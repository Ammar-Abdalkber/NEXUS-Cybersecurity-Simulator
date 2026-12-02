namespace NEXUS.Audio;

public enum Sfx
{
    Click, Hover, Select, ScanStart, ScanDone, ThreatDetected, Isolate, Restore, FirewallOn, FirewallOff,
    Blocked, LinkSecured, Objective, Compromised, Denied, Inspect, Win, Lose, Pause, Resume, Warning, Overload
}

/// <summary>One playing sound effect. All effects are synthesised from formulas, no sample files.</summary>
internal sealed class SfxVoice
{
    private readonly Noise _noise = new(99991u);
    private float _ph1, _ph2, _lp, _prev;

    public Sfx Id { get; private set; }
    public float T { get; private set; }
    public bool Alive { get; private set; }
    public float Age => T;

    public void Start(Sfx id)
    {
        Id = id;
        T = 0f;
        _ph1 = _ph2 = _lp = _prev = 0f;
        Alive = true;
    }

    public static float Length(Sfx id) => id switch
    {
        Sfx.Click => 0.08f, Sfx.Hover => 0.05f, Sfx.Select => 0.12f, Sfx.ScanStart => 0.4f, Sfx.ScanDone => 0.8f,
        Sfx.ThreatDetected => 1.0f, Sfx.Isolate => 0.7f, Sfx.Restore => 1.4f, Sfx.FirewallOn => 1.1f,
        Sfx.FirewallOff => 0.55f, Sfx.Blocked => 0.18f, Sfx.LinkSecured => 1.0f, Sfx.Objective => 1.3f,
        Sfx.Compromised => 1.3f, Sfx.Denied => 0.32f, Sfx.Inspect => 0.16f, Sfx.Win => 2.8f, Sfx.Lose => 2.8f,
        Sfx.Pause => 0.3f, Sfx.Resume => 0.3f, Sfx.Warning => 0.32f, Sfx.Overload => 0.9f,
        _ => 0.3f
    };

    private static float Bell(float f, float t, float decay)
    {
        if (t < 0f) return 0f;
        float e = MathF.Exp(-t * decay);
        return (MathF.Sin(Dsp.TwoPi * f * t) + 0.45f * MathF.Sin(Dsp.TwoPi * f * 2.76f * t) * MathF.Exp(-t * decay * 0.8f)) * e;
    }

