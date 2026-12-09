using System.Globalization;
using System.Text;
using DieDiceDie.Decision;
using DieDiceDie.Rolls;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DieDiceDie.UI
{
    /// <summary>
    /// Developer overlay (F2) showing the last roll's condition, the turn's DDA reading, the player's candidate
    /// categories and each die's base and applied probabilities. GameManager adds it only in the editor and
    /// development builds.
    /// </summary>
    public sealed class RollDebugOverlay : MonoBehaviour
    {
        static readonly Color BackgroundColor = new Color(0f, 0f, 0f, 0.85f);

        GUIStyle _style;
        Texture2D _background;

        public bool Visible { get; set; }

        void Update()
        {
            if (F2Pressed())
                Visible = !Visible;
        }

        void OnGUI()
        {
            var gm = GameManager.Instance;
            if (!Visible || gm == null || gm.LastRoll == null)
                return;

            if (_style == null)
            {
                _background = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
                _background.SetPixel(0, 0, BackgroundColor);
                _background.Apply();
                _style = new GUIStyle(GUI.skin.box)
                {
                    alignment = TextAnchor.UpperLeft,
                    fontSize = 14,
                    richText = false,
                    padding = new RectOffset(10, 10, 8, 8),
                };
                _style.normal.background = _background;
                _style.normal.textColor = Color.white;
            }

            // The reading this roll was resolved on, from its own turn-start totals: after Null's turn the game has
            // already taken the next turn's reading, which must not be paired with Null's last roll.
            string text = Format(gm.LastRoll, ReadingOf(gm.LastRoll, gm.DdaTuning));
            var size = _style.CalcSize(new GUIContent(text));
            GUI.Box(new Rect(10, 10, size.x, size.y), text, _style);
        }

        void OnDestroy()
        {
            if (_background != null)
                Destroy(_background);
        }

        /// <summary>The DDA reading a roll was resolved on: its RollState carries the totals of its turn's start.</summary>
        public static DdaReading? ReadingOf(RollResolution roll, DdaTuning tuning)
        {
            if (roll?.Request == null || tuning == null)
                return null;
            RollState state = roll.Request.State;
            return DdaStrength.Of(state.PlayerTotal - state.OpponentTotal, tuning);
        }

        /// <param name="dda">The DDA reading the roll was resolved on; null leaves the DDA line out.</param>
        public static string Format(RollResolution roll, DdaReading? dda = null)
        {
            if (roll == null)
                return string.Empty;

            var sb = new StringBuilder();
            var req = roll.Request;
            sb.Append("Condition: ").Append(roll.Condition);
            if (req != null)
            {
                sb.Append("  Actor: ").Append(req.Actor);
                sb.Append("  Duel ").Append(req.State.Duel)
                  .Append(" / Turn ").Append(req.State.Turn)
                  .Append(" / Rolls left ").Append(req.State.RerollsRemaining);
            }

            if (dda.HasValue)
            {
                DdaReading r = dda.Value;
                sb.Append("\nDDA S ").Append(r.S.ToString("0.00", CultureInfo.InvariantCulture))
                  .Append("  direction ").Append(r.Direction < 0 ? "player behind" : r.Direction > 0 ? "player ahead" : "none");
            }

            if (req != null && req.Actor == RollActor.Player)
            {
                string candidates = PlayLogWriter.Candidates(req);
                sb.Append("\nCandidates: ").Append(candidates.Length == 0 ? "none" : candidates.Replace(";", ", "));
            }

            if (roll.Dice != null)
            {
                for (int d = 0; d < roll.Dice.Count; d++)
                {
                    var die = roll.Dice[d];
                    sb.Append("\nDie ").Append(d + 1).Append(" -> ").Append(die.Value).Append(":");
                    for (int f = 0; f < die.FaceValues.Length; f++)
                    {
                        sb.Append(f == 0 ? " " : ", ")
                          .Append(die.FaceValues[f]).Append(": ")
                          .Append(Percent(die.BaseProbabilities[f])).Append(" → ")
                          .Append(Percent(die.FinalProbabilities[f]));
                    }
                    sb.Append("  [")
                      .Append(die.Modules == null || die.Modules.Length == 0 ? "none" : string.Join(", ", die.Modules))
                      .Append("]");
                }
            }

            if (req != null && req.FixedValues != null)
            {
                for (int i = 0; i < req.FixedValues.Count; i++)
                    sb.Append("\nFixed ").Append(req.FixedValues[i]);
            }

            return sb.ToString();
        }

        static string Percent(double p) =>
            (p * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "%";

        static bool F2Pressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.f2Key.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.F2);
#endif
        }
    }
}
