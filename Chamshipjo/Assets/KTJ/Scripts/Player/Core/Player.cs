using UnityEngine;

namespace KTJ
{
    [RequireComponent(typeof(PlayerInputReader), typeof(PlayerMovement), typeof(PlayerAim))]
    [RequireComponent(typeof(PlayerVisual), typeof(PlayerWeaponController), typeof(PlayerItemController))]
    public sealed class Player : MonoBehaviour, IDamageable
    {
        [SerializeField] PlayerDataSO data;
        PlayerStateMachine fsm;
        PlayerInputReader input;
        PlayerMovement movement;
        PlayerAim aim;
        PlayerVisual visual;
        PlayerWeaponController weapons;
        PlayerItemController items;
        bool canMove = true, canAttack = true, canDamage = true, canUseItem = true;

        [SerializeField] Relic[] startingRelics = System.Array.Empty<Relic>();
        public PlayerRelics Relics { get; private set; }
        public PlayerHealth Health { get; private set; }
        public PencilGrip Grip { get; private set; }
        public PlayerState State => fsm.State;

        void Awake()
        {
            input = GetComponent<PlayerInputReader>();
            movement = GetComponent<PlayerMovement>();
            aim = GetComponent<PlayerAim>();
            visual = GetComponent<PlayerVisual>();
            weapons = GetComponent<PlayerWeaponController>();
            items = GetComponent<PlayerItemController>();
            Health = new PlayerHealth(data);
            Relics = new PlayerRelics(Health);
            foreach (var id in startingRelics) Relics.Acquire(id);
            Grip = new PencilGrip(data, GetComponent<CircleCollider2D>(), Relics);
            fsm = new PlayerStateMachine(data, Relics);
        }

        void Update()
        {
            var pickup = weapons.HookPickup;
            if (pickup && (pickup.Active || (fsm.CanAct && canMove && canAttack &&
                !Grip.Holding && !weapons.Current.Busy && input.Grab && pickup.TryStart())))
            {
                Grip.Cancel();
                weapons.ShowRange(false);
                return;
            }
            if (fsm.CanAct)
            {
                if (!weapons.Current.Busy) aim.TrackPointer();
                if (canMove) Grip.ReadGrab(input.Grab);
                if (canMove && !Grip.Holding && input.Dash &&
                    fsm.TryDash(input.Move == Vector2.zero ? aim.Direction : input.Move))
                {
                    Grip.Cancel();
                    weapons.Cancel();
                }
                else
                {
                    if (Grip.Holding && weapons.Current.Busy) weapons.Cancel();
                    if (canAttack && !Grip.Holding) weapons.Read(input.Switch, input.Attack);
                    if (input.Item && canUseItem) items.TryUse();
                }
            }
            weapons.ShowRange(fsm.CanAct && canAttack && !Grip.Holding);
            visual.Show(State, Health.Invulnerable);
        }

        void FixedUpdate()
        {
            if (weapons.HookPickup && weapons.HookPickup.Active) return;
            float dt = Time.fixedDeltaTime;
            Health.Tick(dt);
            Vector2 offset = fsm.Step(canMove ? input.Move : Vector2.zero, dt);
            Vector2 displacement = movement.Step(offset);
            visual.StepWalk(State, displacement, dt);
            weapons.Step(dt);
        }

        public bool TakeDamage(int amount)
        {
            if (weapons.HookPickup && weapons.HookPickup.Active) return false;
            if (!canDamage || !fsm.CanAct || !Health.TryDamage(amount)) return false;
            if (weapons.Sounds) weapons.Sounds.Hurt();
            fsm.Hit(Health.Current == 0);
            Grip.Cancel();
            weapons.Cancel();
            return true;
        }

        public void SetMovementEnabled(bool value)
        {
            canMove = value;
            if (!value)
            {
                fsm.StopMoving();
                Grip.Cancel();
            }
        }

        public void SetAttackEnabled(bool value)
        {
            canAttack = value;
            if (!value) weapons.Cancel();
        }

        public void SetDamageEnabled(bool value) => canDamage = value;
        public void SetItemEnabled(bool value) => canUseItem = value;

        public void ResetPlayer()
        {
            fsm.Reset();
            visual.ResetWalk();
            Grip.Cancel();
            Relics.Reset();
            Health.Reset();
            foreach (var id in startingRelics) Relics.Acquire(id);
            weapons.ResetWeapons();
            items.Clear();
        }
    }
}
