using NAudio.Wave;
using NEXUS.Utilities;

namespace NEXUS.Audio;

/// <summary>Static access so UI code can fire a sound without knowing about the audio device.</summary>
public static class AudioService
{
    public static AudioEngine? Engine { get; set; }

    public static void Play(Sfx sfx) => Engine?.Play(sfx);
}

/// <summary>
/// Sends the synthesised audio to the sound card (NAudio, Windows). If anything fails, the game simply
/// runs without sound.
/// </summary>
public sealed class AudioOutput : IDisposable
{
    /// <summary>Feeds the synthesiser to NAudio as 16-bit stereo PCM (converted here, no helper classes needed).</summary>
    private sealed class EngineProvider : IWaveProvider
    {
        private readonly AudioEngine _engine;
        private float[] _scratch = new float[8192];

        public EngineProvider(AudioEngine engine)
        {
            _engine = engine;
            WaveFormat = new WaveFormat(AudioEngine.SampleRate, 16, 2);
        }

        public WaveFormat WaveFormat { get; }

        public int Read(byte[] buffer, int offset, int count)
        {
            int frames = count / 4;
            if (_scratch.Length < frames * 2) _scratch = new float[frames * 2];
            try { _engine.Render(_scratch, 0, frames); }
            catch { Array.Clear(_scratch, 0, frames * 2); } // never throw on the audio thread

            int o = offset;
            for (int i = 0; i < frames * 2; i++)
            {
                short s = (short)Math.Clamp(_scratch[i] * 32767f, -32768f, 32767f);
                buffer[o++] = (byte)(s & 0xFF);
                buffer[o++] = (byte)((s >> 8) & 0xFF);
            }
            return frames * 4;
        }
    }

    private WaveOutEvent? _device;

    public bool IsRunning => _device != null;

    public bool Start(AudioEngine engine)
    {
        if (!OperatingSystem.IsWindows())
        {
            Logger.Info("Audio output is only available on Windows. Running without sound.");
            return false;
        }
        try
        {
            _device = new WaveOutEvent { DesiredLatency = 100, NumberOfBuffers = 3 };
            _device.Init(new EngineProvider(engine));
            _device.Play();
            Logger.Info("Audio started (44.1 kHz stereo).");
            return true;
        }
        catch (Exception ex)
        {
            Logger.Warn("Audio could not start, continuing without sound: " + ex.Message);
            Dispose();
            return false;
        }
    }

    public void Dispose()
    {
        try { _device?.Dispose(); }
        catch { /* ignore */ }
        _device = null;
    }
}
