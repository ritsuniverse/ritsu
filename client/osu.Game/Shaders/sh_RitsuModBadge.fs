// Copyright (c) 2026 Ritsu contributors. Licensed under the MIT Licence.

// Ritsu: a mod mastery badge, ported from the mockup previews/mods-badges.html of the shared workspace (v13).
// The sprite is larger than the badge: the pill sits in the middle, and the space around it holds the outline, gems, glow, ring and particles.
// Tiers add up: 0 grey with a coloured dot, 1 one colour, 2 the mod's pattern, 3 that pattern animated with an inner edge,
// 4 a detached outline and particles around, 5 two gems on the outline and particles inside, 6 a glow and a passing shine, 7 a rotating ring.
// Distances are in the drawable's units; k scales them with the badge's height (44 at full size, like the mockup).

#ifndef RITSU_MOD_BADGE_FS
#define RITSU_MOD_BADGE_FS

#undef HIGH_PRECISION_VERTEX
#define HIGH_PRECISION_VERTEX

#include "sh_Utils.h"
#include "sh_Masking.h"
#include "sh_TextureWrapping.h"

layout(location = 2) in highp vec2 v_TexCoord;

layout(std140, set = 0, binding = 0) uniform m_RitsuModBadgeParameters
{
    highp vec4 g_Colour1;   // dark
    highp vec4 g_Colour2;   // main
    highp vec4 g_Colour3;   // light
    highp vec4 g_Shape;     // xy: sprite size, zw: pill size
    highp vec4 g_State;     // x: seconds, y: tier, z: style, w: seed
    highp vec4 g_Extra;     // x: hue in turns (Ritsu mods), y: particle kind, zw: the pill's centre from the sprite's centre
};

layout(set = 1, binding = 0) uniform lowp texture2D m_Texture;
layout(set = 1, binding = 1) uniform lowp sampler m_Sampler;

layout(location = 0) out vec4 o_Colour;

const highp float TAU = 6.28318530718;

const int STYLE_GRADIENT = 0;
const int STYLE_STRIPES = 1;
const int STYLE_LAVA = 2;
const int STYLE_CRACKS = 3;
const int STYLE_WAVE = 4;
const int STYLE_MIST = 5;
const int STYLE_SPOTLIGHT = 6;
const int STYLE_PULSE = 7;
const int STYLE_GRID = 8;
const int STYLE_HOLO = 9;

const int PARTICLES_TWINKLE = 0;
const int PARTICLES_SMOKE = 1;
const int PARTICLES_SHARDS = 2;

