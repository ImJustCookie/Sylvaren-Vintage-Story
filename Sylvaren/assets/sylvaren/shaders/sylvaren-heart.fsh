#version 330 core

layout(location = 0) out vec4 outColor;
layout(location = 1) out vec4 outGlow;
#if SSAOLEVEL > 0
layout(location = 2) out vec4 outGNormal;
layout(location = 3) out vec4 outGPosition;
#endif

uniform vec3 right;
uniform vec3 facing;
uniform vec3 tint;
uniform float size;
uniform float time;
uniform float fade;
uniform float full;
uniform float drift;

in vec2 at;
in vec3 ray;
in vec4 cam;

const int blobs = 3;

// smaller pixels in smaller hearts
float px = size > 1.0 ? 1.0 / 32.0 : size > 0.5 ? 1.0 / 48.0 : 1.0 / 96.0;

vec2 snap(vec2 p, float s) { return (floor(p / s) + 0.5) * s; }

float half2(vec2 a) { a = floor(a); return fract(a.x / 2.0 + a.y * a.y * 0.75); }
float dither() { vec2 a = floor(at / px); return half2(0.5 * a) * 0.25 + half2(a); }

// two knocks and a rest; late: seconds behind
float beat(float late)
{
    float t = mod(time - late, 2.8), a = t - 0.25, b = t - 0.70;
    return exp(-pow(a / (a < 0.0 ? 0.09 : 0.24), 2.0)) + 0.65 * exp(-pow(b / (b < 0.0 ? 0.10 : 0.42), 2.0));
}

// from dark to light in a few tones
vec3 ramp(float t)
{
    t = floor(clamp(t, 0.0, 1.0) * 6.0 + dither() * 0.95) / 6.0;
    vec3 low = tint * 0.045 + vec3(0.014, 0.016, 0.040), mid = tint * vec3(0.32, 0.25, 0.27) + vec3(0.010, 0.004, 0.014), high = mix(tint, vec3(1.0), 0.08) * 0.66;
    return t < 0.5 ? mix(low, mid, t * 2.0) : mix(mid, high, t * 2.0 - 1.0);
}

float ball(vec3 q, vec3 c, float r) { return length(q - c) - r; }

float melt(float a, float b, float k) { float h = max(k - abs(a - b), 0.0) / k; return min(a, b) - h * h * k * 0.25; }

// slow to leave, slow to come
float sway(float t) { float s = sin(t); return s * (1.25 - 0.25 * s * s); }

// what is left of a blob: they go one after the other, the last one stays as an ember
float left(float k) { return mix(k < 0.5 ? 0.46 : 0.0, 1.0, smoothstep(k * 0.26 - 0.12, k * 0.26 + 0.42, full)); }

// distance to the blobs, each parts in two and closes again; z goes inwards, 1 is the radius
float wax(vec3 q)
{
    float d = 9.0;
    for (int i = 0; i < blobs; i++)
    {
        float k = float(i), much = left(k), part = (0.04 + 0.36 * smoothstep(-0.35, 0.75, sin(drift * (0.36 + 0.05 * k) + k * 1.9))) * much, a = k * 1.3 + drift * 0.12;
        if (much < 0.05) continue;
        // little wax stays low
        vec3 c = vec3(0.44 * sin(k * 2.1 + 0.5 + drift * 0.09) * (0.35 + 0.65 * much), mix(-0.62, -0.28, full) + 0.44 * sway(drift * (0.16 + 0.02 * k) + k * 1.6) * (0.25 + 0.75 * full), 0.60 + 0.25 * cos(k * 2.6)), way = part * vec3(cos(a), sin(a), 0.3 * sin(k));
        float r = 0.37 * much - 0.30 * part + 0.022 * beat(0.06 * k) + 0.02 * sin(k * 4.0);
        d = melt(d, melt(ball(q, c + way, r), ball(q, c - way, r), 0.34), 0.30);
    }
    return d;
}

void main(void)
{
    // the same round of pixels as the frame
    if (length(snap(at, 1.0 / 16.0)) > size || dither() >= fade * 1.25) discard;

    vec2 pixel = snap(at, px);
    vec3 look = normalize(ray + right * (pixel.x - at.x) + vec3(0.0, pixel.y - at.y, 0.0));
    vec2 slide = vec2(dot(look, right), look.y) / max(0.12, -dot(look, facing));
    vec3 way = normalize(vec3(slide / (1.0 + 0.35 * length(slide)), 1.0)), q = vec3(pixel / size, 0.0);

    float gone = 0.0, d = 1.0, near = 1.0, b = beat(0.0);
    for (int i = 0; i < 30 && d >= 0.008 && gone <= 2.0; i++)
    {
        d = wax(q + way * gone);
        near = min(near, d);
        gone += d * 0.85;
    }

    float light;
    if (d < 0.03)
    {
        vec3 hit = q + way * gone;
        vec2 e = vec2(0.03, 0.0);
        vec3 n = normalize(vec3(wax(hit + e.xyy) - d, wax(hit + e.yxy) - d, wax(hit + e.yyx) - d));
        light = 0.45 - 0.35 * hit.y + 0.12 * dot(n, normalize(vec3(-0.45, 0.75, -0.60))) - 0.05 * hit.z + 0.16 * b;
    }
    else light = (0.19 + 0.10 * b) * exp(-near * 8.0) + 0.05 * (0.2 - q.y);

    outColor = vec4(ramp(light * mix(0.75, 1.0, smoothstep(0.0, 0.7, full))), 1.0);
    outGlow = vec4(0.0, 0.0, 0.0, 1.0);
#if SSAOLEVEL > 0
    outGNormal = vec4(0.0, 0.0, 1.0, 1.0);
    outGPosition = vec4(cam.xyz, 1.0);
#endif
}
