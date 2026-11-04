using BillingRequest.Contracts;
using BillingRequest.Domain;
using BillingRequest.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace BillingRequest.LegacyImport;

public sealed record LegacyStornoBackfillResult(int Corrections, int ImportedInvoices, int UpdatedInvoices, int Unchanged);

public static class LegacyStornoBackfill
{
    public static async Task<LegacyStornoBackfillResult> Run(string legacyConnection, BillingDbContext target, CancellationToken ct=default)
    {
        var export=await LegacySourceExporter.ExportAsync(legacyConnection,ct);
        var package=export.Package;
        var sourceInvoices=package.Invoices.ToDictionary(x=>x.LegacyId,StringComparer.Ordinal);
        var correctionIds=package.Corrections.SelectMany(x=>new[]{x.OriginalInvoiceLegacyId,x.StornoInvoiceLegacyId,x.NewInvoiceLegacyId})
            .Where(x=>!string.IsNullOrWhiteSpace(x)).Select(x=>x!).ToHashSet(StringComparer.Ordinal);
        var numericIds=correctionIds.Select(x=>int.Parse(x)).ToArray();

        await using var transaction=await target.Database.BeginTransactionAsync(ct);
        var invoices=await target.Invoices.Where(x=>numericIds.Contains(x.Id)).ToDictionaryAsync(x=>x.Id,ct);
        var imported=0;
        foreach(var legacyId in correctionIds)
        {
            var id=int.Parse(legacyId);
            if(invoices.ContainsKey(id))continue;
            var row=sourceInvoices[legacyId];
            var invoice=new Invoice{Id=id,Version=row.Version,Name=row.Input.Name,CustomerName=row.Input.CustomerName,CustomerCode=row.Input.CustomerCode,Company=row.Input.Company,InvoiceDate=row.Input.InvoiceDate,PerformanceDate=row.Totals.PerformanceDate,Currency=row.Input.Currency,Status=row.Status,Archived=row.Archived,SendByPost=row.Input.SendByPost,Posted=row.Posted,Data=row.Input,Totals=row.Totals,CalculationVersion=row.CalculationVersion,CreatedBy=row.CreatedBy,ExternalId=row.ExternalId,DocumentNumber=row.DocumentNumber,FormType=row.FormType,OriginalInvoiceNumber=row.OriginalInvoiceNumber,InvoiceReceivedByCustomer=row.InvoiceReceivedByCustomer,ReasonOfModification=row.ReasonOfModification,GenerationKey="legacy-storno:"+legacyId};
            target.Invoices.Add(invoice);invoices[id]=invoice;imported++;
        }
        if(imported>0)
        {
            await target.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT dbo.Invoices ON",ct);
            try{await target.SaveChangesAsync(ct);}finally{await target.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT dbo.Invoices OFF",ct);}
            foreach(var legacyId in correctionIds)
            {
                var id=int.Parse(legacyId);var row=sourceInvoices[legacyId];var invoice=invoices[id];
                if(invoice.History.Count==0)foreach(var history in row.History)invoice.History.Add(new AuditEntry{InvoiceId=id,At=history.At,Actor=history.Actor,Action="Legacy:"+history.Action,Description=history.Description,Snapshot=history.Snapshot});
            }
        }

        var updated=0;var unchanged=0;
        foreach(var correction in package.Corrections)
        {
            var originalId=int.Parse(correction.OriginalInvoiceLegacyId);var stornoId=int.Parse(correction.StornoInvoiceLegacyId);var newId=correction.NewInvoiceLegacyId is{Length:>0} value?int.Parse(value):(int?)null;
            if(!invoices.TryGetValue(originalId,out var original)||!invoices.TryGetValue(stornoId,out var storno)||newId is{} replacement&&!invoices.ContainsKey(replacement))throw new InvalidDataException($"Storno {stornoId}: a kapcsolt form hiányzik a céladatbázisból.");
            original.FormType=InvoiceFormType.Normal;
            updated+=Set(storno,sourceInvoices[correction.StornoInvoiceLegacyId]);
            if(newId is{} replacementId)updated+=Set(invoices[replacementId],sourceInvoices[correction.NewInvoiceLegacyId!]);
            if(await target.InvoiceCorrections.AnyAsync(x=>x.OriginalInvoiceId==originalId||x.StornoInvoiceId==stornoId,ct))unchanged++;
            else target.InvoiceCorrections.Add(new InvoiceCorrection{OriginalInvoiceId=originalId,StornoInvoiceId=stornoId,NewInvoiceId=newId});
        }
        await target.SaveChangesAsync(ct);await transaction.CommitAsync(ct);
        return new(package.Corrections.Count,imported,updated,unchanged);
    }

    private static int Set(Invoice invoice,LegacyInvoiceRow row)
    {
        var changed=invoice.FormType!=row.FormType||invoice.OriginalInvoiceNumber!=row.OriginalInvoiceNumber||invoice.InvoiceReceivedByCustomer!=row.InvoiceReceivedByCustomer||invoice.ReasonOfModification!=row.ReasonOfModification;
        invoice.FormType=row.FormType;invoice.OriginalInvoiceNumber=row.OriginalInvoiceNumber;invoice.InvoiceReceivedByCustomer=row.InvoiceReceivedByCustomer;invoice.ReasonOfModification=row.ReasonOfModification;
        return changed?1:0;
    }
}
