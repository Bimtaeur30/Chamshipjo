using System;
using UnityEngine;

namespace KTJ
{
    public sealed class PlayerWeaponController : MonoBehaviour
    {
        [SerializeField] WeaponBase[] weapons;
        [SerializeField] bool showRange = true;
        WeaponRangeView rangeView;
        PlayerVisual visual;
        Player owner;
        internal PlayerRelics Relics => owner ? owner.Relics : null;
        internal FairyEcho Echo { get; private set; }
        public WeaponFeedback Feedback { get; private set; }
        public ArcadeWeaponFx Arcade { get; private set; }
        public WeaponSounds Sounds { get; private set; }
        int index;
        int pendingSwitch;
        public WeaponBase Current => weapons[index];
        internal QuestionHookPickup HookPickup { get; set; }
        internal WeaponBase FindWeapon(char symbol) =>
            Array.Find(weapons, weapon => weapon.Symbol == symbol);
        public event Action<Collider2D> Contact;
        public event Action ManuallySwitched;
        public event Action<Vector3> RewardEquipped;
        public event Action<WeaponBase> WeaponBroken;

        public bool CanEquip(WeaponBase weapon) =>
            !weapon.Broken && (!HookPickup || HookPickup.Available(weapon));

        void Awake()
        {
            owner = GetComponent<Player>();
            visual = GetComponent<PlayerVisual>();
            Echo = new FairyEcho(this, visual);
            Arcade = GetComponent<ArcadeWeaponFx>();
            Sounds = GetComponent<WeaponSounds>();
            Feedback = gameObject.AddComponent<WeaponFeedback>();
            foreach (var weapon in weapons) weapon.Contact += ForwardContact;
            ResetWeapons();
            rangeView = gameObject.AddComponent<WeaponRangeView>();
            rangeView.Init(Current.transform.parent, visual.Body);
        }

        void ForwardContact(Collider2D hit) => Contact?.Invoke(hit);

        public void ResetWeapons()
        {
            ClearSwitch();
            Echo.Clear();
            Feedback.Clear();
            if (Arcade) Arcade.Clear();
            index = 0;
            foreach (var weapon in weapons)
            {
                weapon.ResetWeapon();
                weapon.gameObject.SetActive(weapon == Current);
            }
            visual.ResetHands();
        }

        void Equip(int slot)
        {
            // 파손이나 유물로 이미 교체됐다면 예약한 입력으로 한 번 더 넘기지 않는다.
            ClearSwitch();
            Current.gameObject.SetActive(false);
            visual.ResetHands();
            index = slot;
            Current.gameObject.SetActive(true);
        }

        internal void EquipReward(WeaponBase reward)
        {
            int slot = Array.IndexOf(weapons, reward);
            if (slot < 0) return;
            if (reward.Broken) reward.ResetWeapon();
            Equip(slot);
            RewardEquipped?.Invoke(transform.position);
        }

        int NextSlot(int change)
        {
            int next = index;
            do
            {
                next = (next + change + weapons.Length) % weapons.Length;
            } while (next != index && !CanEquip(weapons[next]));
            return next;
        }

        void BreakCurrent()
        {
            var broken = Current;
            if (HookPickup) HookPickup.Forget(broken);
            Equip(NextSlot(1));
            Feedback.Burst(transform.position, Vector2.up, new Color(1f, .42f, .16f), .85f);
            WeaponBroken?.Invoke(broken);
        }

        internal void QueueSwitch(int change)
        {
            if (change != 0) pendingSwitch = change;
        }

        internal void ClearSwitch() => pendingSwitch = 0;

        internal void Read(bool attack)
        {
            if (Current.Busy) return;
            if (pendingSwitch != 0)
            {
                int next = NextSlot(pendingSwitch);
                ClearSwitch();
                if (next != index)
                {
                    Equip(next);
                    ManuallySwitched?.Invoke();
                }
            }
            if (attack) Current.TryAttack();
        }

        internal void Step(float dt)
        {
            bool attacking = Current.Busy;
            Current.Step(dt);
            if (Relics.BoostRemaining > 0 && owner.State != PlayerState.Dead)
                Feedback.BoostGlint(visual.RightHand.position);
            if (Relics.Has(Relic.Fairy)) Echo.Step();
            if (Current.Broken)
            {
                BreakCurrent();
                return;
            }
            if (!attacking || Current.Busy || !Relics.Has(Relic.Calculator)) return;
            // Uniform draw from other unlocked weapons, including the starting hands.
            int pick = index, count = 0;
            for (int i = 0; i < weapons.Length; i++)
            {
                if (i == index || !CanEquip(weapons[i])) continue;
                if (UnityEngine.Random.Range(0, ++count) == 0) pick = i;
            }
            if (pick != index)
            {
                Equip(pick);
                Relics.Signal(Relic.Calculator);
            }
        }
        internal void ShowRange(bool allowed) => rangeView.Show(Current, showRange && allowed);
        internal void Cancel()
        {
            Current.Cancel();
            if (Current.Broken) BreakCurrent();
        }
    }
}
