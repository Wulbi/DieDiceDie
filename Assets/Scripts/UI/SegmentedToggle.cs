using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DieDiceDie.UI
{
    /// <summary>
    /// A two-way choice that shows both options (Resources/UI/Elements/SegmentedToggle): an ink-outlined pill 56 high,
    /// the option that is on filled crimson with bold cream words, the other bare paper. Clicking the other side
    /// switches and raises <see cref="Changed"/>; clicking the side that is already on does nothing.
    /// </summary>
    public sealed class SegmentedToggle : MonoBehaviour
    {
        public const string PrefabPath = "UI/Elements/SegmentedToggle";

        [SerializeField] Button left;
        [SerializeField] Button right;
        [SerializeField] TMP_Text leftLabel;
        [SerializeField] TMP_Text rightLabel;

        bool _wired;

        public bool RightOn { get; private set; }

        /// <summary>Raised with the new <see cref="RightOn"/> when the player switches sides.</summary>
        public event Action<bool> Changed;

        void Awake() => Wire();

        internal void Wire()
        {
            if (_wired)
                return;
            _wired = true;
            left.onClick.AddListener(() => Pick(false));
            right.onClick.AddListener(() => Pick(true));
        }

        /// <summary>Writes both options and shows which is on. Not a change: <see cref="Changed"/> stays quiet.</summary>
        public void Set(string leftText, string rightText, bool rightOn)
        {
            leftLabel.text = leftText;
            rightLabel.text = rightText;
            Select(rightOn);
        }

        /// <summary>Shows which side is on, leaving the words alone. Not a change.</summary>
        public void Select(bool rightOn)
        {
            RightOn = rightOn;
            Paint(left, leftLabel, !rightOn);
            Paint(right, rightLabel, rightOn);
        }

        void Pick(bool rightSide)
        {
            if (rightSide == RightOn)
                return;
            Select(rightSide);
            Changed?.Invoke(rightSide);
        }

        static void Paint(Button side, TMP_Text label, bool on)
        {
            Color fill = CasinoTheme.Crimson;
            if (!on)
                fill.a = 0f;
            side.targetGraphic.color = fill;
            label.color = on ? CasinoTheme.Text : CasinoTheme.InkSoft;
            label.fontStyle = on ? FontStyles.Bold : FontStyles.Normal;
        }
    }
}
