using System.Globalization;
using System.Text;
using DieDiceDie.Rolls;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DieDiceDie.UI
{
    /// <summary>
    /// Developer overlay (F2) showing the last roll's base and applied probabilities.
    /// GameManager adds it only in the editor and development builds.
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

            string text = Format(gm.LastRoll);
            var size = _style.CalcSize(new GUIContent(text));
            GUI.Box(new Rect(10, 10, size.x, size.y), text, _style);
        }

        void OnDestroy()
        {
            if (_background != null)
                Destroy(_background);
        }

        public static string Format(RollResolution roll)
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
