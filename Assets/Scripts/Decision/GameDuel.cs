using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DieDiceDie.Rolls;
using DieDiceDie.Rolls.Adjust;
using DieDiceDie.Score;
using GameLogic.Enum;

namespace DieDiceDie.Decision
{
    /// <summary>
    /// The duel decisions GameManager makes, outside the MonoBehaviour (spec §5.0): the roll condition, the DDA reading
    /// of the current turn, the player's roll requests and Null's planned turn. Take one reading when the player's turn
    /// starts (<see cref="BeginPlayerTurn"/>) and keep it through Null's turn (spec §5.3.1, <see cref="TurnStartReading"/>).
    /// <c>SimGameParityTests</c> plays these calls in GameManager's order against <c>DuelSimulator</c>.
    /// </summary>
    public sealed class GameDuel
    {
        readonly RollConditionSetup _condition;

        public GameDuel(RollConditionSetup condition, DdaTuning dda)
        {
            _condition = condition ?? throw new ArgumentNullException(nameof(condition));
            if (condition.Resolver == null)
                throw new ArgumentException("The roll condition needs a resolver.", nameof(condition));
            Dda = dda ?? throw new ArgumentNullException(nameof(dda));
        }

        /// <summary>The roll condition name (the log's condition column).</summary>
        public string Condition => _condition.Resolver.Condition;

        public RollResolver Resolver => _condition.Resolver;

        public DdaTuning Dda { get; }

        /// <summary>The near-miss module of the condition, or null when it is off.</summary>
        public NearMissAdjuster NearMiss => _condition.NearMiss;

        /// <summary>The reading of the current turn (both totals when the player's turn started).</summary>
        public TurnStartReading Start { get; private set; }

        /// <summary>Call when the player's turn <paramref name="turn"/> starts, before either side plays it.</summary>
        public void BeginPlayerTurn(int duel, int turn, int playerTotal, int nullTotal)
            => Start = TurnStartReading.Take(duel, turn, playerTotal, nullTotal, Dda);

        /// <param name="rollsLeft">Rolls left this turn including this one.</param>
        public RollResolution ResolvePlayerRoll(IReadOnlyList<int[]> rollingFaces, IReadOnlyList<int> fixedValues,
            int rollsLeft, RollIntent intent, Random random)
        {
            var request = new RollRequest(RollActor.Player, rollingFaces, fixedValues, Start.StateFor(rollsLeft), intent);
            return _condition.Resolver.Resolve(request, random);
        }

        /// <summary>Null's keep tolerance this turn (<see cref="NullTurnPlanner.Tolerance"/> with the condition's behaviour knob).</summary>
        public double NullTolerance(double bandEpsilon)
            => NullTurnPlanner.Tolerance(Start.Dda, bandEpsilon, Dda, _condition.NullBehavior);

        /// <summary>Plans Null's whole turn on this turn's reading; every logical roll is added to <paramref name="rolls"/>.</summary>
        public NullTurnResult PlanNullTurn(IReadOnlyList<int[]> faces, IReadOnlyList<YachtPointEnum> categories,
            ScorecardState sheet, int rerolls, double bandEpsilon, ExpectedValueEngine engine, Random random,
            List<RollResolution> rolls)
            => NullTurnPlanner.Plan(NullInput(faces, categories, sheet, rerolls, bandEpsilon), engine,
                _condition.Resolver, random, rolls);

        /// <summary>
        /// <see cref="PlanNullTurn"/> on a worker thread, for GameManager (a Veteran turn takes a visible fraction of a
        /// second). The reading, tolerance, faces, categories and sheet are copied on the calling thread, so later
        /// changes to them (a new turn reading, a reset scorecard) cannot reach the plan. The same calls run in the same
        /// order as the synchronous path, so the result is identical. While the task runs the caller must not use
        /// <paramref name="engine"/>, <paramref name="random"/>, <see cref="Resolver"/> or <paramref name="rolls"/>
        /// (none of them is thread-safe); nothing in the planner touches the Unity API.
        /// </summary>
        public Task<NullTurnResult> PlanNullTurnAsync(IReadOnlyList<int[]> faces, IReadOnlyList<YachtPointEnum> categories,
            ScorecardState sheet, int rerolls, double bandEpsilon, ExpectedValueEngine engine, Random random,
            List<RollResolution> rolls)
        {
            if (faces == null) throw new ArgumentNullException(nameof(faces));
            if (categories == null) throw new ArgumentNullException(nameof(categories));
            if (sheet == null) throw new ArgumentNullException(nameof(sheet));
            NullTurnInput input = NullInput(faces.Select(f => (int[])f.Clone()).ToArray(), categories.ToArray(),
                sheet.Copy(), rerolls, bandEpsilon);
            RollResolver resolver = _condition.Resolver;
            return Task.Run(() => NullTurnPlanner.Plan(input, engine, resolver, random, rolls));
        }

        NullTurnInput NullInput(IReadOnlyList<int[]> faces, IReadOnlyList<YachtPointEnum> categories,
            ScorecardState sheet, int rerolls, double bandEpsilon) => new NullTurnInput
        {
            Faces = faces,
            Categories = categories,
            Sheet = sheet,
            RerollLimit = rerolls,
            State = Start.StateFor(rerolls + 1),
            Tolerance = NullTolerance(bandEpsilon),
        };

        /// <summary>The categories of the unrecorded slots, in slot order (duplicates kept).</summary>
        public static List<YachtPointEnum> OpenCategories(IReadOnlyList<YachtPointEnum> categories, ScorecardState sheet)
        {
            if (categories == null)
                throw new ArgumentNullException(nameof(categories));
            if (sheet == null)
                throw new ArgumentNullException(nameof(sheet));

            var open = new List<YachtPointEnum>(categories.Count);
            for (int slot = 0; slot < categories.Count && slot < sheet.SlotCount; slot++)
            {
                if (!sheet.GetScore(slot).HasValue)
                    open.Add(categories[slot]);
            }

            return open;
        }
    }
}
