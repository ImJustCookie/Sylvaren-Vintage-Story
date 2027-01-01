#version 330 core

layout(location = 0) out vec4 outColor;
layout(location = 1) out vec4 outGlow;
#if SSAOLEVEL > 0
layout(location = 2) out vec4 outGNormal;
layout(location = 3) out vec4 outGPosition;
#endif

in vec2 uv;
in vec4 tint;
in vec4 cam;

// five drawings side by side, nine pixels each
uniform sampler2D leaf;

void main(void)
{
    vec4 grey = texelFetch(leaf, ivec2(floor(uv * 9.0)), 0);
    if (grey.a < 0.5) discard;
    outColor = vec4(tint.rgb * grey.rgb, 1.0);
    outGlow = vec4(0.0, 0.0, 0.0, 1.0);
#if SSAOLEVEL > 0
    outGNormal = vec4(0.0, 0.0, 1.0, 1.0);
    outGPosition = vec4(cam.xyz, 1.0);
#endif
}
