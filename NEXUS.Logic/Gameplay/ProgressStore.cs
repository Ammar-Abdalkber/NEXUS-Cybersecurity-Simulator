using System.Text.Json;
using NEXUS.Utilities;

namespace NEXUS.Gameplay;

public sealed class MissionRecord
{
    public int Index { get; set; }
    public bool Completed { get; set; }
    public int BestScore { get; set; }
    public int Stars { get; set; }
}

public sealed class SettingsData
{
    public bool Particles { get; set; } = true;
    public bool AnimatedGrid { get; set; } = true;
    public bool ShowFps { get; set; }
    public bool VSync { get; set; } = true;
    public bool Fullscreen { get; set; }
    public bool UnlockAll { get; set; }
    public float MusicVolume { get; set; } = 0.6f;
    public float SfxVolume { get; set; } = 0.8f;
    public bool Muted { get; set; }
}

public sealed class SaveData
{
    public List<MissionRecord> Missions { get; set; } = new();
    public SettingsData Settings { get; set; } = new();
}

/// <summary>Mission progress and settings, stored as JSON. A missing or broken file is never fatal.</summary>
public sealed class ProgressStore
{
    private readonly string? _filePath;

    public ProgressStore(string? filePath) => _filePath = filePath;

    public SaveData Data { get; private set; } = new();
    public SettingsData Settings => Data.Settings;

    public static string DefaultPath()
        => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NEXUS", "save.json");

    public void Load()
    {
        if (_filePath == null || !File.Exists(_filePath)) return;
        try
        {
            Data = JsonSerializer.Deserialize<SaveData>(File.ReadAllText(_filePath)) ?? new SaveData();
        }
        catch (Exception ex)
        {
            Logger.Warn($"Could not read save file, starting fresh: {ex.Message}");
            Data = new SaveData();
        }
    }

    public void Save()
    {
        if (_filePath == null) return;
        try
        {
            string? dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(_filePath, JsonSerializer.Serialize(Data, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex)
        {
            Logger.Warn($"Could not write save file: {ex.Message}");
        }
    }

    public MissionRecord Get(int index)
    {
        var r = Data.Missions.FirstOrDefault(m => m.Index == index);
        if (r == null)
        {
            r = new MissionRecord { Index = index };
            Data.Missions.Add(r);
        }
        return r;
    }

    public bool IsUnlocked(int index) => Settings.UnlockAll || index <= 1 || Get(index - 1).Completed;

    public void Record(int index, int score, int stars)
    {
        var r = Get(index);
        r.Completed = true;
        r.BestScore = Math.Max(r.BestScore, score);
        r.Stars = Math.Max(r.Stars, stars);
        Save();
    }
}
