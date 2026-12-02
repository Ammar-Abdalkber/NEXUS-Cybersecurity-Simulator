namespace NEXUS.Audio;

/// <summary>
/// Step sequencer + mixer shared by both tracks. The subclass says what happens on each 16th note
/// and how loud each layer should be for a given intensity (0 calm .. 1 critical).
/// </summary>
internal abstract class MusicBase
{
    protected const int GPad = 0, GBass = 1, GArp = 2, GLead = 3, GKick = 4, GSnare = 5, GHat = 6, GCrash = 7;

    protected readonly Pad PadV = new();
    protected readonly Bass BassV = new();
    protected readonly Arp ArpV = new();
    protected readonly Lead LeadV = new();
    protected readonly Kick KickV = new();
    protected readonly Snare SnareV = new();
    protected readonly Hat HatC = new(11u), HatO = new(22u);
    protected readonly Crash CrashV = new();
    protected readonly float[] Target = new float[8];

    private readonly float[] _gain = new float[8];
    private readonly StereoDelay _delay;
    private readonly Reverb _reverb = new(0.87f, 0.38f);
    private float _stepCounter;
    private int _step;
    private float _duck = 0f;
    private double _time;

    protected MusicBase(float delayBeats)
    {
        _delay = new StereoDelay(delayBeats * 60f / Bpm, 0.42f);
    }

    protected abstract float Bpm { get; }
    protected abstract int LoopSteps { get; }
    protected abstract float DuckAmount { get; }
    protected abstract float PadCutoff(float time, float intensity);
    protected abstract void OnStep(int step);
    protected abstract void UpdateTargets(float intensity);

    public float Intensity { get; set; }
    protected float StepSeconds => 60f / (Bpm * 4f);
    protected void Duck() => _duck = 1f;

    protected static float Ramp(float a, float b, float x)
    {
        float t = Math.Clamp((x - a) / (b - a), 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    public void Render(float[] left, float[] right, int frames)
    {
        UpdateTargets(Intensity);
        float samplesPerStep = Dsp.Fs * StepSeconds;
        float duckAmt = DuckAmount;

        for (int i = 0; i < frames; i++)
        {
            if (_stepCounter <= 0f)
            {
                OnStep(_step);
                _step = (_step + 1) % LoopSteps;
                _stepCounter += samplesPerStep;
            }
            _stepCounter -= 1f;
            _time += 1.0 / Dsp.Fs;

            for (int k = 0; k < 8; k++) _gain[k] += (Target[k] - _gain[k]) * 0.0004f;
            _duck *= 0.99978f;
            float duck = 1f - duckAmt * _duck;

            PadV.Next(PadCutoff((float)_time, Intensity), out float pl, out float pr);
            float bass = BassV.Next() * _gain[GBass];
            float arp = ArpV.Next() * _gain[GArp];
            float lead = LeadV.Next() * _gain[GLead];
            float kick = KickV.Next() * _gain[GKick];
            float snare = SnareV.Next() * _gain[GSnare];
            float hats = (HatC.Next() + HatO.Next()) * _gain[GHat];
            float crash = CrashV.Next() * _gain[GCrash];

            float padG = _gain[GPad] * duck;
            float l = pl * padG * 1.1f + bass * (1f - 0.45f * _duck * (duckAmt > 0f ? 1f : 0f)) * 0.9f
                      + kick * 0.9f + snare * 0.55f + hats * 0.45f + crash * 0.5f + arp * 0.42f + lead * 0.34f;
            float r = pr * padG * 1.1f + bass * (1f - 0.45f * _duck * (duckAmt > 0f ? 1f : 0f)) * 0.9f
                      + kick * 0.9f + snare * 0.55f + hats * 0.35f + crash * 0.5f + arp * 0.30f + lead * 0.34f;

            _delay.Process(arp * 0.5f + lead * 0.3f, arp * 0.5f + lead * 0.3f, out float dl, out float dr);
            _reverb.Process(arp * 0.35f + lead * 0.45f + snare * 0.35f + (pl + pr) * 0.05f * padG, out float rl, out float rr);

            left[i] = l + dl * 0.55f + rl * 0.9f;
            right[i] = r + dr * 0.55f + rr * 0.9f;
        }
    }
}

/// <summary>Driving synthwave in A minor, 112 BPM, 16 bars. Layers fade in with the threat level.</summary>
internal sealed class GameMusic : MusicBase
{
    private static readonly int[][] PadChords =
    {
        new[] { 45, 57, 60, 64 }, new[] { 41, 53, 57, 60 }, new[] { 48, 55, 60, 64 }, new[] { 43, 55, 59, 62 },
        new[] { 45, 57, 60, 64 }, new[] { 41, 53, 57, 60 }, new[] { 43, 55, 59, 62 }, new[] { 40, 52, 56, 59 },
    };
    private static readonly int[] BassRoot = { 45, 41, 48, 43, 45, 41, 43, 40 };
    private static readonly int[][] ArpChord =
    {
        new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 60, 64, 67 }, new[] { 55, 59, 62 },
        new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 55, 59, 62 }, new[] { 52, 56, 59 },
    };
    private static readonly int[] PatA = { 0, 2, 4, 2, 1, 3, 5, 3, 0, 2, 4, 2, 5, 4, 3, 2 };
    private static readonly int[] PatB = { 0, 1, 2, 3, 4, 5, 4, 3, 2, 3, 4, 5, 4, 3, 2, 1 };

