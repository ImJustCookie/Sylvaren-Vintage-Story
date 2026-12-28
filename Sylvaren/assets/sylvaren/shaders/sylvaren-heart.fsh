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
uniform float awake;
uniform int strokes;  // arcs 0-5, spokes 6-11
uniform int marks;    // three bits a dot
uniform vec2 middle;
uniform float ink;
uniform float written;
uniform vec4 turns[12];  // start, length, backwards

in vec2 at;
in vec3 ray;
in vec4 cam;

const int blobs = 3;

// smaller pixels in the lamp of a small heart
float px = size > 0.5 ? 1.0 / 48.0 : 1.0 / 96.0;

// the name is written in the pixels of the blocks' own textures
const float texel = 1.0 / 32.0;
float wide = size > 1.0 ? 2.0 : 1.0, dots = size > 1.5 ? 3.0 : size > 1.0 ? 2.0 : 1.0;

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

// the seven dots of a name: up, aside, and half up
vec3 grid = size > 1.5 ? vec3(32.0, 28.0, 16.0) : size > 1.0 ? vec3(22.0, 19.0, 11.0) : size > 0.5 ? vec3(14.0, 12.0, 7.0) : vec3(8.0, 7.0, 4.0);

vec2 spot(int n) { return n == 6 ? vec2(0.0) : n == 0 ? vec2(0.0, grid.x) : n == 3 ? vec2(0.0, -grid.x) : vec2(n < 3 ? grid.y : -grid.y, n == 1 || n == 5 ? grid.z : -grid.z); }

// ties go one way, the same on both sides
bool line(vec2 p, vec2 a, vec2 b)
{
    vec2 d = b - a, o = p - a;
    bool flatter = abs(d.x) >= abs(d.y);
    float t = flatter ? o.x / d.x : o.y / d.y, off = flatter ? o.y - t * d.y : (o.x - t * d.x) * (p.x + a.x + b.x < 0.0 ? -1.0 : 1.0);
    return t >= 0.0 && t <= 1.0 && off > -0.5 && off <= wide - 0.5;
}

// is the chisel past this point of a stroke; t: 0 to 1 along it
bool past(int i, float t) { t = clamp(t, 0.0, 1.0); return written >= turns[i].x + turns[i].y * (turns[i].z > 0.5 ? 1.0 - t : t) - 0.001; }

// a mark comes with the first stroke that ends on it
bool there(int n)
{
    float first = 9.0;
    for (int i = 0; i < 12; i++)
    {
        if ((strokes >> i & 1) == 0) continue;
        bool from = n == i % 6, to = n == (i < 6 ? (i + 1) % 6 : 6);
        if (from || to) first = min(first, turns[i].x + (from == turns[i].z > 0.5 ? turns[i].y : 0.0));
    }
    return written >= min(first, 1.0) - 0.001;
}

// near: how far the closest stroke is, as far as it is written
bool inked(vec2 on, out float near)
{
    float r, turn;
    vec2 p = floor(on / texel) + floor(middle * grid.x + 0.5);
    bool found = false;
    near = 99.0;
    r = length(p);
    turn = mod(atan(p.x, p.y) / 1.0471976 + 6.0, 6.0);
    for (int i = 0; i < 12; i++)
    {
        if ((strokes >> i & 1) == 0) continue;
        int m = i % 6;
        vec2 a = spot(m), b = i < 6 ? spot((m + 1) % 6) : vec2(0.0);
        float done = clamp(dot(p - a, b - a) / dot(b - a, b - a), 0.0, 1.0), d = length(p - a - (b - a) * done);
        if (i < 6)
        {
            float t = mod(turn - float(m) + 3.0, 6.0) - 3.0;
            done = t;
            bool along = t > -0.05 && t < 1.05;
            d = along ? abs(r - grid.x - 0.1) : min(length(p - a), length(p - b));
            if (along && d <= 0.52 * wide && past(i, t)) found = true;
        }
        else if (line(p, a, b) && past(i, dot(p - a, b - a) / dot(b - a, b - a))) found = true;
        if (past(i, done)) near = min(near, d);
    }
    for (int n = 0; n < 7; n++)
    {
        int kind = marks >> n * 3 & 7;
        if (kind == 0) continue;
        vec2 from = abs(p - spot(n)), o = floor(from / dots + 0.5);
        float side = max(o.x, o.y), sum = o.x + o.y;
        // always a gap around
        if (kind == 1 ? side <= 2.0 : side <= 3.0 && sum <= 4.0) found = false;
        if (kind == 1 ? side <= 1.0 : side <= 2.0 && sum <= 3.0 && (kind == 2 || side > 1.0 || kind == 4 && side < 0.5)) found = there(n);
        if (there(n)) near = min(near, max(0.0, kind == 1 ? max(from.x, from.y) - 1.5 * dots + 0.5 : length(from) - 2.6 * dots));
    }
    near *= texel;
    return found;
}

const float chunk = 1.0 / 16.0;

// half the width of the groove
float groove = texel * (wide + 0.1);

// where the wood is gone: a groove along the strokes, then voxel after voxel
bool isOpen(vec2 p)
{
    float near;
    inked(p, near);
    if (near <= groove) return true;
    if (awake <= 0.0) return false;
    ivec2 c = ivec2(floor(p / chunk));
    uint n = uint(c.x + 64) * 374761393u + uint(c.y + 64) * 668265263u;
    n = (n ^ n >> 13) * 1274126177u;
    inked(snap(p, chunk), near);
    return awake > 0.03 + 0.72 * min(1.0, near / (0.7 * size)) + 0.23 * float(n >> 16 & 1023u) / 1023.0;
}

void main(void)
{
    // the same round of pixels as the frame
    if (length(snap(at, 1.0 / 16.0)) > size || dither() >= fade * 1.25) discard;

    // the lamp and the name lie under a layer of wood
    vec3 eye = normalize(ray);
    vec2 lean = vec2(dot(eye, right), eye.y) / max(0.12, -dot(eye, facing));
    lean /= 1.0 + 0.35 * length(lean);
    float deep = min(groove, chunk), away;
    bool name = inked(at + lean * deep, away);
#if SSAOLEVEL > 0
    outGNormal = vec4(0.0, 0.0, 1.0, 1.0);
    outGPosition = vec4(cam.xyz, 1.0);
#endif
    outGlow = vec4(0.0, 0.0, 0.0, 1.0);
    if (awake < 1.0)
    {
        if (!isOpen(at))
        {
            // the edge above a hole is a little darker
            if (!isOpen(at - vec2(0.0, 0.5 * texel))) discard;
            outColor = vec4(0.0, 0.0, 0.0, 0.3 * ink);
            return;
        }
        for (int i = 1; i <= 8; i++)
        {
            vec2 p = at + lean * deep * float(i) / 8.0;
            if (isOpen(p)) continue;
            // the cut side is the wood behind, in the shade
            bool level = isOpen(vec2(p.x, at.y));
            float shade = !level ? 0.45 : lean.y > 0.0 ? 0.60 : 0.25;
            outColor = vec4(0.0, 0.0, 0.0, (shade + 0.025 * float(i)) * ink);
            return;
        }
    }
    if (name)
    {
        outGlow.r = 0.4 * ink * fade;
        outColor = vec4(1.0, 1.0, 1.0, ink);
        return;
    }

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

    vec3 colour = ramp(light * mix(0.75, 1.0, smoothstep(0.0, 0.7, full)));

    // darker around the name, so that it reads
    outColor = vec4(colour * (1.0 - 0.55 * exp(-away * 26.0)), awake > 0.0 ? 1.0 : ink);
}
