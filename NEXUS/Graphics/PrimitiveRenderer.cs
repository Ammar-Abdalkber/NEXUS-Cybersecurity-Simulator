using OpenTK.Graphics.OpenGL4;

namespace NEXUS.Graphics;

/// <summary>
/// One method per OpenGL primitive type. Every call uses the current matrix of <see cref="Stack"/>
/// as the model matrix, which the vertex shader applies on the GPU.
/// </summary>
public sealed class PrimitiveRenderer
{
    public PrimitiveRenderer(Renderer renderer) => Renderer = renderer;

    public Renderer Renderer { get; }
    public MatrixStack Stack { get; } = new();

    /// <summary>GL_POINTS: size is in virtual units (drawn as round soft dots).</summary>
    public void Points(ReadOnlySpan<Vertex> v, float size = 2f) => Renderer.Submit(PrimitiveType.Points, v, Stack.Current, size);

    /// <summary>GL_LINES: every two vertices form an independent segment.</summary>
    public void Lines(ReadOnlySpan<Vertex> v) => Renderer.Submit(PrimitiveType.Lines, v, Stack.Current);

    /// <summary>GL_LINE_STRIP: connected polyline.</summary>
    public void LineStrip(ReadOnlySpan<Vertex> v) => Renderer.Submit(PrimitiveType.LineStrip, v, Stack.Current);

    /// <summary>GL_LINE_LOOP: closed polyline (outlines).</summary>
    public void LineLoop(ReadOnlySpan<Vertex> v) => Renderer.Submit(PrimitiveType.LineLoop, v, Stack.Current);

    /// <summary>GL_TRIANGLES: every three vertices form a triangle.</summary>
    public void Triangles(ReadOnlySpan<Vertex> v) => Renderer.Submit(PrimitiveType.Triangles, v, Stack.Current);

    /// <summary>GL_TRIANGLE_STRIP: each new vertex forms a triangle with the previous two (rings, bars, ribbons).</summary>
    public void TriangleStrip(ReadOnlySpan<Vertex> v) => Renderer.Submit(PrimitiveType.TriangleStrip, v, Stack.Current);

    /// <summary>GL_TRIANGLE_FAN: all triangles share the first vertex (discs, glows, polygons).</summary>
    public void TriangleFan(ReadOnlySpan<Vertex> v) => Renderer.Submit(PrimitiveType.TriangleFan, v, Stack.Current);
}
