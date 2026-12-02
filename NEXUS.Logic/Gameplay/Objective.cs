namespace NEXUS.Gameplay;

public sealed class Objective
{
    public Objective(string id, string title, string description, bool optional = false, int target = 1)
    {
        Id = id;
        Title = title;
        Description = description;
        Optional = optional;
        Target = Math.Max(1, target);
    }

    public string Id { get; }
    public string Title { get; }
    public string Description { get; }
    public bool Optional { get; }
    public bool Completed { get; internal set; }
    public int Count { get; private set; }
    public int Target { get; }

    /// <summary>0..1. Counting objectives update it through <see cref="Add"/>; timed ones set it directly.</summary>
    public float Progress { get; internal set; }

    public void Add(int amount = 1)
    {
        Count = Math.Min(Target, Count + amount);
        Progress = (float)Count / Target;
    }

    public string ProgressLabel => Target > 1 ? $"{Count}/{Target}" : "";
}
