using Godot;


public partial class Player : CharacterBody2D, IDamageable, IPushable {
    [ExportGroup("Movement")]
    [Export] public float Speed { get; set; } = 120f;
    [Export] public float Acceleration { get; set; } = 1200f;
    [Export] public float Friction { get; set; } = 1500f;
    public Vector2 Direction { get; private set; }

    [ExportGroup("Gravity")]
    [Export] public float JumpVelocity { get; set; } = -250f;
    [Export] public float Gravity { get; set; } = 500f;
    [Export] public float MaxFallVelocity { get; set; } = 500f;
    public float CoyoteJump { get; private set; } = .2f;
    public float CoyoteJumpCounter { get; set; } = 1f;
    public bool Jump { get; private set; } = false;
    public bool Fall { get; private set; } = false;

    [ExportGroup("Dash")]
    [Export] public float DashVelocity { get; set; } = 250f;
    [Export] public float DashDuration { get; set; } = .5f;
    [Export] public float DashCooldown { get; set; } = .3f;
    public bool Dash { get; private set; } = false;
    public bool IsDashing { get; set; } = false;
    public float DashDirection { get; set; } = 0f;
    public int DashAmount { get; private set; } = 1;
    private bool _dashDebounce { get; set; } = false;

    [ExportGroup("Attack")]
    [Export] public int AttackDamage { get; set; } = 1;
    [Export] public float AttackDuration { get; set; } = .25f;
    [Export] public float AttackCooldown { get; set; } = .2f;
    public bool Attack { get; private set; } = false;
    public bool IsAttacking { get; set; } = false;
    private bool _attackDebounce { get; set; } = false;

    [ExportGroup("Health")]
    [Export] public int MaxHealth { get; set; } = 5;

    [ExportGroup("Iframes")]
    [Export] public float Iframes { get; set; } = 1f;
    public bool Invulnerable { get; set; } = false;

    [ExportGroup("Knockback")]
    [Export] public float KnockbackFriction { get; set; } = 250f;
    public float KnockbackDuration { get; set; }


    public bool CanFlip { get; set; } = true;
    public bool IsFacingRight { get; private set; } = true;

    public bool IsStunned { get; set; } = false;
    private float _damageStunTime { get; set; } = .5f;

    private float _inputBuffer { get; set; } = .15f;
    private float _jumpBuffer { get; set; } = 1f;

    private HealthComponent _health { get; set; }

    public AnimationPlayer Animation { get; private set; }
    private Sprite2D _sprite { get; set; }
    private Hitbox _attackHitbox { get; set; }

    public override void _Ready() {
        CreateObjects();
        GetNodes();
        ConnectEvents();
        SetStates();

        _attackHitbox?.Damage = AttackDamage;
    }

    public override void _ExitTree() {
        DisconnectEvents();
    }

    public override void _PhysicsProcess(double delta) {
        float dt = (float)delta;

        if (!IsStunned) {
            FlipChar();
            FlipCollisions();
            HandleInput();
            CheckJumpBuffer(dt);
        }

        Reset();
        _currentState.Update(dt, Velocity);

        MoveAndSlide();
    }

    public void TakeDamage(DamageData data) {
        if (Invulnerable) { return; }

        Invulnerable = true;
        GetTree().CreateTimer(Iframes).Timeout += () => Invulnerable = false;

        _health.Health -= data.Damage;

        GetTree().Paused = true;
        GetTree().CreateTimer(data.Hitstop).Timeout += () => GetTree().Paused = false;
    }

    public void ApplyKnockback(KnockbackData data) {
        KnockbackDuration = data.Duration;
        SetStun(_damageStunTime);

        float forceX = GlobalPosition.X > data.Source.X ? data.Force.X : -data.Force.X;
        Velocity = new Vector2(forceX, data.Force.Y);

        ChangeState(StateId.Knockback);
    }

    public void SetStun(float duration) {
        if (IsStunned) { return; }

        IsStunned = true;
        GetTree().CreateTimer(duration).Timeout += () => IsStunned = false;
    }

    public bool WantsMove() {
        return Direction.X != 0f;
    }

    public bool IsMoving() {
        return Velocity != Vector2.Zero;
    }

    public bool CanDash() {
        return !IsDashing && !_dashDebounce && DashAmount > 0 && !IsStunned;
    }

    public void StartDashCooldown() {
        _dashDebounce = true;

        GetTree().CreateTimer(DashCooldown).Timeout += () => _dashDebounce = false;
    }

    public bool CanAttack() {
        return !IsDashing && !IsAttacking && !_attackDebounce && !IsStunned;
    }

    public void StartAttackCooldown() {
        _attackDebounce = true;

        GetTree().CreateTimer(AttackCooldown).Timeout += () => _attackDebounce = false;
    }

    private void Reset() {
        if (!IsOnFloor()) { return; }

        DashAmount = 1;
    }

    private void FlipChar() {
        if (_sprite == null) { return; }
        if (!CanFlip) { return; }

        if (Direction.X > 0f) {
            IsFacingRight = true;
        }
        if (Direction.X < 0f) {
            IsFacingRight = false;
        }

        _sprite.FlipH = !IsFacingRight;
    }

    private void FlipCollisions() {

    }

    private void HandleInput() {
        Direction = Input.GetVector("dir_left", "dir_right", "dir_up", "dir_down");
        Jump = Input.IsActionJustPressed("action_jump");
        Fall = Input.IsActionJustReleased("action_jump");
        Dash = Input.IsActionJustPressed("action_dash");
        Attack = Input.IsActionJustPressed("action_attack");
    }

    private void CheckJumpBuffer(float delta) {
        if (Jump && !IsOnFloor()) {
            _jumpBuffer = 0f;
        } else {
            _jumpBuffer += delta;
        }

        if (IsOnFloor() && _jumpBuffer < _inputBuffer) {
            ChangeState(StateId.Jump);
        }
    }

    private void OnHealthDepleted() {
        GD.Print("Died lol");
    }

    private void CreateObjects() {
        _health = new HealthComponent(MaxHealth);
    }

    private void GetNodes() {
        Animation = GetNode<AnimationPlayer>("%AnimationPlayer");
        _sprite = GetNode<Sprite2D>("%Sprite");
        _attackHitbox = GetNode<Hitbox>("%AttackHitbox");
    }

    private void ConnectEvents() {
        _health?.HealthDepleted += OnHealthDepleted;
    }

    private void DisconnectEvents() {
        _health?.HealthDepleted -= OnHealthDepleted;
    }

    private void SetStates() {
        _states[StateId.Idle] = new IdleState(this);
        _states[StateId.Move] = new MoveState(this);
        _states[StateId.Jump] = new JumpState(this);
        _states[StateId.Fall] = new FallState(this);
        _states[StateId.Dash] = new DashState(this);
        _states[StateId.Attack] = new AttackState(this);
        _states[StateId.Knockback] = new KnockbackState(this);

        _currentId = StateId.Idle;
        _currentState = _states[_currentId];

        _currentState.Enter();
    }
}
