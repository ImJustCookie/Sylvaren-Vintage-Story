#version 330 core

layout(location = 0) in vec3 vertex;
layout(location = 1) in vec2 uvIn;
layout(location = 2) in vec4 tintIn;

uniform mat4 projection;
uniform mat4 view;

out vec2 uv;
out vec4 tint;
out vec4 cam;

void main(void)
{
    uv = uvIn;
    tint = tintIn;
    cam = view * vec4(vertex, 1.0);
    gl_Position = projection * cam;
}
