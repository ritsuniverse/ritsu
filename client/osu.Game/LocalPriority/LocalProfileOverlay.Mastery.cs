// Copyright (c) 2026 Ritsu contributors. Licensed under the MIT Licence.
using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Localisation;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.RitsuBadges;
using osu.Game.Graphics.Sprites;
using osu.Game.Overlays;
using osu.Game.Overlays.Profile;
using osuTK;

namespace osu.Game.LocalPriority
{
    public partial class LocalProfileOverlay
    {
        /// <summary>
        /// The badges with a tier, highest first (then the most plays): the ones shown next to the name.
        /// </summary>
        private static IEnumerable<string> bestMasteries(IReadOnlyDictionary<string, int> mastery) =>
            ModMastery.ALL_KEYS.Where(k => ModMastery.TierFor(mastery.GetValueOrDefault(k)) > 0)
                      .OrderByDescending(k => ModMastery.TierFor(mastery.GetValueOrDefault(k)))
                      .ThenByDescending(k => mastery.GetValueOrDefault(k));

        /// <summary>
        /// Right of the name: the best mod mastery badges, and a button down to the "Mod Mastery" section.
        /// </summary>
        private partial class MasteryShowcase : CompositeDrawable
        {
            public const int SHOWN = 4;

            private readonly IReadOnlyDictionary<string, int> mastery;
            private readonly Action openMastery;

            public MasteryShowcase(IReadOnlyDictionary<string, int> mastery, Action openMastery)
            {
                this.mastery = mastery;
                this.openMastery = openMastery;
                AutoSizeAxes = Axes.Both;
            }

            [BackgroundDependencyLoader]
            private void load(OverlayColourProvider colours)
            {
                int started = ModMastery.ALL_KEYS.Count(k => ModMastery.TierFor(mastery.GetValueOrDefault(k)) > 0);

                var badges = bestMasteries(mastery).Take(SHOWN).Select(k => new ModBadge(k, ModMastery.TierFor(mastery[k]))
                {
                    Anchor = Anchor.CentreLeft,
                    Origin = Anchor.CentreLeft,
                    TooltipText = $@"{ModBadgeStyle.For(k).Name} · tier {ModMastery.TierFor(mastery[k])} · {mastery[k]:N0} plays graded A or better",
                });

                InternalChild = new FillFlowContainer
                {
                    AutoSizeAxes = Axes.Both,
                    Direction = FillDirection.Horizontal,
                    Spacing = new Vector2(24, 0),
                    Children = badges.Cast<Drawable>().Append(new MasteryButton(started, openMastery)
                    {
                        Anchor = Anchor.CentreLeft,
                        Origin = Anchor.CentreLeft,
                    }).ToArray(),
                };
            }
        }

        private partial class MasteryButton : OsuClickableContainer
        {
            private readonly int started;
            private Box background = null!;
            private OverlayColourProvider colours = null!;

            public MasteryButton(int started, Action open)
            {
                this.started = started;
                Action = open;
                AutoSizeAxes = Axes.X;
                Height = 40;
            }

            [BackgroundDependencyLoader]
            private void load(OverlayColourProvider colours)
            {
                this.colours = colours;
                Masking = true;
                CornerRadius = 10;

                Children = new Drawable[]
                {
                    background = new Box
                    {
                        RelativeSizeAxes = Axes.Both,
                        Colour = colours.Background4,
                    },
                    new FillFlowContainer
                    {
                        AutoSizeAxes = Axes.X,
                        RelativeSizeAxes = Axes.Y,
                        Direction = FillDirection.Horizontal,
                        Spacing = new Vector2(8, 0),
                        Padding = new MarginPadding { Horizontal = 16 },
                        Children = new Drawable[]
                        {
                            new OsuSpriteText
                            {
                                Anchor = Anchor.CentreLeft,
                                Origin = Anchor.CentreLeft,
                                Text = @"Mod Mastery",
                                Font = OsuFont.GetFont(size: 14, weight: FontWeight.SemiBold),
                            },
                            new OsuSpriteText
                            {
                                Anchor = Anchor.CentreLeft,
                                Origin = Anchor.CentreLeft,
                                Text = $@"{started} / {ModMastery.ALL_KEYS.Count}",
                                Font = OsuFont.GetFont(size: 12),
                                Colour = colours.Content2,
                            },
                            new SpriteIcon
                            {
                                Anchor = Anchor.CentreLeft,
                                Origin = Anchor.CentreLeft,
                                Icon = FontAwesome.Solid.ChevronDown,
                                Size = new Vector2(10),
                            },
                        },
                    },
                };

                TooltipText = @"Every mod and combination, with the plays needed for the next tier";
            }

