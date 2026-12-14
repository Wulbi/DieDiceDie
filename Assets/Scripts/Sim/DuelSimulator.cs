using System;
using System.Collections.Generic;
using DieDiceDie.Decision;
using DieDiceDie.Dice;
using DieDiceDie.Rolls;
using DieDiceDie.Rolls.Adjust;
using DieDiceDie.Score;
using DieDiceDie.Stickers;
using GameLogic.Enum;

namespace DieDiceDie.Sim
{
    public sealed class DuelSetup
    {
        public PlayerLoadout Player;
        public SimBand Band;
        public RollConditionSetup Condition;
        public DdaTuning Dda;
        public IPlayerBot Bot;
        public int Duel;
        /// <summary>
        /// Separate streams, as in the game. Profile is the band-pick stream (the caller picks
        /// <see cref="Band"/> with it via <see cref="SimBands.Pick"/>); the duel itself does not draw from it.
        /// </summary>
        public Random PlayerRolls, NullRolls, Profile;
        /// <summary>Test seam: sticker totals to use instead of looking up <see cref="PlayerLoadout.Stickers"/>.</summary>
        internal StickerTotals PlayerStickersOverride;
    }

    public sealed class DuelRecord
    {
        /// <summary>The duel number played (<see cref="DuelSetup.Duel"/>).</summary>
        public int Duel;
        /// <summary>Name of Null's band.</summary>
        public string Band;
        /// <summary>1 = first try of this duel number, +1 per tie rematch. Set by <see cref="RunSimulator"/> (1 for a lone duel).</summary>
        public int Attempt = 1;
        public int PlayerTotal, NullTotal;
        /// <summary>1 player wins, 0 tie, -1 player loses.</summary>
        public int Outcome;
        /// <summary>Every logical roll in play order (player turn t, then Null turn t).</summary>
        public List<RollResolution> Rolls = new List<RollResolution>();
        public int NullDecisions, NullSubOptimal;
        public double NullEvLoss;
        /// <summary>
        /// DDA reading used by each Null turn, signed: S × direction (negative = player behind). It is the turn-start
        /// reading (<see cref="TurnStartReading"/>, both sides have finished t − 1 turns), the same one the player's
        /// rolls of that turn use.
        /// </summary>
        public List<double> DdaStrengths = new List<double>();
        /// <summary>Near-miss Adjust calls (one per die) that applied / were refused as unsafe (no-op).</summary>
        public int NearMissApplied, NearMissNoOp;
        public ScorecardState PlayerSheet, NullSheet;
    }

