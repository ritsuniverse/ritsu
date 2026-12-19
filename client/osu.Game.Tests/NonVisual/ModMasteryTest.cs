// Copyright (c) 2026 Ritsu contributors. Licensed under the MIT Licence.

using System;
using NUnit.Framework;
using osu.Game.LocalPriority;
using osu.Game.Scoring;

namespace osu.Game.Tests.NonVisual
{
    public class ModMasteryTest
    {
        [TestCase(0, 0)]
        [TestCase(9, 0)]
        [TestCase(10, 1)]
        [TestCase(24, 1)]
        [TestCase(25, 2)]
        [TestCase(249, 4)]
        [TestCase(250, 5)]
        [TestCase(999, 6)]
        [TestCase(1000, 7)]
        [TestCase(50000, 7)]
        public void TestTiers(int count, int tier) => Assert.That(ModMastery.TierFor(count), Is.EqualTo(tier));

        [TestCase(new string[0], new[] { "NM" })]
        [TestCase(new[] { "CL" }, new[] { "NM" })]
        [TestCase(new[] { "DT" }, new[] { "DT" })]
        [TestCase(new[] { "NC" }, new[] { "DT" })]
        [TestCase(new[] { "HD", "NC" }, new[] { "DTHD" })]
        [TestCase(new[] { "HR", "HD", "DT" }, new[] { "DTHDHR" })]
        [TestCase(new[] { "HD", "FL" }, new[] { "HDFL" })]
        [TestCase(new[] { "DC", "HD" }, new[] { "HTHD" })]
        [TestCase(new[] { "DT", "HR", "FL" }, new string[0])]
        [TestCase(new[] { "RX", "HD", "DT" }, new[] { "RX" })]
        [TestCase(new[] { "AP", "NF" }, new[] { "AP" })]
        [TestCase(new[] { "HD", "NF" }, new[] { "HD", "NF" })]
        [TestCase(new[] { "SD", "PF" }, new[] { "NM", "PF" })]
        [TestCase(new[] { "SD" }, new[] { "NM", "SD" })]
        [TestCase(new[] { "HR", "CG" }, new[] { "HR", "CG" })]
        public void TestKeys(string[] mods, string[] keys) => Assert.That(ModMastery.KeysFor(mods), Is.EqualTo(keys));

        [Test]
        public void TestOnlyAOrBetterCounts()
        {
            var counts = ModMastery.Count(new (ScoreRank, System.Collections.Generic.IEnumerable<string>)[]
            {
                (ScoreRank.A, new[] { "DT" }),
                (ScoreRank.XH, new[] { "NC", "HD" }),
                (ScoreRank.B, new[] { "DT" }),
                (ScoreRank.F, Array.Empty<string>()),
            });

            Assert.That(counts["DT"], Is.EqualTo(1));
            Assert.That(counts["DTHD"], Is.EqualTo(1));
            Assert.That(counts["NM"], Is.EqualTo(0));
            Assert.That(counts.Keys, Is.EquivalentTo(ModMastery.ALL_KEYS));
        }

        [Test]
        public void TestProgress()
        {
            Assert.That(ModMastery.Progress(0), Is.EqualTo(0));
            Assert.That(ModMastery.Progress(375), Is.EqualTo(0.5f));
            Assert.That(ModMastery.Progress(1000), Is.EqualTo(1));
        }

        [TestCase(ScoreRank.XH, 1.0, new[] { "DT", "HD", "HR", "FL" }, RitsuGrade.X)]
        [TestCase(ScoreRank.XH, 1.0, new[] { "NC", "HD", "HR", "FL" }, RitsuGrade.X)]
        [TestCase(ScoreRank.XH, 1.0, new[] { "DT", "HD", "HR" }, RitsuGrade.SSS)]
        [TestCase(ScoreRank.XH, 1.0, new[] { "HD", "HR" }, RitsuGrade.SSH)]
        [TestCase(ScoreRank.X, 1.0, new string[0], RitsuGrade.SS)]
        [TestCase(ScoreRank.SH, 0.97, new[] { "DT", "HD", "HR" }, RitsuGrade.SH)]
        [TestCase(ScoreRank.A, 0.92, new string[0], RitsuGrade.A)]
        [TestCase(ScoreRank.D, 0.65, new string[0], RitsuGrade.D)]
        [TestCase(ScoreRank.D, 0.55, new string[0], RitsuGrade.E)]
        [TestCase(ScoreRank.D, 0.45, new string[0], RitsuGrade.F)]
        [TestCase(ScoreRank.F, 0.99, new string[0], RitsuGrade.F)]
        public void TestGrades(ScoreRank rank, double accuracy, string[] mods, RitsuGrade grade)
            => Assert.That(RitsuGrades.From(rank, accuracy, mods), Is.EqualTo(grade));
    }
}
