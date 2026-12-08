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

            // Write the JSON right here: EditorApplication.delayCall only runs when the editor ticks,
            // which an unfocused editor may never do. Only the import of the generated file is deferred
            // (it must not happen inside this callback); a later refresh also picks it up.
            if (Rebuild())
                EditorApplication.delayCall += () => AssetDatabase.ImportAsset(Destination);
        }

        static bool Rebuild()
        {
            if (!File.Exists(Source))
                return false;
            try
            {
                string json = JsonUtility.ToJson(Read(Source), true) + "\n";
                if (File.Exists(Destination) && File.ReadAllText(Destination) == json)
                    return false;
                Directory.CreateDirectory(Path.GetDirectoryName(Destination));
                File.WriteAllText(Destination, json, new UTF8Encoding(false));
                Localization.Unload();
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError($"Localization import failed for {Source}: {exception.Message}");
                return false;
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
