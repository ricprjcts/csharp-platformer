using Godot;
using System.Collections.Generic;


public partial class Player {
    private enum StateId {
        Idle,
        Move,
        Jump,
        Fall,
        Dash,
        Attack,
        Knockback,
    };

    private abstract class State {
        protected readonly Player Player;

        protected State(Player player) {
            Player = player;
        }

        public virtual void Enter() { }
        public virtual void Exit() { }
        public abstract void Update(float delta, Vector2 playerVelocity);
    }

    private class IdleState : State {
        public IdleState(Player player) : base(player) { }

        public override void Enter() { Player.Animation.Play("idle"); }

        public override void Update(float delta, Vector2 playerVelocity) {
            playerVelocity.X = Mathf.MoveToward(
                playerVelocity.X,
                0f,
                Player.Friction * delta
            );

            playerVelocity.Y = Mathf.Min(
                playerVelocity.Y + Player.Gravity * delta,
                Player.MaxFallVelocity
            );

            Player.Velocity = playerVelocity;

            if (Player.WantsMove()) {
                Player.ChangeState(StateId.Move);
                return;
            }

            if (Player.Jump && Player.IsOnFloor()) {
                Player.ChangeState(StateId.Jump);
                return;
            }

            if (Player.Dash && Player.CanDash()) {
                Player.ChangeState(StateId.Dash);
                return;
            }

            if (Player.Attack && Player.CanAttack()) {
                Player.ChangeState(StateId.Attack);
                return;
            }

            if (!Player.IsOnFloor()) {
                Player.ChangeState(StateId.Fall);
                return;
            }
        }
    }

    private class MoveState : State {
        public MoveState(Player player) : base(player) { }

        public override void Enter() { Player.Animation.Play("run"); }

        public override void Update(float delta, Vector2 playerVelocity) {
            playerVelocity.X = Mathf.MoveToward(
                playerVelocity.X,
                Mathf.Round(Player.Direction.X) * Player.Speed,
                Player.Acceleration * delta
            );

            playerVelocity.Y = Mathf.Min(
                playerVelocity.Y + Player.Gravity * delta,
                Player.MaxFallVelocity
            );

            Player.Velocity = playerVelocity;

            if (!Player.WantsMove()) {
                Player.ChangeState(StateId.Idle);
                return;
            }

            if (Player.Jump && Player.IsOnFloor()) {
                Player.ChangeState(StateId.Jump);
                return;
            }

            if (Player.Dash && Player.CanDash()) {
                Player.ChangeState(StateId.Dash);
                return;
            }

            if (Player.Attack && Player.CanAttack()) {
                Player.ChangeState(StateId.Attack);
                return;
            }

            if (!Player.IsOnFloor()) {
                Player.CoyoteJumpCounter += delta;
                if (Player.CoyoteJumpCounter >= Player.CoyoteJump) {
                    Player.CoyoteJumpCounter = 0f;
                    Player.ChangeState(StateId.Fall);
                    return;
                } else if (Player.Jump && Player.CoyoteJumpCounter < Player.CoyoteJump) {
                    Player.CoyoteJumpCounter = 0f;
                    Player.ChangeState(StateId.Jump);
                    return;
                }
            }
        }
    }

    private class JumpState : State {
        public JumpState(Player player) : base(player) { }

        public override void Enter() {
            Player.Animation.Play("jump");

            Vector2 velocity = new() {
                X = Player.Velocity.X,
                Y = Player.JumpVelocity
            };
            Player.Velocity = velocity;
        }

        public override void Update(float delta, Vector2 playerVelocity) {
            playerVelocity.X = Mathf.MoveToward(
                playerVelocity.X,
                Mathf.Round(Player.Direction.X) * Player.Speed,
                Player.Acceleration * delta
            );

            playerVelocity.Y = Mathf.Min(
                playerVelocity.Y + Player.Gravity * delta,
                Player.MaxFallVelocity
            );

            Player.Velocity = playerVelocity;

            if (Player.Velocity.Y > 10f) {
                Player.ChangeState(StateId.Fall);
                return;
            }

            if (Player.Dash && Player.CanDash()) {
                Player.ChangeState(StateId.Dash);
                return;
            }

            if (Player.Attack && Player.CanAttack()) {
                Player.ChangeState(StateId.Attack);
                return;
            }

            if (Player.Fall) {
                playerVelocity.Y = 0f;
                Player.Velocity = playerVelocity;
                Player.ChangeState(StateId.Fall);
                return;
            }
        }
    }

    private class FallState : State {
        public FallState(Player player) : base(player) { }

        public override void Enter() { Player.Animation.Play("fall"); }

