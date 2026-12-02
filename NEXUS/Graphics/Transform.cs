using OpenTK.Mathematics;

namespace NEXUS.Graphics;

/// <summary>
/// Transformation matrices. OpenTK uses the ROW-vector convention, so  v' = v * A * B  applies
/// A first and then B. Typical object transform: Scale * Rotation * Translation
/// (scale about the origin, rotate about the origin, finally move into place).
/// </summary>
public static class Transform
{
    public static Matrix4 Translation(float x, float y) => Matrix4.CreateTranslation(x, y, 0f);
    public static Matrix4 Rotation(float radians) => Matrix4.CreateRotationZ(radians);
    public static Matrix4 Scale(float sx, float sy) => Matrix4.CreateScale(sx, sy, 1f);
    public static Matrix4 Scale(float s) => Matrix4.CreateScale(s, s, 1f);

    /// <summary>Mirror about the Y axis (flipX) and/or the X axis (flipY): a scale by -1.</summary>
    public static Matrix4 Reflection(bool flipX, bool flipY)
        => Matrix4.CreateScale(flipX ? -1f : 1f, flipY ? -1f : 1f, 1f);

    /// <summary>x' = x + shx * y ,  y' = y + shy * x.</summary>
    public static Matrix4 Shear(float shx, float shy)
        => new(1f, shy, 0f, 0f,
               shx, 1f, 0f, 0f,
               0f, 0f, 1f, 0f,
               0f, 0f, 0f, 1f);

    public static Matrix4 Trs(float x, float y, float rotation, float sx, float sy)
        => Scale(sx, sy) * Rotation(rotation) * Translation(x, y);

    public static Matrix4 RotationAbout(float cx, float cy, float radians)
        => Translation(-cx, -cy) * Rotation(radians) * Translation(cx, cy);
}

/// <summary>
/// Stack of model matrices. Push(local) makes "local, then everything already on the stack"
/// the current matrix, so children automatically inherit the transform of their parents.
/// </summary>
public sealed class MatrixStack
{
    private readonly Matrix4[] _stack = new Matrix4[64];
    private int _top;

    public MatrixStack() => _stack[0] = Matrix4.Identity;

    public Matrix4 Current => _stack[_top];
    public int Depth => _top;

    public void Push(in Matrix4 local)
    {
        if (_top + 1 >= _stack.Length) throw new InvalidOperationException("Matrix stack overflow.");
        _stack[_top + 1] = local * _stack[_top];
        _top++;
    }

    public void Pop()
    {
        if (_top == 0) throw new InvalidOperationException("Matrix stack underflow.");
        _top--;
    }

    public void Reset() => _top = 0;
}

/// <summary>
/// Hierarchical animation: a node has its own local transform and a list of children.
/// Rendering pushes the local matrix, draws the node, renders the children, then pops.
/// </summary>
public sealed class SceneNode
{
    public float X, Y, Rotation;
    public float ScaleX = 1f, ScaleY = 1f;
    public Action<ShapeRenderer>? Draw;
    public List<SceneNode> Children { get; } = new();

    public Matrix4 Local => Transform.Trs(X, Y, Rotation, ScaleX, ScaleY);

    public SceneNode Add(SceneNode child)
    {
        Children.Add(child);
        return child;
    }

    public void Render(ShapeRenderer shapes)
    {
        shapes.Push(Local);
        Draw?.Invoke(shapes);
        for (int i = 0; i < Children.Count; i++) Children[i].Render(shapes);
        shapes.Pop();
    }
}
