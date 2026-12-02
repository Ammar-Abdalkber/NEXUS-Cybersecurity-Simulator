namespace NEXUS.Audio;

/// <summary>Sound sources used by the music tracks. Each one renders one sample per call.</summary>
internal sealed class Kick
{
    private float _t = 99f, _phase;

    public void Trigger() { _t = 0f; _phase = 0f; }

    public float Next()
    {
        if (_t > 0.5f) return 0f;
        float f = 44f + 90f * MathF.Exp(-_t * 30f);
        _phase += f / Dsp.Fs;
        float body = MathF.Sin(Dsp.TwoPi * _phase) * MathF.Exp(-_t * 7f);
        float click = MathF.Exp(-_t * 400f) * 0.5f;
        _t += 1f / Dsp.Fs;
        return (body + click) * 0.95f;
    }
}

internal sealed class Snare
{
    private readonly Noise _n = new(12345u);
    private readonly Svf _f = new();
    private float _t = 99f, _phase;

    public void Trigger() { _t = 0f; _phase = 0f; }

    public float Next()
    {
        if (_t > 0.35f) return 0f;
        _f.Process(_n.Next(), 2200f, 0.8f);
        _phase += 185f / Dsp.Fs;
        float noise = _f.Band * MathF.Exp(-_t * 17f) * 1.6f;
        float tone = MathF.Sin(Dsp.TwoPi * _phase) * MathF.Exp(-_t * 28f) * 0.5f;
        _t += 1f / Dsp.Fs;
        return noise + tone;
    }
}

internal sealed class Hat
{
    private readonly Noise _n;
    private float _t = 99f, _prev, _decay = 60f, _vel = 1f;

    public Hat(uint seed) => _n = new Noise(seed);

    public void Trigger(bool open, float velocity = 1f)
    {
        _t = 0f;
        _decay = open ? 11f : 60f;
        _vel = velocity;
    }

    public float Next()
    {
        if (_t > 0.45f) return 0f;
        float n = _n.Next();
        float hp = n - _prev; // first difference: keeps only the high frequencies
        _prev = n;
        _t += 1f / Dsp.Fs;
        return hp * MathF.Exp(-_t * _decay) * 0.5f * _vel;
    }
}

internal sealed class Crash
{
    private readonly Noise _n = new(777u);
    private readonly Svf _f = new();
    private float _t = 99f;

    public void Trigger() => _t = 0f;

    public float Next()
    {
        if (_t > 2.5f) return 0f;
        _f.Process(_n.Next(), 6500f, 0.7f);
        _t += 1f / Dsp.Fs;
        return _f.High * MathF.Exp(-_t * 2.2f) * 0.45f;
    }
}

/// <summary>Mono bass: saw + sine sub through a plucked low-pass filter.</summary>
internal sealed class Bass
{
    private readonly Osc _saw = new(), _sub = new();
    private readonly Svf _f = new();
    private float _freq, _t, _len, _decay = 2f;
    private bool _on;

    public void Trigger(float midi, float lengthSeconds, float decay = 2.2f)
    {
        _freq = Dsp.Hz(midi);
        _t = 0f;
        _len = lengthSeconds;
        _decay = decay;
        _on = true;
    }

    public float Next()
    {
        if (!_on) return 0f;
        if (_t > _len + 0.08f) { _on = false; return 0f; }
        float a = _t < 0.004f ? _t / 0.004f : 1f;
        float rel = _t > _len ? MathF.Max(0f, 1f - (_t - _len) / 0.08f) : 1f;
        float amp = a * rel * MathF.Exp(-_t * _decay);
        float cutoff = 170f + 1300f * MathF.Exp(-_t * 12f);
        _f.Process(_saw.Saw(_freq), cutoff, 1.3f);
        float s = _f.Low * 0.75f + _sub.Sine(_freq) * 0.85f;
        _t += 1f / Dsp.Fs;
        return s * amp;
    }
}

/// <summary>Plucked pulse-wave arpeggio voice.</summary>
internal sealed class Arp
{
    private readonly Osc _o = new();
    private readonly Svf _f = new();
    private float _freq, _t = 99f, _decay = 9f, _bright = 4200f;

