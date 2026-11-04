using BillingRequest.Contracts;
using BillingRequest.Domain;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Net;

namespace BillingRequest.Infrastructure;

public sealed class EmailDeliveryOptions
{
    public bool Enabled { get; set; }
    public string ProfileName { get; set; } = "BillingRequestEmailProfile";
    public string AllowedTestRecipient { get; set; } = "richard.havasi@ps-bpo.com";
    public int PollSeconds { get; set; } = 30;
    public int TimeoutSeconds { get; set; } = 30;
    public int BatchSize { get; set; } = 10;
    public int LeaseSeconds { get; set; } = 120;
    public int MaxAttempts { get; set; } = 5;
    public int BaseRetrySeconds { get; set; } = 60;
}

public sealed record EmailAttachment(string FileName, string ContentType, byte[] Content);
public sealed record EmailEnvelope(string MessageId, string Recipient, string Subject, string Body, IReadOnlyList<EmailAttachment> Attachments);
public sealed record EmailSendResult(string ProviderMessageId);

public interface IEmailSender
{
    Task<EmailSendResult> Send(EmailEnvelope envelope, CancellationToken ct);
}

public sealed class EmailSendException(string message, bool outcomeUncertain, Exception? inner = null) : Exception(message, inner)
{
    public bool OutcomeUncertain { get; } = outcomeUncertain;
}

