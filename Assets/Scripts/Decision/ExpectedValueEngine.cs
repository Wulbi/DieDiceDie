using System;
using System.Collections.Generic;
using DieDiceDie.Score;
using GameLogic.Enum;

namespace DieDiceDie.Decision
{
    public sealed class EngineSettings
    {
        public int Seed = 12345;
        public int Samples = 400;
        public int ExactOutcomeLimit = 7776;
    }

    public readonly struct KeepOption
    {
        /// <summary>Keep[i] is true when die i stays on the table.</summary>
        public bool[] Keep { get; }
        public int KeptCount { get; }
        public double Expected { get; }

        public KeepOption(bool[] keep, double expected)
        {
            Keep = keep ?? throw new ArgumentNullException(nameof(keep));
            int kept = 0;
            foreach (bool k in keep)
            {
                if (k)
                    kept++;
            }

            KeptCount = kept;
            Expected = expected;
        }
    }

    public readonly struct SlotChoice
    {
        public int Slot { get; }
        public int Score { get; }
        public double Value { get; }

        public SlotChoice(int slot, int score, double value)
        {
            Slot = slot;
            Score = score;
            Value = value;
        }
    }

    /// <summary>
    /// Expected value of keep / reroll / record decisions, shared by the Null AI, the player-side
    /// DDA and the simulator bot. Scores only through <see cref="ScoreFunction"/>, which must stay a
    /// pure function for the engine's lifetime (baselines are cached; build a new engine when
    /// score modifiers change). Not thread-safe.
    ///
    /// Method: dice with the same faces are interchangeable, so a hand is a multiset per face group.
    /// Rerolls are expanded one die at a time over those multisets (exact) while the rerolled dice
    /// have at most <see cref="EngineSettings.ExactOutcomeLimit"/> distinct outcomes; above that the
    /// expectation is the mean over <see cref="EngineSettings.Samples"/> completions drawn from a
    /// stream seeded by (Seed, rerolls left, kept dice), so results never depend on call order.
    /// Memos live only for one public call.
    /// </summary>
    public sealed class ExpectedValueEngine
    {
        const int BaselineDiceCount = 5;
        const int BaselineRerolls = 2;
        const int MaxMaskDice = 16;
        static readonly int[] BaselineFaces = { 1, 2, 3, 4, 5, 6 };

        readonly ScoreFunction _score;
        readonly int _seed;
        readonly int _samples;
        readonly int _exactOutcomeLimit;
        readonly Dictionary<YachtPointEnum, double> _baselines = new Dictionary<YachtPointEnum, double>();

        public ExpectedValueEngine(ScoreFunction score, EngineSettings settings = null)
        {
            _score = score ?? throw new ArgumentNullException(nameof(score));
            settings ??= new EngineSettings();
            if (settings.Samples < 1)
                throw new ArgumentOutOfRangeException(nameof(settings), "Samples must be at least 1.");
            if (settings.ExactOutcomeLimit < 0)
                throw new ArgumentOutOfRangeException(nameof(settings), "ExactOutcomeLimit must not be negative.");

            // Copied so later edits to the settings object cannot desync cached baselines.
            _seed = settings.Seed;
            _samples = settings.Samples;
            _exactOutcomeLimit = settings.ExactOutcomeLimit;
        }

        /// <summary>
        /// Every keep pattern (index = bit mask, bit i = keep die i). Keeping all dice means stopping
        /// now. Expected = value of the best slot after spending the remaining rerolls that way.
        /// With no rerolls left only the stop option is returned.
        /// </summary>
        public IReadOnlyList<KeepOption> EvaluateKeeps(IReadOnlyList<int[]> faces, IReadOnlyList<int> values, int rerollsLeft, IReadOnlyList<YachtPointEnum> open)
        {
            ValidateHand(faces, values);
            ValidateRerolls(rerollsLeft);
            int n = values.Count;
            if (n > MaxMaskDice)
                throw new ArgumentException($"At most {MaxMaskDice} dice are supported.", nameof(values));

            DiceSolver solver = CreateSlotSolver(faces, values, open);
            double stop = solver.Final(solver.Encode(values, null));
            if (rerollsLeft == 0)
                return new[] { new KeepOption(Filled(n, true), stop) };

            int count = 1 << n;
            int all = count - 1;
            var options = new KeepOption[count];
            for (int mask = 0; mask < count; mask++)
            {
                var keep = new bool[n];
                for (int i = 0; i < n; i++)
                    keep[i] = (mask & (1 << i)) != 0;

                double expected = mask == all ? stop : solver.KeepValue(rerollsLeft, solver.Encode(values, keep));
                options[mask] = new KeepOption(keep, expected);
            }

            return options;
        }

