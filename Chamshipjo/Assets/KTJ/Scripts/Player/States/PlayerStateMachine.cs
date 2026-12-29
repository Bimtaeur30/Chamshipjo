using UnityEngine;

namespace KTJ
{
    public enum PlayerState { Idle, Move, Dash, Hit, Dead }

    public sealed class PlayerStateMachine
    {
        readonly PlayerDataSO data;
        Vector2 dashDirection;
        float remaining, cooldown, dashInterval;
        internal float DashFill => cooldown > 0 ? 1f - cooldown / dashInterval : 1f;
        public PlayerState State { get; private set; }
        public bool CanAct => State == PlayerState.Idle || State == PlayerState.Move;

        public PlayerStateMachine(PlayerDataSO data, PlayerRelics relics = null)
        {
            this.data = data;
            this.relics = relics;
        }
        readonly PlayerRelics relics;

        public void Reset()
        {
            State = PlayerState.Idle;
            remaining = cooldown = 0;
        }

        public void StopMoving()
        {
            if (State == PlayerState.Move || State == PlayerState.Dash)
                State = PlayerState.Idle;
        }

        public void Hit(bool lethal)
        {
            State = lethal ? PlayerState.Dead : PlayerState.Hit;
            remaining = data.hitDuration;
        }

        public bool TryDash(Vector2 direction)
        {
            if (!CanAct || cooldown > 0 || direction == Vector2.zero) return false;
            State = PlayerState.Dash;
            dashDirection = direction.normalized;
            remaining = data.dashDuration;
            cooldown = dashInterval = data.dashCooldown * (relics?.DashCooldown ?? 1);
            return true;
        }

        public Vector2 Step(Vector2 move, float dt)
        {
            bool cooling = cooldown > 0;
            cooldown = Mathf.Max(0, cooldown - dt);
            if (State == PlayerState.Dead) return Vector2.zero;
            if (cooling && cooldown == 0) relics?.Signal(Relic.Watch);
            if (State == PlayerState.Hit || State == PlayerState.Dash)
            {
                if (remaining > 0)
                {
                    // Only travel the remaining fraction on the last physics step.
                    float slice = Mathf.Min(remaining, dt);
                    remaining -= slice;
                    return State == PlayerState.Dash
                        ? dashDirection * (data.dashDistance * slice / data.dashDuration)
                        : Vector2.zero;
                }
                if (State == PlayerState.Dash) relics?.AfterDash();
                State = PlayerState.Idle;
            }
            if (move != Vector2.zero && State != PlayerState.Move) relics?.Signal(Relic.Slippers);
            State = move == Vector2.zero ? PlayerState.Idle : PlayerState.Move;
            return move * (data.speed * (relics?.Speed ?? 1) * dt);
        }
    }
}
