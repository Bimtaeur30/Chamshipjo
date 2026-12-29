using UnityEngine;

namespace KTJ
{
    public sealed class CloneWeapon : WeaponBase
    {
        [SerializeField] Transform twin;
        [SerializeField] Sprite[] echoFrames;
        readonly SpriteRenderer[] images = new SpriteRenderer[2];
        [SerializeField] float stagger = .27f;
        [SerializeField] float retreat = .42f;
        const float Diameter = .64f;
        readonly float[] nextPuff = new float[2];
        internal override Sprite PrizeSprite => echoFrames[0];
        public override float Width => Diameter;
        protected override Color Accent => new Color(.03f, .73f, 1);

        protected override void Awake()
        {
            base.Awake();
            images[0] = shape.GetComponent<SpriteRenderer>();
            images[1] = twin.GetComponent<SpriteRenderer>();
            foreach (var image in images)
            {
                image.color = new Color(1, 1, 1, .68f);
                image.gameObject.SetActive(false);
            }
        }

        protected override void Rest()
        {
            nextPuff[0] = nextPuff[1] = 0;
            shape.gameObject.SetActive(false);
            twin.gameObject.SetActive(false);
        }

        protected override void Advance(float dt)
        {
            float launch = retreat + stagger + .08f;
            float duration = (Reach + 1) / Data.attackSpeed;
            Animate(shape, 0, launch, duration, dt);
            Animate(twin, 1, launch, duration, dt);
            if (Elapsed >= launch + stagger + duration + .12f) Cancel();
        }

        void Animate(Transform clone, int index, float launch, float duration, float dt)
        {
            float time = Elapsed - index * stagger;
            float t = Mathf.Clamp01((time - launch) / duration);
            float fade = Mathf.Clamp01((time - launch - duration) / .12f);
            bool visible = time >= 0 && fade < 1;
            if (visible && !clone.gameObject.activeSelf && Sounds) Sounds.CloneAppear();
            clone.gameObject.SetActive(visible);
            if (!clone.gameObject.activeSelf) return;
            float u = Mathf.Clamp01(time / retreat) - 1;
            float back = 1 + 2.6f * u * u * u + 1.6f * u * u;
            float side = index == 0 ? 1 : -1;
            float charge = Mathf.Clamp01((time - launch + .17f) / .17f);
            float wind = Mathf.Sin(charge * Mathf.PI);
            float x = Mathf.Lerp(-back - .15f * wind, Reach - Diameter * .5f, t * (1.55f - .55f * t));
            float y = side * .46f * back * (1 - Mathf.SmoothStep(0, 1, t * 4));
            clone.position = Origin + Forward * x + Side * y;
            clone.rotation = Quaternion.identity;
            images[index].sprite = echoFrames[Visual.WalkFrameIndex];
            float stretch = .52f * Mathf.Sin(t * Mathf.PI) - .25f * wind;
            clone.localScale = new Vector3(1 + stretch, 1 - .48f * stretch, 1) * (Diameter * (1 - fade));
            float flying = (time - launch) / SpeedMultiplier;
            if (Arcade && t > 0 && fade == 0 && flying >= nextPuff[index])
            {
                Arcade.ClonePuff(clone.position, Forward);
                nextPuff[index] += ArcadeWeaponFx.PuffInterval;
            }
            if (!Arcade && t > 0 && fade == 0)
                Fx.Mark(clone.position, Forward, new Vector2(.74f,.42f), new Color(.07f,.7f,1,.25f), .12f, -.16f, true);
            if (time >= launch + duration && time - dt < launch + duration)
                Fx.Burst(clone.position, Forward, Accent, .48f);
            if (t > 0 && time - dt < launch + duration)
                Sweep(Origin, Mathf.Max(0, x - Diameter * .5f), x + Diameter * .5f, index);
        }
    }
}