        /// <summary>The best <see cref="KeepOption.Expected"/> of <see cref="EvaluateKeeps"/>.</summary>
        public double BestFinal(IReadOnlyList<int[]> faces, IReadOnlyList<int> values, int rerollsLeft, IReadOnlyList<YachtPointEnum> open)
        {
            ValidateHand(faces, values);
            ValidateRerolls(rerollsLeft);
            DiceSolver solver = CreateSlotSolver(faces, values, open);
            return solver.Value(rerollsLeft, solver.Encode(values, null));
        }

        /// <summary>Slot value = score now − <see cref="SlotBaseline"/>. The one approximation all consumers share.</summary>
        public double SlotValue(YachtPointEnum c, IReadOnlyList<int> values)
        {
            return _score(c, values) - SlotBaseline(c);
        }

        /// <summary>Expected score of five D6 aiming only at c with two rerolls; cached per category.</summary>
        public double SlotBaseline(YachtPointEnum c)
        {
            if (_baselines.TryGetValue(c, out double baseline))
                return baseline;

            var faces = new int[BaselineDiceCount][];
            for (int i = 0; i < faces.Length; i++)
                faces[i] = BaselineFaces;

            baseline = CategoryExpectation(c, faces, new int?[BaselineDiceCount], BaselineRerolls);
            _baselines[c] = baseline;
            return baseline;
        }

        /// <summary>Highest <see cref="SlotValue"/> among unrecorded slots; ties go to the lower slot index.</summary>
        public SlotChoice ChooseSlot(IReadOnlyList<YachtPointEnum> categories, ScorecardState sheet, IReadOnlyList<int> values)
        {
            if (categories == null)
                throw new ArgumentNullException(nameof(categories));
            if (sheet == null)
                throw new ArgumentNullException(nameof(sheet));
            if (values == null)
                throw new ArgumentNullException(nameof(values));
            if (categories.Count != sheet.SlotCount)
                throw new ArgumentException("Need exactly one category per slot.", nameof(categories));

            int bestSlot = -1;
            int bestScore = 0;
            double bestValue = double.NegativeInfinity;
            for (int slot = 0; slot < categories.Count; slot++)
            {
                if (sheet.GetScore(slot).HasValue)
                    continue;

                int score = _score(categories[slot], values);
                double value = score - SlotBaseline(categories[slot]);
                if (value > bestValue)
                {
                    bestSlot = slot;
                    bestScore = score;
                    bestValue = value;
                }
            }

            if (bestSlot < 0)
                throw new InvalidOperationException("Every slot is already recorded.");

            return new SlotChoice(bestSlot, bestScore, bestValue);
        }

        /// <summary>
        /// Dice with known[i] == null are rolled now; then rerollsLeft rerolls are spent aiming only at c.
        /// Returns the expected raw score of c (no baseline).
        /// </summary>
        public double CategoryExpectation(YachtPointEnum c, IReadOnlyList<int[]> faces, IReadOnlyList<int?> known, int rerollsLeft)
        {
            if (faces == null)
                throw new ArgumentNullException(nameof(faces));
            if (known == null)
                throw new ArgumentNullException(nameof(known));
            if (faces.Count != known.Count)
                throw new ArgumentException("Need one known entry per die.", nameof(known));
            ValidateRerolls(rerollsLeft);

            var solver = new DiceSolver(faces, known, values => _score(c, values), _seed, _samples, _exactOutcomeLimit);
            // Rolling the unknown dice now acts as one extra reroll on top of rerollsLeft.
            return solver.KeepValue(rerollsLeft + 1, solver.EncodeKnown(known));
        }

