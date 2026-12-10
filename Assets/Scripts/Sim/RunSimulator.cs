using System;
using System.Collections.Generic;
using DieDiceDie.Decision;
using DieDiceDie.Growth;
using DieDiceDie.PlayLoop;
using DieDiceDie.Rolls.Adjust;
using DieDiceDie.Shop.Offers;
using DieDiceDie.Stickers;
using GameLogic.Enum;

namespace DieDiceDie.Sim
{
    public sealed class RunSetup
    {
        public RollConditionSetup Roll;
        public OfferTuning Offers;
        public DdaTuning Dda;
        public StrategyTuning Strategy;
        public ShopPricing Pricing;
        public SimBand[] Bands;
        /// <summary>The player bot, used when <see cref="BotFactory"/> is null.</summary>
        public IPlayerBot Bot;
        /// <summary>
        /// Optional: builds the run's bot from its own stream derived from <see cref="Seed"/> (use for
        /// <see cref="RandomBot"/>, so the same seed gives the same run).
        /// </summary>
        public Func<Random, IPlayerBot> BotFactory;
        public IShopPolicy Policy;
        public int Seed;
    }

    public sealed class RunRecord
    {
        public bool Cleared;
        /// <summary>The duel number the run ended at (5 when cleared).</summary>
        public int ReachedDuel;
        /// <summary>Every duel played, tie rematches included, in order.</summary>
        public List<DuelRecord> Duels = new List<DuelRecord>();
        public List<ShopEvent> ShopEvents = new List<ShopEvent>();
        /// <summary>Credits left at the end of each shop visit (index 0 = visit 1).</summary>
        public List<int> CreditsLeftPerVisit = new List<int>();
        /// <summary>Strategy weight of every category at the end of each shop visit (= the start of the next).</summary>
        public List<Dictionary<YachtPointEnum, double>> WeightsPerVisit = new List<Dictionary<YachtPointEnum, double>>();
    }

    /// <summary>
    /// Headless run: up to <see cref="RunProgress.DefaultDuelCount"/> duels with shop visits between them. What comes
    /// after each duel is decided by the game's own <see cref="PlayLoopFlow"/> (won → shop → next duel, tied → rematch
    /// against the same band, lost or cleared → run result); dialogue beats and run-end effects are ignored. A win pays
    /// the duel's total scaled by the CreditGain stickers, as the game does. Same setup and seed → same record.
    /// </summary>
    public static class RunSimulator
    {
        public static RunRecord Run(RunSetup s)
        {
            Validate(s);

            // Streams in the game's order (GameManager: profile, opponent rolls, player rolls, shop); new ones after.
            var root = new Random(s.Seed);
            var profile = new Random(root.Next());
            var nullRolls = new Random(root.Next());
            var playerRolls = new Random(root.Next());
            var shopRandom = new Random(root.Next());
            var policyRandom = new Random(root.Next());
            var botRandom = new Random(root.Next());

            IPlayerBot bot = s.BotFactory != null ? s.BotFactory(botRandom) : s.Bot;
            if (bot == null)
                throw new InvalidOperationException("The bot factory returned no bot.");

            int creditPercentPerSticker = new StickerTuning().creditGainPercent;
            var progress = new RunProgress();
            var growth = new RunGrowthState();
            var shop = new SimShop(s.Offers, s.Strategy, s.Pricing, shopRandom);
            PlayerLoadout loadout = PlayerLoadout.Start();
            var record = new RunRecord { ShopEvents = shop.Events };

            SimBand band = SimBands.Pick(s.Bands, progress.CurrentDuel, profile);
            while (true)
            {
                int duel = progress.CurrentDuel;
                DuelRecord d = DuelSimulator.Play(new DuelSetup
                {
                    Player = loadout,
                    Band = band,
                    Condition = s.Roll,
                    Dda = s.Dda,
                    Bot = bot,
                    Duel = duel,
                    PlayerRolls = playerRolls,
                    NullRolls = nullRolls,
                    Profile = profile,
                });
                d.Attempt = progress.Attempt;
                record.Duels.Add(d);
                record.ReachedDuel = duel;

                LoopEvent finished;
                if (d.Outcome > 0)
                {
                    int percent = creditPercentPerSticker * CountStickers(loadout, StickerEffect.CreditGain);
                    growth.AwardCredits(StickerEffects.ScaleCredits(d.PlayerTotal, percent));
                    progress.RecordWin();
                    finished = progress.IsCleared ? LoopEvent.DuelWonRunCleared : LoopEvent.DuelWon;
                }
                else
                {
                    finished = d.Outcome == 0 ? LoopEvent.DuelTied : LoopEvent.DuelLost;
                }

                LoopDestination next = PlayLoopFlow.Next(finished, 0).Next;
                if (next == LoopDestination.Shop)
                {
                    VisitShop(s.Policy, shop, loadout, growth, policyRandom, record);
                    next = PlayLoopFlow.Next(LoopEvent.ShopFinished, 0).Next;
                }

                switch (next)
                {
                    case LoopDestination.Duel:
                        band = SimBands.Pick(s.Bands, progress.CurrentDuel, profile);
                        break;
                    case LoopDestination.Rematch:
                        progress.RecordTie(); // same band, as GameManager.StartRematch
                        break;
                    case LoopDestination.RunResult:
                        record.Cleared = progress.IsCleared;
                        return record;
                    default:
                        throw new InvalidOperationException($"The play loop went to {next}, which the simulator does not have.");
                }
            }
        }

        /// <summary>One shop visit: open, let the policy shop, spend what it spent, close, record credits left and W.</summary>
        internal static void VisitShop(IShopPolicy policy, SimShop shop, PlayerLoadout loadout, RunGrowthState growth,
            Random policyRandom, RunRecord record)
        {
            shop.BeginVisit(loadout);
            int credits = growth.Credits;
            policy.Visit(shop, loadout, ref credits, policyRandom);
            if (credits < 0 || credits > growth.Credits)
                throw new InvalidOperationException($"The shop policy left {credits} credits from {growth.Credits}.");
            growth.TrySpendCredits(growth.Credits - credits);
            shop.EndVisit();

            record.CreditsLeftPerVisit.Add(growth.Credits);
            var weights = new Dictionary<YachtPointEnum, double>(SimShop.AllCategories.Count);
            foreach (YachtPointEnum c in SimShop.AllCategories)
                weights[c] = shop.Weights.Get(c);
            record.WeightsPerVisit.Add(weights);
        }

        static int CountStickers(PlayerLoadout l, StickerEffect effect)
        {
            int n = 0;
            foreach (StickerId id in l.Stickers)
            {
                if (id.Effect == effect)
                    n++;
            }

            return n;
        }

        static void Validate(RunSetup s)
        {
            if (s == null)
                throw new ArgumentNullException(nameof(s));
            if (s.Roll?.Resolver == null || s.Offers == null || s.Dda == null || s.Pricing == null || s.Bands == null
                || s.Policy == null || (s.Bot == null && s.BotFactory == null))
                throw new ArgumentException("Roll (with Resolver), Offers, Dda, Pricing, Bands, Policy and a bot are required.", nameof(s));
        }
    }
}
