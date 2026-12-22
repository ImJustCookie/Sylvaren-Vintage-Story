#version 330 core

uniform sampler2D scene;
uniform sampler2D depthTex;
uniform float strength;
uniform float time;
uniform vec2 lens;
uniform float zNear;
uniform float zFar;

in vec2 uv;

out vec4 outColor;

const float reach = 48.0;
const float band = 7.0;
const float pulseEvery = 7.0;
const vec3 cold = vec3(0.70, 0.82, 0.90);
const vec3 mist = vec3(0.16, 0.21, 0.26);
const vec3 shade = vec3(0.01, 0.03, 0.05);
const vec3 sheen = vec3(0.62, 0.86, 0.88);

float distanceAt(vec2 at)
{
    float d = texture(depthTex, at).r * 2.0 - 1.0;
    float z = 2.0 * zNear * zFar / (zFar + zNear - d * (zFar - zNear));
    return min(z * length(vec3((at * 2.0 - 1.0) * lens, 1.0)), reach * 4.0);
}

float hash(vec2 p)
{
    return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

float noise(vec2 p)
{
    vec2 i = floor(p);
    vec2 f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}

void main(void)
{
    float fx = smoothstep(0.0, 1.0, strength);
    vec2 fromCentre = uv - 0.5;
    float rim = length(fromCentre * vec2(1.0, 0.8)) * 2.0;
    float edge = smoothstep(0.55, 1.15, rim);

    vec2 sway = vec2(sin(uv.y * 9.0 + time * 0.7), cos(uv.x * 7.0 - time * 0.55)) * 0.008 * edge * edge * fx;
    vec2 at = clamp(uv + sway, 0.0, 1.0);
    vec3 colour = texture(scene, at).rgb;
    float dist = distanceAt(at);

    float grown = 1.0 - (1.0 - strength) * (1.0 - strength);
    float front = grown * (reach + band);
    float reached = min(dist, reach);
    float inside = 1.0 - smoothstep(front - band, front, reached);
    vec2 px = 1.0 / vec2(textureSize(depthTex, 0));
    float around = distanceAt(at + vec2(px.x, 0.0)) + distanceAt(at - vec2(px.x, 0.0)) + distanceAt(at + vec2(0.0, px.y)) + distanceAt(at - vec2(0.0, px.y));
    float crease = abs(around - 4.0 * dist) / max(dist, 0.5);
    float line = smoothstep(0.04, 0.35, crease) * (1.0 - smoothstep(reach * 0.6, reach * 1.4, dist)) * (1.0 - edge);

    float wave = fract(time / pulseEvery);
    float pulse = exp(-pow((reached - wave * reach * 1.3) / 2.5, 2.0)) * (1.0 - wave) * (1.0 - step(reach, dist));

    float luma = dot(colour, vec3(0.2126, 0.7152, 0.0722));
    vec3 vision = cold * (pow(luma, 0.75) * 0.78 + 0.05);
    vision = mix(vision, colour * 0.55, 0.07);
    vision *= mix(1.3, 0.85, smoothstep(2.0, 24.0, dist));
    vision = mix(vision, mist, smoothstep(6.0, reach, dist) * 0.5);
    float veil = noise(vec2(uv.x * 2.5 + time * 0.02, uv.y * 6.0 - time * 0.01)) * noise(uv * vec2(5.0, 3.0) - time * 0.015);
    vision += sheen * veil * step(reach, dist) * 0.12;
    vision += sheen * line * (0.3 + 0.8 * pulse);
    vision += sheen * pulse * 0.035;

    float ring = exp(-pow((reached - front) / 1.6, 2.0)) * sin(3.14159 * strength) * (1.0 - step(reach, dist));
    float trail = smoothstep(front - band * 2.5, front, reached) * inside * (1.0 - fx);
    vec3 result = mix(colour, vision, inside) + sheen * (ring * 0.45 + trail * 0.08);

    float breath = 0.5 + 0.5 * sin(time * 1.05);
    float smoke = noise(fromCentre * 3.5 + vec2(time * 0.05, -time * 0.035)) * 0.6 + noise(fromCentre * 7.0 - vec2(time * 0.08, time * 0.03)) * 0.4;
    float vignette = smoothstep(0.45 + 0.08 * breath, 1.3, rim + smoke * 0.18);
    result = mix(result, shade, vignette * 0.8 * fx);
    result += mist * smoothstep(0.6, 1.0, smoke) * edge * 0.35 * fx;

    outColor = vec4(result, 1.0);
}
