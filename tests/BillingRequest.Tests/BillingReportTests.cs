using System.IO.Compression;
using System.Xml.Linq;
using BillingRequest.Application;
using BillingRequest.Contracts;
using BillingRequest.Domain;

namespace BillingRequest.Tests;

public sealed class BillingReportTests
{
    [Fact]
    public void ReportDatesAreExcelDatesWithLegacyFormattingAndAmountsKeepPrecision()
    {
        var input=DomainTests.Input();input.InvoiceDate=new(2024,2,29);input.PeriodStart=new(2024,2,1);input.PeriodEnd=new(2024,2,29);
        input.Lines[0].UnitPrice=1234.56m;
        var invoice=new Invoice { Data=input,Totals=InvoicePolicy.Calculate(input) };
        invoice.History.Add(new(){Action="LedgerImported",At=new(2024,2,29,23,30,0,TimeSpan.Zero)});
        using var archive=new ZipArchive(new MemoryStream(BillingReportWriter.Write([invoice])));
        XNamespace ns="http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        var sheet=XDocument.Load(archive.GetEntry("xl/worksheets/sheet2.xml")!.Open());
        XElement Cell(string reference)=>sheet.Descendants(ns+"c").Single(x=>(string?)x.Attribute("r")==reference);
        var dates=new Dictionary<string,DateOnly>{{"G2",input.InvoiceDate},{"H2",input.PeriodStart.Value},{"I2",input.PeriodEnd.Value},{"K2",invoice.Totals.DueDate},{"L2",invoice.Totals.PerformanceDate},{"R2",new(2024,3,1)}};
        foreach(var (reference,expected) in dates)
        {
            var cell=Cell(reference);Assert.Equal("2",(string?)cell.Attribute("s"));Assert.Null(cell.Attribute("t"));
            var serial=double.Parse(cell.Element(ns+"v")!.Value,System.Globalization.CultureInfo.InvariantCulture);
            Assert.Equal(expected,DateOnly.FromDateTime(DateTime.FromOADate(serial)));
        }
        Assert.Equal("45351",Cell("G2").Value); // Excel's 1900-system leap-day serial.
        Assert.Equal("1234.56",Cell("AD2").Value);Assert.Equal("4",(string?)Cell("AD2").Attribute("s"));
        Assert.Equal("inlineStr",(string?)Cell("G1").Attribute("t"));
        var styles=XDocument.Load(archive.GetEntry("xl/styles.xml")!.Open());
        Assert.Contains(styles.Descendants(ns+"numFmt"), format => (string?)format.Attribute("formatCode") == "yyyy.mm.dd");
        Assert.Equal("164",(string?)styles.Root!.Element(ns+"cellXfs")!.Elements().ElementAt(2).Attribute("numFmtId"));
        XNamespace rel="http://schemas.openxmlformats.org/package/2006/relationships";
        var relationships=XDocument.Load(archive.GetEntry("xl/_rels/workbook.xml.rels")!.Open());
        Assert.Contains(relationships.Elements().Elements(rel+"Relationship"),x=>(string?)x.Attribute("Target")=="styles.xml");
    }

    [Fact]
    public void MissingDatesStayBlankAndUnformattedExportKeepsText()
    {
        var input=DomainTests.Input();var invoice=new Invoice{Data=input,Totals=InvoicePolicy.Calculate(input)};
        XNamespace ns="http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        using(var archive=new ZipArchive(new MemoryStream(BillingReportWriter.Write([invoice]))))
        {
            var sheet=XDocument.Load(archive.GetEntry("xl/worksheets/sheet2.xml")!.Open());
            foreach(var reference in new[]{"H2","I2","R2"})
                Assert.Empty(sheet.Descendants(ns+"c").Single(x=>(string?)x.Attribute("r")==reference).Elements());
        }
        using var export=new ZipArchive(new MemoryStream(SpreadsheetWriter.Write([new[]{"Date","Text"},new[]{"2024-02-29","=1+1"}],"data")));
        Assert.Null(export.GetEntry("xl/styles.xml"));
        var exported=XDocument.Load(export.GetEntry("xl/worksheets/sheet1.xml")!.Open());
        Assert.All(exported.Descendants(ns+"c"),cell=>Assert.Equal("inlineStr",(string?)cell.Attribute("t")));
        Assert.Empty(exported.Descendants(ns+"f"));
    }
    [Fact]
    public void CompletionDateUsesBudapestMidnightAndRequiresImportEvidence()
    {
        var invoice = new Invoice { Status = RequestStatus.Completed };
        Assert.Null(BillingReportPolicy.CompletionDate(invoice));
        invoice.History.Add(new() { Action = "LedgerImported", At = new(2026, 9, 23, 22, 30, 0, TimeSpan.Zero) });
        Assert.Equal(new DateOnly(2026, 9, 24), BillingReportPolicy.CompletionDate(invoice));
        Assert.Single(BillingReportPolicy.Select([invoice], new(2026, 9, 24), new(2026, 9, 24)));
        invoice.Archived = true;
        Assert.Empty(BillingReportPolicy.Select([invoice], DateOnly.MinValue, DateOnly.MaxValue));
    }