    // (step, midi note, length in steps) for each of the 8 bars
    private static readonly (int Step, int Note, int Len)[][] Melody =
    {
        new[] { (0, 76, 2), (3, 72, 1), (4, 74, 2), (6, 76, 2), (8, 81, 4), (12, 79, 2), (14, 76, 2) },
        new[] { (0, 77, 3), (4, 76, 1), (5, 77, 1), (6, 81, 2), (8, 79, 4), (12, 77, 2), (14, 76, 2) },
        new[] { (0, 76, 2), (2, 79, 2), (4, 84, 4), (8, 83, 2), (10, 79, 2), (12, 76, 4) },
        new[] { (0, 74, 2), (2, 79, 2), (4, 83, 4), (8, 81, 2), (10, 79, 2), (12, 74, 4) },
        new[] { (0, 81, 2), (2, 79, 1), (3, 76, 1), (4, 72, 2), (6, 76, 2), (8, 81, 4), (12, 84, 4) },
        new[] { (0, 84, 2), (2, 81, 2), (4, 77, 4), (8, 81, 2), (10, 84, 2), (12, 81, 4) },
        new[] { (0, 83, 2), (2, 79, 2), (4, 74, 2), (6, 79, 2), (8, 83, 4), (12, 86, 4) },
        new[] { (0, 83, 2), (2, 80, 2), (4, 76, 2), (6, 80, 2), (8, 83, 2), (10, 80, 2), (12, 76, 4) },
    };

    public GameMusic() : base(0.75f) { }

    protected override float Bpm => 112f;
    protected override int LoopSteps => 256;
    protected override float DuckAmount => 0.5f * Target[GKick];

    protected override float PadCutoff(float time, float intensity)
        => 850f + 450f * MathF.Sin(time * 0.35f) + 900f * intensity;

    protected override void UpdateTargets(float i)
    {
        Target[GPad] = 0.9f;
        Target[GBass] = 0.85f;
        Target[GKick] = Ramp(0.10f, 0.22f, i);
        Target[GHat] = 0.8f * Ramp(0.12f, 0.30f, i);
        Target[GSnare] = Ramp(0.42f, 0.55f, i);
        Target[GArp] = Ramp(0.22f, 0.40f, i);
        Target[GLead] = Ramp(0.60f, 0.78f, i);
        Target[GCrash] = Ramp(0.50f, 0.70f, i);
    }

