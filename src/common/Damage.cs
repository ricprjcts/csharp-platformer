

public interface IDamageable {
    float Iframes { get; set; }
    bool Invulnerable { get; set; }

    void TakeDamage(DamageData data);
}

public class DamageData {
    public readonly int Damage;
    public readonly float Hitstop;

    public DamageData(int damage, float hitstop) {
        Damage = damage;
        Hitstop = hitstop;
    }
}