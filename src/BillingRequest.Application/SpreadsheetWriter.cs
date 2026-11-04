using System.IO.Compression;
using System.Text;
using System.Xml;
namespace BillingRequest.Application;

// User text is explicit inline text; only declared numeric/date columns are typed.
public static class SpreadsheetWriter
{
    public static byte[] Write(IReadOnlyList<IReadOnlyList<string>> rows, string sheetName, IReadOnlySet<int>? numericColumns = null, IReadOnlySet<int>? dateColumns = null, IReadOnlySet<int>? amountColumns = null)
    {
        var formatted = dateColumns is { Count: > 0 } || amountColumns is { Count: > 0 };
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, true))
        {
            WriteText(zip, "[Content_Types].xml", "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/><Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/><Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>" + (formatted ? "<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>" : "") + "</Types>");
            WriteText(zip, "_rels/.rels", "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>");
            WriteText(zip, "xl/_rels/workbook.xml.rels", "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/>" + (formatted ? "<Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>" : "") + "</Relationships>");
            WriteText(zip, "xl/workbook.xml", $"<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets><sheet name=\"{System.Security.SecurityElement.Escape(sheetName)}\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>");
            if (formatted) WriteText(zip, "xl/styles.xml", """
                <styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
                  <numFmts count="1"><numFmt numFmtId="164" formatCode="yyyy.mm.dd"/></numFmts>
                  <fonts count="1"><font><sz val="11"/><name val="Calibri"/></font></fonts>
                  <fills count="2"><fill><patternFill patternType="none"/></fill><fill><patternFill patternType="gray125"/></fill></fills>
                  <borders count="1"><border><left/><right/><top/><bottom/><diagonal/></border></borders>
                  <cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>
                  <cellXfs count="3">
                    <xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/>
                    <xf numFmtId="164" fontId="0" fillId="0" borderId="0" xfId="0" applyNumberFormat="1"/>
                    <xf numFmtId="3" fontId="0" fillId="0" borderId="0" xfId="0" applyNumberFormat="1"/>
                  </cellXfs>
                  <cellStyles count="1"><cellStyle name="Normal" xfId="0" builtinId="0"/></cellStyles>
                </styleSheet>
                """);
            using var stream = zip.CreateEntry("xl/worksheets/sheet1.xml").Open();
            using var xml = XmlWriter.Create(stream, new XmlWriterSettings { Encoding = new UTF8Encoding(false) });
            const string ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            xml.WriteStartElement("worksheet", ns); xml.WriteStartElement("sheetData", ns);
            for (var row = 0; row < rows.Count; row++)
            {
                xml.WriteStartElement("row", ns); xml.WriteAttributeString("r", (row + 1).ToString());
                for (var column = 0; column < rows[row].Count; column++)
                {
                    xml.WriteStartElement("c", ns); xml.WriteAttributeString("r", Column(column) + (row + 1));
                    if (row > 0 && dateColumns?.Contains(column) == true)
                    {
                        xml.WriteAttributeString("s", "1");
                        if (!string.IsNullOrEmpty(rows[row][column]))
                        {
                            var date = DateOnly.ParseExact(rows[row][column], "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
                            xml.WriteElementString("v", ns, date.ToDateTime(TimeOnly.MinValue).ToOADate().ToString(System.Globalization.CultureInfo.InvariantCulture));
                        }
                        xml.WriteEndElement();
                        continue;
                    }
                    if (row > 0 && numericColumns?.Contains(column) == true && decimal.TryParse(rows[row][column], System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var number))
                    {
                        if (amountColumns?.Contains(column) == true) xml.WriteAttributeString("s", "2");
                        xml.WriteElementString("v", ns, number.ToString(System.Globalization.CultureInfo.InvariantCulture));
                        xml.WriteEndElement();
                        continue;
                    }
                    xml.WriteAttributeString("t", "inlineStr");
                    xml.WriteStartElement("is", ns); xml.WriteStartElement("t", ns); xml.WriteAttributeString("xml", "space", null, "preserve");
                    xml.WriteString(new string((rows[row][column] ?? "").Where(ch => XmlConvert.IsXmlChar(ch)).ToArray()));
                    xml.WriteEndElement(); xml.WriteEndElement(); xml.WriteEndElement();
                }
                xml.WriteEndElement();
            }
            xml.WriteEndElement(); xml.WriteEndElement();
        }
        return buffer.ToArray();
    }
    private static string Column(int index) { var result = ""; for (index++; index > 0; index = (index - 1) / 26) result = (char)('A' + (index - 1) % 26) + result; return result; }
    private static void WriteText(ZipArchive zip, string name, string text) { using var writer = new StreamWriter(zip.CreateEntry(name).Open(), new UTF8Encoding(false)); writer.Write(text); }
}