    protected override void OnStep(int step)
    {
        int bar = step / 16, s = step % 16, bi = bar % 8, pass = bar / 8;
        float stepSec = StepSeconds;
        float intensity = Intensity;

        if (s == 0) PadV.SetChord(PadChords[bi]);

        // Bass: long notes when calm, driving 8ths with octave jumps when it gets tense.
        float root = BassRoot[bi];
        if (intensity > 0.28f)
        {
            if (s % 2 == 0) BassV.Trigger(root + (s == 6 || s == 14 ? 12 : 0), stepSec * 1.7f, 3.5f);
        }
        else if (s == 0 || s == 8)
        {
            BassV.Trigger(root, stepSec * 7f, 1.2f);
        }

        // Drums
        if (s % 4 == 0) { KickV.Trigger(); Duck(); }
        if (s == 4 || s == 12) SnareV.Trigger();
        if (bi == 7 && s >= 12) SnareV.Trigger();                       // fill at the end of the phrase
        if (s % 4 == 2) HatO.Trigger(true, 0.8f);
        else if (s % 2 == 1) HatC.Trigger(false, 0.45f);
        if (bi == 0 && s == 0) CrashV.Trigger();

        // Arpeggio on every 16th
        int idx = (pass == 0 ? PatA : PatB)[s];
        int[] chord = ArpChord[bi];
        ArpV.Trigger(chord[idx % 3] + 12 * (1 + idx / 3), 9f, 4200f);

        // Lead melody
        foreach (var n in Melody[bi])
            if (n.Step == s) LeadV.Trigger(n.Note, n.Len * stepSec * 0.96f);
    }
}

/// <summary>Calm cinematic theme for menus and result screens: A minor, 84 BPM, 8 bars.</summary>
internal sealed class MenuMusic : MusicBase
{
    private static readonly int[][] PadChords =
    {
        new[] { 45, 57, 60, 64 }, new[] { 41, 53, 57, 60 }, new[] { 48, 55, 60, 64 }, new[] { 43, 55, 59, 62 },
        new[] { 45, 57, 60, 64 }, new[] { 41, 53, 57, 60 }, new[] { 48, 55, 60, 64 }, new[] { 43, 55, 59, 62 },
    };
    private static readonly int[] BassRoot = { 45, 41, 48, 43, 45, 41, 48, 43 };
    private static readonly int[][] ArpChord =
    {
        new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 60, 64, 67 }, new[] { 55, 59, 62 },
        new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 60, 64, 67 }, new[] { 55, 59, 62 },
    };
    private static readonly int[] Pat = { 0, 2, 1, 3, 2, 4, 1, 5 };
    private static readonly (int Step, int Note, int Len)[][] Melody =
    {
        new[] { (0, 76, 8), (8, 72, 4), (12, 74, 4) },
        new[] { (0, 77, 8), (8, 76, 4), (12, 72, 4) },
        new[] { (0, 79, 8), (8, 76, 4), (12, 72, 4) },
        new[] { (0, 74, 8), (8, 79, 4), (12, 83, 4) },
        new[] { (0, 81, 8), (8, 79, 4), (12, 76, 4) },
        new[] { (0, 84, 8), (8, 81, 4), (12, 77, 4) },
        new[] { (0, 84, 8), (8, 79, 4), (12, 76, 4) },
        new[] { (0, 83, 8), (8, 86, 4), (12, 83, 4) },
    };

    public MenuMusic() : base(0.75f) { }

    protected override float Bpm => 84f;
    protected override int LoopSteps => 128;
    protected override float DuckAmount => 0.22f;

    protected override float PadCutoff(float time, float intensity) => 1150f + 650f * MathF.Sin(time * 0.22f);

    protected override void UpdateTargets(float intensity)
    {
        Target[GPad] = 1.0f;
        Target[GBass] = 0.75f;
        Target[GArp] = 0.7f;
        Target[GLead] = 0.8f;
        Target[GKick] = 0.5f;
        Target[GSnare] = 0f;
        Target[GHat] = 0f;
        Target[GCrash] = 0f;
    }

    protected override void OnStep(int step)
    {
        int bar = step / 16, s = step % 16, bi = bar % 8;
        float stepSec = StepSeconds;

        if (s == 0) PadV.SetChord(PadChords[bi]);
        if (s == 0 || s == 8) { BassV.Trigger(BassRoot[bi], stepSec * 7.5f, 0.9f); KickV.Trigger(); Duck(); }

        if (s % 2 == 0)
        {
            int idx = Pat[s / 2];
            int[] chord = ArpChord[bi];
            ArpV.Trigger(chord[idx % 3] + 12 * (1 + idx / 3), 6f, 2000f);
        }

        foreach (var n in Melody[bi])
            if (n.Step == s) LeadV.Trigger(n.Note, n.Len * stepSec * 0.97f);
    }
}
