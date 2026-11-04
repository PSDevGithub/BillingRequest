using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace BillingRequest.Application;

internal static class PivotSpreadsheetWriter
{
    private const string DataSheet = "xl/worksheets/sheet2.xml";
    private const string PivotSheet = "xl/worksheets/sheet1.xml";
    private const string PivotDefinition = "xl/pivotTables/pivotTable1.xml";
    private const string CacheDefinition = "xl/pivotCache/pivotCacheDefinition1.xml";
    private const string CacheRecords = "xl/pivotCache/pivotCacheRecords1.xml";
    private static readonly HashSet<int> NumericColumns = [0, 12, 15, 22, 26, 28, 29, 30, 31];
    private static readonly HashSet<int> DateColumns = [6, 7, 8, 10, 11, 17];
    private static readonly HashSet<int> AmountColumns = [29, 30, 31];

    public static byte[] Write(IReadOnlyList<IReadOnlyList<string>> rows)
    {
        var assembly = typeof(PivotSpreadsheetWriter).Assembly;
        var resource = assembly.GetManifestResourceNames().Single(x => x.EndsWith("BillingFormReportPivot.xlsx", StringComparison.Ordinal));
        using var template = assembly.GetManifestResourceStream(resource)!;
        using var source = new ZipArchive(template, ZipArchiveMode.Read, true);
        using var buffer = new MemoryStream();
        using (var output = new ZipArchive(buffer, ZipArchiveMode.Create, true))
        {
            foreach (var entry in source.Entries)
            {
                var target = output.CreateEntry(entry.FullName, CompressionLevel.Optimal);
                using var targetStream = target.Open();
                if (entry.FullName == DataSheet) WriteData(targetStream, rows);
                else if (entry.FullName == PivotSheet) WritePivot(targetStream, rows);
                else if (entry.FullName == CacheDefinition) WriteCacheDefinition(entry, targetStream, rows);
                else if (entry.FullName == CacheRecords) WriteCacheRecords(targetStream, rows);
                else if (entry.FullName == PivotDefinition) WritePivotDefinition(entry, targetStream, rows);
                else { using var input = entry.Open(); input.CopyTo(targetStream); }
            }
        }
        return buffer.ToArray();
    }

    private static void WritePivotDefinition(ZipArchiveEntry source, Stream target, IReadOnlyList<IReadOnlyList<string>> rows)
    {
        XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        using var stream = source.Open();
        var document = XDocument.Load(stream);
        var layout = Layout(rows);
        document.Descendants(ns + "location").Single().SetAttributeValue("ref", $"A3:{Column(layout.Periods.Length + 1)}{layout.Descriptions.Length + 5}");
        var fields = document.Descendants(ns + "pivotField").ToArray();
        SetItems(fields[9], layout.Periods); SetItems(fields[21], layout.Jobs); SetItems(fields[23], layout.Descriptions);
        ReplaceAxis(document.Descendants(ns + "rowItems").Single(), layout.Descriptions.Length);
        ReplaceAxis(document.Descendants(ns + "colItems").Single(), layout.Periods.Length);
        document.Save(target);

        void SetItems(XElement field, IReadOnlyList<string> values)
        {
            field.Element(ns + "items")?.Remove();
            field.Add(new XElement(ns + "items", new XAttribute("count", values.Count + 1), values.Select((_, index) => new XElement(ns + "item", new XAttribute("x", index))), new XElement(ns + "item", new XAttribute("t", "default"))));
        }
        void ReplaceAxis(XElement axis, int count)
        {
            axis.RemoveNodes(); axis.SetAttributeValue("count", count + 1);
            for (var index = 0; index < count; index++) axis.Add(new XElement(ns + "i", new XElement(ns + "x", new XAttribute("v", index))));
            axis.Add(new XElement(ns + "i", new XAttribute("t", "grand"), new XElement(ns + "x")));
        }
    }