    /// <summary>
    /// Headless duel (spec §11-2: the turn order lives here; Part D ties it to the game with a parity test).
    /// Uses the game's score rules, Null AI (<see cref="NullTurnPlanner"/>) and roll decision point
    /// (<see cref="RollResolver"/>). Same setup and same seeds give the same record.
    /// </summary>
    public static class DuelSimulator
    {
        public static DuelRecord Play(DuelSetup s)
        {
            Validate(s);
            PlayerLoadout player = s.Player;
            SimBand band = s.Band;

            // Built here, before any scoring: score functions never look stickers up themselves (sims run in parallel).
            StickerTotals stickers = s.PlayerStickersOverride ?? StickerTotals.Of(player.Stickers);
            var modifiers = new List<ICategoryScoreModifier>();
            stickers.CopyModifiersTo(modifiers);
            // As GameManager.PlayerEngine: the player's card is fixed for the duel, so the copied scorecard stays right.
            SituationalScoreFunction playerScore =
                ScoreFunctions.Situational(new YachtScoreEvaluator(() => modifiers), player.Categories);
            var playerEngine = new ExpectedValueEngine(playerScore, stickers.UsesSituation);
            ScoreFunction diceScore = ScoreFunctions.Plain();
            var nullEngine = new ExpectedValueEngine(diceScore);

            var nullFaces = new List<int[]>(band.Dice.Length);
            foreach (var kind in band.Dice)
                nullFaces.Add(PlayerLoadout.FacesOf(kind));

            int turns = player.Categories.Count;
            var record = new DuelRecord
            {
                Duel = s.Duel,
                Band = band.Name,
                PlayerSheet = new ScorecardState(turns),
                NullSheet = new ScorecardState(turns),
            };
            // Same subtotal bonus as the game: each card's own slots set its threshold, and totals include it once earned.
            record.PlayerSheet.SetBonus(SubtotalBonusRules.Threshold(player.Categories), SubtotalBonusRules.BonusValue());
            record.PlayerSheet.SetTotalMultiplier(stickers.TotalMultiplierFor(player.Categories));
            record.NullSheet.SetBonus(SubtotalBonusRules.Threshold(band.Categories), SubtotalBonusRules.BonusValue());

            NearMissAdjuster nearMiss = s.Condition.NearMiss;
            nearMiss?.ResetCounts();

            for (int turn = 1; turn <= turns; turn++)
            {
                // Spec 5.3.1: one reading per turn, taken before either side plays it, so both compare at equal progress.
                TurnStartReading start = TurnStartReading.Take(s.Duel, turn, record.PlayerSheet.Total,
                    record.NullSheet.Total, s.Dda);
                PlayPlayerTurn(s, start, playerScore, diceScore, playerEngine, record);
                PlayNullTurn(s, start, nullFaces, nullEngine, record);
            }

            record.PlayerTotal = record.PlayerSheet.Total;
            record.NullTotal = record.NullSheet.Total;
            record.Outcome = Math.Sign(record.PlayerTotal - record.NullTotal);
            if (nearMiss != null)
            {
                record.NearMissApplied = nearMiss.AppliedCount;
                record.NearMissNoOp = nearMiss.RefusedCount;
            }

            return record;
        }

        static void PlayPlayerTurn(DuelSetup s, TurnStartReading start, SituationalScoreFunction score,
            ScoreFunction diceScore, ExpectedValueEngine engine, DuelRecord record)
        {
            PlayerLoadout player = s.Player;
            IReadOnlyList<int[]> faces = player.DiceFaces;
            ScorecardState sheet = record.PlayerSheet;

            var open = new List<YachtPointEnum>();
            for (int slot = 0; slot < sheet.SlotCount; slot++)
            {
                if (!sheet.GetScore(slot).HasValue)
                    open.Add(player.Categories[slot]);
            }

            var intent = new RollIntent(open, engine);
            var values = new int[faces.Count];
            var all = new List<int>(faces.Count);
            for (int i = 0; i < faces.Count; i++)
                all.Add(i);

            int rerollLimit = player.RerollLimit;
            // RerollsRemaining = rolls left this turn including this one (the game's and the planner's scale).
            RollPlayer(s, start, faces, all, values, rerollLimit + 1, intent, record);
            // Rerolls still unspent when the dice are recorded (the game's RerollsRemaining after its last roll).
            int unspent = 0;
            for (int used = 0; used < rerollLimit; used++)
            {
                int rerollsLeft = rerollLimit - used;
                bool[] keep = s.Bot.ChooseKeep(faces, values, rerollsLeft, open, engine);
                if (keep == null || keep.Length != faces.Count)
                    throw new InvalidOperationException("The bot must return one keep flag per die.");

                var rolling = new List<int>(faces.Count);
                for (int i = 0; i < keep.Length; i++)
                {
                    if (!keep[i])
                        rolling.Add(i);
                }

                if (!HoldRules.IsAllowedKeep(keep.Length - rolling.Count, keep.Length))
                    throw new InvalidOperationException(
                        $"The bot held {keep.Length - rolling.Count} dice; at most {HoldRules.MaxHeldDice} may be held for a reroll.");
                if (rolling.Count == 0)
                {
                    unspent = rerollsLeft;
                    break;
                }

                RollPlayer(s, start, faces, rolling, values, rerollsLeft, intent, record);
            }

            int chosen = s.Bot.ChooseSlot(player.Categories, sheet, values, unspent, engine);
            if (chosen < 0 || chosen >= sheet.SlotCount || sheet.GetScore(chosen).HasValue)
                throw new InvalidOperationException($"The bot chose slot {chosen}, which is not an open slot.");
            // Scored as the game records it: rerolls left and whether this is the last empty slot. Stickers change
            // the score but never the dice score the bonus is judged on.
            var situation = new ScoreSituation(unspent, sheet.IsLastEmptySlot(chosen));
            sheet.TryRecord(chosen, score(player.Categories[chosen], values, situation),
                diceScore(player.Categories[chosen], values));
        }

