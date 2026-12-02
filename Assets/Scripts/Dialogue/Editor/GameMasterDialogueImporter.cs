using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using UnityEditor;
using UnityEngine;

namespace DieDiceDie.Dialogue.Editor
{
    public sealed class GameMasterDialogueImporter : AssetPostprocessor
    {
        const string Source = "Assets/Data/Dialogue/GameMaster.xlsx";
        const string Destination = "Assets/Resources/Dialogue/GameMaster.json";

        static readonly XNamespace Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        static readonly XNamespace OfficeRelationships = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        static readonly string[] Header = { "event_id", "line", "en", "ko" };

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (!imported.Contains(Source) && !moved.Contains(Source))
                return;

            // Run after asset postprocessing to avoid importing a generated asset recursively.
            EditorApplication.delayCall -= Rebuild;
            EditorApplication.delayCall += Rebuild;
        }

        static void Rebuild()
        {
            if (!File.Exists(Source))
                return;
            try
            {
                string json = JsonUtility.ToJson(Read(Source), true) + "\n";
                if (File.Exists(Destination) && File.ReadAllText(Destination) == json)
                    return;
                Directory.CreateDirectory(Path.GetDirectoryName(Destination));
                File.WriteAllText(Destination, json, new UTF8Encoding(false));
                AssetDatabase.ImportAsset(Destination);
            }
            catch (Exception exception)
            {
                Debug.LogError($"Dialogue import failed for {Source}: {exception.Message}");
            }
        }

        public static DialogueTable Read(string path)
        {
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var zip = new ZipArchive(file, ZipArchiveMode.Read);
            var workbook = ReadPart(zip, "xl/workbook.xml");
            var sheet = workbook.Descendants(Main + "sheet")
                .SingleOrDefault(element => (string)element.Attribute("name") == "Dialogue")
                ?? throw new FormatException("Missing the Dialogue worksheet.");
            string id = (string)sheet.Attribute(OfficeRelationships + "id");
            var relationship = ReadPart(zip, "xl/_rels/workbook.xml.rels").Root.Elements()
                .SingleOrDefault(element => (string)element.Attribute("Id") == id);
            if (relationship == null || (string)relationship.Attribute("TargetMode") == "External")
                throw new FormatException("Missing the Dialogue worksheet relationship.");

            string target = (string)relationship.Attribute("Target")
                ?? throw new FormatException("Missing the Dialogue worksheet path.");
            var baseUri = new Uri("https://workbook.invalid/xl/workbook.xml");
            var sheetUri = new Uri(baseUri, target);
            if (sheetUri.Host != baseUri.Host || !sheetUri.AbsolutePath.StartsWith("/xl/", StringComparison.Ordinal))
                throw new FormatException("The Dialogue worksheet must be inside the workbook.");

            var strings = zip.GetEntry("xl/sharedStrings.xml") == null
                ? Array.Empty<string>()
                : ReadPart(zip, "xl/sharedStrings.xml").Root.Elements(Main + "si").Select(ReadText).ToArray();
            var rows = ReadPart(zip, sheetUri.AbsolutePath.TrimStart('/')).Descendants(Main + "row");
            var lines = new List<DialogueTable.Line>();
            bool headerRead = false;

            foreach (var row in rows)
            {
                var cells = new string[Header.Length];
                foreach (var cell in row.Elements(Main + "c"))
                {
                    string address = (string)cell.Attribute("r") ?? throw new FormatException("Missing cell address.");
                    if (cell.Element(Main + "f") != null || (string)cell.Attribute("t") == "e")
                        throw new FormatException($"Cell {address}: use literal values, not formulas or Excel errors.");
                    string value = ReadCell(cell, strings);
                    if (string.IsNullOrEmpty(value))
                        continue;
                    int column = address[0] - 'A';
                    if (address.Length < 2 || column < 0 || column >= cells.Length || !char.IsDigit(address[1]))
                        throw new FormatException($"Cell {address}: the Dialogue sheet uses columns A through D.");
                    if (cells[column] != null)
                        throw new FormatException($"Cell {address}: repeated cell.");
                    cells[column] = value;
                }

                if (cells.All(string.IsNullOrWhiteSpace))
                    continue;
                if (!headerRead)
                {
                    if (!Header.SequenceEqual(cells))
                        throw new FormatException("Expected header: event_id, line, en, ko.");
                    headerRead = true;
                    continue;
                }

                if (!int.TryParse(cells[1], NumberStyles.None, CultureInfo.InvariantCulture, out int order))
                    throw new FormatException($"Row {(string)row.Attribute("r")}: enter a whole line number.");
                lines.Add(new DialogueTable.Line
                {
                    eventId = cells[0]?.Trim(),
                    order = order,
                    en = cells[2]?.Trim() ?? string.Empty,
                    ko = cells[3]?.Trim() ?? string.Empty
                });
            }

            var table = new DialogueTable { lines = lines.ToArray() };
            table.BuildIndex();
            return table;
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
