#version 330 core

layout(location = 0) in vec3 vertex;

uniform mat4 projection;
uniform mat4 view;
uniform vec3 centre;
uniform vec3 right;
uniform float size;
uniform vec2 arm;  // where it goes in, and how far forward the game draws it

out vec2 at;
out vec3 ray;
out vec4 cam;

void main(void)
{
    at = vertex.xy * size;
    cam = view * vec4(centre + right * at.x + vec3(0.0, at.y, 0.0), 1.0);
    // from the eye, the view starts at the feet
    ray = transpose(mat3(view)) * cam.xyz;
    gl_Position = projection * cam;
    if (arm.x > 0.0)
    {
        vec4 cut = projection * vec4(0.0, 0.0, -arm.x, 1.0);
        gl_Position.z = (cut.z / cut.w + 2.0 * arm.y) * gl_Position.w;
    }
}