    private static void WritePivot(Stream stream, IReadOnlyList<IReadOnlyList<string>> rows)
    {
        const string ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        const string rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        var layout = Layout(rows);
        var lastColumn = Column(layout.Periods.Length + 1);
        var lastRow = layout.Descriptions.Length + 5;
        using var xml = XmlWriter.Create(stream, new XmlWriterSettings { Encoding = new UTF8Encoding(false) });
        xml.WriteStartElement("worksheet", ns); xml.WriteAttributeString("xmlns", "r", null, rel);
        xml.WriteStartElement("dimension", ns); xml.WriteAttributeString("ref", $"A1:{lastColumn}{lastRow}"); xml.WriteEndElement();
        xml.WriteStartElement("sheetViews", ns); xml.WriteStartElement("sheetView", ns); xml.WriteAttributeString("tabSelected", "1"); xml.WriteAttributeString("workbookViewId", "0"); xml.WriteEndElement(); xml.WriteEndElement();
        xml.WriteStartElement("sheetFormatPr", ns); xml.WriteAttributeString("defaultRowHeight", "15"); xml.WriteEndElement();
        xml.WriteStartElement("cols", ns); PivotColumn(1, 28); for (var index = 2; index <= layout.Periods.Length + 2; index++) PivotColumn(index, 16); xml.WriteEndElement();
        xml.WriteStartElement("sheetData", ns);
        PivotRow(1, [("A1", "Job_No_", 6, false), ("B1", layout.JobLabel, 0, false)]);
        PivotRow(3, [("A3", "Sum of ConvertedNetAmount", 6, false), ("B3", "Oszlopcímkék", 6, false)]);
        var header = new List<(string, string, int, bool)> { ("A4", "Sorcímkék", 6, false) };
        for (var index = 0; index < layout.Periods.Length; index++) header.Add(($"{Column(index + 1)}4", layout.Periods[index], 0, false));
        header.Add(($"{lastColumn}4", "Végösszeg", 0, false)); PivotRow(4, header);
        for (var row = 0; row < layout.Descriptions.Length; row++)
        {
            var cells = new List<(string, string, int, bool)> { ($"A{row + 5}", layout.Descriptions[row], 7, false) };
            decimal total = 0;
            for (var column = 0; column < layout.Periods.Length; column++) { var value = layout.Values.GetValueOrDefault((layout.Descriptions[row], layout.Periods[column])); total += value; cells.Add(($"{Column(column + 1)}{row + 5}", Number(value), 5, true)); }
            cells.Add(($"{lastColumn}{row + 5}", Number(total), 5, true)); PivotRow(row + 5, cells);
        }
        var grand = new List<(string, string, int, bool)> { ($"A{lastRow}", "Végösszeg", 7, false) }; decimal grandTotal = 0;
        for (var column = 0; column < layout.Periods.Length; column++) { var value = layout.Descriptions.Sum(description => layout.Values.GetValueOrDefault((description, layout.Periods[column]))); grandTotal += value; grand.Add(($"{Column(column + 1)}{lastRow}", Number(value), 5, true)); }
        grand.Add(($"{lastColumn}{lastRow}", Number(grandTotal), 5, true)); PivotRow(lastRow, grand);
        xml.WriteEndElement();
        xml.WriteStartElement("pageMargins", ns); foreach (var (name, value) in new[] { ("left", "0.7"), ("right", "0.7"), ("top", "0.75"), ("bottom", "0.75"), ("header", "0.3"), ("footer", "0.3") }) xml.WriteAttributeString(name, value); xml.WriteEndElement();
        xml.WriteEndElement();

        void PivotColumn(int index, double width) { xml.WriteStartElement("col", ns); xml.WriteAttributeString("min", index.ToString(CultureInfo.InvariantCulture)); xml.WriteAttributeString("max", index.ToString(CultureInfo.InvariantCulture)); xml.WriteAttributeString("width", width.ToString(CultureInfo.InvariantCulture)); xml.WriteAttributeString("customWidth", "1"); xml.WriteEndElement(); }
        void PivotRow(int number, IReadOnlyList<(string Reference, string Value, int Style, bool Numeric)> cells) { xml.WriteStartElement("row", ns); xml.WriteAttributeString("r", number.ToString(CultureInfo.InvariantCulture)); foreach (var cell in cells) { xml.WriteStartElement("c", ns); xml.WriteAttributeString("r", cell.Reference); if (cell.Style > 0) xml.WriteAttributeString("s", cell.Style.ToString(CultureInfo.InvariantCulture)); if (cell.Numeric) xml.WriteElementString("v", ns, cell.Value); else { xml.WriteAttributeString("t", "inlineStr"); xml.WriteStartElement("is", ns); xml.WriteElementString("t", ns, cell.Value); xml.WriteEndElement(); } xml.WriteEndElement(); } xml.WriteEndElement(); }
    }

