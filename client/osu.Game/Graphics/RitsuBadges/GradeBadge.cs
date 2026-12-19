// Copyright (c) 2026 Ritsu contributors. Licensed under the MIT Licence.

using osu.Framework.Allocation;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Colour;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Effects;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Utils;
using osu.Game.Graphics.Sprites;
using osu.Game.LocalPriority;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.Graphics.RitsuBadges
{
    /// <summary>
    /// A grade on the profile (<see cref="RitsuGrade"/>), in the "Ritsu · improved" style of the mockup previews/grades-compare.html:
    /// a pill with some volume, the effect growing with the grade (E and F matt, F cracked, a passing shine from S, gold edge with HD,
    /// SSS gold and X chrome, both glowing).
    /// </summary>
    public partial class GradeBadge : CompositeDrawable
    {
        public const float WIDTH = 66;
        public const float HEIGHT = 31;

        public readonly RitsuGrade Grade;

        private Container? strip;

        public GradeBadge(RitsuGrade grade)
        {
            Grade = grade;
            Size = new Vector2(WIDTH, HEIGHT);
        }

        private static (Color4 Light, Color4 Main, Color4 Dark) colours(RitsuGrade grade)
        {
            (string a, string b, string d) = grade switch
            {
                RitsuGrade.X => (@"ffffff", @"a99cf5", @"2e2468"),
                RitsuGrade.SSS => (@"fff3b0", @"f0a500", @"6b4200"),
                RitsuGrade.SSH or RitsuGrade.SS => (@"ff8fd0", @"d02397", @"640f49"),
                RitsuGrade.SH or RitsuGrade.S => (@"6fe7ee", @"0f9fb3", @"064850"),
                RitsuGrade.A => (@"b6f36a", @"58b91a", @"24540a"),
                RitsuGrade.B => (@"8fd2ff", @"2f8ff0", @"0d3c78"),
                RitsuGrade.C => (@"ffe08a", @"f0a81e", @"7a4f00"),
                RitsuGrade.D => (@"ff8a8a", @"e23b4e", @"7d1220"),
                RitsuGrade.E => (@"c9a8c0", @"8d6a84", @"3f2a3a"),
                _ => (@"ff6b6b", @"5c5058", @"1e181c"),
            };

            return (Color4Extensions.FromHex(a), Color4Extensions.FromHex(b), Color4Extensions.FromHex(d));
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            double period = Grade == RitsuGrade.SSS ? 1600 : 1900;
            strip?.MoveToX(-1.0f, period, Easing.InOutSine).Then().MoveToX(-0.2f, period, Easing.InOutSine).Loop();
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            var (light, main, dark) = colours(Grade);
            bool hidden = Grade is RitsuGrade.SH or RitsuGrade.SSH;

            ColourInfo top, bottom;
            Color4 text = Color4.White;

            switch (Grade)
            {
                case RitsuGrade.F:
                    top = ColourInfo.GradientVertical(Color4Extensions.FromHex(@"4d4248"), Color4Extensions.FromHex(@"3c3238"));
                    bottom = ColourInfo.GradientVertical(Color4Extensions.FromHex(@"3c3238"), Color4Extensions.FromHex(@"2c2428"));
                    text = Color4Extensions.FromHex(@"ff6b6b");
                    break;

                case RitsuGrade.SSS:
                    top = ColourInfo.GradientHorizontal(Color4Extensions.FromHex(@"b97900"), Color4Extensions.FromHex(@"fff3b0"));
                    bottom = ColourInfo.GradientHorizontal(Color4Extensions.FromHex(@"ffb81f"), Color4Extensions.FromHex(@"c98500"));
                    text = Color4Extensions.FromHex(@"3a2600");
                    break;

                case RitsuGrade.X:
                    top = ColourInfo.GradientHorizontal(Color4Extensions.FromHex(@"8a70ff"), Color4Extensions.FromHex(@"ffffff"));
                    bottom = ColourInfo.GradientHorizontal(Color4Extensions.FromHex(@"ff7ab8"), Color4Extensions.FromHex(@"66ccff"));
                    text = Color4Extensions.FromHex(@"1c1030");
                    break;

                default:
                    var upper = Interpolation.ValueAt(0.55, main, light, 0, 1);
                    top = ColourInfo.GradientVertical(upper, main);
                    bottom = ColourInfo.GradientVertical(main, Interpolation.ValueAt(0.32, main, dark, 0, 1));
                    break;
            }

            if (hidden)
                text = Color4Extensions.FromHex(@"ffe27a");

            float highlight = Grade switch
            {
                RitsuGrade.E or RitsuGrade.F => 0.25f,
                RitsuGrade.D => 0.55f,
                _ => 1,
            };

            Container pill;

            InternalChild = pill = new Container
            {
                RelativeSizeAxes = Axes.Both,
                Masking = true,
                CornerRadius = HEIGHT / 2,
                BorderThickness = hidden ? 1.5f : Grade is RitsuGrade.SSS or RitsuGrade.X ? 1 : 0,
                BorderColour = hidden ? Color4Extensions.FromHex(@"ffd45a") : Color4.White,
                Children = new Drawable[]
                {
                    new Box { RelativeSizeAxes = Axes.Both, Height = 0.52f, Colour = top },
                    new Box { RelativeSizeAxes = Axes.Both, Height = 0.48f, RelativePositionAxes = Axes.Y, Y = 0.52f, Colour = bottom },
                    (strip = sweepingStrip(Grade)) ?? Empty(),
                    // The volume: a soft highlight across the top.
                    new Container
                    {
                        RelativeSizeAxes = Axes.Both,
                        RelativePositionAxes = Axes.X,
                        X = 0.09f,
                        Y = 2,
                        Width = 0.82f,
                        Height = 0.36f,
                        Masking = true,
                        CornerRadius = 6,
                        Alpha = highlight,
                        Child = new Box
                        {
                            RelativeSizeAxes = Axes.Both,
                            Colour = ColourInfo.GradientVertical(Color4.White.Opacity(0.38f), Color4.White.Opacity(0)),
                        },
                    },
                    new OsuSpriteText
                    {
                        Anchor = Anchor.Centre,
                        Origin = Anchor.Centre,
                        Text = RitsuGrades.Text(Grade),
                        Font = OsuFont.GetFont(size: 17, weight: FontWeight.Bold),
                        Colour = text,
                        Shadow = true,
                        ShadowColour = hidden ? Color4Extensions.FromHex(@"7a5200") : dark.Opacity(0.8f),
                        ShadowOffset = new Vector2(0, 0.06f),
                    },
                },
            };

            if (Grade == RitsuGrade.F)
            {
                // Cracked.
                pill.Add(new Box { Anchor = Anchor.Centre, Origin = Anchor.Centre, Size = new Vector2(1.4f, HEIGHT * 1.3f), X = -14, Rotation = 22, Colour = Color4Extensions.FromHex(@"15090c"), Alpha = 0.55f });
                pill.Add(new Box { Anchor = Anchor.Centre, Origin = Anchor.Centre, Size = new Vector2(1.4f, HEIGHT * 1.3f), X = 16, Rotation = -22, Colour = Color4Extensions.FromHex(@"15090c"), Alpha = 0.55f });
            }

            // A shine passes over S and above, faster for the higher grades.
            double? sweep = Grade switch
            {
                RitsuGrade.X or RitsuGrade.SSS => 2400,
                RitsuGrade.SS or RitsuGrade.SSH => 3200,
                RitsuGrade.S or RitsuGrade.SH => 4600,
                _ => null,
            };

            if (sweep is double period)
            {
                Box shine;
                pill.Add(shine = new Box
                {
                    RelativeSizeAxes = Axes.Both,
                    RelativePositionAxes = Axes.X,
                    Width = 0.45f,
                    X = -0.6f,
                    Shear = new Vector2(-0.35f, 0),
                    Colour = ColourInfo.GradientHorizontal(Color4.White.Opacity(0), Color4.White.Opacity(0.55f)),
                });

                shine.Delay(period * 0.45).MoveToX(1.2f, period * 0.4, Easing.InOutSine).Then().Delay(period * 0.15).MoveToX(-0.6f).Loop(0);
            }

            if (Grade is RitsuGrade.SSS or RitsuGrade.X or RitsuGrade.SH or RitsuGrade.SSH)
            {
                Color4 glow = Grade switch
                {
                    RitsuGrade.SSS => Color4Extensions.FromHex(@"ffc83c"),
                    RitsuGrade.X => Color4Extensions.FromHex(@"66ccff"),
                    _ => Color4Extensions.FromHex(@"ffcd50"),
                };

                pill.EdgeEffect = new EdgeEffectParameters
                {
                    Type = EdgeEffectType.Glow,
                    Colour = glow.Opacity(Grade is RitsuGrade.SH or RitsuGrade.SSH ? 0.35f : 0.55f),
                    Radius = Grade is RitsuGrade.SH or RitsuGrade.SSH ? 6 : 10,
                    Roundness = HEIGHT / 2,
                };

                if (Grade == RitsuGrade.SSS)
                    pill.FadeEdgeEffectTo(glow.Opacity(0.85f), 1200, Easing.InOutSine).Then().FadeEdgeEffectTo(glow.Opacity(0.4f), 1200, Easing.InOutSine).Loop();
                else if (Grade == RitsuGrade.X)
                {
                    // Chrome: the glow goes round cyan, pink and violet.
                    pill.FadeEdgeEffectTo(Color4Extensions.FromHex(@"ff7ab8").Opacity(0.85f), 1200, Easing.InOutSine)
                        .Then().FadeEdgeEffectTo(Color4Extensions.FromHex(@"9678ff").Opacity(0.9f), 1200, Easing.InOutSine)
                        .Then().FadeEdgeEffectTo(glow.Opacity(0.8f), 1200, Easing.InOutSine).Loop();
                }
            }
        }
    
        /// <summary>
        /// SSS (gold) and X (chrome): one slanted gradient with many stops, wider than the pill, sliding back and forth like the mockup's.
        /// </summary>
        private static Container? sweepingStrip(RitsuGrade grade)
        {
            string[]? stops = grade switch
            {
                RitsuGrade.SSS => new[] { @"b97900", @"ffd75e", @"fff3b0", @"ffb81f", @"fff0a0", @"c98500" },
                RitsuGrade.X => new[] { @"8a70ff", @"66ccff", @"ffffff", @"ff7ab8", @"c9b8ff", @"ffffff", @"66ccff", @"8a70ff" },
                _ => null,
            };

            if (stops == null)
                return null;

            var flow = new FillFlowContainer
            {
                RelativeSizeAxes = Axes.Both,
                Direction = FillDirection.Horizontal,
            };

            for (int i = 0; i < stops.Length - 1; i++)
            {
                flow.Add(new Box
                {
                    RelativeSizeAxes = Axes.Both,
                    Width = 1f / (stops.Length - 1),
                    Colour = ColourInfo.GradientHorizontal(Color4Extensions.FromHex(stops[i]), Color4Extensions.FromHex(stops[i + 1])),
                });
            }

            var strip = new Container
            {
                RelativeSizeAxes = Axes.Both,
                RelativePositionAxes = Axes.X,
                // 1.8 pills wide, slanted, with room on both sides so the slant never shows an edge.
                Width = 2.2f,
                X = -0.2f,
                Shear = new Vector2(-0.36f, 0),
                Child = flow,
            };

            return strip;
        }
    }
}