    public void Trigger(float midi, float decay, float brightness)
    {
        _freq = Dsp.Hz(midi);
        _t = 0f;
        _decay = decay;
        _bright = brightness;
    }

    public float Next()
    {
        if (_t > 0.6f) return 0f;
        float pwm = 0.42f + 0.1f * MathF.Sin(_t * 18f);
        float cutoff = 500f + _bright * MathF.Exp(-_t * 14f);
        _f.Process(_o.Pulse(_freq, pwm), cutoff, 1.1f);
        float amp = MathF.Min(1f, _t / 0.002f) * MathF.Exp(-_t * _decay);
        _t += 1f / Dsp.Fs;
        return _f.Low * amp;
    }
}

/// <summary>Singing lead: two detuned saws, vibrato that grows in, soft envelope.</summary>
internal sealed class Lead
{
    private readonly Osc _a = new(), _b = new();
    private readonly Svf _f = new();
    private float _freq, _t, _len;
    private bool _on;

    public void Trigger(float midi, float lengthSeconds)
    {
        _freq = Dsp.Hz(midi);
        _t = 0f;
        _len = lengthSeconds;
        _on = true;
    }

    public float Next()
    {
        if (!_on) return 0f;
        const float release = 0.22f;
        if (_t > _len + release) { _on = false; return 0f; }
        float vib = 1f + 0.0065f * MathF.Sin(Dsp.TwoPi * 5.4f * _t) * MathF.Min(1f, _t / 0.3f);
        float f = _freq * vib;
        float s = _a.Saw(f * 0.9965f) + _b.Saw(f * 1.0035f);
        float attack = MathF.Min(1f, _t / 0.025f);
        float rel = _t > _len ? MathF.Max(0f, 1f - (_t - _len) / release) : 1f;
        float sustain = 0.72f + 0.28f * MathF.Exp(-_t * 3f);
        _f.Process(s * 0.5f, 1800f + 2600f * MathF.Exp(-_t * 5f), 1.2f);
        _t += 1f / Dsp.Fs;
        return _f.Low * attack * rel * sustain;
    }
}

/// <summary>Warm detuned-saw pad. Notes glide smoothly from chord to chord (no clicks).</summary>
internal sealed class Pad
{
    private const int Slots = 4;
    private static readonly float[] DetuneL = { 0.99482f, 1.00116f, 1.00637f };
    private static readonly float[] DetuneR = { 0.99363f, 0.99884f, 1.00518f };

    private readonly float[] _target = new float[Slots], _cur = new float[Slots];
    private readonly Osc[] _oscL = new Osc[Slots * 3], _oscR = new Osc[Slots * 3];
    private readonly Svf _fl = new(), _fr = new();

    public Pad()
    {
        for (int i = 0; i < _oscL.Length; i++)
        {
            _oscL[i] = new Osc();
            _oscR[i] = new Osc();
        }
    }

    public void SetChord(ReadOnlySpan<int> midi)
    {
        for (int i = 0; i < Slots; i++)
        {
            float f = Dsp.Hz(midi[Math.Min(i, midi.Length - 1)]);
            _target[i] = f;
            if (_cur[i] <= 0f) _cur[i] = f;
        }
    }

    public void Next(float cutoff, out float l, out float r)
    {
        float sl = 0f, sr = 0f;
        for (int i = 0; i < Slots; i++)
        {
            _cur[i] += (_target[i] - _cur[i]) * 0.0009f;
            float amp = i == 0 ? 1f : 0.8f;
            for (int d = 0; d < 3; d++)
            {
                sl += _oscL[i * 3 + d].Saw(_cur[i] * DetuneL[d]) * amp;
                sr += _oscR[i * 3 + d].Saw(_cur[i] * DetuneR[d]) * amp;
            }
        }
        _fl.Process(sl * 0.09f, cutoff, 0.9f);
        _fr.Process(sr * 0.09f, cutoff, 0.9f);
        l = _fl.Low;
        r = _fr.Low;
    }
}
