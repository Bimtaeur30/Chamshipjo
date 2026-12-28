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
        public WeaponFeedback Feedback { get; private set; }
        public ArcadeWeaponFx Arcade { get; private set; }
        public WeaponSounds Sounds { get; private set; }
        int index;
        public WeaponBase Current => weapons[index];
        internal QuestionHookPickup HookPickup { get; set; }
        internal WeaponBase FindWeapon(char symbol) =>
            Array.Find(weapons, weapon => weapon.Symbol == symbol);
        public event Action<Collider2D> Contact;

        void Awake()
        {
            visual = GetComponent<PlayerVisual>();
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
            Current.gameObject.SetActive(false);
            visual.ResetHands();
            index = slot;
            Current.gameObject.SetActive(true);
        }

        internal void EquipReward(WeaponBase reward)
        {
            int slot = Array.IndexOf(weapons, reward);
            if (slot >= 0) Equip(slot);
        }

        internal void Read(int change, bool attack)
        {
            if (Current.Busy) return;
            if (change != 0)
            {
                int next = index;
                do
                {
                    next = (next + change + weapons.Length) % weapons.Length;
                } while (next != index && HookPickup && !HookPickup.Available(weapons[next]));
                if (next != index) Equip(next);
            }
            if (attack) Current.TryAttack();
        }

        internal void Step(float dt) => Current.Step(dt);
        internal void ShowRange(bool allowed) => rangeView.Show(Current, showRange && allowed);
        internal void Cancel() => Current.Cancel();
    }
}
