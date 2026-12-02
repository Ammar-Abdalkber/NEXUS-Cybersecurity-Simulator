#version 330 core

in vec4 vColor;
out vec4 FragColor;

uniform float uAlpha;   // global fade (screen transitions)
uniform int uIsPoint;   // 1 while drawing GL_POINTS: makes them round and soft

void main()
{
    float a = vColor.a * uAlpha;
    if (uIsPoint == 1)
    {
        float d = length(gl_PointCoord - vec2(0.5));
        if (d > 0.5) discard;
        a *= 1.0 - smoothstep(0.2, 0.5, d);
    }
    FragColor = vec4(vColor.rgb, a);
}