    [Fact]
    public void WorkbookKeepsLegacyColumnsPerLineAndStoredAmountsWithoutExecutingText()
    {
        var input = DomainTests.Input("=1+1");
        input.Lines[0].AdminPercent = 0;
        input.Lines.Add(new() { JobNumber = "OTHER", Description = "+SUM(A1:A2)", Quantity = 3, UnitPrice = 10 });
        var totals = InvoicePolicy.Calculate(input);
        var invoice = new Invoice { Data = input, Totals = totals, Id = 42 };
        input.Lines[0].UnitPrice = 999; // Reading a report must not recalculate saved totals.
        using var archive = new ZipArchive(new MemoryStream(BillingReportWriter.Write([invoice])));
        var sheet = XDocument.Load(archive.GetEntry("xl/worksheets/sheet2.xml")!.Open());
        XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        var rows = sheet.Descendants(ns + "row").ToArray();
        Assert.Equal(3, rows.Length); Assert.All(rows, row => Assert.Equal(32, row.Elements(ns + "c").Count()));
        Assert.Equal("ConvertedNetAmount", rows[0].Elements(ns + "c").Last().Value);
        Assert.Equal("inlineStr", (string?)rows[1].Elements(ns + "c").ElementAt(1).Attribute("t"));
        Assert.Equal("=1+1", rows[1].Elements(ns + "c").ElementAt(1).Value);
        Assert.Equal("20000", rows[1].Elements(ns + "c").ElementAt(30).Value);
        Assert.Null(rows[1].Elements(ns + "c").ElementAt(30).Attribute("t"));
        Assert.Empty(sheet.Descendants(ns + "f"));
    }

