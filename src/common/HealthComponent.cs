using Godot;
using System;


public partial class HealthComponent : Node {
    [Export] public int MaxHealth { get; set; }

    public event Action<int, int> HealthChanged;
    public event Action HealthDepleted;

    private int _health;
    public int Health {
        get => _health;
        set {
            _health = Mathf.Clamp(value, 0, MaxHealth);
            if (_health <= 0) { HealthDepleted?.Invoke(); }
            HealthChanged?.Invoke(_health, MaxHealth);
        }
    }

    public HealthComponent(int maxHealth) {
        MaxHealth = maxHealth;
        Health = maxHealth;
    }
}