            protected override bool OnHover(osu.Framework.Input.Events.HoverEvent e)
            {
                background.FadeColour(colours.Background3, 200, Easing.OutQuint);
                return base.OnHover(e);
            }

            protected override void OnHoverLost(osu.Framework.Input.Events.HoverLostEvent e)
            {
                background.FadeColour(colours.Background4, 200, Easing.OutQuint);
                base.OnHoverLost(e);
            }
        }

        /// <summary>
        /// "Mod Mastery": every badge by group, with its tier, its plays graded A or better and the way to the next tier.
        /// </summary>
        private partial class ModMasteryPanel : ProfileSection
        {
            public override LocalisableString Title => @"Mod Mastery";

            public override string Identifier => @"mastery";

            private readonly IReadOnlyDictionary<string, int> mastery;

            public ModMasteryPanel(IReadOnlyDictionary<string, int> mastery)
            {
                this.mastery = mastery;
            }

            [BackgroundDependencyLoader]
            private void load(OverlayColourProvider colours)
            {
                var flow = new FillFlowContainer
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    Direction = FillDirection.Vertical,
                    Spacing = new Vector2(0, 10),
                    Child = new OsuSpriteText
                    {
                        Text = $@"Plays graded A or better, for each mod or combination. Tiers at {string.Join(@" / ", ModMastery.STEPS.Skip(1))} plays.",
                        Font = OsuFont.GetFont(size: 13),
                        Colour = colours.Content2,
                    },
                };

                foreach (var (group, keys) in ModMastery.GROUPS)
                {
                    flow.Add(new OsuSpriteText
                    {
                        Text = group.ToUpperInvariant(),
                        Font = OsuFont.GetFont(size: 12, weight: FontWeight.Bold),
                        Colour = colours.Content2,
                        Margin = new MarginPadding { Top = 6 },
                    });

                    flow.Add(new FillFlowContainer
                    {
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        Direction = FillDirection.Full,
                        Spacing = new Vector2(12),
                        Children = keys.Select(k => new MasteryCard(k, mastery.GetValueOrDefault(k))).ToArray(),
                    });
                }

                Child = flow;
            }
        }

        private partial class MasteryCard : CompositeDrawable
        {
            private readonly string key;
            private readonly int count;

            public MasteryCard(string key, int count)
            {
                this.key = key;
                this.count = count;
                Size = new Vector2(250, 64);
            }

            [BackgroundDependencyLoader]
            private void load(OverlayColourProvider colours)
            {
                int tier = ModMastery.TierFor(count);
                var style = ModBadgeStyle.For(key);
                string next = tier >= ModMastery.MAX_TIER ? @"max tier" : $@"{count:N0} / {ModMastery.STEPS[tier + 1]:N0} A+";

                InternalChildren = new Drawable[]
                {
                    // Only the background is rounded: the badge's effects may reach past the card.
                    new Container
                    {
                        RelativeSizeAxes = Axes.Both,
                        Masking = true,
                        CornerRadius = 10,
                        Child = new Box
                        {
                            RelativeSizeAxes = Axes.Both,
                            Colour = colours.Background4,
                        },
                    },
                    new ModBadge(key, tier, small: true)
                    {
                        Anchor = Anchor.CentreLeft,
                        Origin = Anchor.CentreLeft,
                        X = 18,
                        TooltipText = $@"{style.Name} · tier {tier}",
                    },
                    new FillFlowContainer
                    {
                        Anchor = Anchor.CentreLeft,
                        Origin = Anchor.CentreLeft,
                        X = 128,
                        Width = 108,
                        AutoSizeAxes = Axes.Y,
                        Direction = FillDirection.Vertical,
                        Spacing = new Vector2(0, 2),
                        Children = new Drawable[]
                        {
                            new OsuSpriteText
                            {
                                Text = style.Label,
                                Font = OsuFont.GetFont(size: 14, weight: FontWeight.Bold),
                            },
                            new OsuSpriteText
                            {
                                Text = $@"tier {tier} · {next}",
                                Font = OsuFont.GetFont(size: 11),
                                Colour = colours.Content2,
                            },
                            new Container
                            {
                                RelativeSizeAxes = Axes.X,
                                Height = 4,
                                Margin = new MarginPadding { Top = 3 },
                                Masking = true,
                                CornerRadius = 2,
                                Children = new Drawable[]
                                {
                                    new Box { RelativeSizeAxes = Axes.Both, Colour = colours.Background6 },
                                    new Box { RelativeSizeAxes = Axes.Both, Width = ModMastery.Progress(count), Colour = style.Light },
                                },
                            },
                        },
                    },
                };
            }
        }
    }
}
