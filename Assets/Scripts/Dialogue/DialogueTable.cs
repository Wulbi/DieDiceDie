using System;
using System.Collections.Generic;
using UnityEngine;

namespace DieDiceDie.Dialogue
{
    [Serializable]
    public sealed class DialogueTable
    {
        [Serializable]
        public sealed class Line
        {
            public string eventId;
            public int order;
            public string en;
            public string ko;

            public string Translate(string language)
                => language == "ko" && !string.IsNullOrWhiteSpace(ko) ? ko : en;
        }

        public Line[] lines = Array.Empty<Line>();

        public Dictionary<string, List<Line>> BuildIndex()
        {
            if (lines == null || lines.Length == 0)
                throw new FormatException("Dialogue must contain at least one line.");

            var events = new Dictionary<string, List<Line>>(StringComparer.Ordinal);
            foreach (var line in lines)
            {
                if (line == null || string.IsNullOrWhiteSpace(line.eventId) || line.order < 1
                    || string.IsNullOrWhiteSpace(line.en))
                    throw new FormatException("Every dialogue row needs an event ID, positive line number and English text.");
                if (!events.TryGetValue(line.eventId, out var eventLines))
                    events.Add(line.eventId, eventLines = new List<Line>());
                eventLines.Add(line);
            }

            foreach (var entry in events)
            {
                entry.Value.Sort((a, b) => a.order.CompareTo(b.order));
                for (int i = 0; i < entry.Value.Count; i++)
                    if (entry.Value[i].order != i + 1)
                        throw new FormatException($"Dialogue '{entry.Key}' needs consecutive line numbers starting at 1.");
            }

            return events;
        }

        public static Dictionary<string, List<Line>> Load()
        {
            var asset = Resources.Load<TextAsset>("Dialogue/GameMaster");
            if (asset == null)
                throw new FormatException("Missing Resources/Dialogue/GameMaster.json.");
            var table = JsonUtility.FromJson<DialogueTable>(asset.text);
            return table?.BuildIndex() ?? throw new FormatException("Invalid Game Master dialogue data.");
        }
    }
}
