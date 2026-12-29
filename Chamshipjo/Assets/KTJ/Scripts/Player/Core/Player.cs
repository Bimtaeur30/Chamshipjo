using UnityEngine;

namespace KTJ
{
    [RequireComponent(typeof(PlayerInputReader), typeof(PlayerMovement), typeof(PlayerAim))]
    [RequireComponent(typeof(PlayerVisual), typeof(PlayerWeaponController))]
    public sealed class Player : MonoBehaviour, IDamageable
    {
        [SerializeField] PlayerDataSO data;
        PlayerStateMachine fsm;
        PlayerInputReader input;
        PlayerMovement movement;
        PlayerAim aim;
        PlayerVisual visual;
        DamageVignette vignette;
        PlayerWeaponController weapons;
        bool canMove = true, canAttack = true, canDamage = true;

        [SerializeField] Relic[] startingRelics = System.Array.Empty<Relic>();
        public PlayerRelics Relics { get; private set; }
        public PlayerHealth Health { get; private set; }
        public PlayerState State => fsm.State;

        void Awake()
        {
            input = GetComponent<PlayerInputReader>();
            movement = GetComponent<PlayerMovement>();
            aim = GetComponent<PlayerAim>();
            visual = GetComponent<PlayerVisual>();
            weapons = GetComponent<PlayerWeaponController>();
            Health = new PlayerHealth(data);
            vignette = new DamageVignette(Health);
            Relics = new PlayerRelics(Health);
            foreach (var id in startingRelics) Relics.Acquire(id);
            fsm = new PlayerStateMachine(data, Relics);
        }

        void LateUpdate() => vignette.Tick(Time.unscaledTime);
        void OnDisable()
        {
            if (weapons) weapons.ClearSwitch();
            vignette?.Hide();
            if (visual) visual.ShowDash(1);
        }
        void OnDestroy() => vignette?.Dispose();

        void Update()
        {
            var pickup = weapons.HookPickup;
            visual.ShowDash(canMove && State != PlayerState.Dead && !(pickup && pickup.Active) ? fsm.DashFill : 1);
            if (pickup && (pickup.Active || (fsm.CanAct && canMove && canAttack &&
                !weapons.Current.Busy && input.Pull && pickup.TryStart())))
            {
                weapons.ClearSwitch();
                weapons.ShowRange(false);
                return;
            }
            // 공격, 대시, 피격 중에도 마지막 교체 입력 하나를 보관한다.
            if (canAttack && input.enabled && State != PlayerState.Dead)
                weapons.QueueSwitch(input.Switch);
            else
                weapons.ClearSwitch();
            if (fsm.CanAct)
            {
                // 일시정지 메뉴가 입력을 끄면 조준도 멈춘다.
                if (input.enabled && !weapons.Current.Busy) aim.TrackPointer();
                if (canMove && input.Dash &&
                    fsm.TryDash(input.Move == Vector2.zero ? aim.Direction : input.Move))
                {
                    if (weapons.Sounds) weapons.Sounds.Dash();
                    visual.ShowDash(fsm.DashFill);
                    weapons.Cancel();
                }
                else if (canAttack && input.enabled) weapons.Read(input.Attack);
            }
            weapons.ShowRange(fsm.CanAct && canAttack);
            visual.Show(State, Health.Invulnerable);
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            var pickup = weapons.HookPickup;
            bool pulling = pickup && pickup.Active;
            if (!pulling || pickup.Vulnerable) Health.Tick(dt);
            if (pulling) return;
            Vector2 offset = fsm.Step(canMove ? input.Move : Vector2.zero, dt);
            Vector2 displacement = movement.Step(offset);
            visual.StepWalk(State, displacement, dt);
            weapons.Step(dt);
        }

        public bool TakeDamage(int amount)
        {
            var pickup = weapons.HookPickup;
            bool pulling = pickup && pickup.Active;
            if (pulling && !pickup.Vulnerable) return false;
            if (!canDamage || !fsm.CanAct || !Health.TryDamage(amount)) return false;
            if (pulling) pickup.Drop();
            if (weapons.Sounds) weapons.Sounds.Hurt(Health.Current == 0);
            fsm.Hit(Health.Current == 0);
            weapons.Cancel();
            return true;
        }

        public void SetMovementEnabled(bool value)
        {
            canMove = value;
            if (!value) fsm.StopMoving();
        }

        public void SetAttackEnabled(bool value)
        {
            canAttack = value;
            if (!value)
            {
                weapons.ClearSwitch();
                weapons.Cancel();
            }
        }

        public bool DamageEnabled => canDamage;
        public void SetDamageEnabled(bool value) => canDamage = value;

        public void ResetPlayer()
        {
            fsm.Reset();
            visual.ResetWalk();
            Relics.Reset();
            Health.Reset();
            foreach (var id in startingRelics) Relics.Acquire(id);
            weapons.ResetWeapons();
        }
    }
}