    public float Next()
    {
        if (!Alive) return 0f;
        float t = T;
        if (t > Length(Id)) { Alive = false; return 0f; }
        const float dt = 1f / Dsp.Fs;
        float v = 0f;

        switch (Id)
        {
            case Sfx.Click:
                v = (MathF.Sin(Dsp.TwoPi * 1400f * t) + 0.5f * MathF.Sin(Dsp.TwoPi * 2100f * t)) * MathF.Exp(-t * 90f) * 0.35f;
                break;
            case Sfx.Hover:
                v = MathF.Sin(Dsp.TwoPi * 2600f * t) * MathF.Exp(-t * 200f) * 0.10f;
                break;
            case Sfx.Select:
                v = MathF.Sin(Dsp.TwoPi * 900f * t) * MathF.Exp(-t * 55f) * 0.25f;
                break;
            case Sfx.ScanStart:
            {
                _ph1 += (450f + 1100f * (t / 0.4f)) * dt;
                float env = MathF.Min(1f, t * 40f) * (1f - t / 0.4f);
                v = MathF.Sin(Dsp.TwoPi * _ph1) * env * (0.8f + 0.2f * MathF.Sin(Dsp.TwoPi * 30f * t)) * 0.28f;
                break;
            }
            case Sfx.ScanDone:
                v = (Bell(1318.5f, t, 7f) + Bell(1760f, t - 0.09f, 7f)) * 0.26f;
                break;
            case Sfx.ThreatDetected:
            {
                int seg = (int)(t / 0.14f);
                float f = seg % 2 == 0 ? 880f : 660f;
                bool gate = (t % 0.14f) < 0.12f && t < 0.84f;
                _ph1 += f * dt;
                float sq = MathF.Sin(Dsp.TwoPi * _ph1) + 0.33f * MathF.Sin(3f * Dsp.TwoPi * _ph1);
                v = (gate ? sq * 0.28f : 0f) + MathF.Sin(Dsp.TwoPi * 70f * t) * MathF.Exp(-t * 10f) * 0.4f;
                break;
            }
            case Sfx.Isolate:
            {
                _ph1 += (45f + 70f * MathF.Exp(-t * 12f)) * dt;
                _ph2 += (800f - 600f * MathF.Min(1f, t / 0.35f)) * dt;
                _lp += 0.2f * (_noise.Next() - _lp);
                v = MathF.Sin(Dsp.TwoPi * _ph1) * MathF.Exp(-t * 6f) * 0.55f
                    + _lp * MathF.Exp(-t * 8f) * 0.5f
                    + MathF.Sin(Dsp.TwoPi * _ph2) * MathF.Exp(-t * 7f) * 0.2f;
                break;
            }
            case Sfx.Restore:
                v = (Bell(523.25f, t, 6f) + Bell(659.25f, t - 0.1f, 6f) + Bell(783.99f, t - 0.2f, 6f) + Bell(1046.5f, t - 0.3f, 5f)) * 0.2f;
                break;
            case Sfx.FirewallOn:
            {
                if (t < 0.45f)
                {
                    float x = t / 0.45f;
                    _ph1 += (150f + 900f * x * x) * dt;
                    float p = Dsp.TwoPi * _ph1;
                    v = (MathF.Sin(p) + 0.5f * MathF.Sin(2f * p) + 0.33f * MathF.Sin(3f * p)) * x * 0.16f;
                }
                else
                {
                    float u = t - 0.45f;
                    v = (MathF.Sin(Dsp.TwoPi * 440f * u) + MathF.Sin(Dsp.TwoPi * 659.25f * u) + MathF.Sin(Dsp.TwoPi * 880f * u)) * MathF.Exp(-u * 5f) * 0.12f;
                }
                break;
            }
            case Sfx.FirewallOff:
            {
                float x = MathF.Min(1f, t / 0.4f);
                _ph1 += (900f - 750f * x) * dt;
                float p = Dsp.TwoPi * _ph1;
                v = (MathF.Sin(p) + 0.4f * MathF.Sin(2f * p)) * (1f - x) * 0.2f;
                break;
            }
            case Sfx.Blocked:
            {
                float n = _noise.Next();
                float hp = n - _prev;
                _prev = n;
                v = hp * MathF.Exp(-t * 45f) * 0.3f + MathF.Sin(Dsp.TwoPi * 300f * t) * MathF.Exp(-t * 40f) * 0.2f;
                break;
            }
            case Sfx.LinkSecured:
                v = MathF.Sin(Dsp.TwoPi * 1200f * t) * MathF.Exp(-t * 80f) * 0.3f + (Bell(784f, t - 0.05f, 8f) + Bell(1046.5f, t - 0.12f, 8f)) * 0.2f;
                break;
            case Sfx.Objective:
            {
                float[] notes = { 440f, 554.37f, 659.25f, 880f };
                for (int i = 0; i < 4; i++)
                {
                    float u = t - i * 0.07f;
                    if (u < 0f) continue;
                    float decay = i == 3 ? 3.2f : 6f;
                    float s = MathF.Sin(Dsp.TwoPi * notes[i] * u) + 0.3f * MathF.Sign(MathF.Sin(Dsp.TwoPi * notes[i] * u));
                    v += s * MathF.Exp(-u * decay) * 0.12f;
                }
                break;
            }
            case Sfx.Compromised:
            {
                _ph1 += 55f * dt;
                float frac = _ph1 - MathF.Floor(_ph1);
                _lp += 0.1f * (_noise.Next() - _lp);
                v = (2f * frac - 1f) * MathF.Exp(-t * 2.5f) * 0.35f + _lp * MathF.Exp(-t * 4f) * 0.3f
                    + MathF.Sin(Dsp.TwoPi * 58f * t) * MathF.Exp(-t * 3f) * 0.25f;
                break;
            }
            case Sfx.Denied:
            {
                bool gate = t < 0.1f || (t > 0.16f && t < 0.26f);
                _ph1 += 140f * dt;
                v = gate ? MathF.Sign(MathF.Sin(Dsp.TwoPi * _ph1)) * 0.16f : 0f;
                break;
            }
            case Sfx.Inspect:
                _ph1 += (700f + 700f * MathF.Min(1f, t / 0.08f)) * dt;
                v = MathF.Sin(Dsp.TwoPi * _ph1) * MathF.Exp(-t * 25f) * 0.25f;
                break;
            case Sfx.Win:
            {
                float[] notes = { 440f, 554.37f, 659.25f, 880f, 1108.7f, 1318.5f };
                float[] start = { 0f, 0.12f, 0.24f, 0.36f, 0.52f, 0.7f };
                for (int i = 0; i < 6; i++) v += Bell(notes[i], t - start[i], 3.5f) * 0.2f;
                float env = MathF.Min(1f, t * 4f) * MathF.Max(0f, 1f - t / 2.6f);
                v += (MathF.Sin(Dsp.TwoPi * 220f * t) + MathF.Sin(Dsp.TwoPi * 277.18f * t) + MathF.Sin(Dsp.TwoPi * 329.63f * t)) * 0.06f * env;
                break;
            }
            case Sfx.Lose:
            {
                float[] notes = { 329.63f, 261.63f, 220f };
                float[] start = { 0f, 0.35f, 0.7f };
                for (int i = 0; i < 3; i++)
                {
                    float u = t - start[i];
                    if (u < 0f) continue;
                    float p = Dsp.TwoPi * notes[i] * u;
                    v += (MathF.Sin(p) + 0.5f * MathF.Sin(2f * p)) * MathF.Exp(-u * 2.2f) * 0.2f;
                }
                _ph1 += 55f * dt;
                v += (2f * (_ph1 - MathF.Floor(_ph1)) - 1f) * 0.1f * MathF.Exp(-t * 0.9f) * MathF.Min(1f, t * 5f);
                break;
            }
            case Sfx.Pause:
                _ph1 += (700f - 450f * (t / 0.3f)) * dt;
                v = MathF.Sin(Dsp.TwoPi * _ph1) * (1f - t / 0.3f) * 0.22f;
                break;
            case Sfx.Resume:
                _ph1 += (250f + 450f * (t / 0.3f)) * dt;
                v = MathF.Sin(Dsp.TwoPi * _ph1) * (1f - t / 0.3f) * 0.22f;
                break;
            case Sfx.Warning:
            {
                bool gate = t < 0.08f || (t > 0.14f && t < 0.22f);
                v = gate ? MathF.Sin(Dsp.TwoPi * 660f * t) * 0.22f : 0f;
                break;
            }
            case Sfx.Overload:
            {
                bool gate = (int)(t / 0.1f) % 2 == 0;
                _ph1 += 110f * dt;
                v = gate ? ((2f * (_ph1 - MathF.Floor(_ph1)) - 1f) * 0.22f + _noise.Next() * 0.1f) * MathF.Max(0f, 1f - t / 0.9f) : 0f;
                break;
            }
        }

        T += dt;
        return v;
    }
}