        public override void Update(float delta, Vector2 playerVelocity) {
            playerVelocity.X = Mathf.MoveToward(
                playerVelocity.X,
                Mathf.Round(Player.Direction.X) * Player.Speed,
                Player.Acceleration * delta
            );

            playerVelocity.Y = Mathf.Min(
                    playerVelocity.Y + Player.Gravity * delta,
                    Player.MaxFallVelocity
            );

            Player.Velocity = playerVelocity;

            if (Player.IsOnFloor()) {
                if (!Player.IsMoving()) {
                    Player.ChangeState(StateId.Idle);
                } else {
                    Player.ChangeState(StateId.Move);
                }
                return;
            }

            if (Player.Dash && Player.CanDash()) {
                Player.ChangeState(StateId.Dash);
                return;
            }

            if (Player.Attack && Player.CanAttack()) {
                Player.ChangeState(StateId.Attack);
                return;
            }
        }
    }

    private class DashState : State {
        public DashState(Player player) : base(player) { }

        private float _dashTimer { get; set; } = 0f;

        public override void Enter() {
            Player.Animation.Play("dash");
            Player.CanFlip = false;
            Player.IsDashing = true;
            Player.DashAmount -= 1;
            Player.DashDirection = Player.IsFacingRight ? 1f : -1f;

            _dashTimer = Player.DashDuration;
        }

        public override void Exit() {
            Player.CanFlip = true;
            Player.IsDashing = false;
            Player.StartDashCooldown();
        }

        public override void Update(float delta, Vector2 playerVelocity) {
            playerVelocity.X = Player.DashDirection * Player.DashVelocity;
            playerVelocity.Y = 0f;
            Player.Velocity = playerVelocity;

            _dashTimer -= delta;
            if (_dashTimer <= 0f) {
                if (Player.IsOnFloor()) {
                    if (Player.WantsMove()) {
                        Player.ChangeState(StateId.Move);
                    } else {
                        Player.ChangeState(StateId.Idle);
                    }
                } else {
                    Player.ChangeState(StateId.Fall);
                }
                return;
            }
        }
    }

    private class AttackState : State {
        public AttackState(Player player) : base(player) { }

        private float _attackCounter { get; set; } = 0f;

        public override void Enter() {
            Player.Animation.Play("attack");
            Player.CanFlip = false;
            Player.IsAttacking = true;

            _attackCounter = Player.AttackDuration;
        }

        public override void Exit() {
            Player.CanFlip = true;
            Player.IsAttacking = false;
        }

        public override void Update(float delta, Vector2 playerVelocity) {
            if (Player.WantsMove()) {
                playerVelocity.X = Mathf.MoveToward(
                    playerVelocity.X,
                    Mathf.Round(Player.Direction.X) * Player.Speed,
                    Player.Acceleration * delta
                );
            } else {
                playerVelocity.X = Mathf.MoveToward(
                    playerVelocity.X,
                    0f,
                    Player.Acceleration * delta
                );
            }

            playerVelocity.Y = Mathf.Min(
                playerVelocity.Y + Player.Gravity * delta,
                Player.MaxFallVelocity
            );

            if (Player.Fall && Player.Velocity.Y < 0f) {
                playerVelocity.Y = 0f;
            }

            Player.Velocity = playerVelocity;

            _attackCounter -= delta;
            if (_attackCounter <= 0f) {
                if (Player.IsOnFloor()) {
                    if (Player.WantsMove()) {
                        Player.ChangeState(StateId.Move);
                    } else {
                        Player.ChangeState(StateId.Idle);
                    }
                } else {
                    Player.ChangeState(StateId.Fall);
                }
                return;
            }
        }
    }

    private class KnockbackState : State {
        public KnockbackState(Player player) : base(player) { }

        private float _knockbackTimer { get; set; } = 0f;

        public override void Enter() {
            Player.Animation.Play("hit");
            _knockbackTimer = Player.KnockbackDuration;
        }

        public override void Update(float delta, Vector2 playerVelocity) {
            playerVelocity.X = Mathf.MoveToward(
                playerVelocity.X,
                0f,
                Player.KnockbackFriction * delta
            );

            playerVelocity.Y = Mathf.Min(
                playerVelocity.Y + Player.Gravity * delta,
                Player.MaxFallVelocity
            );

            Player.Velocity = playerVelocity;

            _knockbackTimer -= delta;
            if (_knockbackTimer <= 0f) {
                if (Player.IsOnFloor()) {
                    if (Player.WantsMove()) {
                        Player.ChangeState(StateId.Move);
                    } else {
                        Player.ChangeState(StateId.Idle);
                    }
                } else {
                    Player.ChangeState(StateId.Fall);
                }
                return;
            }
        }
    }

    private readonly Dictionary<StateId, State> _states = new();
    private State _currentState;
    private StateId _currentId;

    private void ChangeState(StateId nextState) {
        if (_currentId == nextState) { return; }

        _currentState?.Exit();
        _currentId = nextState;
        _currentState = _states[_currentId];
        _currentState.Enter();
    }
}
