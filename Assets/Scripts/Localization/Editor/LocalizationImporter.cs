using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace DieDiceDie.LocalizationTools
{
    public sealed class LocalizationImporter : AssetPostprocessor
    {
        const string Source = "Assets/Data/Localization/Strings.xlsx";
        const string Destination = "Assets/Resources/Localization/Strings.json";
        static readonly string[] Header = { "key", "ko", "en" };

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
                Localization.Unload();
            }
            catch (Exception exception)
            {
                Debug.LogError($"Localization import failed for {Source}: {exception.Message}");
            }
        }

        public static LocalizationTable Read(string path)
        {
            var table = new LocalizationTable
            {
                entries = XlsxSheetReader.ReadRows(path, "Strings", Header)
                    .Select(cells => new LocalizationTable.Entry
                    {
                        key = cells[0]?.Trim(),
                        ko = cells[1]?.Trim(),
                        en = cells[2]?.Trim() ?? string.Empty
                    }).ToArray()
            };
            table.BuildIndex();
            return table;
        }
    }
}
