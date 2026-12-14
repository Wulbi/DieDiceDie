using System;
using System.Collections.Generic;
using DieDiceDie.Dice;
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
    /// DDA and the simulator bot. Scores only through its score function, which must stay a pure
    /// function for the engine's lifetime (baselines, scores and search results are cached; build a new
    /// engine when score modifiers or the scorecard change). Not thread-safe; caches are per instance.
    ///
    /// Situational engines (stickers that pay by rerolls left or the last open slot) score the stop value
    /// of a best-slot search with <see cref="ScoreSituation"/>(rerolls left, one open slot): such searches
    /// keep one stop-value memo per level and score tables per (category, situation). Non-situational
    /// engines ask every score with <see cref="ScoreSituation.None"/> and keep a single stop-value memo.
    ///
    /// Method: dice with the same faces are interchangeable, so a hand is a multiset per face group.
    /// Rerolls are expanded one die at a time over those multisets (exact) while the rerolled dice
    /// have at most <see cref="EngineSettings.ExactOutcomeLimit"/> distinct outcomes; above that the
    /// expectation is the mean over <see cref="EngineSettings.Samples"/> completions drawn from a
    /// stream seeded by (Seed, rerolls left, kept dice), so results never depend on call order.
    ///
    /// Every search value is a pure function of (face groups, target, rerolls left, dice), so search
    /// states are kept across calls: a call with the same face groups and the same target (one
    /// category, or the same open categories, and for a situational engine whether one slot is open)
    /// reuses the states earlier calls computed, and calls with the same face groups share one table of
    /// scores per category and situation. The least recently used searches are
    /// dropped past a memory budget.
    ///
    /// Holds follow <see cref="HoldRules"/>: a reroll keeps at most <see cref="HoldRules.MaxHeldDice"/> dice, at every
    /// level of the search. Scores come from the score function, which takes each category's best five dice
    /// (<see cref="YachtScoreRules.ScoredDiceCount"/>). Both rules are fixed, so they need no part in the cache keys.
    /// </summary>
    public sealed class ExpectedValueEngine
    {
        const int BaselineDiceCount = 5;
        const int BaselineRerolls = 2;
        const int MaxMaskDice = 16;
        static readonly int[] BaselineFaces = { 1, 2, 3, 4, 5, 6 };

        readonly SituationalScoreFunction _score;
        readonly bool _situational;
        readonly int _seed;
        readonly int _samples;
        readonly int _exactOutcomeLimit;
        readonly Dictionary<YachtPointEnum, double> _baselines = new Dictionary<YachtPointEnum, double>();
        readonly SolverCache _solvers = new SolverCache();

        /// <summary>An engine whose scores never depend on the situation of recording.</summary>
        public ExpectedValueEngine(ScoreFunction score, EngineSettings settings = null)
            : this(IgnoreSituation(score), false, settings)
        {
        }

        /// <summary>
        /// When <paramref name="situational"/> is false every score is asked with <see cref="ScoreSituation.None"/>,
        /// exactly like the <see cref="ScoreFunction"/> constructor. When true, stopping with r rerolls left in a
        /// best-slot search scores <c>ScoreSituation(r, one open slot)</c>, and <see cref="ChooseSlot(IReadOnlyList{YachtPointEnum}, ScorecardState, IReadOnlyList{int}, int)"/>
        /// scores each slot with the rerolls left and whether it is the last empty slot. Baselines and one-category
        /// targets (<see cref="CategoryExpectation"/>) always use <see cref="ScoreSituation.None"/>.
        /// </summary>
        public ExpectedValueEngine(SituationalScoreFunction score, bool situational, EngineSettings settings = null)
        {
            _score = score ?? throw new ArgumentNullException(nameof(score));
            _situational = situational;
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

        static SituationalScoreFunction IgnoreSituation(ScoreFunction score)
        {
            if (score == null)
                throw new ArgumentNullException(nameof(score));
            return (category, dice, _) => score(category, dice);
        }

        /// <summary>
        /// Every legal keep pattern (<see cref="HoldRules.IsAllowedKeep"/>), in bit-mask order (bit i = keep die i).
        /// Keeping all dice means stopping now; holding more than <see cref="HoldRules.MaxHeldDice"/> dice for a
        /// reroll is not offered, so with five or six dice every pattern is there and with seven the six-dice holds
        /// are not. Expected = value of the best slot after spending the remaining rerolls that way.
        /// With no rerolls left only the stop option is returned.
        /// </summary>
        public IReadOnlyList<KeepOption> EvaluateKeeps(IReadOnlyList<int[]> faces, IReadOnlyList<int> values, int rerollsLeft, IReadOnlyList<YachtPointEnum> open)
        {
            ValidateHand(faces, values);
            ValidateRerolls(rerollsLeft);
            int n = values.Count;
            if (n > MaxMaskDice)
                throw new ArgumentException($"At most {MaxMaskDice} dice are supported.", nameof(values));

            Search search = SlotSearch(faces, values, open);
            double stop = search.Solver.Final(rerollsLeft, search.Encode(values, null));
            if (rerollsLeft == 0)
                return new[] { new KeepOption(Filled(n, true), stop) };

            int count = 1 << n;
            int all = count - 1;
            var options = new List<KeepOption>(count);
            for (int mask = 0; mask < count; mask++)
            {
                var keep = new bool[n];
                int kept = 0;
                for (int i = 0; i < n; i++)
                {
                    keep[i] = (mask & (1 << i)) != 0;
                    if (keep[i])
                        kept++;
                }

                if (!HoldRules.IsAllowedKeep(kept, n))
                    continue;

                double expected = mask == all ? stop : search.Solver.KeepValue(rerollsLeft, search.Encode(values, keep));
                options.Add(new KeepOption(keep, expected));
            }

            return options;
        }

        /// <summary>The best <see cref="KeepOption.Expected"/> of <see cref="EvaluateKeeps"/>.</summary>
        public double BestFinal(IReadOnlyList<int[]> faces, IReadOnlyList<int> values, int rerollsLeft, IReadOnlyList<YachtPointEnum> open)
        {
            ValidateHand(faces, values);
            ValidateRerolls(rerollsLeft);
            Search search = SlotSearch(faces, values, open);
            return search.Solver.Value(rerollsLeft, search.Encode(values, null));
        }

        /// <summary>
        /// Slot value = score now (<see cref="ScoreSituation.None"/>) − <see cref="SlotBaseline"/>. The one
        /// approximation all consumers share.
        /// </summary>
        public double SlotValue(YachtPointEnum c, IReadOnlyList<int> values)
        {
            return _score(c, values, ScoreSituation.None) - SlotBaseline(c);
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

        /// <summary>The slot to record with no rerolls left.</summary>
        public SlotChoice ChooseSlot(IReadOnlyList<YachtPointEnum> categories, ScorecardState sheet, IReadOnlyList<int> values)
        {
            return ChooseSlot(categories, sheet, values, 0);
        }

        /// <summary>
        /// Highest score − <see cref="SlotBaseline"/> among unrecorded slots; ties go to the lower slot index. A
        /// situational engine scores each slot with <paramref name="rerollsLeft"/> and whether it is the sheet's
        /// last empty slot; otherwise with <see cref="ScoreSituation.None"/>.
        /// </summary>
        public SlotChoice ChooseSlot(IReadOnlyList<YachtPointEnum> categories, ScorecardState sheet, IReadOnlyList<int> values,
            int rerollsLeft)
        {
            ValidateRerolls(rerollsLeft);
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

                ScoreSituation situation = _situational
                    ? new ScoreSituation(rerollsLeft, sheet.IsLastEmptySlot(slot))
                    : ScoreSituation.None;
                int score = _score(categories[slot], values, situation);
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
        /// Returns the expected raw score of c (no baseline), scored with <see cref="ScoreSituation.None"/>.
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

            Layout layout = Layout.Of(faces, known);
            var key = new SolverKey(TargetKind.Category, new[] { c }, layout);
            DiceSolver solver = _solvers.Find(key);
            if (solver == null)
            {
                ScoreTable scores = null;
                solver = _solvers.Add(key, layout, (level, hand, dice) => scores.Get(hand, dice), false, _seed, _samples,
                    _exactOutcomeLimit);
                scores = _solvers.Scores(solver, c, ScoreSituation.None, _score);
            }

            var search = new Search(solver, layout.DieGroup);
            // Rolling the unknown dice now acts as one extra reroll on top of rerollsLeft.
            return solver.KeepValue(rerollsLeft + 1, search.EncodeKnown(known));
        }

        Search SlotSearch(IReadOnlyList<int[]> faces, IReadOnlyList<int> values, IReadOnlyList<YachtPointEnum> open)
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

            var shown = new int?[values.Count];
            for (int i = 0; i < shown.Length; i++)
                shown[i] = values[i];

            Layout layout = Layout.Of(faces, shown);
            // Duplicate slots are still separate slots: the last open slot is one slot, not one category.
            bool lastOpenSlot = _situational && open.Count == 1;
            var key = new SolverKey(lastOpenSlot ? TargetKind.LastSlot : TargetKind.BestSlot, categories, layout);
            DiceSolver solver = _solvers.Find(key);
            if (solver == null)
            {
                solver = _situational
                    ? AddSituationalSlotSolver(key, layout, categories, baselines, lastOpenSlot)
                    : AddSlotSolver(key, layout, categories, baselines);
            }

            return new Search(solver, layout.DieGroup);
        }

        // Stop value = best (score − baseline) over the categories, the same at every level.
        DiceSolver AddSlotSolver(SolverKey key, Layout layout, List<YachtPointEnum> categories, double[] baselines)
        {
            var tables = new ScoreTable[categories.Count];

            double Terminal(int level, long hand, int[] dice)
            {
                double best = double.NegativeInfinity;
                for (int i = 0; i < tables.Length; i++)
                    best = Math.Max(best, tables[i].Get(hand, dice) - baselines[i]);
                return best;
            }

            DiceSolver solver = _solvers.Add(key, layout, Terminal, false, _seed, _samples, _exactOutcomeLimit);
            for (int i = 0; i < tables.Length; i++)
                tables[i] = _solvers.Scores(solver, categories[i], ScoreSituation.None, _score);
            return solver;
        }

        // Stop value with `level` rerolls left scores ScoreSituation(level, lastOpenSlot); each level gets its own
        // score tables, made on first use (shared with other searches of these face groups through the cache).
        DiceSolver AddSituationalSlotSolver(SolverKey key, Layout layout, List<YachtPointEnum> categories, double[] baselines,
            bool lastOpenSlot)
        {
            var tablesByLevel = new List<ScoreTable[]>();
            DiceSolver solver = null;

            ScoreTable[] TablesAt(int level)
            {
                while (tablesByLevel.Count <= level)
                    tablesByLevel.Add(null);
                ScoreTable[] tables = tablesByLevel[level];
                if (tables != null)
                    return tables;

                var situation = new ScoreSituation(level, lastOpenSlot);
                tables = new ScoreTable[categories.Count];
                for (int i = 0; i < tables.Length; i++)
                    tables[i] = _solvers.Scores(solver, categories[i], situation, _score);
                tablesByLevel[level] = tables;
                return tables;
            }

            double Terminal(int level, long hand, int[] dice)
            {
                ScoreTable[] tables = TablesAt(level);
                double best = double.NegativeInfinity;
                for (int i = 0; i < tables.Length; i++)
                    best = Math.Max(best, tables[i].Get(hand, dice) - baselines[i]);
                return best;
            }

            solver = _solvers.Add(key, layout, Terminal, true, _seed, _samples, _exactOutcomeLimit);
            return solver;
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
        /// Stop value of a full hand with `level` rerolls left: its state key and its dice in group order. Only a
        /// situational solver passes the real level; the others always ask level 0.
        /// </summary>
        delegate double Terminal(int level, long hand, int[] dice);

        /// <summary>One category; the best of the open categories; the same with exactly one open slot (situational only).</summary>
        enum TargetKind { Category, BestSlot, LastSlot }

        /// <summary>A cached solver plus this call's die → group map.</summary>
        readonly struct Search
        {
            public readonly DiceSolver Solver;
            readonly int[] _dieGroup;

            public Search(DiceSolver solver, int[] dieGroup)
            {
                Solver = solver;
                _dieGroup = dieGroup;
            }

            public long Encode(IReadOnlyList<int> values, bool[] keep)
            {
                long key = 0;
                for (int i = 0; i < _dieGroup.Length; i++)
                {
                    if (keep == null || keep[i])
                        key = Solver.AddDie(key, _dieGroup[i], values[i]);
                }

                return key;
            }

            public long EncodeKnown(IReadOnlyList<int?> known)
            {
                long key = 0;
                for (int i = 0; i < _dieGroup.Length; i++)
                {
                    if (known[i].HasValue)
                        key = Solver.AddDie(key, _dieGroup[i], known[i].Value);
                }

                return key;
            }
        }

        /// <summary>
        /// How one call's dice split into face groups: groups ordered by face signature (so die order
        /// does not matter), each with its dice count and its values (faces plus shown values).
        /// </summary>
        sealed class Layout
        {
            public readonly int[] DieGroup;
            public readonly int[][] Signatures;
            public readonly int[] Counts;
            public readonly int[] FaceKinds;
            public readonly int[][] Values;

            Layout(int[] dieGroup, int[][] signatures, int[] counts, int[] faceKinds, int[][] values)
            {
                DieGroup = dieGroup;
                Signatures = signatures;
                Counts = counts;
                FaceKinds = faceKinds;
                Values = values;
            }

            public int GroupCount => Signatures.Length;

            public static Layout Of(IReadOnlyList<int[]> faces, IReadOnlyList<int?> shown)
            {
                int diceCount = faces.Count;
                var signatures = new List<int[]>();
                var dieSignature = new int[diceCount][];
                for (int i = 0; i < diceCount; i++)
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

                int groupCount = signatures.Count;
                var dieGroup = new int[diceCount];
                var counts = new int[groupCount];
                var valueSets = new SortedSet<int>[groupCount];
                var faceKinds = new int[groupCount];
                for (int g = 0; g < groupCount; g++)
                {
                    valueSets[g] = new SortedSet<int>(signatures[g]);
                    faceKinds[g] = valueSets[g].Count;
                }

                for (int i = 0; i < diceCount; i++)
                {
                    int g = IndexOfSignature(signatures, dieSignature[i]);
                    dieGroup[i] = g;
                    counts[g]++;
                    if (shown[i].HasValue)
                        valueSets[g].Add(shown[i].Value);
                }

                var values = new int[groupCount][];
                for (int g = 0; g < groupCount; g++)
                {
                    values[g] = new int[valueSets[g].Count];
                    valueSets[g].CopyTo(values[g]);
                }

                return new Layout(dieGroup, signatures.ToArray(), counts, faceKinds, values);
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
        }

        /// <summary>
        /// Identifies a search: what it aims at (one category, or the best of the open categories in
        /// order) and the face groups with their values. Two calls with equal keys share every state.
        /// </summary>
        sealed class SolverKey : IEquatable<SolverKey>
        {
            readonly int[] _data;
            readonly int _hash;

            public SolverKey(TargetKind kind, IReadOnlyList<YachtPointEnum> categories, Layout layout)
                : this(Describe(kind, categories, layout))
            {
            }

            SolverKey(int[] data)
            {
                _data = data;
                unchecked
                {
                    int hash = (int)2166136261;
                    foreach (int v in data)
                        hash = (hash ^ v) * 16777619;
                    _hash = hash;
                }
            }

            /// <summary>Key of the face groups alone (shared score tables).</summary>
            public static SolverKey Groups(Layout layout) => new SolverKey(Describe(null, null, layout));

            static int[] Describe(TargetKind? kind, IReadOnlyList<YachtPointEnum> categories, Layout layout)
            {
                var data = new List<int>();
                if (kind.HasValue)
                {
                    data.Add((int)kind.Value);
                    data.Add(categories.Count);
                    foreach (YachtPointEnum c in categories)
                        data.Add((int)c);
                }

                data.Add(layout.GroupCount);
                for (int g = 0; g < layout.GroupCount; g++)
                {
                    data.Add(layout.Counts[g]);
                    data.Add(layout.Signatures[g].Length);
                    data.AddRange(layout.Signatures[g]);
                    data.Add(layout.Values[g].Length);
                    data.AddRange(layout.Values[g]);
                }

                return data.ToArray();
            }

            public bool Equals(SolverKey other)
            {
                if (other == null || other._hash != _hash || other._data.Length != _data.Length)
                    return false;
                for (int i = 0; i < _data.Length; i++)
                {
                    if (_data[i] != other._data[i])
                        return false;
                }

                return true;
            }

            public override bool Equals(object obj) => Equals(obj as SolverKey);

            public override int GetHashCode() => _hash;
        }

        /// <summary>Score of one category for each full hand of one face-group layout, computed on first use.</summary>
        sealed class ScoreTable
        {
            readonly Func<int[], int> _score;
            readonly Memo _memo;

            public ScoreTable(long stateCount, Func<int[], int> score)
            {
                _score = score;
                _memo = new Memo(stateCount);
            }

            public long Cells => _memo.Cells;

            public double Get(long hand, int[] dice)
            {
                if (_memo.TryGet(hand, out double cached))
                    return cached;

                double value = _score(dice);
                _memo.Set(hand, value);
                return value;
            }
        }

        /// <summary>
        /// Solvers by key, most recently used last, plus score tables by (face groups, category, situation). On every
        /// lookup the least recently used solvers go while all memos (solvers and score tables, counted
        /// by <see cref="Memo.Cells"/>) pass <see cref="CellBudget"/>; the solver being used is never
        /// dropped. Score tables go with the last solver of their face groups.
        /// </summary>
        sealed class SolverCache
        {
            // 4M cells ≈ 32 MB. After each trim the cache holds at most this, or only the solver in use
            // (with its score tables) when that alone is larger. A call grows only its own solver, each
            // paged memo by at most Memo.PagedLimit cells.
            const long CellBudget = 1L << 22;
            const int MaxSolvers = 64;

            readonly Dictionary<SolverKey, DiceSolver> _solvers = new Dictionary<SolverKey, DiceSolver>();
            readonly List<SolverKey> _recent = new List<SolverKey>();
            readonly Dictionary<SolverKey, Dictionary<(YachtPointEnum, ScoreSituation), ScoreTable>> _scores =
                new Dictionary<SolverKey, Dictionary<(YachtPointEnum, ScoreSituation), ScoreTable>>();

            public DiceSolver Find(SolverKey key)
            {
                if (!_solvers.TryGetValue(key, out DiceSolver solver))
                    return null;

                int at = _recent.IndexOf(key);
                if (at != _recent.Count - 1)
                {
                    _recent.RemoveAt(at);
                    _recent.Add(key);
                }

                // Cached solvers grow when reused, so check the budget on hits too (keeping this one).
                Trim(1);
                return solver;
            }

            /// <summary>Makes room, then builds and caches the solver for a key <see cref="Find"/> did not have.</summary>
            public DiceSolver Add(SolverKey key, Layout layout, Terminal terminal, bool situational, int seed, int samples,
                int exactOutcomeLimit)
            {
                Trim(0);
                var solver = new DiceSolver(SolverKey.Groups(layout), layout, terminal, situational, seed, samples,
                    exactOutcomeLimit);
                _solvers[key] = solver;
                _recent.Add(key);
                return solver;
            }

            /// <summary>The score table of category c in the given situation for the solver's face groups.</summary>
            public ScoreTable Scores(DiceSolver solver, YachtPointEnum c, ScoreSituation situation, SituationalScoreFunction score)
            {
                if (!_scores.TryGetValue(solver.GroupsKey, out Dictionary<(YachtPointEnum, ScoreSituation), ScoreTable> byCategory))
                {
                    byCategory = new Dictionary<(YachtPointEnum, ScoreSituation), ScoreTable>();
                    _scores[solver.GroupsKey] = byCategory;
                }

                if (!byCategory.TryGetValue((c, situation), out ScoreTable table))
                {
                    table = new ScoreTable(solver.StateCount, dice => score(c, dice, situation));
                    byCategory[(c, situation)] = table;
                }

                return table;
            }

            // Drops least recently used solvers, never the `keep` most recent ones.
            void Trim(int keep)
            {
                while (_recent.Count > keep && (_recent.Count >= MaxSolvers || Cells() > CellBudget))
                {
                    SolverKey oldest = _recent[0];
                    _recent.RemoveAt(0);
                    DiceSolver removed = _solvers[oldest];
                    _solvers.Remove(oldest);
                    if (!AnySolverWith(removed.GroupsKey))
                        _scores.Remove(removed.GroupsKey);
                }
            }

            bool AnySolverWith(SolverKey groups)
            {
                foreach (DiceSolver solver in _solvers.Values)
                {
                    if (solver.GroupsKey.Equals(groups))
                        return true;
                }

                return false;
            }

            long Cells()
            {
                long cells = 0;
                foreach (DiceSolver solver in _solvers.Values)
                    cells += solver.Cells;
                foreach (Dictionary<(YachtPointEnum, ScoreSituation), ScoreTable> byCategory in _scores.Values)
                {
                    foreach (ScoreTable table in byCategory.Values)
                        cells += table.Cells;
                }

                return cells;
            }
        }

        /// <summary>
        /// One search target over one face-group layout. A state key packs, per face group, the index of
        /// the multiset of known values in that group: in bit fields when they span at most
        /// <see cref="Memo.PagedLimit"/> keys (fast to decode), else mixed radix. Sampling is always
        /// seeded from the mixed-radix key. Levels count rerolls still to spend.
        /// </summary>
        sealed class DiceSolver
        {
            readonly Group[] _groups;
            // Key = Σ index_g × _strides[g]; bit fields (_strides[g] = 1 << _shifts[g]) when _packed.
            readonly long[] _strides;
            readonly bool _packed;
            readonly int[] _shifts;
            readonly long[] _masks;
            readonly long[] _radixStrides;
            readonly long _stateCount;
            readonly Terminal _terminal;
            // When true the stop value depends on the level, so Final keeps one memo per level.
            readonly bool _situational;
            readonly int _seed;
            readonly int _samples;
            readonly int _exactOutcomeLimit;
            readonly int _diceCount;

            // Reused for every terminal evaluation: score functions are pure, so they do not keep it.
            int[] _dice;
            Memo _final;
            Memo[] _finals = new Memo[0];
            Memo[] _value = new Memo[0];
            Memo[] _best = new Memo[0];
            Memo[] _keep = new Memo[0];

            public DiceSolver(SolverKey groupsKey, Layout layout, Terminal terminal, bool situational, int seed, int samples,
                int exactOutcomeLimit)
            {
                GroupsKey = groupsKey;
                _terminal = terminal;
                _situational = situational;
                _seed = seed;
                _samples = samples;
                _exactOutcomeLimit = exactOutcomeLimit;

                int groupCount = layout.GroupCount;
                _groups = new Group[groupCount];
                _radixStrides = new long[groupCount];
                _shifts = new int[groupCount];
                _masks = new long[groupCount];
                long stride = 1;
                int bits = 0;
                for (int g = 0; g < groupCount; g++)
                {
                    _groups[g] = new Group(layout.Signatures[g], layout.Counts[g], layout.FaceKinds[g], layout.Values[g]);
                    _diceCount += _groups[g].Count;
                    _radixStrides[g] = stride;
                    try
                    {
                        stride = checked(stride * _groups[g].Table.Count);
                    }
                    catch (OverflowException)
                    {
                        throw new NotSupportedException("Too many distinct dice states for the expected value engine.");
                    }

                    int width = BitWidth(_groups[g].Table.Count - 1);
                    _shifts[g] = bits;
                    _masks[g] = (1L << width) - 1;
                    bits += width;
                }

                // Bit fields leave gaps in the key space, so pack only while that space still pages.
                _packed = bits <= Memo.PagedBits;
                if (_packed)
                {
                    _strides = new long[groupCount];
                    for (int g = 0; g < groupCount; g++)
                        _strides[g] = 1L << _shifts[g];
                    _stateCount = 1L << bits;
                }
                else
                {
                    _strides = _radixStrides;
                    _stateCount = stride;
                }
            }

            static int BitWidth(int maxValue)
            {
                int width = 0;
                while (maxValue >> width != 0)
                    width++;
                return width;
            }

            /// <summary>Key of the face groups alone; solvers with equal groups share score tables.</summary>
            public SolverKey GroupsKey { get; }

            /// <summary>Size of the key space (memo size).</summary>
            public long StateCount => _stateCount;

            /// <summary>Memo cells this solver holds.</summary>
            public long Cells
            {
                get
                {
                    long cells = _final?.Cells ?? 0;
                    foreach (Memo[] memos in new[] { _finals, _value, _best, _keep })
                    {
                        foreach (Memo memo in memos)
                            cells += memo?.Cells ?? 0;
                    }

                    return cells;
                }
            }

            /// <summary>Terminal value of a full hand (stop now) with `level` rerolls left.</summary>
            public double Final(int level, long hand)
            {
                Memo memo = FinalMemo(level);
                if (memo.TryGet(hand, out double cached))
                    return cached;

                int[] dice = _dice ??= new int[_diceCount];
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

                double value = _terminal(_situational ? level : 0, hand, dice);
                memo.Set(hand, value);
                return value;
            }

            // Non-situational stop values do not depend on the level: one memo serves them all.
            Memo FinalMemo(int level) => _situational ? MemoAt(ref _finals, level) : _final ??= new Memo(_stateCount);

            /// <summary>Value of a full hand with `level` rerolls left: stop, or the best strict keep of at most <see cref="HoldRules.MaxHeldDice"/> dice.</summary>
            public double Value(int level, long hand)
            {
                if (level == 0)
                    return Final(0, hand);

                Memo memo = MemoAt(ref _value, level);
                if (memo.TryGet(hand, out double cached))
                    return cached;

                double value = Math.Max(Final(level, hand), BestSub(level, hand));
                memo.Set(hand, value);
                return value;
            }

            /// <summary>Expected value after rolling the unknown dice of `partial`, with `level` − 1 rerolls left afterwards.</summary>
            public double KeepValue(int level, long partial)
            {
                if (!HasUnknown(partial))
                    return Value(level - 1, partial);
                return OpenKeepValue(level, partial);
            }

            public long AddDie(long key, int g, int value)
            {
                return AddValue(key, g, Array.BinarySearch(_groups[g].Values, value));
            }

            // KeepValue of a partial that still has unknown dice.
            double OpenKeepValue(int level, long partial)
            {
                Memo memo = MemoAt(ref _keep, level);
                if (memo.TryGet(partial, out double cached))
                    return cached;

                double value = OutcomeCount(partial) <= _exactOutcomeLimit
                    ? ExactKeepValue(level, partial, memo)
                    : SampledKeepValue(level, partial);
                memo.Set(partial, value);
                return value;
            }

            // Best KeepValue over this partial (if it still has unknown dice) and every sub-multiset of it, counting
            // only keeps of at most HoldRules.MaxHeldDice dice (bigger partials are passed through to their subsets).
            double BestSub(int level, long partial)
            {
                Memo memo = MemoAt(ref _best, level);
                if (memo.TryGet(partial, out double cached))
                    return cached;
                return NewBestSub(level, partial, HasUnknown(partial), memo);
            }

            // BestSub of a partial missing from the memo. Every strict sub-multiset has an unknown die.
            double NewBestSub(int level, long partial, bool hasUnknown, Memo memo)
            {
                double best = hasUnknown && Known(partial) <= HoldRules.MaxHeldDice
                    ? OpenKeepValue(level, partial)
                    : double.NegativeInfinity;
                for (int g = 0; g < _groups.Length; g++)
                {
                    Group group = _groups[g];
                    int index = IndexOf(partial, g);
                    int row = index * group.K;
                    long stride = _strides[g];
                    // Values present in this group, ascending: exactly the ones that can be removed.
                    int[] present = group.Table.Present[index];
                    for (int p = 0; p < present.Length; p++)
                    {
                        int smaller = group.Table.Remove[row + present[p]];
                        long sub = partial + (smaller - index) * stride;
                        if (!memo.TryGet(sub, out double value))
                            value = NewBestSub(level, sub, true, memo);
                        best = Math.Max(best, value);
                    }
                }

                memo.Set(partial, best);
                return best;
            }

            // Roll one unknown die of the first open group; its children hold fewer outcomes, so stay exact.
            // `memo` is the KeepValue memo of this level.
            double ExactKeepValue(int level, long partial, Memo memo)
            {
                int first = -1;
                int unknown = 0;
                for (int g = 0; g < _groups.Length; g++)
                {
                    int u = Unknown(partial, g);
                    if (u > 0 && first < 0)
                        first = g;
                    unknown += u;
                }

                if (first < 0)
                    return Value(level - 1, partial);

                Group group = _groups[first];
                int index = IndexOf(partial, first);
                int row = index * group.K;
                long stride = _strides[first];
                // Children are full hands when one die is left to roll: look them up in the memo of
                // Value(level − 1) (Final's memo at level 1) before computing.
                Memo full = unknown > 1 ? null : level == 1 ? FinalMemo(0) : MemoAt(ref _value, level - 1);
                double sum = 0;
                for (int v = 0; v < group.K; v++)
                {
                    double weight = group.Weights[v];
                    if (weight <= 0)
                        continue;

                    long child = partial + (group.Table.Add[row + v] - index) * stride;
                    double value;
                    if (full != null)
                    {
                        if (!full.TryGet(child, out value))
                            value = Value(level - 1, child);
                    }
                    else if (!memo.TryGet(child, out value))
                    {
                        value = ExactKeepValue(level, child, memo);
                        memo.Set(child, value);
                    }

                    sum += weight * value;
                }

                return sum;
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

            // Dice with a known value in this key (the held dice, for a keep).
            int Known(long key)
            {
                int known = 0;
                for (int g = 0; g < _groups.Length; g++)
                    known += _groups[g].Table.Size[IndexOf(key, g)];
                return known;
            }

            int IndexOf(long key, int g) =>
                _packed ? (int)((key >> _shifts[g]) & _masks[g]) : (int)(key / _strides[g] % _groups[g].Table.Count);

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
                return Mix64(seed ^ unchecked((ulong)RadixKey(key)));
            }

            long RadixKey(long key)
            {
                if (!_packed)
                    return key;

                long radix = 0;
                for (int g = 0; g < _groups.Length; g++)
                    radix += IndexOf(key, g) * _radixStrides[g];
                return radix;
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
        }

        /// <summary>
        /// Values by state key, allocated in pages on first write (NaN = not computed yet), or a
        /// dictionary when the state space is too large to page.
        /// </summary>
        sealed class Memo
        {
            public const int PagedBits = 24;
            public const long PagedLimit = 1L << PagedBits;
            const int PageBits = 9;
            const int PageSize = 1 << PageBits;
            const long PageMask = PageSize - 1;
            // Rough 8-byte words per dictionary entry (key, value, hash and link, bucket).
            const int SparseEntryCells = 4;

            readonly double[][] _pages;
            readonly Dictionary<long, double> _sparse;

            public Memo(long size)
            {
                if (size <= PagedLimit)
                {
                    _pages = new double[(size + PageSize - 1) >> PageBits][];
                    // The page directory costs one reference (8 bytes) per page.
                    Cells = _pages.Length;
                }
                else
                {
                    _sparse = new Dictionary<long, double>();
                }
            }

            /// <summary>Memory held, in 8-byte cells (pages, page directory, dictionary entries).</summary>
            public long Cells { get; private set; }

            public bool TryGet(long key, out double value)
            {
                if (_pages == null)
                    return _sparse.TryGetValue(key, out value);

                double[] page = _pages[key >> PageBits];
                if (page == null)
                {
                    value = double.NaN;
                    return false;
                }

                value = page[key & PageMask];
                return !double.IsNaN(value);
            }

            public void Set(long key, double value)
            {
                if (_pages == null)
                {
                    _sparse[key] = value;
                    Cells = (long)_sparse.Count * SparseEntryCells;
                    return;
                }

                double[] page = _pages[key >> PageBits];
                if (page == null)
                {
                    page = new double[PageSize];
                    Array.Fill(page, double.NaN);
                    _pages[key >> PageBits] = page;
                    Cells += PageSize;
                }

                page[key & PageMask] = value;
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

            public Group(int[] sortedFaces, int count, int faceKinds, int[] values)
            {
                Count = count;
                Values = values;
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
            /// <summary>Per multiset, the values it holds at least once, ascending.</summary>
            public readonly int[][] Present;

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

                Present = new int[Count][];
                var present = new List<int>(k);
                for (int i = 0; i < Count; i++)
                {
                    present.Clear();
                    for (int v = 0; v < k; v++)
                    {
                        if (Counts[i * k + v] > 0)
                            present.Add(v);
                    }

                    Present[i] = present.ToArray();
                }
            }
        }
    }
}
