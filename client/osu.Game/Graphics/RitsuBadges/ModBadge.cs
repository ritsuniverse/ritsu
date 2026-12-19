// Copyright (c) 2026 Ritsu contributors. Licensed under the MIT Licence.

using System;
using System.Runtime.InteropServices;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Cursor;
using osu.Framework.Graphics.Rendering;
using osu.Framework.Graphics.Shaders;
using osu.Framework.Graphics.Shaders.Types;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Localisation;
using osu.Game.Graphics.Sprites;
using osu.Game.LocalPriority;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.Graphics.RitsuBadges
{
    /// <summary>
    /// A mod mastery badge (<see cref="ModMastery"/>): a pill drawn by <c>Shaders/sh_RitsuModBadge.fs</c>, with the mod's letters on it.
    /// Its size is the pill's; the effects (outline, gems, glow, ring, particles) are drawn around it, outside that size.
    /// </summary>
    public partial class ModBadge : CompositeDrawable, IHasTooltip
    {
        public const float LARGE_HEIGHT = 44;
        public const float SMALL_HEIGHT = 30;

        /// <summary>Room around the pill for its effects, at full size: sideways, above (rising smoke) and below.</summary>
        private const float margin_side = 18;

        private const float margin_top = 50;
        private const float margin_bottom = 16;

        public readonly ModBadgeStyle Style;
        public readonly int Tier;

        private readonly bool small;
        private OsuSpriteText label = null!;
        private Sprite skin = null!;

        public LocalisableString TooltipText { get; set; }

        public ModBadge(string key, int tier, bool small = false)
        {
            Style = ModBadgeStyle.For(key);
            Tier = Math.Clamp(tier, 0, ModMastery.MAX_TIER);
            this.small = small;

            float height = small ? SMALL_HEIGHT : LARGE_HEIGHT;
            float width = Style.Label.Contains(' ')
                ? (small ? 34 + Style.Label.Length * 7.5f : 52 + Style.Label.Length * 10.5f)
                : (small ? 78 : 132);

            Size = new Vector2(width, height);
            TooltipText = $@"{Style.Name} · tier {Tier}";
        }

        [BackgroundDependencyLoader]
        private void load(ShaderManager shaders, IRenderer renderer)
        {
            float k = Height / LARGE_HEIGHT;
            var spriteSize = new Vector2(Width + 2 * margin_side * k, Height + (margin_top + margin_bottom) * k);
            // From the sprite's centre to the pill's: the sprite reaches further above than below.
            var pillOffset = new Vector2(0, (margin_top - margin_bottom) / 2 * k);

            InternalChildren = new Drawable[]
            {
                skin = new Sprite
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Size = spriteSize,
                    Position = -pillOffset,
                    Texture = renderer.WhitePixel,
                    ShaderEffect = new ModBadgeEffect(shaders, this, spriteSize, pillOffset),
                },
                label = new OsuSpriteText
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Text = Style.Label,
                    Font = OsuFont.GetFont(size: Height * (Tier >= 5 ? 0.4f : 0.37f), weight: FontWeight.Bold),
                    Shadow = true,
                    ShadowColour = Tier >= 5 ? Style.Dark.Opacity(0.95f) : new Color4(0, 0, 0, 0.75f),
                    ShadowOffset = new Vector2(0, 0.08f),
                    Alpha = Tier == 0 ? 0.75f : 1,
                },
            };
        }

        protected override void Update()
        {
            base.Update();

            // Hidden and its combinations: the letters come and go from tier 3, like the mockup's ghost text.
            if (Style.GhostLabel && Tier >= 3)
                label.Alpha = 0.85f + 0.15f * MathF.Sin((float)Time.Current / 700f);
        }

        /// <summary>Feeds the badge's colours, tier, pattern and time to the shader.</summary>
        private sealed class ModBadgeEffect : ISpriteShaderEffect
        {
            public const string SHADER = @"RitsuModBadge";

            private readonly ModBadge badge;
            private readonly Vector2 spriteSize;
            private readonly Vector2 pillOffset;
            private readonly float seed;

            public ModBadgeEffect(ShaderManager shaders, ModBadge badge, Vector2 spriteSize, Vector2 pillOffset)
            {
                Shader = shaders.Load(VertexShaderDescriptor.TEXTURE_2, SHADER);
                this.badge = badge;
                this.spriteSize = spriteSize;
                this.pillOffset = pillOffset;
                seed = badge.Style.Key.Sum(c => c * 31) % 997 / 997f;
            }

            public IShader Shader { get; }

            /// <summary>From tier 3 the badge moves; below that the picture is still and drawn again only when something changes.</summary>
            public bool Animated => badge.Tier >= 3;

            public object CaptureState(Drawable drawable)
            {
                var style = badge.Style;

                return new ModBadgeUniforms
                {
                    Colour1 = colour(style.Dark),
                    Colour2 = colour(style.Main),
                    Colour3 = colour(style.Light),
                    Shape = new Vector4(spriteSize.X, spriteSize.Y, badge.DrawWidth, badge.DrawHeight),
                    // Seconds, kept small so the shader's float precision holds over long sessions.
                    State = new Vector4((float)(drawable.Time.Current / 1000 % 3600), badge.Tier, (float)style.Pattern, seed),
                    Extra = new Vector4(style.Hue, (float)style.Particles, pillOffset.X, pillOffset.Y),
                };
            }

            private static Vector4 colour(Color4 c) => new Vector4(c.R, c.G, c.B, 1);

            public void Bind(object state, IShader shader, IRenderer renderer, ref IDisposable? resources)
            {
                if (resources is not IUniformBuffer<ModBadgeUniforms> buffer)
                {
                    resources?.Dispose();
                    resources = buffer = renderer.CreateUniformBuffer<ModBadgeUniforms>();
                }

                buffer.Data = (ModBadgeUniforms)state;
                shader.BindUniformBlock(@"m_RitsuModBadgeParameters", buffer);
            }
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private record struct ModBadgeUniforms
        {
            public UniformVector4 Colour1;
            public UniformVector4 Colour2;
            public UniformVector4 Colour3;
            public UniformVector4 Shape;
            public UniformVector4 State;
            public UniformVector4 Extra;
        }
    }
}