        DiceSolver CreateSlotSolver(IReadOnlyList<int[]> faces, IReadOnlyList<int> values, IReadOnlyList<YachtPointEnum> open)
        {
            if (open == null)
                throw new ArgumentNullException(nameof(open));
            if (open.Count == 0)
                throw new ArgumentException("Need at least one open slot.", nameof(open));

            // Duplicate slots share a value, so evaluate each category once.
            var categories = new List<YachtPointEnum>();
            foreach (YachtPointEnum c in open)
            {
                if (!categories.Contains(c))
                    categories.Add(c);
            }

            var baselines = new double[categories.Count];
            for (int i = 0; i < categories.Count; i++)
                baselines[i] = SlotBaseline(categories[i]);

            double Terminal(int[] dice)
            {
                double best = double.NegativeInfinity;
                for (int i = 0; i < categories.Count; i++)
                    best = Math.Max(best, _score(categories[i], dice) - baselines[i]);
                return best;
            }

            var shown = new int?[values.Count];
            for (int i = 0; i < shown.Length; i++)
                shown[i] = values[i];

            return new DiceSolver(faces, shown, Terminal, _seed, _samples, _exactOutcomeLimit);
        }

        static void ValidateHand(IReadOnlyList<int[]> faces, IReadOnlyList<int> values)
        {
            if (faces == null)
                throw new ArgumentNullException(nameof(faces));
            if (values == null)
                throw new ArgumentNullException(nameof(values));
            if (faces.Count != values.Count)
                throw new ArgumentException("Need one value per die.", nameof(values));
        }

        static void ValidateRerolls(int rerollsLeft)
        {
            if (rerollsLeft < 0)
                throw new ArgumentOutOfRangeException(nameof(rerollsLeft));
        }

        static bool[] Filled(int n, bool value)
        {
            var array = new bool[n];
            for (int i = 0; i < n; i++)
                array[i] = value;
            return array;
        }

        /// <summary>
        /// One call's search state. A state key packs, per face group, the index of the multiset of
        /// known values in that group (mixed radix). Levels count rerolls still to spend.
        /// </summary>
        sealed class DiceSolver
        {
            const long DenseMemoLimit = 1L << 20;

            readonly Group[] _groups;
            readonly int[] _dieGroup;
            readonly long[] _strides;
            readonly long _stateCount;
            readonly Func<int[], double> _terminal;
            readonly int _seed;
            readonly int _samples;
            readonly int _exactOutcomeLimit;
            readonly int _diceCount;

            Memo _final;
            Memo[] _value = new Memo[0];
            Memo[] _best = new Memo[0];
            Memo[] _keep = new Memo[0];

            public DiceSolver(IReadOnlyList<int[]> faces, IReadOnlyList<int?> shown, Func<int[], double> terminal, int seed, int samples, int exactOutcomeLimit)
            {
                _terminal = terminal;
                _seed = seed;
                _samples = samples;
                _exactOutcomeLimit = exactOutcomeLimit;
                _diceCount = faces.Count;

                // Group dice by face multiset; order groups by signature so die order does not matter.
                var signatures = new List<int[]>();
                var dieSignature = new int[_diceCount][];
                for (int i = 0; i < _diceCount; i++)
                {
                    int[] dieFaces = faces[i];
                    if (dieFaces == null || dieFaces.Length == 0)
                        throw new ArgumentException($"Die {i} has no faces.", nameof(faces));

                    var signature = (int[])dieFaces.Clone();
                    Array.Sort(signature);
                    dieSignature[i] = signature;
                    if (IndexOfSignature(signatures, signature) < 0)
                        signatures.Add(signature);
                }

                signatures.Sort(CompareSignatures);

                _dieGroup = new int[_diceCount];
                var groupDice = new List<int>[signatures.Count];
                for (int g = 0; g < groupDice.Length; g++)
                    groupDice[g] = new List<int>();
                for (int i = 0; i < _diceCount; i++)
                {
                    int g = IndexOfSignature(signatures, dieSignature[i]);
                    _dieGroup[i] = g;
                    groupDice[g].Add(i);
                }

                _groups = new Group[signatures.Count];
                _strides = new long[signatures.Count];
                long stride = 1;
                for (int g = 0; g < _groups.Length; g++)
                {
                    var shownValues = new List<int>();
                    foreach (int die in groupDice[g])
                    {
                        if (shown[die].HasValue)
                            shownValues.Add(shown[die].Value);
                    }

                    _groups[g] = new Group(signatures[g], groupDice[g].Count, shownValues);
                    _strides[g] = stride;
                    try
                    {
                        stride = checked(stride * _groups[g].Table.Count);
                    }
                    catch (OverflowException)
                    {
                        throw new NotSupportedException("Too many distinct dice states for the expected value engine.");
                    }
                }

                _stateCount = stride;
            }

