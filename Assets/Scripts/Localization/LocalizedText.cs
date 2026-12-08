using System;
using TMPro;
using UnityEngine;

namespace DieDiceDie
{
    /// <summary>Keeps a TMP_Text in sync with a localization key. Never touches the font.</summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class LocalizedText : MonoBehaviour
    {
        [SerializeField] string key;

        TMP_Text _text;
        object[] _args = Array.Empty<object>();

        public string Key => key;

        void OnEnable()
        {
            Localization.Changed += Refresh;
            Refresh();
        }

        void OnDisable() => Localization.Changed -= Refresh;

        public void SetKey(string newKey, params object[] args)
        {
            key = newKey;
            _args = args ?? Array.Empty<object>();
            Refresh();
        }

        public void SetArgs(params object[] args)
        {
            _args = args ?? Array.Empty<object>();
            Refresh();
        }

        public void Refresh()
        {
            if (string.IsNullOrEmpty(key)) return;
            if (_text == null) _text = GetComponent<TMP_Text>();
            _text.text = _args.Length == 0 ? Localization.Get(key) : Localization.Get(key, _args);
        }
    }
}
