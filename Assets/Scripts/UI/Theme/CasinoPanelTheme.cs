using UnityEngine;

namespace DieDiceDie.UI
{
    [DisallowMultipleComponent]
    public sealed class CasinoPanelTheme : MonoBehaviour
    {
        bool pending;

        void OnEnable()
        {
            CasinoTheme.Changed += Refresh;
            pending = true;
        }

        void OnDisable() => CasinoTheme.Changed -= Refresh;

        public void Refresh()
        {
            CasinoTheme.Apply(transform);
            pending = true;
        }

        void LateUpdate()
        {
            if (!pending)
                return;
            pending = false;
            CasinoTheme.Apply(transform);
        }
    }
}
