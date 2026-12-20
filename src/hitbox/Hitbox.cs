using Godot;


public partial class Hitbox : Area2D {
    [Export] private Node2D _parent { get; set; }

    [ExportGroup("Damage")]
    [Export] public int Damage { get; set; } = 1;
    [Export] private float _hitstopDuration { get; set; } = .05f;

    [ExportGroup("Knockback")]
    [Export] public Vector2 Knockback { get; set; } = new(150f, -150f);
    [Export] private float _knockbackDuration { get; set; } = .5f;

    public override void _Ready() {
        BodyEntered += OnBodyEntered;
    }

    public void OnBodyEntered(Node2D body) {
        if (_parent == body) { return; }

        if (body is IPushable knockbackTarget) {
            var knockbackData = new KnockbackData(GlobalPosition, Knockback, _knockbackDuration);
            knockbackTarget.ApplyKnockback(knockbackData);
        }
        if (body is IDamageable damageTarget) {
            var damageData = new DamageData(Damage, _hitstopDuration);
            damageTarget.TakeDamage(damageData);
        }
    }
}