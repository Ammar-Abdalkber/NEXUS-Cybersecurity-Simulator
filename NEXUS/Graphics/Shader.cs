using System.Reflection;
using NEXUS.Utilities;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace NEXUS.Graphics;

public sealed class ShaderException : Exception
{
    public ShaderException(string message) : base(message) { }
}

/// <summary>Compiles, links and wraps a GLSL program. Compile and link errors are never hidden.</summary>
public sealed class Shader : IDisposable
{
    private readonly Dictionary<string, int> _uniforms = new();
    private bool _disposed;

    public int Handle { get; }
    public string Name { get; }

    public Shader(string name, string vertexSource, string fragmentSource)
    {
        Name = name;
        int vs = Compile(ShaderType.VertexShader, vertexSource, name + ".vert");
        int fs;
        try { fs = Compile(ShaderType.FragmentShader, fragmentSource, name + ".frag"); }
        catch { GL.DeleteShader(vs); throw; }

        Handle = GL.CreateProgram();
        GL.AttachShader(Handle, vs);
        GL.AttachShader(Handle, fs);
        GL.LinkProgram(Handle);
        GL.GetProgram(Handle, GetProgramParameterName.LinkStatus, out int ok);

        GL.DetachShader(Handle, vs);
        GL.DetachShader(Handle, fs);
        GL.DeleteShader(vs);
        GL.DeleteShader(fs);

        if (ok == 0)
        {
            string log = GL.GetProgramInfoLog(Handle);
            GL.DeleteProgram(Handle);
            throw new ShaderException($"Shader program '{name}' failed to link:\n{log}");
        }
        string linkInfo = GL.GetProgramInfoLog(Handle);
        if (!string.IsNullOrWhiteSpace(linkInfo)) Logger.Warn($"Shader '{name}' link message: {linkInfo.Trim()}");
        Logger.Info($"Shader '{name}' compiled and linked.");
    }

    public static Shader FromResources(string name)
        => new(name, ReadResource($"Shaders.{name}.vert"), ReadResource($"Shaders.{name}.frag"));

    private static string ReadResource(string logicalName)
    {
        var asm = Assembly.GetExecutingAssembly();
        using var stream = asm.GetManifestResourceStream(logicalName)
            ?? throw new ShaderException($"Embedded shader '{logicalName}' is missing from the build.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private static int Compile(ShaderType type, string source, string label)
    {
        int id = GL.CreateShader(type);
        GL.ShaderSource(id, source);
        GL.CompileShader(id);
        GL.GetShader(id, ShaderParameter.CompileStatus, out int ok);
        if (ok == 0)
        {
            string log = GL.GetShaderInfoLog(id);
            GL.DeleteShader(id);
            throw new ShaderException($"Shader '{label}' failed to compile:\n{log}");
        }
        string info = GL.GetShaderInfoLog(id);
        if (!string.IsNullOrWhiteSpace(info)) Logger.Warn($"Shader '{label}' compiler message: {info.Trim()}");
        return id;
    }

    public void Use() => GL.UseProgram(Handle);

    private int Location(string uniform)
    {
        if (_uniforms.TryGetValue(uniform, out int loc)) return loc;
        loc = GL.GetUniformLocation(Handle, uniform);
        if (loc < 0) Logger.Warn($"Uniform '{uniform}' not found in shader '{Name}' (optimised out?).");
        _uniforms[uniform] = loc;
        return loc;
    }

    public void SetMatrix4(string uniform, in Matrix4 value)
    {
        var m = value;
        // OpenTK matrices are row-major with the row-vector convention. transpose = true makes GLSL see the
        // same rows, so "vec * matrix" in the shader equals "vector * matrix" in C#.
        GL.UniformMatrix4(Location(uniform), true, ref m);
    }

    public void SetFloat(string uniform, float value) => GL.Uniform1(Location(uniform), value);
    public void SetInt(string uniform, int value) => GL.Uniform1(Location(uniform), value);

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        GL.DeleteProgram(Handle);
    }
}
