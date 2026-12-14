using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using BillingRequest.Contracts;
using Microsoft.Data.SqlClient;

namespace BillingRequest.LegacyImport;

public sealed record LegacyExportResult(LegacyImportPackage Package, IReadOnlyList<string> Warnings);

public static class LegacySourceExporter
{

    public static async Task<LegacyExportResult> ExportAsync(string connectionString, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        var before = await Fingerprint(connection, cancellationToken);
        var package = new LegacyImportPackage { PackageId = "legacy-full-" + DateTimeOffset.UtcNow.ToString("yyyyMMdd-HHmmss"), ExportedAt = DateTimeOffset.UtcNow, SourceFingerprint = before };
        var warnings = new List<string>();
        var invoices = new Dictionary<int, LegacyInvoiceRow>();
        var storedLines = new Dictionary<int, List<LineAmounts>>();
        var adminTotals = new Dictionary<int, decimal>();

        await using (var command = connection.CreateCommand())
        {
            command.CommandTimeout = 300;
            command.CommandText = @"SELECT ID,Form_Name,InvoiceSource,Customer_ID,Customer_Name,ID_status,Periodic_settlement,Invoice_Date,
ServicePeriod_StartDate,ServicePeriod_EndDate,Due_Date,Perform_Date,[Payment Term],Language_Code,[Other Information],Inv_Currency,
Agreement_Currency,Currency_Rate,VAT_No,VAT_EU_no,SendByPost,SendEmailCentrally,MailRecipient,MailRecipientPerson,MailCountry,MailCity,MailAddress,
MailZipCode,Def_VatCode,Fixed_VatCode,vatPercent,Posted,TS_CREATE,CREATED_BY,OBSOLETE,[Document No_],VAT_Posting_Group,
isFixedDueDate,External_ID,ID_RuleHeader,AlertDate,CONVERT(nvarchar(max),Comment) Comment,InvoiceType,CentralDispatchEmails,BlockedExport,
ServicePeriodComment,adminCostMerge,FormType FROM dbo.InvoiceHeader ORDER BY ID";
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                var id = reader.Int("ID");
                var invoiceDate = reader.Date("Invoice_Date") ?? new DateOnly(2000, 1, 1);
                var due = reader.Date("Due_Date") ?? invoiceDate;
                var performance = reader.Date("Perform_Date") ?? invoiceDate;
                var fixedDue = reader.Bool("isFixedDueDate");
                var input = new InvoiceInput
                {
                    Name = NonEmpty(reader.Text("Form_Name"), "Legacy #" + id), Company = NonEmpty(reader.Text("InvoiceSource"), "HU_PS"), CustomerCode = NonEmpty(reader.Text("Customer_ID"), "UNKNOWN-" + id), CustomerName = reader.Text("Customer_Name"),
                    InvoiceDate = invoiceDate, PaymentTermCode = NonEmpty(reader.Text("Payment Term"), Math.Clamp(due.DayNumber - invoiceDate.DayNumber, 0, 365) + "DAY"), PaymentDays = Math.Clamp(due.DayNumber - invoiceDate.DayNumber, 0, 365), FixedDueDate = fixedDue ? due : null,
                    PeriodicSettlement = reader.Bool("Periodic_settlement"), PeriodStart = reader.Date("ServicePeriod_StartDate"), PeriodEnd = reader.Date("ServicePeriod_EndDate"), PerformanceDate = performance,
                    Currency = NonEmpty(reader.Text("Inv_Currency"), "HUF"), AgreementCurrency = NonEmpty(reader.Text("Agreement_Currency"), "HUF"), ExchangeRate = reader.Decimal("Currency_Rate", 1),
                    LanguageCode = reader.Text("Language_Code"), HeaderText = reader.Text("Other Information"), ServiceDescription = reader.Text("ServicePeriodComment"), VatNumber = reader.Text("VAT_No"), EuVatNumber = reader.Text("VAT_EU_no"),
                    VatPostingGroup = reader.Text("VAT_Posting_Group"), InvoiceDeadline = reader.Date("AlertDate"), InvoiceType = reader.Text("InvoiceType"), RecipientName = reader.Text("MailRecipient"), RecipientPerson = reader.Text("MailRecipientPerson"),
                    PostalCountry = reader.Text("MailCountry"), PostalCode = reader.Text("MailZipCode"), PostalCity = reader.Text("MailCity"), PostalAddress = reader.Text("MailAddress"), SendByPost = reader.Bool("SendByPost"), SendEmailCentrally = reader.Bool("SendEmailCentrally"),
                    RecipientEmail = NormalizeRecipients(reader.Text("CentralDispatchEmails")), Comment = reader.Text("Comment"), AdminVatPercent = reader.Decimal("vatPercent", 27), AdminVatCode = NonEmpty(reader.Text("Fixed_VatCode"), reader.Text("Def_VatCode", "27")), AdminMergeGroup = Math.Clamp(reader.Int("adminCostMerge", 1), 1, 100), BlockedExport = reader.Bool("BlockedExport")
                };
                var row = new LegacyInvoiceRow
                {
                    LegacyId = id.ToString(CultureInfo.InvariantCulture), Number = id, Version = 1, Status = MapStatus(reader.Int("ID_status")), Archived = reader.Bool("OBSOLETE"), Posted = reader.Bool("Posted"), Input = input,
                    Totals = new(due, performance, 0, 0, 0, 0, []), CalculationVersion = "Legacy-stored-v2", CreatedBy = reader.NullableInt("CREATED_BY")?.ToString(CultureInfo.InvariantCulture) ?? "legacy-system",
                    ExternalId = reader.Text("External_ID"), DocumentNumber = reader.Text("Document No_"), RuleLegacyId = reader.NullableInt("ID_RuleHeader")?.ToString(CultureInfo.InvariantCulture),
                    FormType = ParseFormType(reader.Text("FormType"))
                };
                invoices[id] = row; storedLines[id] = [];
            }
        }

