using System;
using System.Collections.Generic;
using System.Globalization;

namespace DieDiceDie
{
    /// <summary>Key/ko/en translation rows loaded from Resources/Localization/Strings.json.</summary>
    [Serializable]
    public sealed class LocalizationTable
    {
        [Serializable]
        public sealed class Entry
        {
            public string key;
            public string ko;
            public string en;
        }

        const string DialoguePrefix = "dlg.";

        public Entry[] entries = Array.Empty<Entry>();

        public Dictionary<string, Entry> BuildIndex()
        {
            if (entries == null || entries.Length == 0)
                throw new FormatException("Localization table must contain at least one entry.");

            var index = new Dictionary<string, Entry>(StringComparer.Ordinal);
            var dialogue = new Dictionary<string, List<int>>(StringComparer.Ordinal);
            foreach (var entry in entries)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.key))
                    throw new FormatException("Localization entry has an empty key.");
                if (index.ContainsKey(entry.key))
                    throw new FormatException($"Duplicate localization key '{entry.key}'.");
                if (string.IsNullOrWhiteSpace(entry.ko))
                    throw new FormatException($"Localization key '{entry.key}' has no Korean text.");
                index.Add(entry.key, entry);

                if (entry.key.StartsWith(DialoguePrefix, StringComparison.Ordinal))
                {
                    int dot = entry.key.LastIndexOf('.');
                    string suffix = entry.key.Substring(dot + 1);
                    int n = 0;
                    if (dot < DialoguePrefix.Length + 1 ||
                        !int.TryParse(suffix, NumberStyles.None, CultureInfo.InvariantCulture, out n) || n < 1 ||
                        n.ToString(CultureInfo.InvariantCulture) != suffix)
                        throw new FormatException($"Dialogue key '{entry.key}' must look like dlg.<event>.<n>.");
                    string eventId = entry.key.Substring(0, dot);
                    if (!dialogue.TryGetValue(eventId, out var list))
                        dialogue.Add(eventId, list = new List<int>());
                    list.Add(n);
                }
            }

            foreach (var pair in dialogue)
            {
                pair.Value.Sort();
                for (int i = 0; i < pair.Value.Count; i++)
                    if (pair.Value[i] != i + 1)
                        throw new FormatException($"Dialogue '{pair.Key}' needs consecutive line numbers starting at 1.");
            }

            return index;
        }
    }
}
