using NEXUS.Utilities;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace NEXUS.Graphics;

/// <summary>
/// Owns the GPU objects (one shader, one VAO, one streaming VBO) and draws batches of vertices.
/// Consecutive triangle/line/point submissions that share a model matrix are merged into one draw call.
/// All GPU buffers are created once; per frame we only stream new vertex data into the same VBO.
/// </summary>
public sealed class Renderer : IDisposable
{
    public const int VirtualWidth = 1600;
    public const int VirtualHeight = 900;

    private readonly Shader _shader;
    private readonly int _vao, _vbo;
    private readonly Matrix4 _projection;

    private Vertex[] _buf = new Vertex[1 << 15];
    private int _count;
    private PrimitiveType _mode;
    private Matrix4 _model = Matrix4.Identity;
    private float _pointSize = 1f;
    private Matrix4 _view = Matrix4.Identity;
    private float _alpha = 1f;
    private bool _additive;
    private bool _scissor;
    private bool _disposed;

    private int _fbW = 1, _fbH = 1, _vpX, _vpY, _vpW = 1, _vpH = 1;

    public Renderer()
    {
        _shader = Shader.FromResources("basic");

        _vao = GL.GenVertexArray();
        _vbo = GL.GenBuffer();
        GL.BindVertexArray(_vao);
        GL.BindBuffer(BufferTarget.ArrayBuffer, _vbo);
        GL.BufferData(BufferTarget.ArrayBuffer, _buf.Length * Vertex.SizeInBytes, IntPtr.Zero, BufferUsageHint.StreamDraw);

        // Vertex attributes: location 0 = position (2 floats), location 1 = colour (4 floats).
        GL.EnableVertexAttribArray(0);
        GL.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, Vertex.SizeInBytes, 0);
        GL.EnableVertexAttribArray(1);
        GL.VertexAttribPointer(1, 4, VertexAttribPointerType.Float, false, Vertex.SizeInBytes, 2 * sizeof(float));