highp float hash12(highp vec2 p)
{
    highp vec3 p3 = fract(vec3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return fract((p3.x + p3.y) * p3.z);
}

highp vec2 hash22(highp vec2 p)
{
    highp vec3 p3 = fract(vec3(p.xyx) * vec3(0.1031, 0.1030, 0.0973));
    p3 += dot(p3, p3.yzx + 33.33);
    return fract((p3.xx + p3.yz) * p3.zy);
}

highp float valueNoise(highp vec2 p)
{
    highp vec2 cell = floor(p);
    highp vec2 f = p - cell;
    highp vec2 s = f * f * (3.0 - 2.0 * f);

    highp float a = hash12(cell);
    highp float b = hash12(cell + vec2(1.0, 0.0));
    highp float c = hash12(cell + vec2(0.0, 1.0));
    highp float d = hash12(cell + vec2(1.0, 1.0));

    return mix(mix(a, b, s.x), mix(c, d, s.x), s.y);
}

highp float fbm(highp vec2 p)
{
    highp float sum = 0.0;
    highp float amplitude = 0.5;

    for (int o = 0; o < 4; o++)
    {
        sum += valueNoise(p) * amplitude;
        p = p * 2.03 + vec2(17.1, 9.2);
        amplitude *= 0.5;
    }

    return sum / 0.9375;
}

// Distance to the edge of a pill of half size h (negative inside).
highp float pillDistance(highp vec2 q, highp vec2 h)
{
    highp float r = h.y;
    highp vec2 d = abs(q) - vec2(h.x - r, 0.0);
    return length(max(d, 0.0)) + min(max(d.x, d.y), 0.0) - r;
}

highp vec3 hueColour(highp float hue)
{
    highp vec3 k = clamp(abs(fract(hue + vec3(0.0, 2.0 / 3.0, 1.0 / 3.0)) * 6.0 - 3.0) - 1.0, 0.0, 1.0);
    return k;
}

// The mockup's default fill: dark at the top, main colour a little past the middle, light at the bottom.
highp vec3 verticalGradient(highp float y, highp vec3 top, highp vec3 middle, highp vec3 bottom)
{
    return y < 0.55 ? mix(top, middle, y / 0.55) : mix(middle, bottom, (y - 0.55) / 0.45);
}

highp vec3 lavaRamp(highp float v, highp vec3 c1, highp vec3 c2, highp vec3 c3)
{
    highp vec3 crust = c1 * 0.45;
    if (v < 0.35) return mix(crust, c1, v / 0.35);
    if (v < 0.65) return mix(c1, c2, (v - 0.35) / 0.3);
    if (v < 0.88) return mix(c2, c3, (v - 0.65) / 0.23);
    return mix(c3, vec3(1.0, 0.97, 0.88), (v - 0.88) / 0.12);
}

// The mockup's magma colours (the same table as its SVG filter): crust, deep red, red, orange, pale yellow.
highp vec3 magmaRamp(highp float v)
{
    if (v < 0.375) return mix(vec3(0.110, 0.016, 0.016), vec3(0.431, 0.031, 0.031), v / 0.375);
    if (v < 0.625) return mix(vec3(0.431, 0.031, 0.031), vec3(0.831, 0.118, 0.118), (v - 0.375) / 0.25);
    if (v < 0.8) return mix(vec3(0.831, 0.118, 0.118), vec3(1.0, 0.416, 0.102), (v - 0.625) / 0.175);
    return mix(vec3(1.0, 0.416, 0.102), vec3(1.0, 0.824, 0.478), (v - 0.8) / 0.2);
}

// Distance to the nearest edge between Voronoi cells (the cracks of the rock).
highp float crackDistance(highp vec2 p)
{
    highp vec2 cell = floor(p);
    highp vec2 f = p - cell;
    highp float first = 8.0;
    highp float second = 8.0;

    for (int y = -1; y <= 1; y++)
    {
        for (int x = -1; x <= 1; x++)
        {
            highp vec2 o = vec2(float(x), float(y));
            highp vec2 point = o + hash22(cell + o) * 0.8 + 0.1;
            highp float d = length(point - f);

            if (d < first)
            {
                second = first;
                first = d;
            }
            else if (d < second)
                second = d;
        }
    }

    return second - first;
}

// The mod's own pattern inside the pill. u runs 0..1 across and down the pill, l is the same in units, t the animation time.
highp vec3 pattern(int style, highp vec2 u, highp vec2 l, highp vec2 pill, highp float t, highp float k, highp vec3 c1, highp vec3 c2, highp vec3 c3)
{
    if (style == STYLE_STRIPES)
    {
        highp vec3 colour = verticalGradient(u.y, mix(c2, c3, 0.35), c2, mix(c1, c2, 0.55));
        highp float period = 22.0 * k;
        highp float along = l.x + l.y * 0.40 - t * 14.0 * k;
        highp float distanceToLine = abs(fract(along / period) - 0.5) * period;
        return colour + vec3(0.32) * (1.0 - smoothstep(0.35 * k, 1.1 * k, distanceToLine));
    }

    if (style == STYLE_LAVA)
    {
        highp vec2 p = l / (26.0 * k);
        highp vec2 warp = vec2(fbm(p + vec2(t * 0.06, 0.0)), fbm(p + vec2(3.1, 1.7) - vec2(0.0, t * 0.05)));
        highp float v = fbm(p * 1.3 + warp * 1.4 + vec2(t * 0.09, t * 0.02));
        highp float crust = smoothstep(0.42, 0.30, fbm(p * 2.1 - vec2(t * 0.03, 0.0)));
        highp vec3 colour = lavaRamp(clamp((v - 0.2) / 0.65, 0.0, 1.0), c1, c2, c3);
        return mix(colour, c1 * 0.35, crust * 0.55);
    }

    if (style == STYLE_CRACKS)
    {
        // Like the mockup's "fissures": near-black rock, thin uneven cracks, and lava flowing inside them.
        highp vec2 p = l / (17.0 * k);
        highp float speckle = fbm(p * 4.5 + vec2(7.3, 2.1));
        highp vec3 colour = mix(vec3(0.063, 0.020, 0.020), vec3(0.173, 0.063, 0.063), smoothstep(0.35, 0.75, speckle));
        // Bent cell edges, so the cracks wander instead of running straight.
        highp vec2 bent = p + (vec2(fbm(p * 1.7), fbm(p * 1.7 + vec2(5.2, 1.3))) - 0.5) * 0.55;
        highp float edge = crackDistance(bent);
        highp float width = 0.05 + 0.05 * fbm(p * 2.3 + vec2(1.9, 4.4));
        highp float crack = 1.0 - smoothstep(width * 0.55, width, edge);
        highp float halo = 1.0 - smoothstep(0.0, width * 3.0, edge);
        // The lava in the cracks: the liquid lava's noise, moving along.
        highp vec2 q = l / (24.0 * k);
        highp float v = fbm(q * 1.4 + vec2(fbm(q + vec2(t * 0.08, 0.0)), fbm(q + vec2(2.7, 0.9) - vec2(0.0, t * 0.06))) * 1.3 + vec2(t * 0.12, 0.0));
        highp vec3 lava = magmaRamp(clamp((v - 0.12) / 0.6, 0.0, 1.0));
        colour = mix(colour, lava * 0.5, halo * 0.35);
        return mix(colour, lava, crack);
    }

    if (style == STYLE_WAVE)
    {
        // Ritsu's logo gradient: sky blue, lavender, pale pink.
        highp vec3 sky = vec3(0.373, 0.561, 0.910);
        highp vec3 lavender = vec3(0.541, 0.518, 0.918);
        highp vec3 pink = vec3(0.769, 0.529, 0.839);
        highp vec3 colour = u.x < 0.45 ? mix(sky, lavender, u.x / 0.45) : mix(lavender, pink, (u.x - 0.45) / 0.55);
        highp float wave1 = 0.62 + 0.08 * sin(l.x / (11.0 * k) + t * 2.1);
        highp float wave2 = 0.74 + 0.07 * sin(l.x / (8.0 * k) - t * 1.6 + 1.3);
        colour = mix(colour, vec3(1.0), 0.22 * smoothstep(wave1 - 0.02, wave1 + 0.02, u.y));
        colour = mix(colour, vec3(1.0), 0.16 * smoothstep(wave2 - 0.02, wave2 + 0.02, u.y));
        return colour;
    }

    if (style == STYLE_MIST)
    {
        highp vec3 colour = verticalGradient(u.y, c1, c2, c3) * 0.92;
        highp float fog = fbm(l / (18.0 * k) + vec2(t * 0.12, -t * 0.04));
        return mix(colour, c3, smoothstep(0.5, 0.85, fog) * 0.45);
    }

    if (style == STYLE_SPOTLIGHT)
    {
        highp vec3 colour = mix(c1, c2 * 0.35, u.y);
        highp float x = 0.5 + 0.34 * sin(t * 0.9);
        highp vec2 d = (u - vec2(x, 0.5)) * vec2(pill.x / (pill.y * 0.9), 1.0 / 0.7);
        highp float spot = 1.0 - smoothstep(0.0, 1.0, length(d));
        return colour + mix(c2, c3, spot) * spot * 1.1;
    }

    if (style == STYLE_PULSE)
    {
        highp vec3 colour = verticalGradient(u.y, c1, c2, c3);
        highp float distanceFromCentre = length((l - pill * 0.5) / k);
        highp float ring = fract(distanceFromCentre / 18.0 - t * 0.6);
        return colour + c3 * 0.35 * smoothstep(0.75, 0.95, ring) * (1.0 - smoothstep(0.95, 1.0, ring));
    }

    if (style == STYLE_GRID)
    {
        highp vec3 colour = verticalGradient(u.y, c1, c2, c3);
        highp vec2 cell = abs(fract((l + vec2(t * 6.0 * k, 0.0)) / (9.0 * k)) - 0.5) * 9.0 * k;
        highp float line = 1.0 - smoothstep(0.3 * k, 0.9 * k, min(cell.x, cell.y));
        return colour + vec3(0.16) * line;
    }

    if (style == STYLE_HOLO)
    {
        highp float hue = g_Extra.x + u.x * 0.45 - t * 0.08 + u.y * 0.1;
        highp vec3 colour = mix(hueColour(hue), vec3(1.0), 0.28);
        highp float sheen = exp(-pow((fract(u.x - t * 0.15) - 0.5) * 6.0, 2.0));
        return colour * 0.92 + vec3(0.18) * sheen;
    }

    highp vec3 colour = verticalGradient(u.y, c1, c2, c3);
    highp float sheen = exp(-pow((fract(u.x * 0.8 + u.y * 0.2 - t * 0.12) - 0.5) * 5.0, 2.0));
    return colour + vec3(0.1) * sheen;
}

// A particle: soft disc of radius r (alpha), with a brighter core for sparks.
highp float softDisc(highp vec2 p, highp float r)
{
    return exp(-dot(p, p) / max(r * r, 0.0001));
}

highp float star(highp vec2 p, highp float r)
{
    highp vec2 a = abs(p) / max(r, 0.0001);
    return clamp(exp(-a.x * 6.0) * exp(-a.y * 1.4) + exp(-a.y * 6.0) * exp(-a.x * 1.4) + exp(-dot(a, a) * 4.0), 0.0, 1.0);
}

highp float shard(highp vec2 p, highp float angle, highp float r)
{
    highp float c = cos(angle);
    highp float s = sin(angle);
    highp vec2 q = vec2(c * p.x - s * p.y, s * p.x + c * p.y);
    return 1.0 - smoothstep(0.0, 0.6, abs(q.x) / max(r * 0.45, 0.0001) + abs(q.y) / max(r, 0.0001) - 0.4);
}

// Particles around the pill (tier 4 on). Returns premultiplied colour.
highp vec4 outerParticles(highp vec2 q, highp vec2 h, highp float t, highp float k, int kind, int count, highp float seed, highp vec3 c3)
{
    highp vec4 sum = vec4(0.0);

    for (int i = 0; i < 24; i++)
    {
        if (i >= count)
            break;

        highp float fi = float(i) + seed * 13.0;
        highp float h1 = hash12(vec2(fi, 1.7));
        highp float h2 = hash12(vec2(fi, 5.3));
        highp float h3 = hash12(vec2(fi, 9.1));
        highp float h4 = hash12(vec2(fi, 12.9));

        if (kind == PARTICLES_SMOKE)
        {
            bool spark = i % 3 == 0;
            highp float life = spark ? 1.4 + h2 : 2.6 + 1.2 * h2;
            highp float phase = fract(t / life + h3);
            highp vec2 start = vec2(mix(-h.x * 0.85, h.x * 0.85, h1), -h.y + 3.0 * k);
            highp vec2 position = start + vec2((h4 - 0.5) * 20.0 * k * phase, -phase * (spark ? 30.0 + 14.0 * h4 : 22.0 + 16.0 * h4) * k);
            highp float fade = sin(phase * 3.14159);

            if (spark)
            {
                highp float a = softDisc(q - position, 1.1 * k) * fade;
                sum += vec4(mix(c3, vec3(1.0), 0.4), 1.0) * a * 0.9;
            }
            else
            {
                highp float radius = (4.0 + 4.0 * h2) * k * mix(0.6, 2.2, phase);
                highp float a = softDisc(q - position, radius) * fade * 0.38;
                sum += vec4(mix(c3, vec3(1.0), 0.35), 1.0) * a;
            }
        }
        else if (kind == PARTICLES_SHARDS)
        {
            highp float angle = h1 * TAU;
            highp vec2 direction = vec2(cos(angle), sin(angle));
            highp float life = 1.3 + h2 * 0.9;
            highp float phase = fract(t / life + h3);
            highp vec2 start = direction * vec2(h.x * 0.95, h.y * 1.05);
            highp vec2 position = start + direction * phase * (10.0 + 8.0 * h4) * k;
            highp float a = shard(q - position, angle + phase * 3.0, (3.0 + 3.0 * h4) * k) * sin(phase * 3.14159);
            sum += vec4(mix(c3, vec3(1.0), 0.3), 1.0) * a * 0.9;
        }
        else
        {
            highp float side = h2 < 0.5 ? -1.0 : 1.0;
            highp vec2 position = vec2(mix(-h.x - 6.0 * k, h.x + 6.0 * k, h1), side * (h.y + (3.0 + 9.0 * h3) * k));
            highp float life = 1.6 + 1.4 * h4;
            highp float phase = fract(t / life + h1);
            highp float a = star(q - position, (2.5 + 2.5 * h3) * k) * pow(sin(phase * 3.14159), 2.0);
            sum += vec4(mix(c3, vec3(1.0), 0.5), 1.0) * a * 0.85;
        }
    }

    return sum;
}

// Particles inside the pill (tier 5 on): bubbles in lava, falling debris for shards, sparkles otherwise. Premultiplied.
highp vec4 innerParticles(highp vec2 q, highp vec2 h, highp float t, highp float k, int kind, highp float seed, highp vec3 c3)
{
    highp vec4 sum = vec4(0.0);

    for (int i = 0; i < 7; i++)
    {
        highp float fi = float(i) + seed * 7.0 + 40.0;
        highp float h1 = hash12(vec2(fi, 2.3));
        highp float h2 = hash12(vec2(fi, 6.1));
        highp float h3 = hash12(vec2(fi, 8.7));
        highp float life = 2.0 + 1.5 * h2;
        highp float phase = fract(t / life + h3);
        highp float fade = sin(phase * 3.14159);
        highp float x = mix(-h.x * 0.8, h.x * 0.8, h1);

        if (kind == PARTICLES_SMOKE)
        {
            highp vec2 position = vec2(x, mix(h.y * 0.8, -h.y * 0.7, phase));
            highp float radius = (1.6 + 1.6 * h2) * k;
            highp float d = length(q - position);
            highp float rim = exp(-pow((d - radius) / (0.6 * k), 2.0)) + 0.25 * softDisc(q - position, radius);
            sum += vec4(mix(c3, vec3(1.0), 0.3), 1.0) * rim * fade * 0.7;
        }
        else if (kind == PARTICLES_SHARDS)
        {
            highp vec2 position = vec2(x, mix(-h.y * 0.9, h.y * 0.9, phase));
            highp float a = shard(q - position, h1 * TAU + phase * 4.0, (2.0 + 1.5 * h2) * k) * fade;
            sum += vec4(mix(c3, vec3(1.0), 0.4), 1.0) * a * 0.85;
        }
        else
        {
            highp vec2 position = vec2(x, mix(-h.y * 0.6, h.y * 0.6, h2) + sin(t + fi) * 2.0 * k);
            highp float a = star(q - position, (1.8 + 1.4 * h3) * k) * pow(fade, 2.0);
            sum += vec4(vec3(1.0), 1.0) * a * 0.75;
        }
    }

    return sum;
}

// Puts premultiplied colour b over premultiplied colour a.
highp vec4 over(highp vec4 a, highp vec4 b)
{
    return b + a * (1.0 - b.a);
}

void main(void)
{
    highp vec2 wrappedCoord = wrap(v_TexCoord, v_TexRect);

    highp vec2 size = g_Shape.xy;
    highp vec2 pill = g_Shape.zw;
    highp vec2 h = pill * 0.5;
    highp float k = pill.y / 44.0;

    highp float time = g_State.x;
    int tier = int(g_State.y + 0.5);
    int style = int(g_State.z + 0.5);
    highp float seed = g_State.w;
    int kind = int(g_Extra.y + 0.5);

    highp vec3 c1 = g_Colour1.rgb;
    highp vec3 c2 = g_Colour2.rgb;
    highp vec3 c3 = g_Colour3.rgb;

    highp vec2 uv = (v_TexCoord - v_TexRect.xy) / (v_TexRect.zw - v_TexRect.xy);
    highp vec2 q = uv * size - size * 0.5 - g_Extra.zw;
    highp vec2 l = q + h;
    highp vec2 u = l / pill;

    highp float d = pillDistance(q, h);
    highp float aa = max(fwidth(d), 0.0001);
    highp float inside = 1.0 - smoothstep(-aa, aa, d);

    // Below the pill: glow (6), rotating ring (7), detached outline (4).
    highp vec4 result = vec4(0.0);

    if (tier >= 6)
    {
        highp float glow = exp(-max(d, 0.0) / (7.0 * k)) * (0.42 + 0.08 * sin(time * 2.0));
        result = over(result, vec4(c3, 1.0) * glow * (1.0 - inside));
    }

    if (tier >= 7)
    {
        highp float ringDistance = abs(d - 7.5 * k);
        highp float ring = 1.0 - smoothstep(0.6 * k, 0.6 * k + aa, ringDistance);
        highp float angle = atan(q.y / h.y, q.x / h.x) / TAU;
        highp float arc1 = smoothstep(0.55, 1.0, fract(angle - time * 0.22));
        highp float arc2 = smoothstep(0.75, 1.0, fract(angle - time * 0.22 + 0.5));
        result = over(result, vec4(mix(c3, vec3(1.0), 0.35), 1.0) * ring * max(arc1, arc2 * 0.6));
    }

    if (tier >= 4)
    {
        highp float outline = 1.0 - smoothstep(0.75 * k, 0.75 * k + aa, abs(d - 3.25 * k));
        result = over(result, vec4(c3, 1.0) * outline * 0.75);
    }

    // The pill.
    highp vec3 colour;

    if (tier == 0)
    {
        colour = vec3(0.329, 0.271, 0.298);
        highp float tierDot = 1.0 - smoothstep(0.16 * pill.y - aa, 0.16 * pill.y + aa, length(l - vec2(h.y * 0.75, h.y)));
        colour = mix(colour, c2, tierDot);
    }
    else if (tier == 1)
        colour = c2;
    else
        colour = pattern(style, u, l, pill, tier >= 3 ? time : 0.0, k, c1, c2, c3);

    // Gloss on the upper half and a darker bottom edge, like the mockup.
    colour += vec3(0.26) * (1.0 - smoothstep(0.0, 0.46, u.y));
    colour *= 1.0 - 0.28 * smoothstep(pill.y - 2.0 * k, pill.y, l.y);

    if (tier >= 3)
    {
        highp float edge = 1.0 - smoothstep(1.6 * k, 2.2 * k, -d);
        colour = mix(colour, vec3(1.0), 0.5 * edge);
    }
    else
    {
        highp float edge = 1.0 - smoothstep(0.6 * k, 1.2 * k, -d);
        colour = mix(colour, vec3(1.0), 0.16 * edge);
    }

    highp vec4 pillColour = vec4(clamp(colour, 0.0, 1.0), 1.0);

    if (tier >= 5)
        pillColour = over(pillColour, innerParticles(q, h, time, k, kind, seed, c3));

    if (tier >= 6)
    {
        highp float sweep = fract(time / 3.4);
        highp float x = mix(-0.4, 1.4, smoothstep(0.0, 0.6, sweep));
        highp float shine = exp(-pow((u.x + (u.y - 0.5) * 0.35 - x) * 7.0, 2.0)) * 0.45;
        pillColour.rgb += vec3(shine);
    }

    result = over(result, vec4(clamp(pillColour.rgb, 0.0, 1.0), 1.0) * inside);

    // Gems on the outline, left and right (5).
    if (tier >= 5)
    {
        highp float pulse = 0.5 + 0.5 * sin(time * 2.6);

        for (int side = 0; side < 2; side++)
        {
            highp float sx = side == 0 ? -1.0 : 1.0;
            highp vec2 g = q - vec2(sx * (h.x + 3.25 * k), 0.0);
            highp float diamond = (abs(g.x) + abs(g.y)) - 6.2 * k;
            highp float fill = 1.0 - smoothstep(-aa, aa, diamond);
            highp float border = 1.0 - smoothstep(0.5 * k, 0.5 * k + aa, abs(diamond + 0.7 * k));
            highp float halo = exp(-max(diamond, 0.0) / (3.0 * k)) * (0.35 + 0.35 * (side == 0 ? pulse : 1.0 - pulse));
            highp vec3 gem = mix(vec3(1.0), mix(c3, c2, 0.5), smoothstep(-5.0 * k, 5.0 * k, g.x * sx + g.y));

            result = over(result, vec4(c3, 1.0) * halo * (1.0 - fill));
            result = over(result, vec4(mix(gem, vec3(1.0), border * 0.85), 1.0) * fill);
        }
    }

    // Particles around (4), more at 6 and 7.
    if (tier >= 4)
    {
        int count = kind == PARTICLES_SMOKE ? 9 : kind == PARTICLES_SHARDS ? 8 : 7;
        if (tier >= 7) count *= 2;
        else if (tier >= 6) count = count * 3 / 2;

        result = over(result, outerParticles(q, h, time, k, kind, count, seed, c3));
    }

    highp float alpha = clamp(result.a, 0.0, 1.0);
    highp vec3 straight = alpha > 0.0001 ? result.rgb / alpha : vec3(0.0);

    o_Colour = getRoundedColor(vec4(straight, alpha), wrappedCoord);
}

#endif
