#version 330 core

// Per-vertex data: 2D position and RGBA vertex color.
layout(location = 0) in vec2 aPos;
layout(location = 1) in vec4 aColor;

// Transformation matrices (set from C#, uploaded with transpose = true). OpenTK matrices use the
// row-vector convention, so points are multiplied on the LEFT: v * Model * View * Projection.
//   Model      : object space -> world space  (scale, rotate, translate, reflect, shear)
//   View       : world space  -> screen space (camera pan and zoom)
//   Projection : screen space -> clip space   (orthographic 1600 x 900)
uniform mat4 uModel;
uniform mat4 uView;
uniform mat4 uProjection;
uniform float uPointSize;

out vec4 vColor;

void main()
{
    vColor = aColor;
    gl_Position = vec4(aPos, 0.0, 1.0) * uModel * uView * uProjection;
    gl_PointSize = uPointSize;
}
