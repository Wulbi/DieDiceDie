using UnityEngine;

namespace DieDiceDie.PlayLoop
{
    /// <summary>
    /// The spotlights on Null. They are dark while the title is up and come on, all at once, when the run starts
    /// (the play loop director calls <see cref="TurnOn"/> on the finger snap); they then stay on until the scene
    /// is loaded again. The lights stay enabled in the saved scene so the lit look can be edited there.
    /// </summary>
    public sealed class StageSpotlights : MonoBehaviour
    {
        [SerializeField] Light[] lights;

        public bool IsLit { get; private set; }

        void Awake() => Apply(false);

        public void TurnOn() => Apply(true);

        public void TurnOff() => Apply(false);

        void Apply(bool lit)
        {
            IsLit = lit;
            if (lights == null)
                return;
            foreach (var light in lights)
                if (light != null)
                    light.enabled = lit;
        }
    }
}
