using UnityEngine;

namespace DieDiceDie.Characters
{
    /// <summary>Which camera the dealer's censor box should face.</summary>
    public static class NullCameraTarget
    {
        public static Camera Override { get; set; }

        public static Camera Current
        {
            get
            {
                var o = Override;
                if (o != null && o.isActiveAndEnabled) return o;
                return Camera.main;
            }
        }
    }
}
