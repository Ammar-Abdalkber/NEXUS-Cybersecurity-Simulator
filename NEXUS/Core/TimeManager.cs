namespace NEXUS.Core;

/// <summary>Frame timing. Delta is clamped so a long hitch cannot blow up animations.</summary>
public sealed class TimeManager
{
    private float _fpsAccumulator;
    private int _fpsFrames;

    public float Delta { get; private set; }
    public float Time { get; private set; }
    public float Fps { get; private set; }

    public void Update(double rawDelta)
    {
        Delta = (float)Math.Min(rawDelta, 0.1);
        Time += Delta;
        _fpsAccumulator += (float)rawDelta;
        _fpsFrames++;
        if (_fpsAccumulator >= 0.5f)
        {
            Fps = _fpsFrames / _fpsAccumulator;
            _fpsAccumulator = 0f;
            _fpsFrames = 0;
        }
    }
}
