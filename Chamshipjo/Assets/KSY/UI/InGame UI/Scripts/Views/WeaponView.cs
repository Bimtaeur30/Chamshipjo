using UnityEngine;
using UnityEngine.UI;

namespace KSY.InGame
{
    public sealed class WeaponView : HudView<IWeaponRack>
    {
        [SerializeField] EntryView current;
        [SerializeField] EntryView previous;
        [SerializeField] EntryView next;

        [Header("무기 전환")]
        [SerializeField, Min(.08f)] float turnTime = .32f;
        [SerializeField, Range(0, .2f)] float bounce = .09f;

        struct Pose
        {
            public Vector2 position, size;
            public float angle;
            public Color tint;
        }

        sealed class Card
        {
            public readonly EntryView view;
            public readonly Pose home;
            readonly RectTransform rect;
            readonly Image background;
            readonly Vector3 scale;
            readonly int order;
            public Pose pose, start;

            public Card(EntryView view)
            {
                this.view = view;
                rect = (RectTransform)view.transform;
                background = view.GetComponent<Image>();
                order = rect.GetSiblingIndex();
                scale = rect.localScale;
                home = pose = new Pose { position = rect.anchoredPosition, size = rect.rect.size,
                    tint = background.color, angle = rect.localEulerAngles.z };
            }

            public void Move(float t, float arc, float tilt, float stretch, float squash, Color tint)
            {
                pose.position = Vector2.LerpUnclamped(start.position, home.position, t) + Vector2.up * arc;
                pose.size = Vector2.Scale(Vector2.Lerp(start.size, home.size, t), new Vector2(stretch, squash));
                pose.angle = Mathf.LerpAngle(start.angle, home.angle, t) + tilt;
                pose.tint = tint;
                Apply();
            }

            public void Restore()
            {
                pose = home;
                rect.SetSiblingIndex(order);
                Apply();
            }

            void Apply()
            {
                rect.anchoredPosition = pose.position;
                rect.localScale = Vector3.Scale(scale, new Vector3(pose.size.x / home.size.x, pose.size.y / home.size.y, 1));
                rect.localRotation = Quaternion.Euler(0, 0, pose.angle);
                background.color = pose.tint;
            }
        }

        Card center, left, right, outgoing, rear;
        int shownIndex, shownCount, direction;
        float age;
        bool rotating, swapRear;
        HudEntry rearEntry;
        PickupFlight pickup;
        DurabilityBar durability;
        WeaponShatter shatter;

        public void ShowDurability(int remaining, int maximum)
        {
            current.SetWear(maximum > 0 ? 1f - (float)remaining / maximum : 0);
            if (!durability)
            {
                if (maximum == 0) return;
                durability = new GameObject("Durability", typeof(RectTransform), typeof(CanvasRenderer),
                    typeof(DurabilityBar)).GetComponent<DurabilityBar>();
                durability.transform.SetParent(current.transform, false);
                durability.rectTransform.sizeDelta = new Vector2(192, 18);
                durability.rectTransform.anchoredPosition = new Vector2(0, -99);
                durability.raycastTarget = false;
            }
            durability.Show(remaining, maximum);
        }

        public void PlayBreak(HudEntry broken)
        {
            if (!isActiveAndEnabled || !broken.Icon) return;
            if (!shatter)
            {
                shatter = new GameObject("Weapon Shatter", typeof(RectTransform), typeof(CanvasRenderer),
                    typeof(WeaponShatter)).GetComponent<WeaponShatter>();
                shatter.transform.SetParent(transform, false);
            }
            shatter.Play(broken, current.Icon);
        }

        public void PlayPickup(Vector3 origin)
        {
            if (!isActiveAndEnabled) return;
            CancelPickup();
            if (rotating) Finish();   // 카드가 돌던 중이면 원래 크기로 맞춘 뒤 시작한다
            pickup = PickupFlight.Launch(current.Icon, current.transform, origin, .32f, .16f);
        }

        void CancelPickup()
        {
            pickup?.Cancel();
            pickup = null;
        }

        protected override void Show(IWeaponRack weapons, bool instant)
        {
            if (center == null)
            {
                center = new Card(current);
                left = new Card(previous);
                right = new Card(next);
            }

            int count = weapons.Count;
            int index = weapons.CurrentIndex;
            if (!instant && count == shownCount && index == shownIndex) return;
            if (shatter) shatter.Stop();
            CancelPickup();
            bool turn = !instant && isActiveAndEnabled && count > 1 && count == shownCount;
            direction = turn && (shownIndex + 1) % count != index &&
                (shownIndex + count - 1) % count == index ? -1 : 1;
            shownCount = count;
            shownIndex = index;

            if (!turn)
            {
                Finish();
                if (count == 0) current.Clear();
                else current.Show(weapons.GetWeapon(index));
                if (count < 2)
                {
                    previous.Clear();
                    next.Clear();
                }
                else
                {
                    previous.Show(weapons.GetWeapon((index + count - 1) % count));
                    next.Show(weapons.GetWeapon((index + 1) % count));
                }
                return;
            }

            // Start from the actual moving cards when Tab is pressed again mid-turn.
            outgoing = direction > 0 ? left : right;
            rear = direction > 0 ? right : left;
            center.start = rear.pose;
            outgoing.start = center.pose;
            rear.start = outgoing.pose;
            rear.view.transform.SetAsFirstSibling();
            current.Show(weapons.GetWeapon(index));
            outgoing.view.Show(weapons.GetWeapon((index + count - direction) % count));
            rear.view.Show(weapons.GetWeapon((index + count - 2 * direction) % count));
            rearEntry = weapons.GetWeapon((index + direction + count) % count);
            swapRear = rotating = true;
            age = 0;
            Animate(0);
        }

        void Update()
        {
            if (pickup != null && pickup.Advance(Time.deltaTime)) pickup = null;
            if (!rotating) return;
            age += Time.unscaledDeltaTime;
            if (age >= turnTime) Finish();
            else Animate(age / turnTime);
        }

        void Animate(float t)
        {
            float travel = Mathf.SmoothStep(0, 1, t / .68f);
            float lift = Mathf.Sin(Mathf.PI * travel);
            float settle = Mathf.Clamp01((t - .58f) / .42f);
            float recoil = Mathf.Sin(settle * Mathf.PI * 2) * (1 - settle);
            float punch = bounce * recoil;
            center.Move(travel + punch * .58f, 16 * lift, direction * (8 * lift - 24 * punch),
                1 + .06f * lift + punch, 1 - .04f * lift - punch * .72f,
                Color.Lerp(new Color(.75f,.75f,.75f), center.home.tint, travel));
            outgoing.Move(travel, -12 * lift, -direction * 7 * lift,
                1 - .08f * lift, 1 - .08f * lift, outgoing.home.tint);

            // Replace the wrapping icon only while it is behind the foreground cards.
            float back = Mathf.SmoothStep(0, 1, t / .85f);
            float depth = Mathf.Sin(Mathf.PI * back);
            if (swapRear && back >= .5f)
            {
                rear.view.Show(rearEntry);
                swapRear = false;
            }
            float size = 1 - .62f * depth;
            rear.Move(back, 58 * depth, direction * 9 * depth, size, size,
                Color.Lerp(rear.home.tint, new Color(.53f,.48f,.48f), depth));
        }

        void Finish()
        {
            if (swapRear) rear.view.Show(rearEntry);
            swapRear = rotating = false;
            left.Restore();
            right.Restore();
            center.Restore();
        }

        void OnDisable()
        {
            if (shatter) shatter.Stop();
            CancelPickup();
            if (rotating) Finish();
        }
    }
}
