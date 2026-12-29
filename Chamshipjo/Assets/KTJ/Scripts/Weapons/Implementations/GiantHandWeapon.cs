using UnityEngine;

namespace KTJ
{
    public sealed class GiantHandWeapon : TransportWeapon
    {
        public static readonly Color PalmTint = new Color32(126, 94, 255, 255);
        public const float VisualScale = 1.2f;
        [SerializeField] Sprite palm;
        [SerializeField, Min(.01f)] float growthTime = .44f;
        [SerializeField, Min(.1f), Tooltip("맞은 연필이 요정을 따라다니는 시간(초)")] float followTime = 5;
        [SerializeField, Min(.1f), Tooltip("요정을 따라오는 최고 속도")] float followSpeed = 12;
        [SerializeField, Min(.1f), Tooltip("클수록 요정에게 빨리 붙는다")] float followSharpness = 5;
        [SerializeField, Min(0), Tooltip("요정과 이만큼 떨어져서 따라다닌다")] float followGap = .9f;
        [SerializeField, Tooltip("연필 뒤로 도는 이펙트 시트")] Texture2D orbitBack;
        [SerializeField, Tooltip("연필 앞으로 도는 이펙트 시트")] Texture2D orbitFront;
        // 학생의 손과 연필(39~41)에 가리지 않게 공격하는 동안에만 위에 그린다.
        const int HandOrder = 45, TetherOrder = 42;
        ArmTether tipTether;
        SpriteRenderer leftImage, rightImage;
        int restOrder;
        PencilOrbit orbit;
        internal override bool KeepThroughDash => Connected;
        Vector2 caughtAt;
        float travelled;
        bool returning;
        Vector2 returnFrom;
        float returnStart;
        protected override float Impact => 1.1f;
        protected override Color Accent => new Color(.6f, .28f, .96f);
        internal override Sprite PrizeSprite => palm;
        public override float Width => 1.65f;

        protected override void Begin()
        {
            Visual.EquipHands(palm, PalmTint);
            leftImage.sortingOrder = rightImage.sortingOrder = HandOrder;
            Hands(transform.position, 0);
            if (Arcade) Arcade.Grow(Visual.LeftHand, Visual.RightHand, Forward);
        }

        protected override void Awake()
        {
            base.Awake();
            var material = shape.GetComponent<SpriteRenderer>().sharedMaterial;
            orbit = new PencilOrbit(orbitBack, orbitFront, material);
            leftImage = Visual.LeftHand.GetComponent<SpriteRenderer>();
            rightImage = Visual.RightHand.GetComponent<SpriteRenderer>();
            restOrder = leftImage.sortingOrder;
            tipTether = new ArmTether(material, TetherOrder, 0);
            shaft.gameObject.SetActive(false);
            shape.gameObject.SetActive(false);
        }

        protected override void Rest()
        {
            base.Rest();
            travelled = 0;
            returning = false;
            orbit?.Hide();
            tipTether?.Hide();
            if (leftImage) leftImage.sortingOrder = rightImage.sortingOrder = restOrder;
            shaft.gameObject.SetActive(false);
            if (Visual && isActiveAndEnabled) Visual.ResetHands();
        }

        protected override void Approach(float dt)
        {
            if (returning)
            {
                float t = Mathf.Clamp01((Elapsed - returnStart) / .8f);
                Hands(Vector2.Lerp(returnFrom, transform.position, 1 - (1-t)*(1-t)), 1 - t);
                if (t >= 1) Cancel();
                return;
            }
            if (Elapsed < growthTime)
            {
                float t = Elapsed / growthTime;
                float u = t - 1;
                float growth = 1 + 3.25f * u * u * u + 2.25f * u * u;
                Hands((Vector2)transform.position - Forward * (.28f * Mathf.Sin(t * Mathf.PI)), growth);
                return;
            }
            if (travelled == 0)
            {
                Fx.Kick(-Forward, .13f);
                if (Sounds) Sounds.HandPush();
            }
            float next = Mathf.Min(Reach, travelled + dt * Data.attackSpeed);
            Hands((Vector2)transform.position + Forward * Mathf.Max(0, next - .84f), 1);
            Sweep(transform.position, Mathf.Max(0, travelled - .5f), next);
            travelled = next;
            if (!Connected && travelled >= Reach) Finish((Vector2)transform.position + Forward * Reach);
        }

        protected override void OnPencil(Chamshipjo.Boss.PencilTip tip)
        {
            base.OnPencil(tip);
            caughtAt = tip.TipPosition - Forward * .84f;
            orbit.Show(tip.TipPosition);
            Fx.Burst(tip.TipPosition, Forward, Accent, .7f);
        }

        // 손이 쥐고 있는 것이 아니라, 마법에 걸린 연필이 줄에 이어진 채 요정을 계속 따라다닌다.
        protected override void Carry(Vector2 position, float dt)
        {
            if (AttachedSeconds >= followTime)
            {
                Finish(position);
                return;
            }
            // 가까이 있을 때는 밀어내지 않고 그 자리에 세운다.
            Vector2 owner = Owner.position;
            Vector2 away = position - owner;
            Vector2 goal = away.magnitude > followGap ? owner + away.normalized * followGap : position;
            Move(position, goal, followSpeed, followSharpness, dt);
        }

        protected override void Follow(Vector2 end)
        {
            orbit.Follow(end, followTime - AttachedSeconds);
            // 큰 손은 요정에게 돌아와서 연필 쪽으로 뻗고 있고, 줄은 요정과 연필심을 잇는다.
            float back = Mathf.SmoothStep(0, 1, AttachedSeconds / .5f);
            Vector2 toward = end - (Vector2)transform.position;
            var facing = Quaternion.Slerp(transform.rotation,
                Quaternion.Euler(0, 0, Mathf.Atan2(toward.y, toward.x) * Mathf.Rad2Deg), back);
            float sway = .04f * back * Mathf.Sin(AttachedSeconds * 11);
            Hands(Vector2.Lerp(caughtAt, transform.position, back), Mathf.Lerp(1, .55f, back) + sway, facing);
            tipTether.Draw(transform.position, end);
        }

        protected override void Finish(Vector2 end)
        {
            if (Target)
            {
                Fx.Burst(end, Vector2.up, Accent, .6f);
                Cancel();
                return;
            }
            returning = true;
            returnFrom = end - Forward * .84f;
            returnStart = Elapsed;
        }

        void OnDestroy()
        {
            orbit?.Destroy();
            tipTether?.Destroy();
        }

        void Hands(Vector2 center, float growth) => Hands(center, growth, transform.rotation);

        void Hands(Vector2 center, float growth, Quaternion facing)
        {
            float size = Mathf.LerpUnclamped(.24f, .64f * VisualScale, growth);
            Place(Visual.LeftHand, Visual.LeftRest, .44f);
            Place(Visual.RightHand, Visual.RightRest, -.44f);

            void Place(Transform hand, Vector3 rest, float gap)
            {
                Vector3 offset = Vector3.LerpUnclamped(rest, new Vector3(.46f, gap), growth);
                hand.position = (Vector3)center + facing * offset;
                hand.rotation = facing;
                hand.localScale = new Vector3(size, size, 1);
            }
        }
    }
}
