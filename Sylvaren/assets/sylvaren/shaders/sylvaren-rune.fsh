#version 330 core

layout(location = 0) out vec4 outColor;
layout(location = 1) out vec4 outGlow;
#if SSAOLEVEL > 0
layout(location = 2) out vec4 outGNormal;
layout(location = 3) out vec4 outGPosition;
#endif

uniform sampler2D ink;
uniform vec3 right;
uniform vec3 facing;
uniform vec3 tint;
uniform vec3 lit;
uniform float size;
uniform float time;
uniform float fade;
uniform float level;
uniform float guides;

in vec2 at;
in vec3 ray;
in vec4 cam;

const float deep = 2.6;

float half2(vec2 a) { a = floor(a); return fract(a.x / 2.0 + a.y * a.y * 0.75); }

// long fibres
float grain(vec2 p) { p = floor(p); return fract(sin(dot(vec2(p.x, floor(p.y / 3.0)), vec2(12.9, 78.2))) * 43758.5); }

// the heart's
float beat(float late)
{
    float t = mod(time - late, 2.8), a = t - 0.25, b = t - 0.70;
    return exp(-pow(a / (a < 0.0 ? 0.09 : 0.24), 2.0)) + 0.65 * exp(-pow(b / (b < 0.0 ? 0.10 : 0.42), 2.0));
}

bool cut(vec2 p) { return p.x >= 0.0 && p.y >= 0.0 && p.x < 32.0 && p.y < 32.0 && texelFetch(ink, ivec2(p), 0).r > 0.5; }

// nicks where a chisel can go, for who aims one here: dark above, light below
float nick(vec2 p)
{
    for (int i = 0; i < 7; i++)
    {
        vec2 q = p - 16.0 - (i < 6 ? floor(11.0 * vec2(sin(float(i) * 1.0471976), cos(float(i) * 1.0471976)) + 0.5) : vec2(0.0));
        if (abs(q.x) < 1.0 && abs(q.y) < 1.0) return q.y > 0.0 ? 0.24 : 0.85;
    }
    return 0.0;
}

const vec3 bare = vec3(0.31, 0.255, 0.225);

void main(void)
{
    vec2 at32 = (at / size * 0.5 + 0.5) * 32.0, p = floor(at32) + 0.5;
    if (half2(0.5 * p) * 0.25 + half2(p) >= fade * 1.25) discard;

    float full = smoothstep(0.985, 1.0, level), pulse = beat(0.12), glow = level * (0.66 + (0.16 + 0.22 * full) * pulse);
    vec3 low = tint * 0.045 + vec3(0.014, 0.016, 0.040), mid = tint * vec3(0.32, 0.25, 0.27) + vec3(0.010, 0.004, 0.014), high = mix(tint, vec3(1.0), 0.08) * 0.66;
    vec3 wood = bare * (0.8 + 0.4 * grain(p)) * lit, colour;
    if (!cut(at32))
    {
        // the edge of the cut: light catches the lower lip, the upper one is worn dark
        bool under = cut(at32 + vec2(0.0, 1.0)), over = cut(at32 - vec2(0.0, 1.0)), side = cut(at32 + vec2(1.0, 0.0)) || cut(at32 - vec2(1.0, 0.0));
        float hint = guides > 0.5 ? nick(p) : 0.0;
        if (!under && !over && !side && hint == 0.0) discard;
        colour = wood * (under ? 0.78 : over ? 0.26 : side ? 0.46 : hint);
    }
    else
    {
        // down into the wood, until a wall or the bottom
        vec3 way = normalize(ray);
        vec2 slide = vec2(dot(way, right), way.y) / max(0.15, -dot(way, facing)), q = at32;
        slide /= 1.0 + 0.35 * length(slide);
        float z = 0.0;
        bool wall = false;
        for (int i = 0; i < 26 && !wall; i++)
        {
            z += deep / 26.0;
            q = at32 + slide * z;
            wall = !cut(q);
        }
        if (wall)
        {
            bool isFlat = floor((q - slide * deep / 26.0).y) != floor(q.y);
            colour = bare * lit * (isFlat ? (slide.y < 0.0 ? 0.85 : 0.22) : 0.45) * (1.0 - 0.45 * z / deep) * (0.85 + 0.3 * grain(q)) + mid * glow * z / deep * 0.9;
        }
        else
        {
            float t = clamp(glow, 0.0, 1.0);
            vec3 dark = bare * lit * 0.24 * (0.8 + 0.4 * grain(q)) * (cut(q + vec2(0.0, 1.0)) ? 1.0 : 0.6);
            colour = mix(dark, t < 0.5 ? mix(low, mid, t * 2.0) : mix(mid, high, t * 2.0 - 1.0), smoothstep(0.0, 0.12, level));
        }
    }
    outColor = vec4(colour, 1.0);
    outGlow = vec4(0.0, 0.0, 0.0, 1.0);
#if SSAOLEVEL > 0
    outGNormal = vec4(0.0, 0.0, 1.0, 1.0);
    outGPosition = vec4(cam.xyz, 1.0);
#endif
}
