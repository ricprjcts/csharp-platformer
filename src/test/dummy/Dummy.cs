using Godot;
using System;

public partial class Dummy : CharacterBody2D, IDamageable, IPushable {
    [Export] public float Iframes { get; set; }
    public bool Invulnerable { get; set; }

    [Export] public float KnockbackFriction { get; set; }
    public float KnockbackDuration { get; set; }

    private HealthComponent _health { get; set; } = new(3);

    public override void _Ready() {
        _health.HealthDepleted += OnHealthDepleted;
    }

    public override void _ExitTree() {
        _health.HealthDepleted -= OnHealthDepleted;
    }


    public void TakeDamage(DamageData data) {
        _health.Health -= data.Damage;
    }

    public void ApplyKnockback(KnockbackData data) {

    }

    private void OnHealthDepleted() {
        QueueFree();
    }
}
