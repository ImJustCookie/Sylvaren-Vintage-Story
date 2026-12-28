#version 330 core

uniform sampler2D depthTex;
uniform sampler2D ground;
uniform vec2 lens;
uniform vec2 depth;
uniform mat4 toWorld;
uniform vec3 eye;
uniform float time;
uniform float reach;
uniform float day;
uniform float front;
uniform float strength;

in vec2 uv;

out vec4 outColor;

const float turn = 5.6, speed = 7.0;
const vec3 pale = vec3(0.60, 0.60, 0.55);

float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }

float noise(vec2 p)
{
    vec2 i = floor(p), f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y);
}

float knock(float t, float rise, float fall)
{
    float x = t / (t < 0.0 ? rise : fall);
    return exp(-x * x);
}

void main(void)
{
    float z = depth.y / (texture(depthTex, uv).r * 2.0 - 1.0 + depth.x);
    if (z > 160.0) discard;
    vec3 p = eye + (toWorld * vec4((uv * 2.0 - 1.0) * lens * z, -z, 1.0)).xyz;
    float far = length(p.xz - 0.5);
    if (far > reach) discard;

    // a hair further, or a face falls in the block in front
    vec3 q = p + normalize(p - eye) * 0.02;
    vec4 here = texelFetch(ground, ivec2(floor(q.xz)) + 64, 0) * 255.0;
    float up = q.y - (here.r - 16.0);
    if (here.r < 0.5 || up < -2.5 || up > (here.g > 0.5 ? 0.02 : 0.95)) discard;

    float away = far - 3.0 * (noise(p.xz * 0.13) - 0.5) - 0.6 * (noise(p.xz * 0.4) - 0.5), light = 0.0;
    for (int i = 0; i < 3; i++) light += 0.6 * knock((time - 0.5 + float(i) * turn) * speed - away, 2.6, 4.2);
    // a heart broke: one great wave, and the land goes dark behind it
    if (front >= 0.0)
    {
        float behind = front - away, edge = 1.0 - smoothstep(reach * 0.85, reach * 1.08, far);
        light = 3.6 * knock(behind, 0.4 + reach * 0.02, 0.8 + reach * 0.07) + 0.9 * knock(behind - reach * 0.22, reach * 0.05, reach * 0.1);
        light *= edge * strength * (up > 0.02 ? 0.7 : 1.0);
        float dark = 0.5 * smoothstep(0.0, 1.0 + reach * 0.08, behind) * (1.0 - smoothstep(reach * 0.2, reach * 0.8, behind)) * edge * strength;
        outColor = vec4(pale * light * mix(0.09, 0.22, day) + (hash(gl_FragCoord.xy) - 0.5) / 255.0 * step(0.01, light), dark);
        return;
    }
    light *= (1.0 - smoothstep(reach * 0.45, reach, far)) * smoothstep(1.0, 4.0, far) * (up > 0.02 ? 0.7 : 1.0);

    // less than one step of colour, or a slow fade shows bands
    outColor = vec4(pale * light * mix(0.06, 0.2, day) + (hash(gl_FragCoord.xy) - 0.5) / 255.0 * step(0.01, light), 1.0);
}
