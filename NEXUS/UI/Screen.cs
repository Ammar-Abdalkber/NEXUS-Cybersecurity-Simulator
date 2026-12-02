using NEXUS.Core;

namespace NEXUS.UI;

public abstract class Screen
{
    protected readonly AppServices S;

    protected Screen(AppServices services) => S = services;

    /// <summary>Seconds since the screen was entered (drives the staggered entrance animation).</summary>
    public float Age { get; protected set; }

    public virtual void OnEnter() => Age = 0f;
    public virtual void Update(float dt) => Age += dt;
    public abstract void Draw();

    /// <summary>0..1 entrance progress for item number i (items slide in one after the other).</summary>
    protected float Entrance(int i, float delay = 0.07f, float duration = 0.35f)
        => Utilities.MathUtils.EaseOutCubic((Age - i * delay) / duration);
}