            public long Encode(IReadOnlyList<int> values, bool[] keep)
            {
                long key = 0;
                for (int i = 0; i < _diceCount; i++)
                {
                    if (keep == null || keep[i])
                        key = AddDie(key, i, values[i]);
                }

                return key;
            }

            public long EncodeKnown(IReadOnlyList<int?> known)
            {
                long key = 0;
                for (int i = 0; i < _diceCount; i++)
                {
                    if (known[i].HasValue)
                        key = AddDie(key, i, known[i].Value);
                }

                return key;
            }

            /// <summary>Terminal value of a full hand (stop now).</summary>
            public double Final(long hand)
            {
                Memo memo = _final ??= new Memo(_stateCount);
                if (memo.TryGet(hand, out double cached))
                    return cached;

                var dice = new int[_diceCount];
                int at = 0;
                for (int g = 0; g < _groups.Length; g++)
                {
                    Group group = _groups[g];
                    int index = IndexOf(hand, g);
                    for (int v = 0; v < group.K; v++)
                    {
                        int count = group.Table.Counts[index * group.K + v];
                        for (int j = 0; j < count; j++)
                            dice[at++] = group.Values[v];
                    }
                }

                double value = _terminal(dice);
                memo.Set(hand, value);
                return value;
            }

            /// <summary>Value of a full hand with `level` rerolls left: stop, or the best strict keep.</summary>
            public double Value(int level, long hand)
            {
                if (level == 0)
                    return Final(hand);

                Memo memo = MemoAt(ref _value, level);
                if (memo.TryGet(hand, out double cached))
                    return cached;

                double value = Math.Max(Final(hand), BestSub(level, hand));
                memo.Set(hand, value);
                return value;
            }

            /// <summary>Expected value after rolling the unknown dice of `partial`, with `level` − 1 rerolls left afterwards.</summary>
            public double KeepValue(int level, long partial)
            {
                if (!HasUnknown(partial))
                    return Value(level - 1, partial);

                Memo memo = MemoAt(ref _keep, level);
                if (memo.TryGet(partial, out double cached))
                    return cached;

                double value = OutcomeCount(partial) <= _exactOutcomeLimit
                    ? ExactKeepValue(level, partial)
                    : SampledKeepValue(level, partial);
                memo.Set(partial, value);
                return value;
            }

            // Best KeepValue over this partial (if it still has unknown dice) and every sub-multiset of it.
            double BestSub(int level, long partial)
            {
                Memo memo = MemoAt(ref _best, level);
                if (memo.TryGet(partial, out double cached))
                    return cached;

                double best = HasUnknown(partial) ? KeepValue(level, partial) : double.NegativeInfinity;
                for (int g = 0; g < _groups.Length; g++)
                {
                    Group group = _groups[g];
                    int index = IndexOf(partial, g);
                    for (int v = 0; v < group.K; v++)
                    {
                        int smaller = group.Table.Remove[index * group.K + v];
                        if (smaller >= 0)
                            best = Math.Max(best, BestSub(level, partial + (smaller - index) * _strides[g]));
                    }
                }

                memo.Set(partial, best);
                return best;
            }

            // Roll one unknown die of the first open group; its children hold fewer outcomes, so stay exact.
            double ExactKeepValue(int level, long partial)
            {
                for (int g = 0; g < _groups.Length; g++)
                {
                    if (Unknown(partial, g) == 0)
                        continue;

                    Group group = _groups[g];
                    double sum = 0;
                    for (int v = 0; v < group.K; v++)
                    {
                        double weight = group.Weights[v];
                        if (weight > 0)
                            sum += weight * KeepValue(level, AddValue(partial, g, v));
                    }

                    return sum;
                }

                return Value(level - 1, partial);
            }