        static void RollPlayer(DuelSetup s, TurnStartReading start, IReadOnlyList<int[]> faces, List<int> rolling,
            int[] values, int rollsLeft, RollIntent intent, DuelRecord record)
        {
            var rollingFaceValues = new List<int[]>(rolling.Count);
            foreach (int i in rolling)
                rollingFaceValues.Add(faces[i]);

            var fixedValues = new List<int>(faces.Count - rolling.Count);
            for (int i = 0, r = 0; i < faces.Count; i++)
            {
                if (r < rolling.Count && rolling[r] == i)
                    r++;
                else
                    fixedValues.Add(values[i]);
            }

            var request = new RollRequest(RollActor.Player, rollingFaceValues, fixedValues, start.StateFor(rollsLeft), intent);
            RollResolution resolution = s.Condition.Resolver.Resolve(request, s.PlayerRolls);
            record.Rolls.Add(resolution);

            for (int r = 0; r < rolling.Count; r++)
                values[rolling[r]] = faces[rolling[r]][resolution.FaceIndices[r]];
        }

        static void PlayNullTurn(DuelSetup s, TurnStartReading start, List<int[]> faces, ExpectedValueEngine engine,
            DuelRecord record)
        {
            record.DdaStrengths.Add(start.SignedStrength);

            var input = new NullTurnInput
            {
                Faces = faces,
                Categories = s.Band.Categories,
                Sheet = record.NullSheet,
                RerollLimit = s.Band.Rerolls,
                State = start.StateFor(s.Band.Rerolls + 1),
                Tolerance = NullTurnPlanner.Tolerance(start.Dda, s.Band.Epsilon, s.Dda, s.Condition.NullBehavior),
            };

            NullTurnResult result = NullTurnPlanner.Plan(input, engine, s.Condition.Resolver, s.NullRolls, record.Rolls);
            record.NullSheet.TryRecord(result.Slot, result.Score);
            record.NullDecisions += result.Decisions;
            record.NullSubOptimal += result.SubOptimalDecisions;
            record.NullEvLoss += result.EvLoss;
        }

        static void Validate(DuelSetup s)
        {
            if (s == null)
                throw new ArgumentNullException(nameof(s));
            if (s.Player == null || s.Band == null || s.Condition?.Resolver == null || s.Dda == null || s.Bot == null
                || s.PlayerRolls == null || s.NullRolls == null)
                throw new ArgumentException("Player, Band, Condition (with Resolver), Dda, Bot, PlayerRolls and NullRolls are required.", nameof(s));
            if (s.Player.DiceFaces == null || s.Player.DiceFaces.Count == 0 || s.Player.Categories == null
                || s.Player.Categories.Count == 0 || s.Player.Stickers == null)
                throw new ArgumentException("The player needs dice, score slots and a sticker list.", nameof(s));
            if (s.Band.Dice == null || s.Band.Dice.Length == 0 || s.Band.Categories == null)
                throw new ArgumentException("The band needs dice and categories.", nameof(s));
            if (s.Band.Categories.Length != s.Player.Categories.Count)
                throw new ArgumentException("Null needs one score slot per player slot (one turn each).", nameof(s));
            if (s.Band.Rerolls < 0 || s.Player.BaseRerolls < 0)
                throw new ArgumentException("Rerolls must not be negative.", nameof(s));
        }
    }
}
