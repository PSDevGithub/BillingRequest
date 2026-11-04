using BillingRequest.Application;
using BillingRequest.Contracts;
namespace BillingRequest.Api;

public static class OperationsEndpoints
{
    private const string ExcelContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    public static void MapOperations(this RouteGroupBuilder api)
    {
        api.MapGet("/exports/{id:guid}/invoices", (Guid id, OperationsService service, CancellationToken ct) => service.ExportInvoices(id, ct));
        api.MapPost("/exports/re-export", (ReExportRequest input, OperationsService service, CancellationToken ct) => service.ReExport(input, ct));
        api.MapGet("/master-data", (MasterDataKind? kind, string? company, string? search, bool? includeInactive, int? limit, OperationsService service, CancellationToken ct) => service.MasterData(kind, company, search, includeInactive == true, limit ?? 2000, ct));
        api.MapPost("/master-data", (SaveMasterData input, OperationsService service, CancellationToken ct) => service.SaveMaster(null, input, ct));
        api.MapPut("/master-data/{id:guid}", (Guid id, SaveMasterData input, OperationsService service, CancellationToken ct) => service.SaveMaster(id, input, ct));
        api.MapPost("/exchange-rates", async (ExchangeRateInput input, OperationsService service, CancellationToken ct) => { await service.SaveRate(input, ct); return Results.NoContent(); });
        api.MapGet("/exchange-rates/quote", (string company, string from, string to, DateOnly asOf, OperationsService service, CancellationToken ct) => service.Quote(company, from, to, asOf, ct));
        api.MapPost("/reference-sync", (ReferenceDataSyncService service, CancellationToken ct) => service.Run(ct));
        api.MapGet("/reference-sync", (int? count, ReferenceDataSyncService service, CancellationToken ct) => service.Runs(count ?? 20, ct));
        api.MapGet("/reference-sync/{id:guid}", (Guid id, ReferenceDataSyncService service, CancellationToken ct) => service.Details(id, ct));
        api.MapGet("/invoices/{id:int}/attachments", (int id, OperationsService service, CancellationToken ct) => service.Attachments(id, ct));
        api.MapGet("/attachment-drafts", (Guid setId, OperationsService service, CancellationToken ct) => service.AttachmentDrafts(setId, ct));
        api.MapPost("/attachment-drafts", async (Guid setId, string name, HttpRequest request, OperationsService service, CancellationToken ct) =>
        {
            const int limit = 10 * 1024 * 1024;
            if (request.ContentLength > limit) return Results.Problem("Legfeljebb 10 MB tölthető fel.", statusCode: 413);
            using var buffer = new MemoryStream(); var block = new byte[81920]; int read;
            while ((read = await request.Body.ReadAsync(block, ct)) > 0) { if (buffer.Length + read > limit) return Results.Problem("Legfeljebb 10 MB tölthető fel.", statusCode: 413); await buffer.WriteAsync(block.AsMemory(0, read), ct); }
            return Results.Ok(await service.StageAttachment(setId, name, request.ContentType, buffer.ToArray(), ct));
        });
        api.MapDelete("/attachment-drafts/{id:guid}", async (Guid id, OperationsService service, CancellationToken ct) => { await service.DeleteAttachmentDraft(id, ct); return Results.NoContent(); });
        api.MapPost("/invoices/{id:int}/attachments", async (int id, long version, string name, HttpRequest request, OperationsService service, CancellationToken ct) =>
        {
            const int limit = 10 * 1024 * 1024;
            if (request.ContentLength > limit) return Results.Problem("Legfeljebb 10 MB tölthető fel.", statusCode: 413);
            using var buffer = new MemoryStream(); var block = new byte[81920]; int read;
            while ((read = await request.Body.ReadAsync(block, ct)) > 0) { if (buffer.Length + read > limit) return Results.Problem("Legfeljebb 10 MB tölthető fel.", statusCode: 413); await buffer.WriteAsync(block.AsMemory(0, read), ct); }
            return Results.Ok(await service.Upload(id, version, name, buffer.ToArray(), ct));
        });
        api.MapGet("/attachments/{id:guid}", async (Guid id, OperationsService service, HttpResponse response, CancellationToken ct) => { var attachment = await service.Download(id, ct); response.Headers.XContentTypeOptions = "nosniff"; return Results.File(attachment.Content, attachment.ContentType, attachment.FileName); });
        api.MapGet("/invoices/{id:int}/document", async (int id, OperationsService service, HttpResponse response, CancellationToken ct) => { var document = await service.DownloadInvoiceDocument(id, ct); response.Headers.XContentTypeOptions = "nosniff"; return Results.File(document.Content, document.ContentType, document.FileName); });
        api.MapDelete("/attachments/{id:guid}", async (Guid id, long version, OperationsService service, CancellationToken ct) => { await service.DeleteAttachment(id, version, ct); return Results.NoContent(); });
        api.MapGet("/rules/{id:int}/history", (int id, OperationsService service, CancellationToken ct) => service.RuleHistory(id, ct));
        api.MapPost("/rules/{id:int}/state", async (int id, RuleStateChange input, OperationsService service, CancellationToken ct) => { await service.ChangeRuleState(id, input, ct); return Results.NoContent(); });
        api.MapPost("/rules/{id:int}/archive", async (int id, VersionRequest input, OperationsService service, CancellationToken ct) => { await service.ArchiveRule(id, input.Version, ct); return Results.NoContent(); });
        api.MapGet("/exports", (OperationsService service, CancellationToken ct) => service.Exports(ct));
        api.MapPost("/exports", (ExportRequest input, OperationsService service, CancellationToken ct) => service.Export(input, ct));
        api.MapPost("/exports/multiple", (ExportRequest input, OperationsService service, CancellationToken ct) => service.ExportMultiple(input, ct));
        api.MapGet("/exports/{id:guid}", async (Guid id, OperationsService service, CancellationToken ct) => { var batch = await service.ExportFile(id, ct); return Results.File(batch.Content, batch.FileName.EndsWith(".xlsx") ? ExcelContentType : "application/octet-stream", batch.FileName); });
        api.MapPost("/ledger/import", async (List<LedgerMatch> input, OperationsService service, CancellationToken ct) => { await service.ImportLedger(input, ct); return Results.NoContent(); });
        api.MapPost("/external-operations/load", (ExternalOperationsSyncService service, CancellationToken ct) => service.Run(ct));
        api.MapGet("/external-operations/runs", (int? count, ExternalOperationsSyncService service, CancellationToken ct) => service.Runs(count ?? 20, ct));
        api.MapGet("/external-operations/runs/{id:guid}", (Guid id, ExternalOperationsSyncService service, CancellationToken ct) => service.Details(id, ct));
        api.MapGet("/reports.xlsx", async (DateOnly from, DateOnly? to, OperationsService service, CancellationToken ct) => Results.File(await service.ReportSpreadsheet(from, to ?? DateOnly.MaxValue, ct), ExcelContentType, "BillingReport.xlsx"));
        api.MapGet("/dispatch", (OperationsService service, CancellationToken ct) => service.Dispatches(ct));
        api.MapPost("/dispatch", (DispatchRequest input, OperationsService service, CancellationToken ct) => service.QueueMail(input, ct));
        api.MapPost("/dispatch/post", async (DispatchRequest input, OperationsService service, CancellationToken ct) => { await service.MarkPosted(input, ct); return Results.NoContent(); });
        api.MapGet("/dispatch/{id:guid}/message", async (Guid id, OperationsService service, CancellationToken ct) => Results.File(await service.PreparedMail(id, ct), "message/rfc822", $"{id:N}.eml"));
        api.MapPost("/dispatch/{id:guid}/reconcile", (Guid id, DispatchReconciliation input, OperationsService service, CancellationToken ct) => service.ReconcileDispatch(id, input, ct));
        api.MapGet("/planning", (string company, DateOnly from, DateOnly to, OperationsService service, CancellationToken ct) => service.Forecast(company, from, to, ct));
        api.MapGet("/planning/detail", (string company, DateOnly from, DateOnly to, OperationsService service, CancellationToken ct) => service.ForecastDetail(company, from, to, ct));
        api.MapPost("/planning/invoice", (SeniorPlanningRequest input, OperationsService service, CancellationToken ct) => service.SeniorPlanning(input, ct));
        api.MapPost("/planning", async (ForecastInput input, OperationsService service, CancellationToken ct) => { await service.SaveForecast(input, ct); return Results.NoContent(); });
        api.MapGet("/job-access", (OperationsService service, CancellationToken ct) => service.Access(ct));
        api.MapPost("/job-access", async (JobAccessInput input, OperationsService service, CancellationToken ct) => { await service.SaveAccess(input, ct); return Results.NoContent(); });
    }
}
