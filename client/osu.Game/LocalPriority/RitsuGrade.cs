// Copyright (c) 2026 Ritsu contributors. Licensed under the MIT Licence.

using System.Collections.Generic;
using System.Linq;
using osu.Game.Scoring;

namespace osu.Game.LocalPriority
{
    /// <summary>
    /// Ritsu's grades on the profile, from lowest to highest. They extend the stored <see cref="ScoreRank"/> without changing it:
    /// X is a full SS with DT, HD, HR and FL; SSS a full SS with DT, HD and HR; E a D under 60% accuracy; F a fail or under 50% accuracy.
    /// </summary>
    public enum RitsuGrade
    {
        F,
        E,
        D,
        C,
        B,
        A,
        S,
        SH,
        SS,
        SSH,
        SSS,
        X,
    }

    public static class RitsuGrades
    {
        /// <summary>Every grade, highest first (the order of the profile's grade block).</summary>
        public static readonly IReadOnlyList<RitsuGrade> HIGHEST_FIRST = new[]
        {
            RitsuGrade.X, RitsuGrade.SSS, RitsuGrade.SSH, RitsuGrade.SS, RitsuGrade.SH, RitsuGrade.S,
            RitsuGrade.A, RitsuGrade.B, RitsuGrade.C, RitsuGrade.D, RitsuGrade.E, RitsuGrade.F,
        };

        /// <param name="rank">The score's stored rank.</param>
        /// <param name="accuracy">0 to 1.</param>
        /// <param name="acronyms">The score's mods. Nightcore counts as Double Time.</param>
        public static RitsuGrade From(ScoreRank rank, double accuracy, IEnumerable<string> acronyms)
        {
            if (rank == ScoreRank.F || accuracy < 0.5)
                return RitsuGrade.F;

            if (rank is ScoreRank.X or ScoreRank.XH)
            {
                var mods = acronyms.ToHashSet();
                bool speed = mods.Contains(@"DT") || mods.Contains(@"NC");

                if (speed && mods.Contains(@"HD") && mods.Contains(@"HR"))
                    return mods.Contains(@"FL") ? RitsuGrade.X : RitsuGrade.SSS;
            }

            return rank switch
            {
                ScoreRank.XH => RitsuGrade.SSH,
                ScoreRank.X => RitsuGrade.SS,
                ScoreRank.SH => RitsuGrade.SH,
                ScoreRank.S => RitsuGrade.S,
                ScoreRank.A => RitsuGrade.A,
                ScoreRank.B => RitsuGrade.B,
                ScoreRank.C => RitsuGrade.C,
                _ => accuracy < 0.6 ? RitsuGrade.E : RitsuGrade.D,
            };
        }

        /// <summary>The text on the badge: SS and S with HD are told apart by their colour, not their letters.</summary>
        public static string Text(RitsuGrade grade) => grade switch
        {
            RitsuGrade.SSH => @"SS",
            RitsuGrade.SH => @"S",
            _ => grade.ToString(),
        };
    }
}
