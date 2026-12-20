// Copyright (c) 2026 Ritsu contributors. Licensed under the MIT Licence.
using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Cursor;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Localisation;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.RitsuBadges;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osu.Game.Overlays;
using osu.Game.Overlays.Profile;
using osuTK;
using osuTK.Graphics;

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
        /// "Mod Mastery": the most advanced badges first, five on one line, then more with "show more" (like Most Played).
        /// Each badge has one notch per tier below it and, on its right, its plays graded A or better out of the next tier's.
        /// </summary>
        internal partial class ModMasteryPanel : ProfileSection
        {
            public override LocalisableString Title => @"Mod Mastery";

            public override string Identifier => @"mastery";

            private static readonly int[] expansion_steps = { 5, 15, int.MaxValue };

            private const string mastery_list = @"mastery";

            private readonly IReadOnlyDictionary<string, int> mastery;
            private readonly IDictionary<string, int> expandedLists;
            private readonly string[] ordered;

            private FillFlowContainer cards = null!;
            private FillFlowContainer footer = null!;

            public ModMasteryPanel(IReadOnlyDictionary<string, int> mastery, IDictionary<string, int> expandedLists)
            {
                this.mastery = mastery;
                this.expandedLists = expandedLists;

                // Highest tier first, then the closest to its next tier, then the most plays; the group order breaks ties.
                ordered = ModMastery.ALL_KEYS.OrderByDescending(k => ModMastery.TierFor(mastery.GetValueOrDefault(k)))
                                    .ThenByDescending(k => ModMastery.Progress(mastery.GetValueOrDefault(k)))
                                    .ThenByDescending(k => mastery.GetValueOrDefault(k))
                                    .ToArray();
            }

            [BackgroundDependencyLoader]
            private void load(OverlayColourProvider colours)
            {
                Child = new FillFlowContainer
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    Direction = FillDirection.Vertical,
                    Spacing = new Vector2(0, 10),
                    Children = new Drawable[]
                    {
                        new OsuSpriteText
                        {
                            Text = $@"Plays graded A or better, for each mod or combination. Tiers at {string.Join(@" / ", ModMastery.STEPS.Skip(1))} plays.",
                            Font = OsuFont.GetFont(size: 13),
                            Colour = colours.Content2,
                        },
                        cards = new FillFlowContainer
                        {
                            RelativeSizeAxes = Axes.X,
                            AutoSizeAxes = Axes.Y,
                            Direction = FillDirection.Full,
                            // Room above each line for the badges' effects (rising smoke, outline, ring).
                            Spacing = new Vector2(34, 34),
                            Padding = new MarginPadding { Top = 24, Left = 16, Bottom = 6 },
                        },
                        footer = new FillFlowContainer
                        {
                            RelativeSizeAxes = Axes.X,
                            AutoSizeAxes = Axes.Y,
                        },
                    },
                };

                show(Math.Clamp(expandedLists.TryGetValue(mastery_list, out int step) ? step : 0, 0, expansion_steps.Length - 1));
            }

            private void show(int step)
            {
                int shown = Math.Min(ordered.Length, expansion_steps[step]);

                foreach (string key in ordered.Skip(cards.Count).Take(shown - cards.Count))
                    cards.Add(new MasteryCard(key, mastery.GetValueOrDefault(key)));

                footer.Clear();

                if (shown < ordered.Length && step + 1 < expansion_steps.Length)
                {
                    footer.Add(new ShowMoreButton
                    {
                        Anchor = Anchor.TopCentre,
                        Origin = Anchor.TopCentre,
                        Action = () =>
                        {
                            expandedLists[mastery_list] = step + 1;
                            show(step + 1);
                        },
                    });
                }
            }
        }

        /// <summary>
        /// One badge as in the mockup previews/mastery-levels.html (C + D): the badge, a notch per tier below it lit in the mod's colour,
        /// and on its right the plays graded A or better over the next tier's count.
        /// </summary>
        private partial class MasteryCard : CompositeDrawable, IHasTooltip
        {
            private readonly string key;
            private readonly int count;

            public LocalisableString TooltipText { get; private set; }

            public MasteryCard(string key, int count)
            {
                this.key = key;
                this.count = count;
                AutoSizeAxes = Axes.Both;
            }

            [BackgroundDependencyLoader]
            private void load(OverlayColourProvider colours)
            {
                int tier = ModMastery.TierFor(count);
                var style = ModBadgeStyle.For(key);
                bool maxed = tier >= ModMastery.MAX_TIER;

                TooltipText = maxed
                    ? $@"{style.Name} · tier {tier} (max) · {count:N0} plays graded A or better"
                    : $@"{style.Name} · tier {tier} · {count:N0} / {ModMastery.STEPS[tier + 1]:N0} plays graded A or better for tier {tier + 1}";

                var badge = new ModBadge(key, tier, small: true)
                {
                    // Its own tooltip would cover the card's.
                    TooltipText = TooltipText,
                };

                var notches = new FillFlowContainer
                {
                    AutoSizeAxes = Axes.Both,
                    Anchor = Anchor.TopCentre,
                    Origin = Anchor.TopCentre,
                    Y = ModBadge.SMALL_HEIGHT + 5,
                    Direction = FillDirection.Horizontal,
                    Spacing = new Vector2(3, 0),
                };

                for (int i = 1; i <= ModMastery.MAX_TIER; i++)
                {
                    notches.Add(new Circle
                    {
                        Size = new Vector2(8, 3),
                        Colour = i <= tier ? style.Light : colours.Background6,
                    });
                }

                InternalChildren = new Drawable[]
                {
                    new Container
                    {
                        AutoSizeAxes = Axes.X,
                        Height = ModBadge.SMALL_HEIGHT + 8,
                        Children = new Drawable[] { badge, notches },
                    },
                    // Right next to the badge, centred on it.
                    new FillFlowContainer
                    {
                        Origin = Anchor.CentreLeft,
                        AutoSizeAxes = Axes.Both,
                        X = badge.Width + 10,
                        Y = ModBadge.SMALL_HEIGHT / 2,
                        Direction = FillDirection.Vertical,
                        Spacing = new Vector2(0, -2),
                        Children = new Drawable[]
                        {
                            new OsuSpriteText
                            {
                                Text = count.ToString(@"N0"),
                                Font = OsuFont.GetFont(size: 14, weight: FontWeight.Bold),
                                Colour = tier == 0 ? colours.Content2 : Color4.White,
                            },
                            new OsuSpriteText
                            {
                                Text = maxed ? @"max" : $@"/ {ModMastery.STEPS[tier + 1]:N0}",
                                Font = OsuFont.GetFont(size: 10),
                                Colour = colours.Foreground1,
                            },
                        },
                    },
                };
            }
        }
    }
}