    private static PivotLayout Layout(IReadOnlyList<IReadOnlyList<string>> rows)
    {
        var data = rows.Skip(1).ToArray();
        var periods = data.Select(x => x[9]).Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        if (periods.Length == 0) periods = [""];
        var descriptions = data.Select(x => x[23]).Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        var values = data.GroupBy(x => (Description: x[23], Period: x[9])).ToDictionary(x => x.Key, x => x.Sum(y => decimal.Parse(y[31], CultureInfo.InvariantCulture)));
        var jobs = data.Select(x => x[21]).Where(x => !string.IsNullOrEmpty(x)).Distinct(StringComparer.Ordinal).ToArray();
        return new(periods, descriptions, jobs, values, jobs.Length switch { 0 => "(Mind)", 1 => jobs[0], _ => "(Több tétel)" });
    }

    private sealed record PivotLayout(string[] Periods, string[] Descriptions, string[] Jobs, Dictionary<(string Description, string Period), decimal> Values, string JobLabel);
    private static string Number(decimal value) => value.ToString(CultureInfo.InvariantCulture);

    private static void WriteCacheDefinition(ZipArchiveEntry source, Stream target, IReadOnlyList<IReadOnlyList<string>> rows)
    {
        XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        using var stream = source.Open();
        var document = XDocument.Load(stream);
        var root = document.Root!;
        var layout = Layout(rows);
        root.SetAttributeValue("refreshOnLoad", "1"); root.SetAttributeValue("saveData", "1"); root.SetAttributeValue("recordCount", Math.Max(0, rows.Count - 1));
        root.Descendants(ns + "worksheetSource").Single().SetAttributeValue("ref", $"A1:AF{Math.Max(1, rows.Count)}");
        var fields = root.Element(ns + "cacheFields")!; fields.RemoveNodes(); fields.SetAttributeValue("count", rows[0].Count);
        for (var index = 0; index < rows[0].Count; index++)
        {
            var field = new XElement(ns + "cacheField", new XAttribute("name", rows[0][index]), new XAttribute("numFmtId", DateColumns.Contains(index) ? "164" : AmountColumns.Contains(index) ? "165" : "0"));
            var values = index switch { 9 => layout.Periods, 21 => layout.Jobs, 23 => layout.Descriptions, _ => [] };
            field.Add(new XElement(ns + "sharedItems", values.Length == 0 ? null : new XAttribute("count", values.Length), values.Select(value => new XElement(ns + "s", new XAttribute("v", value))))); fields.Add(field);
        }
        document.Save(target);
    }

    private static void WriteCacheRecords(Stream target, IReadOnlyList<IReadOnlyList<string>> rows)
    {
        XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        var layout = Layout(rows);
        var root = new XElement(ns + "pivotCacheRecords", new XAttribute("count", Math.Max(0, rows.Count - 1)));
        foreach (var row in rows.Skip(1))
        {
            var record = new XElement(ns + "r");
            for (var index = 0; index < row.Count; index++)
            {
                var value = row[index];
                if (string.IsNullOrEmpty(value)) record.Add(new XElement(ns + "m"));
                else if (index == 9) record.Add(Index(Array.IndexOf(layout.Periods, value)));
                else if (index == 21) record.Add(Index(Array.IndexOf(layout.Jobs, value)));
                else if (index == 23) record.Add(Index(Array.IndexOf(layout.Descriptions, value)));
                else if (DateColumns.Contains(index)) record.Add(new XElement(ns + "d", new XAttribute("v", value + "T00:00:00")));
                else if (NumericColumns.Contains(index)) record.Add(new XElement(ns + "n", new XAttribute("v", value)));
                else if (index is 5 or 16 && bool.TryParse(value, out var boolean)) record.Add(new XElement(ns + "b", new XAttribute("v", boolean ? "1" : "0")));
                else record.Add(new XElement(ns + "s", new XAttribute("v", value)));
            }
            root.Add(record);
        }
        new XDocument(root).Save(target);
        XElement Index(int value) => new(ns + "x", new XAttribute("v", value));
    }