        await using (var command = connection.CreateCommand())
        {
            command.CommandText = @"SELECT h.ID StornoId,
MAX(CASE WHEN l.ConnectionType='Original' THEN l.ConnectedFormID END) OriginalId,
MAX(CASE WHEN l.ConnectionType='New' THEN l.ConnectedFormID END) NewId,
s.InvoiceReceivedByCustomer,s.OriginalInvoiceNr,s.ReasonOfTheModification
FROM dbo.InvoiceHeader h
JOIN dbo.Storno s ON s.FormHeaderID=h.ID
LEFT JOIN dbo.StornoLink l ON l.FormHeaderID=h.ID
WHERE h.FormType='Storno'
GROUP BY h.ID,s.InvoiceReceivedByCustomer,s.OriginalInvoiceNr,s.ReasonOfTheModification";
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                var stornoId=reader.Int("StornoId");var originalId=reader.NullableInt("OriginalId");var newId=reader.NullableInt("NewId");
                if(originalId is null||!invoices.ContainsKey(stornoId)||!invoices.ContainsKey(originalId.Value)){warnings.Add($"storno/{stornoId}: incomplete links");continue;}
                var storno=invoices[stornoId];storno.OriginalInvoiceNumber=reader.Text("OriginalInvoiceNr");storno.InvoiceReceivedByCustomer=reader.IsDBNull(reader.GetOrdinal("InvoiceReceivedByCustomer"))?null:reader.GetBoolean(reader.GetOrdinal("InvoiceReceivedByCustomer"));storno.ReasonOfModification=reader.Text("ReasonOfTheModification");
                if(newId is{} replacement&&invoices.TryGetValue(replacement,out var newInvoice)){newInvoice.OriginalInvoiceNumber=storno.OriginalInvoiceNumber;newInvoice.InvoiceReceivedByCustomer=storno.InvoiceReceivedByCustomer;newInvoice.ReasonOfModification=storno.ReasonOfModification;}
                package.Corrections.Add(new LegacyCorrectionRow{LegacyId=stornoId.ToString(CultureInfo.InvariantCulture),OriginalInvoiceLegacyId=originalId.Value.ToString(CultureInfo.InvariantCulture),StornoInvoiceLegacyId=stornoId.ToString(CultureInfo.InvariantCulture),NewInvoiceLegacyId=newId?.ToString(CultureInfo.InvariantCulture)});
            }
        }

        await using (var command = connection.CreateCommand())
        {
            command.CommandTimeout = 300;
            command.CommandText = @"SELECT ID,[Inv_ Header ID] HeaderId,[Order] LineOrder,LineType,[Job No_] JobNumber,[Resource Code] ResourceCode,Merge_,Description,Measure,Inv_Currency,Currency_Rate,vatCode,vatPercent,Quantity,UnitPrice,NetAmount,ConvertedNetAmount,AdminCostPercent,BudgetCode FROM dbo.InvoiceBody ORDER BY [Inv_ Header ID],[Order],ID";
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                var headerId = reader.Int("HeaderId");
                if (!invoices.TryGetValue(headerId, out var invoice)) continue;
                var converted = reader.Decimal("ConvertedNetAmount");
                var net = reader.Decimal("NetAmount");
                var percentText = reader.Text("AdminCostPercent");
                var percent = percentText.Length == 0 ? 0 : decimal.Parse(percentText.Replace(',', '.'), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
                var admin = net == 0 ? 0 : MoneyRound(converted * percent / 100, invoice.Input.Currency);
                var vat = MoneyRound(converted * reader.Decimal("vatPercent") / 100, invoice.Input.Currency)
                    + MoneyRound(admin * invoice.Input.AdminVatPercent / 100, invoice.Input.Currency);
                invoice.Input.Lines.Add(new LineInput { Kind = MapLineKind(reader.Text("LineType")), JobNumber = NonEmpty(reader.Text("JobNumber"), "UNKNOWN"), BudgetCode = reader.Text("BudgetCode"), ResourceCode = reader.Int("ResourceCode"), Description = NonEmpty(reader.Text("Description"), "Legacy line " + reader.Int("ID")), Unit = NonEmpty(reader.Text("Measure"), "DB"), Quantity = reader.Decimal("Quantity", 1), UnitPrice = reader.Decimal("UnitPrice"), VatPercent = reader.Decimal("vatPercent"), AdminPercent = percent, VatCode = reader.Text("vatCode"), Currency = reader.Text("Inv_Currency"), ExchangeRate = reader.Decimal("Currency_Rate", 1), MergeGroup = reader.Int("Merge_") });
                storedLines[headerId].Add(new(net, converted, admin, vat, converted + admin + vat));
            }
        }

        await using (var command = connection.CreateCommand())
        {
            command.CommandTimeout = 300;
            command.CommandText = @"SELECT ID,[Inv_ Header ID] HeaderId,[Job No_] JobNumber,ConvertedNetAmount,NetAmount,BudgetCode FROM dbo.InvoiceBodyAdminCost ORDER BY [Inv_ Header ID],ID";
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                var headerId = reader.Int("HeaderId"); if (!invoices.TryGetValue(headerId, out var invoice)) continue;
                var amount = reader.Decimal("NetAmount");
                invoice.Input.FixedAdminCosts.Add(new FixedAdminCostInput { JobNumber = reader.Text("JobNumber", "UNKNOWN"), BudgetCode = reader.Text("BudgetCode"), NetAmount = amount });
                adminTotals[headerId] = adminTotals.GetValueOrDefault(headerId) + MoneyRound(amount, invoice.Input.Currency);
            }
        }

        foreach (var pair in invoices)
        {
            var invoice = pair.Value; var lines = storedLines[pair.Key];
            var net = lines.Sum(x => x.ConvertedNet);
            var fixedAdmin = adminTotals.GetValueOrDefault(pair.Key);
            var admin = fixedAdmin + lines.Sum(x => x.AdminNet);
            var vat = lines.Sum(x => x.Vat) + invoice.Input.FixedAdminCosts.Sum(cost =>
                MoneyRound(MoneyRound(cost.NetAmount, invoice.Input.Currency) * invoice.Input.AdminVatPercent / 100, invoice.Input.Currency));
            invoice.Totals = new(invoice.Totals.DueDate, invoice.Totals.PerformanceDate, net, admin, vat, net + admin + vat, lines);
        }

        await using (var command = connection.CreateCommand())
        {
            command.CommandTimeout = 300;
            command.CommandText = @"SELECT h.ID,h.ID_invoiceHeader,h.TS_CREATE,h.CREATED_BY,h.Description,s.Name StatusName FROM dbo.StatusHistory h LEFT JOIN dbo.Statuses s ON s.ID_Status=h.ID_status ORDER BY h.ID_invoiceHeader,h.ID";
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken)) if (invoices.TryGetValue(reader.Int("ID_invoiceHeader"), out var invoice)) invoice.History.Add(new LegacyAuditRow { LegacyId = reader.Int("ID").ToString(), At = reader.Offset("TS_CREATE"), Actor = reader.NullableInt("CREATED_BY")?.ToString() ?? "legacy-system", Action = "Status:" + reader.Text("StatusName", "Unknown"), Description = reader.Text("Description"), Snapshot = "{}" });
        }

        await using (var command = connection.CreateCommand())
        {
            command.CommandTimeout = 300;
            command.CommandText = @"SELECT ID,ID_InvoiceHeader,DateOfSendingToClient,MaiTo,MailSubject,TS_CREATE FROM dbo.tbl_SentBRFormsToClient ORDER BY ID_InvoiceHeader,ID";
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken)) if (invoices.TryGetValue(reader.Int("ID_InvoiceHeader"), out var invoice)) invoice.Dispatches.Add(new LegacyDispatchRow { LegacyId = reader.Int("ID").ToString(), Recipient = reader.Text("MaiTo"), Subject = reader.Text("MailSubject"), Body = "", Kind = DispatchKind.Invoice, Attempts = 1, CreatedAt = reader.Offset("TS_CREATE", reader.Offset("DateOfSendingToClient")), SentAt = reader.Offset("DateOfSendingToClient"), ProviderMessageId = "legacy-sent-" + reader.Int("ID") });
        }

        await ExportAttachments(connection, invoices, warnings, cancellationToken);
        await ExportRules(connection, package, invoices, warnings, cancellationToken);
        var ruleIds = package.Rules.Select(x => x.LegacyId).ToHashSet(StringComparer.Ordinal);
        foreach (var invoice in invoices.Values.Where(x => x.RuleLegacyId is { Length: > 0 } && !ruleIds.Contains(x.RuleLegacyId))) { warnings.Add($"invoice/{invoice.LegacyId}: missing rule {invoice.RuleLegacyId}"); invoice.RuleLegacyId = null; }
        package.Invoices = invoices.Values.OrderBy(x => x.Number).ToList();
        var after = await Fingerprint(connection, cancellationToken);
        if (!string.Equals(before, after, StringComparison.Ordinal)) throw new InvalidOperationException("A régi adatbázis az export közben megváltozott; a csomag eldobva, új export szükséges.");
        return new(package, warnings);
    }

    private static async Task ExportRules(SqlConnection connection, LegacyImportPackage package, Dictionary<int, LegacyInvoiceRow> invoices, List<string> warnings, CancellationToken ct)
    {
        var rules = new Dictionary<int, LegacyRuleRow>();
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = @"SELECT r.ID,r.Name,r.Invoince_Source,r.ID_Customer,r.InvoiceDay,r.ID_Frequency,r.InvoiceMonth,r.Const_InvoiceHeader,r.DeadlineFlag,r.ID_InvoiceHeader,r.OBSOLATE,r.VALID_FROM,r.VALID_TO,r.CREATED_BY,r.FormCreationBeforeInvoiceDate,f.FrequencyValue FROM dbo.tbl_RuleHeader r LEFT JOIN dbo.tbl_RuleFrequency f ON f.ID=r.ID_Frequency ORDER BY r.ID";
            await using var reader = await command.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                var id = reader.Int("ID"); var template = reader.NullableInt("ID_InvoiceHeader"); var hasTemplate = template is not null && invoices.ContainsKey(template.Value);
                if (template is not null && !hasTemplate) warnings.Add($"rule/{id}: missing template invoice {template}");
                var input = new RuleInput { Name = NonEmpty(reader.Text("Name"), "Legacy rule " + id), StartDate = reader.Date("VALID_FROM") ?? new DateOnly(2000, 1, 1), EndDate = reader.Date("VALID_TO"), InvoiceDay = Math.Clamp(reader.Int("InvoiceDay", 1), 1, 31), FrequencyMonths = Math.Max(1, reader.NullableInt("FrequencyValue") ?? Frequency(reader.Int("ID_Frequency"))), CreateDaysBefore = Math.Clamp(reader.Int("FormCreationBeforeInvoiceDate"), 0, 60), Active = true, UseLegacyCalendar = true, FixedInvoice = reader.Bool("Const_InvoiceHeader"), LegacyFrequencyId = reader.Int("ID_Frequency", 1), InvoiceMonth = reader.Int("InvoiceMonth", 1), DeadlineFlag = reader.Int("DeadlineFlag", 2) };
                var company = NonEmpty(reader.Text("Invoince_Source"), "HU_PS"); var customer = NonEmpty(reader.Text("ID_Customer"), "UNKNOWN-" + id);
                if (!hasTemplate) input.Invoice = new InvoiceInput { Name = input.Name, Company = company, CustomerCode = customer, CustomerName = customer, InvoiceDate = input.StartDate, Lines = [] };
                rules[id] = new LegacyRuleRow { LegacyId = id.ToString(), Number = id, Version = 1, Name = input.Name, Company = company, CreatedBy = reader.NullableInt("CREATED_BY")?.ToString() ?? "legacy-system", TemplateInvoiceLegacyId = hasTemplate ? template!.Value.ToString() : null, Input = input, Archived = reader.Bool("OBSOLATE") || !hasTemplate };
            }
        }
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = @"SELECT h.ID,h.ID_RuleHeader,h.ID_RuleStatus,h.Status_Date,h.TS_CREATE,h.CREATED_BY,s.Name FROM dbo.tbl_RuleStatusHistory h LEFT JOIN dbo.tbl_RuleStatus s ON s.ID=h.ID_RuleStatus ORDER BY h.ID_RuleHeader,h.ID";
            await using var reader = await command.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct)) if (rules.TryGetValue(reader.Int("ID_RuleHeader"), out var rule))
            {
                var active = reader.Int("ID_RuleStatus") == 1; var id = reader.Int("ID"); var at = reader.Offset("TS_CREATE"); var effective = reader.DateTimeDate("Status_Date");
                rule.Statuses.Add(new LegacyRuleStatusRow { LegacyId = id.ToString(), Active = active, EffectiveFrom = effective, Sequence = id, Reason = reader.Text("Name", active ? "Enabled" : "Disabled") });
                rule.History.Add(new LegacyRuleAuditRow { LegacyId = id.ToString(), At = at, Actor = reader.NullableInt("CREATED_BY")?.ToString() ?? "legacy-system", Action = "Status:" + reader.Text("Name"), Snapshot = "{}" });
                rule.Input.Active = active;
            }
        }
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = @"SELECT b.ID,b.ID_RuleHeader,b.ID_Job,j.JobNumber,b.OBSOLATE,b.VALID_FROM,b.VALID_TO,b.TS_CREATE,b.TS_MODIFY,b.CREATED_BY,b.MODIFIED_BY
FROM dbo.tbl_RuleBody b
LEFT JOIN [PSDEV1].[PS_Intranet_Latest].[job].[tbl_JobList] j ON j.ID=b.ID_Job
ORDER BY b.ID_RuleHeader,b.ID";
            await using var reader = await command.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct)) if (rules.TryGetValue(reader.Int("ID_RuleHeader"), out var rule))
            {
                var id = reader.Int("ID"); var jobNumber = reader.Text("JobNumber");
                if (string.IsNullOrWhiteSpace(jobNumber)) warnings.Add($"ruleJob/{id}: job {reader.Int("ID_Job")} cannot be resolved");
                rule.Jobs.Add(new LegacyRuleJobRow
                {
                    LegacyId=id.ToString(), LegacyJobId=reader.Int("ID_Job"), JobNumber=jobNumber,
                    Obsolete=reader.Bool("OBSOLATE"), ValidFrom=reader.Date("VALID_FROM")??rule.Input.StartDate,
                    ValidTo=reader.Date("VALID_TO"), CreatedAt=reader.Offset("TS_CREATE"), ModifiedAt=reader.Offset("TS_MODIFY",reader.Offset("TS_CREATE")),
                    CreatedBy=reader.NullableInt("CREATED_BY")?.ToString()??"legacy-system", ModifiedBy=reader.NullableInt("MODIFIED_BY")?.ToString()??"legacy-system"
                });
            }
        }
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = @"SELECT h.ID,h.ID_RuleBody,h.ID_RuleHeader,h.ID_Job,j.JobNumber,h.OBSOLATE,h.VALID_FROM,h.VALID_TO,h.TS_CREATE,h.MODIFIED_BY,h.CREATED_BY
FROM dbo.tbl_RuleBodyHistory h
LEFT JOIN [PSDEV1].[PS_Intranet_Latest].[job].[tbl_JobList] j ON j.ID=h.ID_Job
ORDER BY h.ID_RuleHeader,h.ID";
            await using var reader = await command.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct)) if (rules.TryGetValue(reader.Int("ID_RuleHeader"), out var rule))
            {
                var bodyId=reader.NullableInt("ID_RuleBody"); var job=bodyId==null?null:rule.Jobs.FirstOrDefault(x=>x.LegacyId==bodyId.Value.ToString());
                if(job==null){warnings.Add($"ruleJobHistory/{reader.Int("ID")}: missing body {bodyId}");continue;}
                job.History.Add(new LegacyRuleJobHistoryRow{LegacyId=reader.Int("ID").ToString(),JobNumber=reader.Text("JobNumber",job.JobNumber),Obsolete=reader.Bool("OBSOLATE"),
                    ValidFrom=reader.Date("VALID_FROM")??job.ValidFrom,ValidTo=reader.Date("VALID_TO"),At=reader.Offset("TS_CREATE"),
                    Actor=reader.NullableInt("MODIFIED_BY")?.ToString()??reader.NullableInt("CREATED_BY")?.ToString()??"legacy-system"});
            }
        }
        foreach(var rule in rules.Values) rule.Input.Jobs=rule.Jobs.Select(x=>new RuleJobInput{JobNumber=x.JobNumber,LegacyJobId=x.LegacyJobId,Obsolete=x.Obsolete,ValidFrom=x.ValidFrom,ValidTo=x.ValidTo}).ToList();
        package.Rules = rules.Values.OrderBy(x => x.Number).ToList();
    }
    private static InvoiceFormType ParseFormType(string value)=>value switch{"Storno"=>InvoiceFormType.Storno,"New"=>InvoiceFormType.New,_=>InvoiceFormType.Normal};

    private static async Task ExportAttachments(SqlConnection connection, Dictionary<int, LegacyInvoiceRow> invoices, List<string> warnings, CancellationToken ct)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT ID,HeaderID,AttachmentURL,CREATED_BY,TS_CREATE FROM dbo.InvoiceAttachments WHERE OBSOLETE=0 ORDER BY HeaderID,ID";
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var id = reader.Int("ID"); if (!invoices.TryGetValue(reader.Int("HeaderID"), out var invoice)) { warnings.Add($"attachment/{id}: orphan header"); continue; }
            var path = reader.Text("AttachmentURL");
            try
            {
                if (!File.Exists(path)) { warnings.Add($"attachment/{id}: content not reachable"); continue; }
                var content = await File.ReadAllBytesAsync(path, ct); var fileName = Path.GetFileName(path);
                invoice.Attachments.Add(new LegacyAttachmentRow { LegacyId = id.ToString(), FileName = string.IsNullOrWhiteSpace(fileName) ? "legacy-attachment-" + id : fileName, ContentType = ContentType(fileName), Base64Content = Convert.ToBase64String(content), Sha256 = Convert.ToHexString(SHA256.HashData(content)), UploadedAt = reader.Offset("TS_CREATE"), UploadedBy = reader.NullableInt("CREATED_BY")?.ToString() ?? "legacy-system" });
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or NotSupportedException) { warnings.Add($"attachment/{id}: {error.GetType().Name}"); }
        }
    }

    private static async Task<string> Fingerprint(SqlConnection connection, CancellationToken ct)
    {
        await using var command = connection.CreateCommand();
        command.CommandTimeout = 300;
        command.CommandText = @"SELECT CONCAT(
(SELECT CONCAT(COUNT_BIG(*),'/',ISNULL(MAX(ID),0),'/',ISNULL(CONVERT(varchar(33),MAX(TS_MODIFY),126),'')) FROM dbo.InvoiceHeader),'|',
(SELECT CONCAT(COUNT_BIG(*),'/',ISNULL(MAX(ID),0),'/',ISNULL(CONVERT(varchar(33),MAX(TS_MODIFY),126),'')) FROM dbo.InvoiceBody),'|',
(SELECT CONCAT(COUNT_BIG(*),'/',ISNULL(MAX(ID),0)) FROM dbo.StatusHistory),'|',
(SELECT CONCAT(COUNT_BIG(*),'/',ISNULL(MAX(ID),0),'/',ISNULL(CONVERT(varchar(33),MAX(TS_MODIFY),126),'')) FROM dbo.tbl_RuleHeader),'|',
(SELECT CONCAT(COUNT_BIG(*),'/',ISNULL(MAX(ID),0),'/',ISNULL(CONVERT(varchar(33),MAX(TS_MODIFY),126),'')) FROM dbo.tbl_RuleBody),'|',
(SELECT CONCAT(COUNT_BIG(*),'/',ISNULL(MAX(ID),0)) FROM dbo.tbl_RuleBodyHistory),'|',
(SELECT CONCAT(COUNT_BIG(*),'/',ISNULL(MAX(ID),0)) FROM dbo.tbl_RuleStatusHistory),'|',
(SELECT CONCAT(COUNT_BIG(*),'/',ISNULL(MAX(ID),0)) FROM dbo.InvoiceAttachments),'|',
(SELECT CONCAT(COUNT_BIG(*),'/',ISNULL(MAX(ID),0)) FROM dbo.tbl_SentBRFormsToClient))";
        var text = Convert.ToString(await command.ExecuteScalarAsync(ct)) ?? "";
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    }

    private static RequestStatus MapStatus(int value) => value switch { 1 => RequestStatus.Created, 2 => RequestStatus.Approved, 3 => RequestStatus.Submitted, 4 => RequestStatus.Exported, 5 => RequestStatus.Completed, 6 => RequestStatus.NotInvoiced, _ => RequestStatus.Created };
    private static string NormalizeRecipients(string value) => string.Join(";", value.Split([';', ','], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
    private static LineKind MapLineKind(string value) => value.Trim().ToLowerInvariant() switch { "outofpocket" => LineKind.OutOfPocket, "damages" => LineKind.Damages, "advance" => LineKind.Advance, "other fee" => LineKind.OtherFee, "admin" => LineKind.Admin, _ => LineKind.Normal };
    private static int Frequency(int value) => value switch { 2 => 2, 3 => 3, 4 => 6, 5 => 12, _ => 1 };
    private static decimal MoneyRound(decimal value, string currency) => decimal.Round(value, currency == "HUF" ? 0 : 2, MidpointRounding.ToEven);
    private static string ContentType(string file) => Path.GetExtension(file).ToLowerInvariant() switch { ".pdf" => "application/pdf", ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", ".xls" => "application/vnd.ms-excel", ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document", ".doc" => "application/msword", ".png" => "image/png", ".jpg" or ".jpeg" => "image/jpeg", ".txt" => "text/plain", _ => "application/octet-stream" };
    private static string NonEmpty(string value, string fallback) => string.IsNullOrWhiteSpace(value) ? fallback : value;
}

internal static class SqlReaderExtensions
{
    public static int Int(this SqlDataReader reader, string name, int fallback = 0) => reader[name] is DBNull ? fallback : Convert.ToInt32(reader[name], CultureInfo.InvariantCulture);
    public static int? NullableInt(this SqlDataReader reader, string name) => reader[name] is DBNull ? null : Convert.ToInt32(reader[name], CultureInfo.InvariantCulture);
    public static decimal Decimal(this SqlDataReader reader, string name, decimal fallback = 0) => reader[name] is DBNull ? fallback : Convert.ToDecimal(reader[name], CultureInfo.InvariantCulture);
    public static bool Bool(this SqlDataReader reader, string name) => reader[name] is not DBNull && Convert.ToBoolean(reader[name], CultureInfo.InvariantCulture);
    public static string Text(this SqlDataReader reader, string name, string fallback = "") => reader[name] is DBNull ? fallback : (Convert.ToString(reader[name], CultureInfo.InvariantCulture) ?? fallback).Trim();
    public static DateOnly? Date(this SqlDataReader reader, string name) => reader[name] is DBNull ? null : DateOnly.FromDateTime(Convert.ToDateTime(reader[name], CultureInfo.InvariantCulture));
    public static DateOnly DateTimeDate(this SqlDataReader reader, string name) => DateOnly.FromDateTime(Convert.ToDateTime(reader[name], CultureInfo.InvariantCulture));
    public static DateTimeOffset Offset(this SqlDataReader reader, string name, DateTimeOffset? fallback = null) => reader[name] is DBNull ? fallback ?? DateTimeOffset.UnixEpoch : new DateTimeOffset(DateTime.SpecifyKind(Convert.ToDateTime(reader[name], CultureInfo.InvariantCulture), DateTimeKind.Local));
}