    [Fact]
    public void WorkbookHasSanitizedRefreshableLegacyPivotOverTheCompleteDataRange()
    {
        var input = DomainTests.Input();
        input.Lines[0].AdminPercent = 0;
        input.Lines.Add(new() { JobNumber = "SECOND", ResourceCode = 42, Description = "Second", Unit = "O", Quantity = 1, UnitPrice = 10 });
        var invoice = new Invoice { Data = input, Totals = InvoicePolicy.Calculate(input) };
        using var archive = new ZipArchive(new MemoryStream(BillingReportWriter.Write([invoice])));
        XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        Assert.NotNull(archive.GetEntry("xl/pivotTables/pivotTable1.xml"));
        Assert.NotNull(archive.GetEntry("xl/pivotCache/pivotCacheDefinition1.xml"));
        Assert.NotNull(archive.GetEntry("xl/pivotCache/pivotCacheRecords1.xml"));
        Assert.NotNull(archive.GetEntry("xl/sharedStrings.xml")); // contains only headers and synthetic template values
        Assert.DoesNotContain(archive.Entries, entry => entry.FullName.StartsWith("customXml/", StringComparison.Ordinal));
        var workbook = XDocument.Load(archive.GetEntry("xl/workbook.xml")!.Open());
        Assert.Equal(["Pivot", "Data"], workbook.Descendants(ns + "sheet").Select(x => (string)x.Attribute("name")!).ToArray());
        var cache = XDocument.Load(archive.GetEntry("xl/pivotCache/pivotCacheDefinition1.xml")!.Open());
        Assert.Equal("A1:AF3", (string?)cache.Descendants(ns + "worksheetSource").Single().Attribute("ref"));
        Assert.Equal("1", (string?)cache.Root!.Attribute("refreshOnLoad"));
        Assert.Equal("1", (string?)cache.Root.Attribute("saveData"));
        Assert.Equal(32, cache.Descendants(ns + "cacheField").Count());
        Assert.Null(cache.Root.Attribute("refreshedBy"));
        var pivot = XDocument.Load(archive.GetEntry("xl/pivotTables/pivotTable1.xml")!.Open());
        Assert.Equal("PivotStyleLight16", (string?)pivot.Descendants(ns + "pivotTableStyleInfo").Single().Attribute("name"));
        Assert.Equal("21", (string?)pivot.Descendants(ns + "pageField").Single().Attribute("fld"));
        Assert.Equal("23", (string?)pivot.Descendants(ns + "rowFields").Elements(ns + "field").Single().Attribute("x"));
        Assert.Equal("9", (string?)pivot.Descendants(ns + "colFields").Elements(ns + "field").Single().Attribute("x"));
        Assert.Equal("31", (string?)pivot.Descendants(ns + "dataField").Single().Attribute("fld"));
        var allText = string.Join("", archive.Entries.Where(x => x.FullName.EndsWith(".xml", StringComparison.Ordinal)).Select(Read));
        Assert.DoesNotContain("C:\\Users\\", allText, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("richa", allText, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("havasi", allText, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ReportAddsOneAdminLinePerJobAndBudgetAndReconcilesStoredNetTotal()
    {
        var input = DomainTests.Input();
        input.Lines[0].AdminPercent = 10;
        input.Lines.Add(new() { JobNumber = input.Lines[0].JobNumber, BudgetCode = "B2", ResourceCode = 9, Description = "Other", Unit = "O", Quantity = 1, UnitPrice = 1000, AdminPercent = 5 });
        input.FixedAdminCosts.Add(new() { JobNumber = input.Lines[0].JobNumber, BudgetCode = "B2", NetAmount = 250 });
        var invoice = new Invoice { Data = input, Totals = InvoicePolicy.Calculate(input) };
        using var archive = new ZipArchive(new MemoryStream(BillingReportWriter.Write([invoice])));
        XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        var sheet = XDocument.Load(archive.GetEntry("xl/worksheets/sheet2.xml")!.Open());
        var rows = sheet.Descendants(ns + "row").Skip(1).ToArray();
        Assert.Equal(4, rows.Length); // two business rows + two distinct (job, budget) admin rows
        Assert.All(rows.Skip(2), row => Assert.Equal("admincost", row.Elements(ns + "c").ElementAt(20).Value));
        Assert.All(rows.Skip(2), row => Assert.Equal("17", row.Elements(ns + "c").ElementAt(22).Value));
        var exported = rows.Sum(row => decimal.Parse(row.Elements(ns + "c").ElementAt(31).Value, System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal(invoice.Totals.Net + invoice.Totals.AdminNet, exported);
        var pivot = XDocument.Load(archive.GetEntry("xl/worksheets/sheet1.xml")!.Open());
        var grandRow = pivot.Descendants(ns + "row").Single(row => row.Elements(ns + "c").First().Value == "Végösszeg");
        Assert.Equal(exported, decimal.Parse(grandRow.Elements(ns + "c").Last().Value, System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public void EmptyAndLargeReportsKeepAValidFullPivotSourceRange()
    {
        XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        using (var empty = new ZipArchive(new MemoryStream(BillingReportWriter.Write([]))))
        {
            var cache = XDocument.Load(empty.GetEntry("xl/pivotCache/pivotCacheDefinition1.xml")!.Open());
            Assert.Equal("A1:AF1", (string?)cache.Descendants(ns + "worksheetSource").Single().Attribute("ref"));
        }
        var invoices = Enumerable.Range(0, 2500).Select(i =>
        {
            var input = DomainTests.Input($"Report {i}");
            input.Lines[0].AdminPercent = 0;
            var invoice = new Invoice { Data = input, Totals = InvoicePolicy.Calculate(input), Id = i + 1 };
            return invoice;
        }).ToArray();
        using var large = new ZipArchive(new MemoryStream(BillingReportWriter.Write(invoices)));
        var largeCache = XDocument.Load(large.GetEntry("xl/pivotCache/pivotCacheDefinition1.xml")!.Open());
        Assert.Equal("A1:AF2501", (string?)largeCache.Descendants(ns + "worksheetSource").Single().Attribute("ref"));
        var data = XDocument.Load(large.GetEntry("xl/worksheets/sheet2.xml")!.Open());
        Assert.Equal(2501, data.Descendants(ns + "row").Count());
    }

    private static string Read(ZipArchiveEntry entry) { using var reader = new StreamReader(entry.Open()); return reader.ReadToEnd(); }
}
