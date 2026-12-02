namespace NEXUS.Audio;

/// <summary>Small DSP toolbox: oscillators, filter, delay, reverb. No allocations while rendering.</summary>
public static class Dsp
{
    public const float Fs = 44100f;
    public const float TwoPi = MathF.PI * 2f;

    public static float Hz(float midiNote) => 440f * MathF.Pow(2f, (midiNote - 69f) / 12f);

    /// <summary>Band-limiting correction for saw and pulse edges (removes most aliasing).</summary>
    public static float PolyBlep(float t, float dt)
    {
        if (t < dt)
        {
            t /= dt;
            return t + t - t * t - 1f;
        }
        if (t > 1f - dt)
        {
            t = (t - 1f) / dt;
            return t * t + t + t + 1f;
        }
        return 0f;
    }
}

public sealed class Osc
{
    private float _p;

    public float Saw(float freq)
    {
        float dt = freq / Dsp.Fs;
        _p += dt;
        if (_p >= 1f) _p -= 1f;
        return 2f * _p - 1f - Dsp.PolyBlep(_p, dt);
    }

    public float Pulse(float freq, float width)
    {
        float dt = freq / Dsp.Fs;
        _p += dt;
        if (_p >= 1f) _p -= 1f;
        float v = _p < width ? 1f : -1f;
        v += Dsp.PolyBlep(_p, dt);
        float t2 = _p - width;
        if (t2 < 0f) t2 += 1f;
        v -= Dsp.PolyBlep(t2, dt);
        return v;
    }

    public float Sine(float freq)
    {
        _p += freq / Dsp.Fs;
        if (_p >= 1f) _p -= 1f;
        return MathF.Sin(Dsp.TwoPi * _p);
    }
}

/// <summary>Deterministic white noise (xorshift).</summary>
public sealed class Noise
{
    private uint _s;

    public Noise(uint seed = 2463534242u) => _s = seed == 0 ? 1u : seed;

    public float Next()
    {
        _s ^= _s << 13;
        _s ^= _s >> 17;
        _s ^= _s << 5;
        return _s * (1f / 4294967296f) * 2f - 1f;
    }
}

/// <summary>State variable filter (Simper / TPT form). Stable while the cutoff is modulated.</summary>
public sealed class Svf
{
    private float _ic1, _ic2;

    public float Low { get; private set; }
    public float Band { get; private set; }
    public float High { get; private set; }

    public void Process(float x, float cutoff, float q)
    {
        float g = MathF.Tan(MathF.PI * MathF.Min(cutoff, Dsp.Fs * 0.45f) / Dsp.Fs);
        float k = 1f / q;
        float a1 = 1f / (1f + g * (g + k));
        float a2 = g * a1;
        float a3 = g * a2;
        float v3 = x - _ic2;
        float v1 = a1 * _ic1 + a2 * v3;
        float v2 = _ic2 + a2 * _ic1 + a3 * v3;
        _ic1 = 2f * v1 - _ic1;
        _ic2 = 2f * v2 - _ic2;
        Low = v2;
        Band = v1;
        High = x - k * v1 - v2;
    }
}

/// <summary>Ping-pong delay with a darkened feedback path.</summary>
public sealed class StereoDelay
{
    private readonly float[] _l, _r;
    private readonly float _feedback;
    private int _pos;
    private float _lpL, _lpR;

    public StereoDelay(float seconds, float feedback)
    {
        int len = Math.Max(2, (int)(seconds * Dsp.Fs));
        _l = new float[len];
        _r = new float[len];
        _feedback = feedback;
    }

    public void Process(float inL, float inR, out float outL, out float outR)
    {
        float dl = _l[_pos], dr = _r[_pos];
        _lpL += 0.45f * (dl - _lpL);
        _lpR += 0.45f * (dr - _lpR);
        _l[_pos] = inL + _feedback * _lpR;
        _r[_pos] = inR + _feedback * _lpL;
        if (++_pos >= _l.Length) _pos = 0;
        outL = dl;
        outR = dr;
    }
}

/// <summary>Freeverb-style reverb: 4 comb filters + 2 all-pass filters per side.</summary>
public sealed class Reverb
{
    private sealed class Comb
    {
        private readonly float[] _buf;
        private int _i;
        private float _store;

        public Comb(int len) => _buf = new float[len];

        public float Process(float input, float feedback, float damp)
        {
            float o = _buf[_i];
            _store = o * (1f - damp) + _store * damp;
            _buf[_i] = input + _store * feedback;
            if (++_i >= _buf.Length) _i = 0;
            return o;
        }
    }

    private sealed class AllPass
    {
        private readonly float[] _buf;
        private int _i;

        public AllPass(int len) => _buf = new float[len];

        public float Process(float input)
        {
            float b = _buf[_i];
            float o = -input + b;
            _buf[_i] = input + b * 0.5f;
            if (++_i >= _buf.Length) _i = 0;
            return o;
        }
    }

    private static readonly int[] CombLen = { 1116, 1188, 1277, 1356 };
    private static readonly int[] AllLen = { 556, 441 };
    private const int Spread = 23;

    private readonly Comb[] _cl = new Comb[4], _cr = new Comb[4];
    private readonly AllPass[] _al = new AllPass[2], _ar = new AllPass[2];
    private readonly float _feedback, _damp;

    public Reverb(float room = 0.86f, float damp = 0.35f)
    {
        _feedback = room;
        _damp = damp;
        for (int i = 0; i < 4; i++)
        {
            _cl[i] = new Comb(CombLen[i]);
            _cr[i] = new Comb(CombLen[i] + Spread);
        }
        for (int i = 0; i < 2; i++)
        {
            _al[i] = new AllPass(AllLen[i]);
            _ar[i] = new AllPass(AllLen[i] + Spread);
        }
    }

    public void Process(float input, out float l, out float r)
    {
        float x = input * 0.015f;
        float sl = 0f, sr = 0f;
        for (int i = 0; i < 4; i++)
        {
            sl += _cl[i].Process(x, _feedback, _damp);
            sr += _cr[i].Process(x, _feedback, _damp);
        }
        for (int i = 0; i < 2; i++)
        {
            sl = _al[i].Process(sl);
            sr = _ar[i].Process(sr);
        }
        l = sl;
        r = sr;
    }
}
