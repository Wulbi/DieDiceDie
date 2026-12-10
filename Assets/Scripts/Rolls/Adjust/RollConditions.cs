using System;
using System.Collections.Generic;
using DieDiceDie.Decision;

namespace DieDiceDie.Rolls.Adjust
{
    /// <summary>One named experiment condition: the roll resolver plus whether Null's behavior is adjusted.</summary>
    public sealed class RollConditionSetup
    {
        public string Name;
        public RollResolver Resolver;
        public bool NullBehavior;
        /// <summary>The near-miss adjuster in <see cref="Resolver"/>'s chain, or null; the simulator reads its counts.</summary>
        public NearMissAdjuster NearMiss;
    }

    public static class RollConditions
    {
        public static readonly string[] Names =
            { "none", "nearmiss", "dda-null-behavior", "dda-null-prob", "dda-null", "dda-player", "dda", "all" };

        public static RollConditionSetup Create(string name, DdaTuning t)
        {
            bool tilt = false, player = false, nearMiss = false, behavior = false;
            switch (name)
            {
                case "none": break;
                case "nearmiss": nearMiss = true; break;
                case "dda-null-behavior": behavior = true; break;
                case "dda-null-prob": tilt = true; break;
                case "dda-null": tilt = true; behavior = true; break;
                case "dda-player": player = true; break;
                case "dda": tilt = true; player = true; behavior = true; break;
                case "all": tilt = true; player = true; nearMiss = true; behavior = true; break;
                default: throw new ArgumentException($"Unknown roll condition '{name}'.", nameof(name));
            }

            // Each adjuster gates on the actor, so one list serves both sides; player help runs before near-miss.
            var adjusters = new List<IRollAdjuster>();
            if (tilt) adjusters.Add(new NullTiltAdjuster(t));
            if (player) adjusters.Add(new PlayerHelpAdjuster(t));
            NearMissAdjuster nearMissAdjuster = nearMiss ? new NearMissAdjuster(t) : null;
            if (nearMissAdjuster != null) adjusters.Add(nearMissAdjuster);

            return new RollConditionSetup
            {
                Name = name,
                Resolver = new RollResolver(name, adjusters),
                NullBehavior = behavior,
                NearMiss = nearMissAdjuster,
            };
        }
    }
}