public sealed class StoredProcedureEmailSender(EmailDeliveryOptions options, string applicationConnectionString) : IEmailSender
{
    public async Task<EmailSendResult> Send(EmailEnvelope envelope, CancellationToken ct)
    {
        var recipients = Split(envelope.Recipient);
        if (recipients.Length != 1 || !string.Equals(recipients[0], options.AllowedTestRecipient, StringComparison.OrdinalIgnoreCase))
            throw new EmailSendException($"A tesztküldés címzettje nem engedélyezett: {envelope.Recipient}", false);
        if (string.IsNullOrWhiteSpace(applicationConnectionString))
            throw new EmailSendException("A BillingRequest adatbázis-kapcsolata nincs konfigurálva.", false);
        if (envelope.Subject.Length > 500) throw new EmailSendException("A levél tárgya hosszabb 500 karakternél.", false);

        // E-mail is always submitted through dbo.sendMails in the same database used by BillingRequest.
        await using var connection = new SqlConnection(applicationConnectionString);
        await using var command = new SqlCommand("dbo.sendMails", connection) { CommandType = CommandType.StoredProcedure, CommandTimeout = options.TimeoutSeconds };
        command.Parameters.Add("@Profile_name", SqlDbType.VarChar, 100).Value = options.ProfileName;
        command.Parameters.Add("@Recipients", SqlDbType.VarChar, 5000).Value = recipients[0];
        command.Parameters.Add("@Copy_recipients", SqlDbType.VarChar, 5000).Value = "";
        command.Parameters.Add("@Blind_copy_recipients", SqlDbType.VarChar, 5000).Value = "";
        command.Parameters.Add("@Subject", SqlDbType.VarChar, 500).Value = envelope.Subject;
        var htmlBody = envelope.Body.Contains('<') ? envelope.Body : $"<p>{WebUtility.HtmlEncode(envelope.Body).Replace("\r\n", "<br>").Replace("\n", "<br>")}</p>";
        command.Parameters.Add("@Body", SqlDbType.VarChar, -1).Value = htmlBody;
        // The legacy procedure accepts only a server-side path. New binary attachments remain in the outbox/.eml path until a shared test file store is approved.
        command.Parameters.Add("@FileName", SqlDbType.VarChar, -1).Value = DBNull.Value;
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(options.TimeoutSeconds));
            await connection.OpenAsync(timeout.Token);
            await command.ExecuteNonQueryAsync(timeout.Token);
            // dbo.sendMails does not expose sp_send_dbmail's mailitem_id; retain the stable outbox key for reconciliation.
            return new EmailSendResult($"dbmail:{envelope.MessageId}");
        }
        catch (OperationCanceledException e) { throw new EmailSendException("A Database Mail eredménye időtúllépés vagy leállás miatt bizonytalan.", true, e); }
        catch (SqlException e) { throw new EmailSendException(e.Message, e.Number is -2 or 0, e); }
    }

    private static string[] Split(string value) => value.Split([';', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}

public sealed class DispatchDeliveryService(BillingDbContext db, IEmailSender sender, EmailDeliveryOptions options, TimeProvider clock)
{
    public async Task<int> RunBatch(string owner, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        await db.Database.ExecuteSqlInterpolatedAsync($@"UPDATE [DispatchMessages]
            SET [State] = {(int)DispatchState.Uncertain}, [LastError] = {"A feldolgozó lease lejárt; a küldés eredménye kézi egyeztetést igényel."},
                [LeaseOwner] = NULL, [LeaseUntil] = NULL, [Version] = [Version] + 1
            WHERE [State] = {(int)DispatchState.Processing} AND [LeaseUntil] < {now}", ct);

        var pending = await db.DispatchMessages.AsNoTracking().Where(x => x.State == DispatchState.Pending).ToListAsync(ct);
        var candidates = pending.Where(x => x.NextAttemptAt == null || x.NextAttemptAt <= now)
            .OrderBy(x => x.CreatedAt).Select(x => x.Id).Take(options.BatchSize).ToArray();
        var processed = 0;
        foreach (var id in candidates)
        {
            var leaseUntil = now.AddSeconds(options.LeaseSeconds);
            var claimed = await db.Database.ExecuteSqlInterpolatedAsync($@"UPDATE [DispatchMessages]
                SET [State] = {(int)DispatchState.Processing}, [LeaseOwner] = {owner}, [LeaseUntil] = {leaseUntil},
                    [LastAttemptAt] = {now}, [Attempts] = [Attempts] + 1, [Version] = [Version] + 1
                WHERE [Id] = {id} AND [State] = {(int)DispatchState.Pending}
                    AND ([NextAttemptAt] IS NULL OR [NextAttemptAt] <= {now})", ct);
            if (claimed == 0) continue;
            processed++;
            var row = await db.DispatchMessages.AsNoTracking().SingleAsync(x => x.Id == id, ct);
            var attachments = row.Kind == DispatchKind.Invoice
                ? await db.Attachments.AsNoTracking().Where(x => x.InvoiceId == row.InvoiceId).Select(x => new EmailAttachment(x.FileName, x.ContentType, x.Content)).ToArrayAsync(ct)
                : [];
            try
            {
                var result = await sender.Send(new EmailEnvelope(row.IdempotencyKey, row.Recipient, row.Subject, row.Body, attachments), ct);
                await Complete(id, owner, DispatchState.Sent, null, null, result.ProviderMessageId, clock.GetUtcNow(), CancellationToken.None);
                db.Set<AuditEntry>().Add(new AuditEntry { InvoiceId = row.InvoiceId, At = clock.GetUtcNow(), Actor = "system:email-delivery", Action = "EmailSent", Description = $"Kézbesítve: {row.Kind}; provider: {result.ProviderMessageId}", Snapshot = "{}" });
                await db.SaveChangesAsync(CancellationToken.None);
            }
            catch (EmailSendException e) when (e.OutcomeUncertain)
            {
                await Complete(id, owner, DispatchState.Uncertain, e.Message, null, null, null, CancellationToken.None);
            }
            catch (EmailSendException e)
            {
                var terminal = row.Attempts >= options.MaxAttempts;
                DateTimeOffset? retry = terminal ? null : clock.GetUtcNow().AddSeconds(options.BaseRetrySeconds * Math.Pow(2, Math.Max(0, row.Attempts - 1)));
                await Complete(id, owner, terminal ? DispatchState.Failed : DispatchState.Pending, e.Message, retry, null, null, CancellationToken.None);
            }
        }
        return processed;
    }

    private Task<int> Complete(Guid id, string owner, DispatchState state, string? error, DateTimeOffset? next, string? providerId, DateTimeOffset? sentAt, CancellationToken ct)
        => db.Database.ExecuteSqlInterpolatedAsync($@"UPDATE [DispatchMessages]
            SET [State] = {(int)state}, [LastError] = {error}, [NextAttemptAt] = {next}, [ProviderMessageId] = {providerId},
                [SentAt] = {sentAt}, [LeaseOwner] = NULL, [LeaseUntil] = NULL, [Version] = [Version] + 1
            WHERE [Id] = {id} AND [State] = {(int)DispatchState.Processing} AND [LeaseOwner] = {owner}", ct);
}
