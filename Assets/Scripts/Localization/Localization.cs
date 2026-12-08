using System;
using System.Collections.Generic;
using UnityEngine;

namespace DieDiceDie
{
    /// <summary>Key-based Korean/English text lookup. Missing data never throws; it shows the key.</summary>
    public static class Localization
    {
        public const string Korean = "ko";
        public const string English = "en";
        const string DefaultResourcePath = "Localization/Strings";

        static string _language = Korean;
        static Dictionary<string, LocalizationTable.Entry> _index;
        static bool _tableFailed;
        static readonly HashSet<string> Warned = new HashSet<string>(StringComparer.Ordinal);

        public static string ResourcePath { get; set; } = DefaultResourcePath;

        public static event Action Changed;

        public static string Language
        {
            get => _language;
            set
            {
                string next = string.Equals(value, English, StringComparison.OrdinalIgnoreCase) ? English : Korean;
                if (next == _language) return;
                _language = next;
                Changed?.Invoke();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _language = Korean;
            ResourcePath = DefaultResourcePath;
            Changed = null;
            Unload();
        }

        /// <summary>Uses the table directly (tests, import validation). Rule violations throw FormatException.</summary>
        public static void Load(LocalizationTable table)
        {
            var index = table?.BuildIndex() ?? throw new FormatException("Localization table is null.");
            _index = index;
            _tableFailed = false;
            Warned.Clear();
        }

        /// <summary>Drops the table so the next lookup reloads it from Resources.</summary>
        public static void Unload()
        {
            _index = null;
            _tableFailed = false;
            Warned.Clear();
        }

        public static bool Has(string key) => key != null && EnsureTable() && _index.ContainsKey(key);

        public static string Get(string key)
            => TryGetTemplate(key, out string template) ? template : key;

        public static string Get(string key, params object[] args)
        {
            if (!TryGetTemplate(key, out string template)) return key;
            if (args == null || args.Length == 0) return template;
            try
            {
                return string.Format(template, args);
            }
            catch (FormatException)
            {
                WarnOnce("format:" + key, $"Localization '{key}' has a format that does not fit {args.Length} argument(s): {template}");
                return template;
            }
        }

        static bool TryGetTemplate(string key, out string template)
        {
            template = key;
            if (string.IsNullOrEmpty(key) || !EnsureTable()) return false;
            if (!_index.TryGetValue(key, out var entry))
            {
                WarnOnce("missing:" + key, $"Missing localization key '{key}'.");
                return false;
            }
            template = _language == English && !string.IsNullOrWhiteSpace(entry.en) ? entry.en : entry.ko;
            return true;
        }

        static bool EnsureTable()
        {
            if (_index != null) return true;
            if (_tableFailed) return false;
            try
            {
                var asset = Resources.Load<TextAsset>(ResourcePath);
                if (asset == null)
                    throw new FormatException($"Missing Resources/{ResourcePath}.json.");
                var table = JsonUtility.FromJson<LocalizationTable>(asset.text);
                _index = table?.BuildIndex() ?? throw new FormatException("Invalid localization data.");
                return true;
            }
            catch (Exception ex) when (ex is FormatException || ex is ArgumentException)
            {
                _tableFailed = true;
                Debug.LogError($"Localization table unavailable ({ResourcePath}); showing keys. {ex.Message}");
                return false;
            }
        }

        static void WarnOnce(string id, string message)
        {
            if (Warned.Add(id)) Debug.LogWarning(message);
        }
    }
}
