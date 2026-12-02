using System.Collections.Concurrent;

namespace NEXUS.Audio;

public enum MusicTrack { None, Menu, Game }

/// <summary>
/// Real-time audio source: music tracks + sound effects mixed into stereo floats.
/// Platform neutral. An output device (NAudio in the app) just calls <see cref="Render"/>.
/// Settings can be changed from the game thread while the audio thread renders.
/// </summary>
public sealed class AudioEngine
{
    public const int SampleRate = 44100;
    private const int Block = 256;
    private const int MaxVoices = 16;

    private readonly MenuMusic _menu = new();
    private readonly GameMusic _game = new();
    private readonly SfxVoice[] _voices = new SfxVoice[MaxVoices];
    private readonly ConcurrentQueue<Sfx> _queue = new();
    private readonly float[] _l = new float[Block], _r = new float[Block];
    private readonly float[] _l2 = new float[Block], _r2 = new float[Block];

    private volatile float _musicVolume = 0.6f, _sfxVolume = 0.8f, _duck = 1f, _intensity = 0.15f;
    private volatile bool _muted;
    private volatile int _track = (int)MusicTrack.None;

    private float _gMenu, _gGame, _gMaster = 1f, _gDuck = 1f, _intSmooth = 0.15f;
    private float _xL, _xR, _yL, _yR; // DC blocker state

    public AudioEngine()
    {
        for (int i = 0; i < MaxVoices; i++) _voices[i] = new SfxVoice();
    }

    public float MusicVolume { get => _musicVolume; set => _musicVolume = Math.Clamp(value, 0f, 1f); }
    public float SfxVolume { get => _sfxVolume; set => _sfxVolume = Math.Clamp(value, 0f, 1f); }
    public bool Muted { get => _muted; set => _muted = value; }

    /// <summary>Music loudness multiplier, e.g. 0.35 while the game is paused.</summary>
    public float Duck { get => _duck; set => _duck = Math.Clamp(value, 0f, 1f); }

    public MusicTrack Track => (MusicTrack)_track;

    public void SetTrack(MusicTrack track) => _track = (int)track;
    public void SetIntensity(float value) => _intensity = Math.Clamp(value, 0f, 1f);

    public void Play(Sfx sfx)
    {
        if (_queue.Count < 64) _queue.Enqueue(sfx);
    }

    /// <summary>Fills <paramref name="frames"/> stereo frames (interleaved L R) into the buffer.</summary>
    public void Render(float[] buffer, int offset, int frames)
    {
        int done = 0;
        while (done < frames)
        {
            int n = Math.Min(Block, frames - done);
            RenderBlock(n);
            int o = offset + done * 2;
            for (int i = 0; i < n; i++)
            {
                buffer[o + 2 * i] = _l[i];
                buffer[o + 2 * i + 1] = _r[i];
            }
            done += n;
        }
    }

    private void RenderBlock(int n)
    {
        while (_queue.TryDequeue(out var sfx)) StartVoice(sfx);

        var track = (MusicTrack)_track;
        float fade = 1f - MathF.Exp(-n / (Dsp.Fs * 0.9f));        // about 0.9 s cross-fade
        _gMenu += ((track == MusicTrack.Menu ? 1f : 0f) - _gMenu) * fade;
        _gGame += ((track == MusicTrack.Game ? 1f : 0f) - _gGame) * fade;
        _intSmooth += (_intensity - _intSmooth) * (1f - MathF.Exp(-n / (Dsp.Fs * 1.2f)));
        _gDuck += (_duck - _gDuck) * (1f - MathF.Exp(-n / (Dsp.Fs * 0.15f)));
        _gMaster += ((_muted ? 0f : 1f) - _gMaster) * (1f - MathF.Exp(-n / (Dsp.Fs * 0.05f)));

        Array.Clear(_l, 0, n);
        Array.Clear(_r, 0, n);

        float music = _musicVolume * _gDuck * 0.62f;
        if (_gMenu > 0.002f)
        {
            _menu.Intensity = _intSmooth;
            _menu.Render(_l2, _r2, n);
            float g = _gMenu * music;
            for (int i = 0; i < n; i++) { _l[i] += _l2[i] * g; _r[i] += _r2[i] * g; }
        }
        if (_gGame > 0.002f)
        {
            _game.Intensity = _intSmooth;
            _game.Render(_l2, _r2, n);
            float g = _gGame * music;
            for (int i = 0; i < n; i++) { _l[i] += _l2[i] * g; _r[i] += _r2[i] * g; }
        }

        float sg = _sfxVolume * 0.9f;
        for (int v = 0; v < MaxVoices; v++)
        {
            var voice = _voices[v];
            if (!voice.Alive) continue;
            for (int i = 0; i < n; i++)
            {
                float s = voice.Next() * sg;
                _l[i] += s;
                _r[i] += s;
            }
        }

        // Master: gentle saturation so loud moments never clip.
        for (int i = 0; i < n; i++)
        {
            // DC blocker (removes any constant offset) then soft clip.
            float yl = _l[i] - _xL + 0.995f * _yL; _xL = _l[i]; _yL = yl;
            float yr = _r[i] - _xR + 0.995f * _yR; _xR = _r[i]; _yR = yr;
            _l[i] = MathF.Tanh(yl * _gMaster);
            _r[i] = MathF.Tanh(yr * _gMaster);
        }
    }

    private void StartVoice(Sfx sfx)
    {
        SfxVoice? pick = null;
        for (int i = 0; i < MaxVoices; i++)
            if (!_voices[i].Alive) { pick = _voices[i]; break; }
        if (pick == null)
        {
            pick = _voices[0];
            for (int i = 1; i < MaxVoices; i++)
                if (_voices[i].Age > pick.Age) pick = _voices[i];
        }
        pick.Start(sfx);
    }
}
