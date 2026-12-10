using System;
using System.Collections.Generic;
using DieDiceDie.Shop;

namespace DieDiceDie.Dice
{
    /// <summary>One die as plain data: its kind and one value per face (face count = (int)kind).</summary>
    [Serializable]
    public sealed class PlayerDieData
    {
        public DieKind kind;
        public int[] faces;

        public PlayerDieData() { }

        public PlayerDieData(DieKind kind, int[] faces)
        {
            this.kind = kind;
            this.faces = faces;
        }
    }

    /// <summary>Copy of the player's dice for the run reset and save/load (JsonUtility-friendly).</summary>
    [Serializable]
    public sealed class PlayerDiceSnapshot
    {
        public List<PlayerDieData> dice = new List<PlayerDieData>();
    }

    /// <summary>Read side of <see cref="PlayerDiceLoadout"/>: what the shop panels and the dice views show.</summary>
    public interface IReadOnlyPlayerDice
    {
        int Count { get; }
        DieKind KindOf(int die);
        int FaceCount(int die);
        int GetFace(int die, int face);
        /// <summary>Largest face count among the dice (0 with no dice).</summary>
        int MaxFace { get; }
        event Action Changed;
        PlayerDiceSnapshot Snapshot();
    }

    /// <summary>
    /// The player's dice as plain data, in tray order: the one source the game (scene templates, roll pools, shop
    /// panels) and the simulator build from. Adding and replacing follow <see cref="PlayerDiceRules"/>; a face edit
    /// follows <see cref="PencilRules.IsValidFaceValue"/> and must change the value.
    /// </summary>
    public sealed class PlayerDiceLoadout : IReadOnlyPlayerDice
    {
        readonly List<DieKind> _kinds = new List<DieKind>(ShopTuning.MaxPlayerDice);
        readonly List<int[]> _faces = new List<int[]>(ShopTuning.MaxPlayerDice);

        public event Action Changed;

        public int Count => _faces.Count;

        /// <summary>
        /// The face values of each die, in order. The arrays are the model's own: read them, never write them
        /// (use <see cref="TrySetFace"/>).
        /// </summary>
        public IReadOnlyList<int[]> FaceArrays => _faces;

        public int MaxFace
        {
            get
            {
                int max = 0;
                foreach (int[] faces in _faces)
                {
                    if (faces.Length > max)
                        max = faces.Length;
                }

                return max;
            }
        }

        public DieKind KindOf(int die) => _kinds[die];
        public int FaceCount(int die) => _faces[die].Length;
        public int GetFace(int die, int face) => _faces[die][face];

        /// <summary>Run start: five D6 with faces 1..6.</summary>
        public static PlayerDiceLoadout Starting()
        {
            var loadout = new PlayerDiceLoadout();
            for (int i = 0; i < 5; i++)
                loadout.AddDie(DieKind.D6, FreshFaces(DieKind.D6));
            return loadout;
        }

        /// <summary>Face values 1..n of a fresh die of this kind.</summary>
        public static int[] FreshFaces(DieKind kind)
        {
            var faces = new int[(int)kind];
            for (int f = 0; f < faces.Length; f++)
                faces[f] = f + 1;
            return faces;
        }

        public static bool IsKnownKind(DieKind kind) => Enum.IsDefined(typeof(DieKind), kind);

        public bool CanAdd(DieKind kind) => IsKnownKind(kind) && PlayerDiceRules.CanAdd(Count);

        public bool CanReplace(int die, DieKind kind) => IsKnownKind(kind) && PlayerDiceRules.CanReplace(Count, die);

        /// <summary>The face pencil may write <paramref name="value"/> there: in range, valid for the die, and different.</summary>
        public bool CanSetFace(int die, int face, int value) =>
            die >= 0 && die < Count && face >= 0 && face < _faces[die].Length
            && PencilRules.IsValidFaceValue(value, _faces[die].Length) && _faces[die][face] != value;

        /// <summary>Adds a fresh die of <paramref name="kind"/> to the end.</summary>
        public bool TryAdd(DieKind kind)
        {
            if (!CanAdd(kind))
                return false;
            AddDie(kind, FreshFaces(kind));
            Changed?.Invoke();
            return true;
        }

        /// <summary>Swaps the die at <paramref name="die"/> for a fresh <paramref name="kind"/>; the others keep their faces.</summary>
        public bool TryReplace(int die, DieKind kind)
        {
            if (!CanReplace(die, kind))
                return false;
            _kinds[die] = kind;
            _faces[die] = FreshFaces(kind);
            Changed?.Invoke();
            return true;
        }

        public bool TrySetFace(int die, int face, int value)
        {
            if (!CanSetFace(die, face, value))
                return false;
            _faces[die][face] = value;
            Changed?.Invoke();
            return true;
        }

        public PlayerDiceSnapshot Snapshot()
        {
            var snapshot = new PlayerDiceSnapshot();
            for (int i = 0; i < Count; i++)
                snapshot.dice.Add(new PlayerDieData(_kinds[i], (int[])_faces[i].Clone()));
            return snapshot;
        }

        /// <summary>Replaces every die with a copy of <paramref name="snapshot"/> (throws when it is not a valid loadout).</summary>
        public void Restore(PlayerDiceSnapshot snapshot)
        {
            if (snapshot == null || snapshot.dice == null)
                throw new ArgumentNullException(nameof(snapshot));
            if (snapshot.dice.Count > ShopTuning.MaxPlayerDice)
                throw new ArgumentException($"At most {ShopTuning.MaxPlayerDice} dice.", nameof(snapshot));
            foreach (PlayerDieData die in snapshot.dice)
            {
                if (die == null || !IsKnownKind(die.kind) || die.faces == null || die.faces.Length != (int)die.kind)
                    throw new ArgumentException("Each die needs a known kind and one value per face.", nameof(snapshot));
            }

            _kinds.Clear();
            _faces.Clear();
            foreach (PlayerDieData die in snapshot.dice)
                AddDie(die.kind, (int[])die.faces.Clone());
            Changed?.Invoke();
        }

        public PlayerDiceLoadout Clone()
        {
            var copy = new PlayerDiceLoadout();
            for (int i = 0; i < Count; i++)
                copy.AddDie(_kinds[i], (int[])_faces[i].Clone());
            return copy;
        }

        void AddDie(DieKind kind, int[] faces)
        {
            _kinds.Add(kind);
            _faces.Add(faces);
        }
    }
}