    private static void WriteData(Stream stream, IReadOnlyList<IReadOnlyList<string>> rows)
    {
        const string ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        using var xml = XmlWriter.Create(stream, new XmlWriterSettings { Encoding = new UTF8Encoding(false) });
        xml.WriteStartElement("worksheet", ns);
        xml.WriteStartElement("dimension", ns); xml.WriteAttributeString("ref", $"A1:AF{Math.Max(1, rows.Count)}"); xml.WriteEndElement();
        xml.WriteStartElement("sheetViews", ns); xml.WriteStartElement("sheetView", ns); xml.WriteAttributeString("workbookViewId", "0");
        xml.WriteStartElement("pane", ns); xml.WriteAttributeString("ySplit", "1"); xml.WriteAttributeString("topLeftCell", "A2"); xml.WriteAttributeString("activePane", "bottomLeft"); xml.WriteAttributeString("state", "frozen"); xml.WriteEndElement();
        xml.WriteEndElement(); xml.WriteEndElement();
        xml.WriteStartElement("sheetFormatPr", ns); xml.WriteAttributeString("defaultRowHeight", "15"); xml.WriteEndElement();
        xml.WriteStartElement("cols", ns);
        var widths = new[] { 10d, 24, 15, 15, 24, 18, 14, 22, 22, 18, 14, 14, 14, 16, 18, 16, 12, 18, 24, 20, 16, 14, 14, 30, 12, 14, 14, 12, 12, 14, 14, 20 };
        for (var index = 0; index < widths.Length; index++)
        {
            xml.WriteStartElement("col", ns); xml.WriteAttributeString("min", (index + 1).ToString(CultureInfo.InvariantCulture)); xml.WriteAttributeString("max", (index + 1).ToString(CultureInfo.InvariantCulture)); xml.WriteAttributeString("width", widths[index].ToString(CultureInfo.InvariantCulture)); xml.WriteAttributeString("customWidth", "1"); xml.WriteEndElement();
        }
        xml.WriteEndElement();
        xml.WriteStartElement("sheetData", ns);
        for (var row = 0; row < rows.Count; row++)
        {
            xml.WriteStartElement("row", ns); xml.WriteAttributeString("r", (row + 1).ToString(CultureInfo.InvariantCulture));
            for (var column = 0; column < rows[row].Count; column++) WriteCell(xml, rows[row][column], row, column, ns);
            xml.WriteEndElement();
        }
        xml.WriteEndElement();
        xml.WriteStartElement("autoFilter", ns); xml.WriteAttributeString("ref", $"A1:AF{Math.Max(1, rows.Count)}"); xml.WriteEndElement();
        xml.WriteStartElement("pageMargins", ns); foreach (var (name, value) in new[] { ("left", "0.7"), ("right", "0.7"), ("top", "0.75"), ("bottom", "0.75"), ("header", "0.3"), ("footer", "0.3") }) xml.WriteAttributeString(name, value); xml.WriteEndElement();
        xml.WriteEndElement();
    }

    private static void WriteCell(XmlWriter xml, string value, int row, int column, string ns)
    {
        xml.WriteStartElement("c", ns); xml.WriteAttributeString("r", Column(column) + (row + 1).ToString(CultureInfo.InvariantCulture));
        if (row == 0)
        {
            xml.WriteAttributeString("s", "1"); xml.WriteAttributeString("t", "inlineStr"); xml.WriteStartElement("is", ns); xml.WriteStartElement("t", ns); xml.WriteAttributeString("xml", "space", null, "preserve"); xml.WriteString(value); xml.WriteEndElement(); xml.WriteEndElement();
        }
        else if (DateColumns.Contains(column))
        {
            xml.WriteAttributeString("s", "2");
            if (!string.IsNullOrEmpty(value))
            {
                var date = DateOnly.ParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture);
                xml.WriteElementString("v", ns, date.ToDateTime(TimeOnly.MinValue).ToOADate().ToString(CultureInfo.InvariantCulture));
            }
        }
        else if (row > 0 && NumericColumns.Contains(column) && decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var number))
        {
            if (AmountColumns.Contains(column)) xml.WriteAttributeString("s", "4");
            xml.WriteElementString("v", ns, number.ToString(CultureInfo.InvariantCulture));
        }
        else
        {
            xml.WriteAttributeString("t", "inlineStr"); xml.WriteStartElement("is", ns); xml.WriteStartElement("t", ns); xml.WriteAttributeString("xml", "space", null, "preserve");
            xml.WriteString(new string((value ?? "").Where(XmlConvert.IsXmlChar).ToArray())); xml.WriteEndElement(); xml.WriteEndElement();
        }
        xml.WriteEndElement();
    }

    private static string Column(int index) { var result = ""; for (index++; index > 0; index = (index - 1) / 26) result = (char)('A' + (index - 1) % 26) + result; return result; }
}
