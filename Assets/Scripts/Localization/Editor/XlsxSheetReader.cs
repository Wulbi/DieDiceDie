using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

namespace DieDiceDie.LocalizationTools
{
    /// <summary>Minimal .xlsx reader: literal text/number cells only, no formulas.</summary>
    public static class XlsxSheetReader
    {
        static readonly XNamespace Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        static readonly XNamespace OfficeRelationships = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

        /// <summary>Rows after the header, each with header.Length cells (empty cell = null).</summary>
        public static List<string[]> ReadRows(string path, string sheetName, string[] header)
        {
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var zip = new ZipArchive(file, ZipArchiveMode.Read);
            var workbook = ReadPart(zip, "xl/workbook.xml");
            var sheet = workbook.Descendants(Main + "sheet")
                .SingleOrDefault(element => (string)element.Attribute("name") == sheetName)
                ?? throw new FormatException($"Missing the {sheetName} worksheet.");
            string id = (string)sheet.Attribute(OfficeRelationships + "id");
            var relationship = ReadPart(zip, "xl/_rels/workbook.xml.rels").Root.Elements()
                .SingleOrDefault(element => (string)element.Attribute("Id") == id);
            if (relationship == null || (string)relationship.Attribute("TargetMode") == "External")
                throw new FormatException($"Missing the {sheetName} worksheet relationship.");

            string target = (string)relationship.Attribute("Target")
                ?? throw new FormatException($"Missing the {sheetName} worksheet path.");
            var baseUri = new Uri("https://workbook.invalid/xl/workbook.xml");
            var sheetUri = new Uri(baseUri, target);
            if (sheetUri.Host != baseUri.Host || !sheetUri.AbsolutePath.StartsWith("/xl/", StringComparison.Ordinal))
                throw new FormatException($"The {sheetName} worksheet must be inside the workbook.");

            var strings = zip.GetEntry("xl/sharedStrings.xml") == null
                ? Array.Empty<string>()
                : ReadPart(zip, "xl/sharedStrings.xml").Root.Elements(Main + "si").Select(ReadText).ToArray();
            var rows = ReadPart(zip, sheetUri.AbsolutePath.TrimStart('/')).Descendants(Main + "row");
            var result = new List<string[]>();
            bool headerRead = false;

            foreach (var row in rows)
            {
                var cells = new string[header.Length];
                foreach (var cell in row.Elements(Main + "c"))
                {
                    string address = (string)cell.Attribute("r") ?? throw new FormatException("Missing cell address.");
                    if (cell.Element(Main + "f") != null || (string)cell.Attribute("t") == "e")
                        throw new FormatException($"Cell {address}: use literal values, not formulas or Excel errors.");
                    string value = ReadCell(cell, strings);
                    if (string.IsNullOrEmpty(value))
                        continue;
                    int column = address[0] - 'A';
                    if (address.Length < 2 || column < 0 || !char.IsLetterOrDigit(address[1]))
                        throw new FormatException($"Cell {address}: invalid cell address.");
                    // Columns to the right of the header (e.g. translator notes, AA and beyond) are ignored.
                    if (column >= cells.Length || char.IsLetter(address[1]))
                        continue;
                    if (cells[column] != null)
                        throw new FormatException($"Cell {address}: repeated cell.");
                    cells[column] = value;
                }

                if (cells.All(string.IsNullOrWhiteSpace))
                    continue;
                if (!headerRead)
                {
                    if (!header.SequenceEqual(cells))
                        throw new FormatException("Expected header: " + string.Join(", ", header) + ".");
                    headerRead = true;
                    continue;
                }
                result.Add(cells);
            }

            if (!headerRead)
                throw new FormatException("Expected header: " + string.Join(", ", header) + ".");
            return result;
        }

        static string ReadCell(XElement cell, IReadOnlyList<string> strings)
        {
            string value = (string)cell.Element(Main + "v") ?? string.Empty;
            switch ((string)cell.Attribute("t"))
            {
                case "inlineStr":
                    return ReadText(cell.Element(Main + "is"));
                case "s":
                    if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int index)
                        || index < 0 || index >= strings.Count)
                        throw new FormatException("Invalid shared text in workbook.");
                    return strings[index];
                default:
                    return value;
            }
        }

        static string ReadText(XElement element)
            => element == null ? string.Empty : string.Concat(element.Descendants(Main + "t")
                .Where(text => !text.Ancestors(Main + "rPh").Any()).Select(text => text.Value));

        static XDocument ReadPart(ZipArchive zip, string path)
        {
            var entry = zip.GetEntry(path) ?? throw new FormatException($"Missing workbook part: {path}");
            using var stream = entry.Open();
            using var reader = XmlReader.Create(stream, new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersInDocument = 2_000_000
            });
            return XDocument.Load(reader);
        }
    }
}
