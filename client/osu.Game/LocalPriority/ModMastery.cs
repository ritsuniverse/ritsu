// Copyright (c) 2026 Ritsu contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Game.Scoring;

namespace osu.Game.LocalPriority
{
    /// <summary>
    /// Mod mastery: plays graded A or better, counted per mod or combination. The count gives a badge tier from 0 to 7.
    /// </summary>
    /// <remarks>
    /// Rules (proposal validated in the mod badge mockups):
    /// <list type="bullet">
    /// <item>Relax and Autopilot "contain" their mod: every play with RX counts for RX only, whatever else is on (like their separate boards).</item>
    /// <item>Difficulty mods (EZ, HR, DT, HT, HD, FL) count as the exact combination: DT HD is not DT. Nightcore counts as DT, Daycore as HT.</item>
    /// <item>A play without difficulty mods counts for No Mod.</item>
    /// <item>No Fail, Sudden Death, Perfect, Spun Out and Ritsu's own mods count for their badge as well, whatever else is on. Perfect replaces Sudden Death.</item>
    /// </list>
    /// </remarks>
    public static class ModMastery
    {
        /// <summary>Plays graded A or better needed for each tier: tier i from STEPS[i] on.</summary>
        public static readonly IReadOnlyList<int> STEPS = new[] { 0, 10, 25, 50, 100, 250, 500, 1000 };

        public const int MAX_TIER = 7;

        /// <summary>The badges, grouped as on the profile.</summary>
        public static readonly IReadOnlyList<(string Group, IReadOnlyList<string> Keys)> GROUPS = new (string, IReadOnlyList<string>)[]
        {
            (@"Difficulty", new[] { @"NM", @"EZ", @"HR", @"DT", @"HT", @"HD", @"FL" }),
            (@"Combinations", new[] { @"DTHD", @"DTHR", @"HRHD", @"DTHDHR", @"HDFL", @"HTHD", @"EZHD" }),
            (@"Safety", new[] { @"NF", @"SD", @"PF" }),
            (@"Variants", new[] { @"RX", @"AP", @"SO" }),
            (@"Ritsu mods", new[] { @"CG", @"DCY", @"DFK", @"HST", @"MC", @"NL", @"HFR", @"RSL", @"SA", @"SOT" }),
        };

        public static readonly IReadOnlyList<string> ALL_KEYS = GROUPS.SelectMany(g => g.Keys).ToArray();

        /// <summary>Difficulty mods in the order their combination keys are written.</summary>
        private static readonly string[] difficulty_order = { @"DT", @"HT", @"EZ", @"HR", @"HD", @"FL" };

        private static readonly Dictionary<string, string> combination_keys = new Dictionary<string, string>
        {
            [@"DT HD"] = @"DTHD",
            [@"DT HR"] = @"DTHR",
            [@"HR HD"] = @"HRHD",
            [@"DT HR HD"] = @"DTHDHR",
            [@"HD FL"] = @"HDFL",
            [@"HT HD"] = @"HTHD",
            [@"EZ HD"] = @"EZHD",
        };

        private static readonly string[] contained = { @"NF", @"SO", @"CG", @"DCY", @"DFK", @"HST", @"MC", @"NL", @"HFR", @"RSL", @"SA", @"SOT" };

        public static int TierFor(int count)
        {
            int tier = 0;

            for (int i = 0; i < STEPS.Count; i++)
            {
                if (count >= STEPS[i])
                    tier = i;
            }

            return tier;
        }

        /// <summary>Whether a play with this rank counts towards mastery (A or better, passed).</summary>
        public static bool Counts(ScoreRank rank) => rank >= ScoreRank.A;

        /// <summary>The badges a play with these mods counts for.</summary>
        public static IReadOnlyList<string> KeysFor(IEnumerable<string> acronyms)
        {
            var mods = acronyms.Select(a => a.ToUpperInvariant() switch
            {
                @"NC" => @"DT",
                @"DC" => @"HT",
                _ => a.ToUpperInvariant(),
            }).ToHashSet();

            var keys = new List<string>();

            if (mods.Contains(@"RX"))
                keys.Add(@"RX");

            if (mods.Contains(@"AP"))
                keys.Add(@"AP");

            if (keys.Count > 0)
                return keys;

            string combination = string.Join(' ', difficulty_order.Where(mods.Contains));

            if (combination.Length == 0)
                keys.Add(@"NM");
            else if (!combination.Contains(' '))
                keys.Add(combination);
            else if (combination_keys.TryGetValue(combination, out string? key))
                keys.Add(key);

            keys.AddRange(contained.Where(mods.Contains));

            if (mods.Contains(@"PF"))
                keys.Add(@"PF");
            else if (mods.Contains(@"SD"))
                keys.Add(@"SD");

            return keys;
        }

        /// <summary>Counts every play (each saved score) graded A or better.</summary>
        public static Dictionary<string, int> Count(IEnumerable<(ScoreRank Rank, IEnumerable<string> Acronyms)> plays)
        {
            var counts = ALL_KEYS.ToDictionary(k => k, _ => 0);

            foreach (var (rank, acronyms) in plays)
            {
                if (!Counts(rank))
                    continue;

                foreach (string key in KeysFor(acronyms))
                    counts[key] = counts.GetValueOrDefault(key) + 1;
            }

            return counts;
        }

        /// <summary>The progress towards the next tier, 0 to 1 (1 at the last tier).</summary>
        public static float Progress(int count)
        {
            int tier = TierFor(count);
            if (tier >= MAX_TIER)
                return 1;

            return Math.Clamp((float)(count - STEPS[tier]) / (STEPS[tier + 1] - STEPS[tier]), 0, 1);
        }
    }
}