            double SampledKeepValue(int level, long partial)
            {
                ulong state = SeedFor(level, partial);
                double sum = 0;
                for (int s = 0; s < _samples; s++)
                {
                    long hand = partial;
                    for (int g = 0; g < _groups.Length; g++)
                    {
                        Group group = _groups[g];
                        int unknown = Unknown(partial, g);
                        for (int j = 0; j < unknown; j++)
                        {
                            int face = NextInt(ref state, group.FaceValueIndex.Length);
                            hand = AddValue(hand, g, group.FaceValueIndex[face]);
                        }
                    }

                    sum += Value(level - 1, hand);
                }

                return sum / _samples;
            }

            double OutcomeCount(long partial)
            {
                double outcomes = 1;
                for (int g = 0; g < _groups.Length; g++)
                    outcomes *= _groups[g].OutcomesByUnknown[Unknown(partial, g)];
                return outcomes;
            }

            bool HasUnknown(long partial)
            {
                for (int g = 0; g < _groups.Length; g++)
                {
                    if (Unknown(partial, g) > 0)
                        return true;
                }

                return false;
            }

            int Unknown(long key, int g) => _groups[g].Count - _groups[g].Table.Size[IndexOf(key, g)];

            int IndexOf(long key, int g) => (int)(key / _strides[g] % _groups[g].Table.Count);

            long AddDie(long key, int die, int value)
            {
                int g = _dieGroup[die];
                return AddValue(key, g, Array.BinarySearch(_groups[g].Values, value));
            }

            long AddValue(long key, int g, int valueIndex)
            {
                Group group = _groups[g];
                int index = IndexOf(key, g);
                int bigger = group.Table.Add[index * group.K + valueIndex];
                return key + (bigger - index) * _strides[g];
            }

            Memo MemoAt(ref Memo[] memos, int level)
            {
                if (level >= memos.Length)
                    Array.Resize(ref memos, level + 1);
                return memos[level] ??= new Memo(_stateCount);
            }

            ulong SeedFor(int level, long key)
            {
                ulong seed = Mix64(unchecked((ulong)(uint)_seed + 0x9E3779B97F4A7C15UL * (ulong)(level + 1)));
                return Mix64(seed ^ unchecked((ulong)key));
            }

            static int NextInt(ref ulong state, int bound)
            {
                state = unchecked(state + 0x9E3779B97F4A7C15UL);
                return (int)((Mix64(state) >> 33) % (ulong)bound);
            }

            static ulong Mix64(ulong z)
            {
                unchecked
                {
                    z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                    z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                    return z ^ (z >> 31);
                }
            }

            static int IndexOfSignature(List<int[]> signatures, int[] signature)
            {
                for (int i = 0; i < signatures.Count; i++)
                {
                    if (CompareSignatures(signatures[i], signature) == 0)
                        return i;
                }

                return -1;
            }

            static int CompareSignatures(int[] a, int[] b)
            {
                if (a.Length != b.Length)
                    return a.Length.CompareTo(b.Length);
                for (int i = 0; i < a.Length; i++)
                {
                    if (a[i] != b[i])
                        return a[i].CompareTo(b[i]);
                }

                return 0;
            }

            sealed class Memo
            {
                readonly double[] _dense;
                readonly Dictionary<long, double> _sparse;

                public Memo(long size)
                {
                    if (size <= DenseMemoLimit)
                    {
                        _dense = new double[size];
                        for (int i = 0; i < _dense.Length; i++)
                            _dense[i] = double.NaN;
                    }
                    else
                    {
                        _sparse = new Dictionary<long, double>();
                    }
                }

                public bool TryGet(long key, out double value)
                {
                    if (_dense == null)
                        return _sparse.TryGetValue(key, out value);

                    value = _dense[key];
                    return !double.IsNaN(value);
                }

                public void Set(long key, double value)
                {
                    if (_dense != null)
                        _dense[key] = value;
                    else
                        _sparse[key] = value;
                }
            }
        }

