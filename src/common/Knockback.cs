using Godot;


public interface IPushable {
    float KnockbackDuration { get; set; }
    float KnockbackFriction { get; set; }

    void ApplyKnockback(KnockbackData data);
}

public class KnockbackData {
    public readonly Vector2 Source;
    public readonly Vector2 Force;
    public readonly float Duration;

    public KnockbackData(Vector2 source, Vector2 force, float duration) {
        Source = source;
        Force = force;
        Duration = duration;
    }
}