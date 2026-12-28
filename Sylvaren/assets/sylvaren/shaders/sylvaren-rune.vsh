#version 330 core

layout(location = 0) in vec3 vertex;

uniform mat4 projection;
uniform mat4 view;
uniform vec3 centre;
uniform vec3 right;
uniform float size;

out vec2 at;
out vec3 ray;
out vec4 cam;

void main(void)
{
    at = vertex.xy * size;
    ray = centre + right * at.x + vec3(0.0, at.y, 0.0);
    cam = view * vec4(ray, 1.0);
    gl_Position = projection * cam;
}
