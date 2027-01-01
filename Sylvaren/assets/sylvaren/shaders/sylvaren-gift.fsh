#version 330 core

layout(location = 0) out vec4 outColor;

uniform vec3 tint;
uniform vec2 screen;
uniform float time;
uniform float near;     // 1 at the last blow
uniform float pulse;
uniform float blow;     // the last one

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

void main(void)
{
    vec2 cell = floor(uv * screen / screen.y * rows), edge = vec2(screen.x / screen.y, 1.0), p = (cell + 0.5) / rows * 2.0 - edge, q = p / edge;
    q *= q;
    // 1 on the edges, a little more in the corners, never quite still
    float grain = dither(cell), far = sqrt(sqrt(dot(q, q)));
    far += 0.05 * sin(p.x * 2.6 + time * 0.9 + sin(p.y * 1.7 - time * 0.5)) + 0.04 * sin(p.y * 3.7 - time * 1.1 + sin(p.x * 2.1 + time * 0.6));
    float much = smoothstep(1.02 - 0.72 * near, 1.42 - 0.50 * near, far);
    if (much <= grain * 0.97 + 0.03) discard;

    // light and dark drift through it
    vec2 drift = p + 0.35 * vec2(sin(p.y * 2.9 + time * 0.7), sin(p.x * 2.3 - time * 0.6));
    float shade = 0.5 + 0.3 * sin(drift.x * 3.4 - drift.y * 2.2 + time * 0.8) + 0.2 * sin(drift.x * 2.1 + drift.y * 5.3 - time * 1.1);
    float light = much * (0.02 + 0.95 * shade * shade) + 0.12 * pulse + 0.12 * blow;
    light = floor(clamp(light, 0.0, 1.0) * 5.0 + grain * 0.95) / 5.0;
    outColor = vec4(ramp(light), 0.92);
}