        GL.Enable(EnableCap.Blend);
        GL.Enable(EnableCap.ProgramPointSize);
        GL.Enable(EnableCap.Multisample);
        GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);

        // Orthographic projection: 0..1600 left to right, 0..900 top to bottom.
        _projection = Matrix4.CreateOrthographicOffCenter(0f, VirtualWidth, VirtualHeight, 0f, -1f, 1f);
        CheckErrors("renderer setup");
    }

    private int _errorsLogged, _framesChecked;

    public int DrawCalls { get; private set; }

    /// <summary>Logs OpenGL errors (first few only) with the stage where they were noticed.</summary>
    public void CheckErrors(string stage)
    {
        if (_errorsLogged >= 8) return;
        var e = GL.GetError();
        while (e != ErrorCode.NoError && _errorsLogged < 8)
        {
            Logger.Warn($"OpenGL error {e} after {stage}");
            _errorsLogged++;
            e = GL.GetError();
        }
    }

    /// <summary>Virtual units -> framebuffer pixels.</summary>
    public float PixelScale => _vpW / (float)VirtualWidth;

    /// <summary>Keep the 16:9 virtual screen undistorted by letterboxing it in the window.</summary>
    public void Resize(int framebufferWidth, int framebufferHeight)
    {
        _fbW = Math.Max(1, framebufferWidth);
        _fbH = Math.Max(1, framebufferHeight);
        float scale = MathF.Min(_fbW / (float)VirtualWidth, _fbH / (float)VirtualHeight);
        _vpW = Math.Max(1, (int)(VirtualWidth * scale));
        _vpH = Math.Max(1, (int)(VirtualHeight * scale));
        _vpX = (_fbW - _vpW) / 2;
        _vpY = (_fbH - _vpH) / 2;
    }

    public void BeginFrame()
    {
        DrawCalls = 0;
        _count = 0;
        GL.Disable(EnableCap.ScissorTest);
        _scissor = false;

        GL.Viewport(0, 0, _fbW, _fbH);
        var bg = ColorPalette.Background;
        GL.ClearColor(bg.R, bg.G, bg.B, 1f);
        GL.Clear(ClearBufferMask.ColorBufferBit);
        GL.Viewport(_vpX, _vpY, _vpW, _vpH);

        _shader.Use();
        _view = Matrix4.Identity;
        _alpha = 1f;
        _additive = false;
        GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
        _shader.SetMatrix4("uProjection", _projection);
        _shader.SetMatrix4("uView", _view);
        _shader.SetFloat("uAlpha", _alpha);
    }

    public void EndFrame()
    {
        Flush();
        ClearClip();
        SetAdditive(false);
        if (_framesChecked < 600) { _framesChecked++; CheckErrors($"frame {_framesChecked}"); }
    }

    // ---------------------------------------------------------------- state

    public void SetView(in Matrix4 view)
    {
        Flush();
        _view = view;
        _shader.SetMatrix4("uView", _view);
    }

    public void SetGlobalAlpha(float alpha)
    {
        Flush();
        _alpha = alpha;
        _shader.SetFloat("uAlpha", alpha);
    }

    public void SetAdditive(bool additive)
    {
        if (_additive == additive) return;
        Flush();
        _additive = additive;
        GL.BlendFunc(BlendingFactor.SrcAlpha, additive ? BlendingFactor.One : BlendingFactor.OneMinusSrcAlpha);
    }

    /// <summary>Restrict drawing to a rectangle given in virtual units.</summary>
    public void SetClip(Rect r)
    {
        Flush();
        float s = PixelScale;
        int x = _vpX + (int)MathF.Floor(r.X * s);
        int w = (int)MathF.Ceiling(r.W * s);
        int h = (int)MathF.Ceiling(r.H * s);
        int y = _fbH - (_vpY + (int)MathF.Ceiling((r.Y + r.H) * s)); // GL origin is bottom-left
        GL.Enable(EnableCap.ScissorTest);
        GL.Scissor(x, y, Math.Max(1, w), Math.Max(1, h));
        _scissor = true;
    }

    public void ClearClip()
    {
        if (!_scissor) return;
        Flush();
        GL.Disable(EnableCap.ScissorTest);
        _scissor = false;
    }

    // ---------------------------------------------------------------- drawing

    public void Submit(PrimitiveType mode, ReadOnlySpan<Vertex> vertices, in Matrix4 model, float pointSize = 1f)
    {
        if (vertices.Length == 0) return;

        bool batchable = mode == PrimitiveType.Triangles || mode == PrimitiveType.Lines || mode == PrimitiveType.Points;
        if (!batchable)
        {
            // Strips, fans and loops cannot be merged with their neighbours.
            Flush();
            if (vertices.Length > _buf.Length) _buf = new Vertex[NextPow2(vertices.Length)];
            vertices.CopyTo(_buf);
            DrawBuffer(mode, vertices.Length, model, pointSize);
            return;
        }

        if (_count > 0 && (mode != _mode || !_model.Equals(model) || (mode == PrimitiveType.Points && _pointSize != pointSize)))
            Flush();

        if (_count + vertices.Length > _buf.Length)
        {
            Flush();
            if (vertices.Length > _buf.Length) _buf = new Vertex[NextPow2(vertices.Length)];
        }

        if (_count == 0)
        {
            _mode = mode;
            _model = model;
            _pointSize = pointSize;
        }
        vertices.CopyTo(_buf.AsSpan(_count));
        _count += vertices.Length;
    }

    public void Flush()
    {
        if (_count == 0) return;
        int n = _count;
        _count = 0;
        DrawBuffer(_mode, n, _model, _pointSize);
    }

    private void DrawBuffer(PrimitiveType mode, int count, in Matrix4 model, float pointSize)
    {
        bool points = mode == PrimitiveType.Points;
        _shader.SetMatrix4("uModel", model);
        _shader.SetInt("uIsPoint", points ? 1 : 0);
        _shader.SetFloat("uPointSize", points ? MathF.Max(1f, pointSize * PixelScale) : 1f);

        GL.BindVertexArray(_vao);
        GL.BindBuffer(BufferTarget.ArrayBuffer, _vbo);
        GL.BufferData(BufferTarget.ArrayBuffer, count * Vertex.SizeInBytes, _buf, BufferUsageHint.StreamDraw);
        GL.DrawArrays(mode, 0, count);
        DrawCalls++;
    }

    private static int NextPow2(int v)
    {
        int p = 1;
        while (p < v) p <<= 1;
        return p;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        GL.DeleteBuffer(_vbo);
        GL.DeleteVertexArray(_vao);
        _shader.Dispose();
    }
}
