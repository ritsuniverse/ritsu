// Copyright (c) 2026 Ritsu contributors. Licensed under the MIT Licence.

using System.Collections.Generic;
using osu.Framework.Extensions.Color4Extensions;
using osuTK.Graphics;

namespace osu.Game.Graphics.RitsuBadges
{
    /// <summary>
    /// How a mod mastery badge looks: its text, colours (dark, main, light), pattern and particles.
    /// The colours and choices come from the mockup previews/mods-badges.html of the shared workspace (v13).
    /// </summary>
    public sealed record ModBadgeStyle(string Key, string Label, string Name, Color4 Dark, Color4 Main, Color4 Light,
                                       ModBadgePattern Pattern, ModBadgeParticles Particles, bool GhostLabel = false, float Hue = 0)
    {
        private static ModBadgeStyle style(string key, string label, string name, string dark, string main, string light,
                                           ModBadgePattern pattern, ModBadgeParticles particles = ModBadgeParticles.Twinkle, bool ghost = false, float hue = 0)
            => new ModBadgeStyle(key, label, name, Color4Extensions.FromHex(dark), Color4Extensions.FromHex(main), Color4Extensions.FromHex(light), pattern, particles, ghost, hue);

        private static ModBadgeStyle ritsuMod(string key, string name, float hueDegrees)
            => style(key, key, name, @"3a1a5a", @"b06cff", @"7fe0ff", ModBadgePattern.Holographic, hue: hueDegrees / 360f);

        private static readonly Dictionary<string, ModBadgeStyle> styles = new Dictionary<string, ModBadgeStyle>
        {
            [@"NM"] = style(@"NM", @"NM", @"No Mod", @"2c2f6e", @"8a84ea", @"e3d4ff", ModBadgePattern.Wave),
            [@"EZ"] = style(@"EZ", @"EZ", @"Easy", @"0f4a37", @"2fbf8f", @"8ff5d0", ModBadgePattern.Gradient),
            [@"HR"] = style(@"HR", @"HR", @"Hard Rock", @"4a0613", @"e0314a", @"ff8a9a", ModBadgePattern.Stripes, ModBadgeParticles.Shards),
            [@"DT"] = style(@"DT", @"DT", @"Double Time and Nightcore", @"7a1a00", @"ff7a00", @"ffcf5c", ModBadgePattern.Lava, ModBadgeParticles.Smoke),
            [@"HT"] = style(@"HT", @"HT", @"Half Time and Daycore", @"1d2a55", @"6f86d6", @"cfdcff", ModBadgePattern.Gradient),
            [@"HD"] = style(@"HD", @"HD", @"Hidden", @"241258", @"7c4dff", @"d2c0ff", ModBadgePattern.Mist, ghost: true),
            [@"FL"] = style(@"FL", @"FL", @"Flashlight", @"0b0907", @"a07a2a", @"ffe9a0", ModBadgePattern.Spotlight),
            [@"NF"] = style(@"NF", @"NF", @"No Fail", @"123a6e", @"3d8fe8", @"c8e4ff", ModBadgePattern.Pulse),
            [@"SD"] = style(@"SD", @"SD", @"Sudden Death", @"3a0d00", @"d9431a", @"ffa05c", ModBadgePattern.Stripes, ModBadgeParticles.Shards),
            [@"PF"] = style(@"PF", @"PF", @"Perfect", @"5a4300", @"f2bd1d", @"fff3a8", ModBadgePattern.Gradient),
            [@"RX"] = style(@"RX", @"RX", @"Relax", @"06404a", @"17c7c0", @"a6fff2", ModBadgePattern.Gradient),
            [@"AP"] = style(@"AP", @"AP", @"Autopilot", @"202a88", @"5b6bff", @"c2c9ff", ModBadgePattern.Grid),
            [@"SO"] = style(@"SO", @"SO", @"Spun Out", @"4a1736", @"f06aa8", @"ffc8e2", ModBadgePattern.Gradient),
            [@"CG"] = ritsuMod(@"CG", @"Circle Generation", 0),
            [@"DCY"] = ritsuMod(@"DCY", @"Decoy Circles", 36),
            [@"DFK"] = ritsuMod(@"DFK", @"Directional Flicks", 72),
            [@"HST"] = ritsuMod(@"HST", @"Streamline", 108),
            [@"MC"] = ritsuMod(@"MC", @"Miss Challenge", 144),
            [@"NL"] = ritsuMod(@"NL", @"No Sliding", 180),
            [@"HFR"] = ritsuMod(@"HFR", @"One Eye", 216),
            [@"RSL"] = ritsuMod(@"RSL", @"Reversed Sliders", 252),
            [@"SA"] = ritsuMod(@"SA", @"Spacing Adjust", 288),
            [@"SOT"] = ritsuMod(@"SOT", @"Spacing Overtime", 324),
            [@"DTHD"] = style(@"DTHD", @"DT HD", @"Spectral lava", @"170936", @"7b3dff", @"e2d0ff", ModBadgePattern.Lava, ModBadgeParticles.Smoke, ghost: true),
            [@"DTHR"] = style(@"DTHR", @"DT HR", @"Magma", @"3a0508", @"e0314a", @"ffb347", ModBadgePattern.Cracks, ModBadgeParticles.Smoke),
            [@"HRHD"] = style(@"HRHD", @"HR HD", @"Ghost blade", @"3a0820", @"a51a4c", @"d9b8ff", ModBadgePattern.Stripes, ModBadgeParticles.Shards, ghost: true),
            [@"DTHDHR"] = style(@"DTHDHR", @"DT HD HR", @"Spectral blaze", @"10041d", @"c02a7a", @"e6c8ff", ModBadgePattern.Lava, ModBadgeParticles.Smoke, ghost: true),
            [@"HTHD"] = style(@"HTHD", @"HT HD", @"Frozen mist", @"1b1f4a", @"7d86d9", @"ece6ff", ModBadgePattern.Mist, ghost: true),
            [@"EZHD"] = style(@"EZHD", @"EZ HD", @"Undergrowth", @"0b2f2c", @"2fa889", @"cbbcff", ModBadgePattern.Mist, ghost: true),
            [@"HDFL"] = style(@"HDFL", @"HD FL", @"Darkness", @"040308", @"3a1f7a", @"c8aaff", ModBadgePattern.Spotlight, ghost: true),
        };

        public static ModBadgeStyle For(string key) => styles.TryGetValue(key, out var found)
            ? found
            : style(key, key, key, @"2e262a", @"6b5a62", @"d8c8d0", ModBadgePattern.Gradient);
    }

    /// <summary>The pattern drawn in the badge from tier 2 on (the <c>STYLE_*</c> values of sh_RitsuModBadge.fs).</summary>
    public enum ModBadgePattern
    {
        Gradient = 0,
        Stripes = 1,
        Lava = 2,
        Cracks = 3,
        Wave = 4,
        Mist = 5,
        Spotlight = 6,
        Pulse = 7,
        Grid = 8,
        Holographic = 9,
    }

    /// <summary>The particles from tier 4 on (the <c>PARTICLES_*</c> values of sh_RitsuModBadge.fs).</summary>
    public enum ModBadgeParticles
    {
        Twinkle = 0,
        Smoke = 1,
        Shards = 2,
    }
}
