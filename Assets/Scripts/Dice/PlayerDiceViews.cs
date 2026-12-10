using System;
using System.Collections.Generic;

namespace DieDiceDie.Dice
{
    /// <summary>
    /// The template <see cref="Die"/> objects the tray rolls from, kept one per die of the player's dice data
    /// (<see cref="IReadOnlyPlayerDice"/>) and in the same order. <see cref="Sync"/> only writes data into the
    /// templates; nothing reads the dice back from them. The scene's own templates are reused for dice of their kind
    /// (parked inactive while unused); other templates come from <c>create</c> and go to <c>destroy</c>.
    /// </summary>
    public sealed class PlayerDiceViews
    {
        readonly List<Die> _templates = new List<Die>();
        readonly Die[] _sceneTemplates;
        // Scene templates not in use (inactive after each Sync).
        readonly List<Die> _parked = new List<Die>();
        readonly Func<DieKind, Die> _create;
        readonly Action<Die> _destroy;

        public PlayerDiceViews(IReadOnlyList<Die> sceneTemplates, Func<DieKind, Die> create, Action<Die> destroy)
        {
            _create = create ?? throw new ArgumentNullException(nameof(create));
            _destroy = destroy ?? throw new ArgumentNullException(nameof(destroy));
            var scene = new List<Die>();
            if (sceneTemplates != null)
            {
                foreach (Die die in sceneTemplates)
                {
                    if (die != null && !scene.Contains(die))
                        scene.Add(die);
                }
            }

            _sceneTemplates = scene.ToArray();
            _parked.AddRange(_sceneTemplates);
        }

        /// <summary>One template per die, in the data's order.</summary>
        public IReadOnlyList<Die> Templates => _templates;

        /// <summary>Makes the templates match <paramref name="dice"/>: one of the right kind per die, with its face values.</summary>
        public void Sync(IReadOnlyPlayerDice dice)
        {
            if (dice == null)
                throw new ArgumentNullException(nameof(dice));

            for (int i = 0; i < dice.Count; i++)
            {
                DieKind kind = dice.KindOf(i);
                Die template = i < _templates.Count ? _templates[i] : null;
                if (template == null || template.FaceCount != (int)kind)
                {
                    if (template != null)
                        Release(template);
                    template = Acquire(kind);
                    if (i < _templates.Count)
                        _templates[i] = template;
                    else
                        _templates.Add(template);
                }

                if (template == null)
                    continue;
                for (int f = 0; f < dice.FaceCount(i); f++)
                {
                    int value = dice.GetFace(i, f);
                    if (template.GetFaceValue(f) != value)
                        template.SetFaceValue(f, value);
                }
            }

            for (int i = _templates.Count - 1; i >= dice.Count; i--)
            {
                if (_templates[i] != null)
                    Release(_templates[i]);
                _templates.RemoveAt(i);
            }

            foreach (Die parked in _parked)
            {
                if (parked != null && parked.gameObject.activeSelf)
                    parked.gameObject.SetActive(false);
            }
        }

        Die Acquire(DieKind kind)
        {
            for (int i = 0; i < _parked.Count; i++)
            {
                Die scene = _parked[i];
                if (scene == null || scene.FaceCount != (int)kind)
                    continue;
                _parked.RemoveAt(i);
                scene.gameObject.SetActive(true);
                return scene;
            }

            return _create(kind);
        }

        void Release(Die template)
        {
            if (Array.IndexOf(_sceneTemplates, template) >= 0)
            {
                if (!_parked.Contains(template))
                    _parked.Add(template);
                template.gameObject.SetActive(false);
                return;
            }

            _destroy(template);
        }
    }
}
