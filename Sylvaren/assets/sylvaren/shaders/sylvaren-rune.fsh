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
uniform float time;
uniform float fade;
uniform float level;
uniform vec4 guide;
uniform int aimed;

in vec2 at;
in vec3 ray;
in vec4 cam;

const float deep = 2.0;

float half2(vec2 a) { a = floor(a); return fract(a.x / 2.0 + a.y * a.y * 0.75); }

// the heart's
float beat(float late)
{
    float t = mod(time - late, 2.8), a = t - 0.25, b = t - 0.70;
    return exp(-pow(a / (a < 0.0 ? 0.09 : 0.24), 2.0)) + 0.65 * exp(-pow(b / (b < 0.0 ? 0.10 : 0.42), 2.0));
}

bool cut(vec2 p) { return p.x >= 0.0 && p.y >= 0.0 && p.x < 32.0 && p.y < 32.0 && texelFetch(ink, ivec2(p), 0).r > 0.5; }

// where RuneCut has them
const vec2 places[7] = vec2[7](vec2(0.0, 11.0), vec2(10.0, 5.0), vec2(10.0, -5.0), vec2(0.0, -11.0), vec2(-10.0, -5.0), vec2(-10.0, 5.0), vec2(0.0));

// thin outlines as for clay forming, clear where one stroke can reach from under the chisel
float outline(vec2 p)
{
    float line = 0.0, thin = 0.8 * max(fwidth(p.x), fwidth(p.y));
    for (int i = 0; i < 7; i++)
    {
        vec2 q = abs(p - 16.0 - places[i]);
        float side = max(q.x, q.y), near = aimed < 0 ? 0.25 : distance(places[i], places[aimed]) < 12.0 ? 0.9 : 0.15;
        if (abs(side - 1.0) < thin) line = near * guide.a;
        else if (i == aimed && side < 1.0) line = 0.4 * guide.a;
    }
    return line;
}

vec4 over(vec4 top, vec4 under)
{
    float a = 1.0 - (1.0 - top.a) * (1.0 - under.a);
    return vec4((top.rgb * top.a + under.rgb * under.a * (1.0 - top.a)) / max(a, 0.001), a);
}

void main(void)
{
    vec2 at32 = (at + 0.5) * 32.0, p = floor(at32) + 0.5;
    if (half2(0.5 * p) * 0.25 + half2(p) >= fade * 1.25) discard;

    float full = smoothstep(0.985, 1.0, level), pulse = beat(0.12), glow = level * (0.66 + (0.16 + 0.22 * full) * pulse);
    vec3 low = tint * 0.045 + vec3(0.014, 0.016, 0.040), mid = tint * vec3(0.32, 0.25, 0.27) + vec3(0.010, 0.004, 0.014), high = mix(tint, vec3(1.0), 0.08) * 0.66;
    float line = guide.a > 0.0 ? outline(at32) : 0.0;
    outGlow = vec4(0.0, 0.0, 0.0, 1.0);
#if SSAOLEVEL > 0
    outGNormal = vec4(0.0, 0.0, 1.0, 1.0);
    outGPosition = vec4(cam.xyz, 1.0);
#endif
    // the bark itself, in the shade
    vec4 colour = vec4(0.0);
    if (cut(at32))
    {
        // down into the wood, until a wall or the bottom
        vec3 way = normalize(ray);
        vec2 slide = vec2(dot(way, right), way.y) / max(0.15, -dot(way, facing)), q = at32;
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
            // back to where it is met
            float open = z - deep / 26.0;
            for (int i = 0; i < 6; i++)
            {
                float middle = 0.5 * (open + z);
                if (cut(at32 + slide * middle)) open = middle;
                else z = middle;
            }
            q = at32 + slide * z;
            bool isFlat = cut(vec2(q.x, (at32 + slide * open).y));
            float shade = isFlat ? (slide.y < 0.0 ? 0.30 : 0.80) : 0.62;
            colour = over(vec4(mid, 0.6 * glow * z / deep), vec4(vec3(0.0), shade));
        }
        else
        {
            float t = clamp(glow, 0.0, 1.0);
            colour = over(vec4(t < 0.5 ? mix(low, mid, t * 2.0) : mix(mid, high, t * 2.0 - 1.0), smoothstep(0.0, 0.12, level)), vec4(vec3(0.0), 0.50));
        }
    }
    outColor = over(vec4(guide.rgb, line), colour);
    if (outColor.a == 0.0) discard;
}
