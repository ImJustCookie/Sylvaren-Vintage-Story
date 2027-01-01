#version 330 core

layout(location = 0) in vec3 vertex;

out vec2 uv;

void main(void)
{
    gl_Position = vec4(vertex.xy, 0.0, 1.0);
    uv = vertex.xy * 0.5 + 0.5;
}