        /// <summary>Dice sharing one face multiset. Values include shown values missing from the faces (weight 0).</summary>
        sealed class Group
        {
            public readonly int Count;
            public readonly int K;
            public readonly int[] Values;
            public readonly double[] Weights;
            public readonly int[] FaceValueIndex;
            public readonly double[] OutcomesByUnknown;
            public readonly MultisetTable Table;

            public Group(int[] sortedFaces, int count, List<int> shownValues)
            {
                Count = count;
                var values = new SortedSet<int>(sortedFaces);
                int faceKinds = values.Count;
                foreach (int v in shownValues)
                    values.Add(v);

                Values = new int[values.Count];
                values.CopyTo(Values);
                K = Values.Length;

                Weights = new double[K];
                FaceValueIndex = new int[sortedFaces.Length];
                for (int f = 0; f < sortedFaces.Length; f++)
                {
                    int index = Array.BinarySearch(Values, sortedFaces[f]);
                    FaceValueIndex[f] = index;
                    Weights[index] += 1.0 / sortedFaces.Length;
                }

                // Distinct outcomes of u dice from this group = multisets of size u over faceKinds values.
                OutcomesByUnknown = new double[count + 1];
                for (int u = 0; u <= count; u++)
                    OutcomesByUnknown[u] = Binomial(u + faceKinds - 1, u);

                Table = MultisetTable.Get(count, K);
            }

            static double Binomial(int n, int k)
            {
                double result = 1;
                for (int i = 1; i <= k; i++)
                    result = result * (n - k + i) / i;
                return result;
            }
        }

        /// <summary>
        /// All multisets of size ≤ N over K values with add/remove transitions. Index 0 is empty.
        /// Depends only on (N, K), so instances are shared and immutable.
        /// </summary>
        sealed class MultisetTable
        {
            static readonly Dictionary<(int, int), MultisetTable> Cache = new Dictionary<(int, int), MultisetTable>();
            static readonly object CacheLock = new object();

            public readonly int Count;
            public readonly int[] Size;
            public readonly int[] Counts;
            public readonly int[] Add;
            public readonly int[] Remove;

            public static MultisetTable Get(int n, int k)
            {
                lock (CacheLock)
                {
                    if (!Cache.TryGetValue((n, k), out MultisetTable table))
                    {
                        table = new MultisetTable(n, k);
                        Cache[(n, k)] = table;
                    }

                    return table;
                }
            }

            MultisetTable(int n, int k)
            {
                var radix = new long[k];
                try
                {
                    long r = 1;
                    for (int v = 0; v < k; v++)
                    {
                        radix[v] = r;
                        if (v + 1 < k)
                            r = checked(r * (n + 1));
                    }
                }
                catch (OverflowException)
                {
                    throw new NotSupportedException("Too many dice values in one face group for the expected value engine.");
                }

                var indexByCode = new Dictionary<long, int> { [0] = 0 };
                var codes = new List<long> { 0 };
                var counts = new List<int[]> { new int[k] };
                var sizes = new List<int> { 0 };
                var edges = new List<(int parent, int value, int child)>();

                for (int i = 0; i < counts.Count; i++)
                {
                    if (sizes[i] == n)
                        continue;

                    for (int v = 0; v < k; v++)
                    {
                        long childCode = codes[i] + radix[v];
                        if (!indexByCode.TryGetValue(childCode, out int child))
                        {
                            child = counts.Count;
                            var childCounts = (int[])counts[i].Clone();
                            childCounts[v]++;
                            indexByCode[childCode] = child;
                            codes.Add(childCode);
                            counts.Add(childCounts);
                            sizes.Add(sizes[i] + 1);
                        }

                        edges.Add((i, v, child));
                    }
                }

                Count = counts.Count;
                Size = sizes.ToArray();
                Counts = new int[Count * k];
                Add = new int[Count * k];
                Remove = new int[Count * k];
                for (int i = 0; i < Count; i++)
                {
                    Array.Copy(counts[i], 0, Counts, i * k, k);
                    for (int v = 0; v < k; v++)
                    {
                        Add[i * k + v] = -1;
                        Remove[i * k + v] = -1;
                    }
                }

                foreach ((int parent, int value, int child) in edges)
                {
                    Add[parent * k + value] = child;
                    Remove[child * k + value] = parent;
                }
            }
        }
    }
}
