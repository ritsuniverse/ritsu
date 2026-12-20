// Copyright (c) 2026 Ritsu contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Extensions.Color4Extensions;
using osu.Game.Graphics.RitsuBadges;
using osu.Game.LocalPriority;
using osu.Game.Overlays;
using osuTK;

namespace osu.Game.Tests.Visual.Profile
{
    /// <summary>
    /// The mod mastery badges at every tier and Ritsu's grades, to compare with the mockups (previews/mods-badges.html, grades-compare.html).
    /// </summary>
    public partial class TestSceneRitsuBadges : OsuTestScene
    {
        private static readonly string[] ladder = { @"NM", @"HR", @"DT", @"DTHR", @"DTHD", @"HD", @"FL", @"NF", @"AP", @"CG", @"HDFL" };

        [Test]
        public void TestLadders()
        {
            AddStep(@"show every tier", () => Child = ladders(0));
            AddStep(@"show tiers 4 to 7", () => Child = ladders(4));
        }

        private static Drawable ladders(int fromTier) => new Container
            {
                RelativeSizeAxes = Axes.Both,
                Children = new Drawable[]
                {
                    new Box { RelativeSizeAxes = Axes.Both, Colour = Color4Extensions.FromHex(@"2e262a") },
                    new BasicScrollContainer
                    {
                        RelativeSizeAxes = Axes.Both,
                        Child = new FillFlowContainer
                        {
                            AutoSizeAxes = Axes.Both,
                            Direction = FillDirection.Vertical,
                            Spacing = new Vector2(0, 46),
                            Padding = new MarginPadding { Horizontal = 40, Top = 60, Bottom = 40 },
                            Children = new Drawable[]
                            {
                                new FillFlowContainer
                                {
                                    AutoSizeAxes = Axes.Both,
                                    Direction = FillDirection.Horizontal,
                                    Spacing = new Vector2(14, 0),
                                    Children = RitsuGrades.HIGHEST_FIRST.Select(g => new GradeBadge(g)).ToArray(),
                                },
                            }.Concat(ladder.Select(key => new FillFlowContainer
                            {
                                AutoSizeAxes = Axes.Both,
                                Direction = FillDirection.Horizontal,
                                Spacing = new Vector2(34, 0),
                                Children = Enumerable.Range(fromTier, ModMastery.MAX_TIER + 1 - fromTier).Select(t => new ModBadge(key, t)).ToArray(),
                            })).ToArray(),
                        },
                    },
                },
            };

        [Test]
        public void TestMasterySection()
        {
            var counts = new Dictionary<string, int> { [@"NM"] = 340, [@"HR"] = 120, [@"DT"] = 64, [@"DTHR"] = 27, [@"HD"] = 12, [@"FL"] = 3, [@"DTHD"] = 1000, [@"NF"] = 9 };

            AddStep(@"show the Mod Mastery section", () => Child = new DependencyProvidingContainer
            {
                RelativeSizeAxes = Axes.Both,
                CachedDependencies = new (Type, object)[] { (typeof(OverlayColourProvider), new OverlayColourProvider(OverlayColourScheme.Pink)) },
                Child = new BasicScrollContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    Child = new LocalProfileOverlay.ModMasteryPanel(ModMastery.ALL_KEYS.ToDictionary(k => k, k => counts.GetValueOrDefault(k)), new Dictionary<string, int>()),
                },
            });
        }

        [Test]
        public void TestSmallBadges()
        {
            AddStep(@"show every badge small at tier 5", () => Child = new Container
            {
                RelativeSizeAxes = Axes.Both,
                Children = new Drawable[]
                {
                    new Box { RelativeSizeAxes = Axes.Both, Colour = Color4Extensions.FromHex(@"2e262a") },
                    new FillFlowContainer
                    {
                        RelativeSizeAxes = Axes.Both,
                        Direction = FillDirection.Full,
                        Spacing = new Vector2(30, 50),
                        Padding = new MarginPadding(50),
                        Children = ModMastery.ALL_KEYS.Select(k => new ModBadge(k, 5, small: true)).ToArray(),
                    },
                },
            });
        }
    }
}
