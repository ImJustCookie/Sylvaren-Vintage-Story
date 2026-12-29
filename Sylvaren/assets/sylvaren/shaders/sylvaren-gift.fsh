#version 330 core

layout(location = 0) out vec4 outColor;

uniform vec3 tint;
uniform vec2 screen;
uniform float time;
uniform float closed;  // how far it comes from the edges
uniform float sweep;   // the last blow, under 0 before it
uniform float pulse;

in vec2 uv;

// as many pixels from top to bottom
const float rows = 180.0;

float half2(vec2 a) { a = floor(a); return fract(a.x / 2.0 + a.y * a.y * 0.75); }
float dither(vec2 a) { return half2(0.25 * a) * 0.0625 + half2(0.5 * a) * 0.25 + half2(a); }

// the lamp's own tones
vec3 ramp(float t)
{
    vec3 low = tint * 0.045 + vec3(0.014, 0.016, 0.040), mid = tint * vec3(0.32, 0.25, 0.27) + vec3(0.010, 0.004, 0.014), high = mix(tint, vec3(1.0), 0.08) * 0.66;
    return t < 0.5 ? mix(low, mid, t * 2.0) : mix(mid, high, t * 2.0 - 1.0);
}

float melt(float a, float b, float k) { float h = max(k - abs(a - b), 0.0) / k; return min(a, b) - h * h * k * 0.25; }

// blobs of wax that drift along the edges
float wax(vec2 p, vec2 edge)
{
    float d = 9.0;
    for (int i = 0; i < 9; i++)
    {
        float k = float(i), a = k * 0.698 + 0.22 * sin(time * 0.5 + k * 2.4);
        vec2 c = edge * vec2(cos(a), sin(a)) * (1.36 - 0.50 * closed + 0.07 * sin(time * 0.8 + k * 1.7));
        d = melt(d, length(p - c) - (0.16 + 0.08 * sin(k * 4.0) + 0.26 * closed), 0.45);
    }
    return d;
}

void main(void)
{
    vec2 cell = floor(uv * screen / screen.y * rows), p = (cell + 0.5) / rows * 2.0, edge = vec2(screen.x / screen.y, 1.0);
    p -= edge;
    float grain = dither(cell), far = length(p / edge), d = wax(p, edge);
    // thick in the corners, a thin haze towards the middle
    float much = smoothstep(0.22, -0.18, d) * smoothstep(0.0, 0.25, closed);
    much = max(much, smoothstep(1.65 - 1.65 * closed, 2.0 - 1.35 * closed, far));

    float ring = 0.0;
    if (sweep >= 0.0)
    {
        // it leaves with the ring
        float at = 1.75 * (1.0 - (1.0 - sweep) * (1.0 - sweep)), off = length(p) / 1.35 - at;
        ring = (off < 0.0 ? smoothstep(-0.30, 0.0, off) : smoothstep(0.05, 0.0, off)) * (1.0 - 0.5 * sweep);
        much = max(off > 0.0 ? much : 0.0, ring);
    }
    if (much <= grain * 0.97 + 0.03) discard;

    float light = 0.30 + 0.55 * smoothstep(0.05, -0.35, d) + 0.15 * pulse + 0.8 * ring;
    light = floor(clamp(light, 0.0, 1.0) * 5.0 + grain * 0.95) / 5.0;
    outColor = vec4(ramp(light), 0.88);
}
