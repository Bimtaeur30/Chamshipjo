using Chamshipjo.Boss;
using UnityEngine;

namespace KTJ
{
    public sealed class SuitWeapon : TransportWeapon
    {
        [SerializeField] Sprite fin, thruster, core;
        [SerializeField, Min(.01f)] float interval = .15f;
        [SerializeField, Min(.01f)] float flightTime = .43f;
        readonly Transform[] plates = new Transform[5];
        readonly float[] nextPuff = new float[5];
        float nextJet;
        PencilTip candidate;
        bool assembled;
        int locked;
        protected override float Impact => 1.15f;
        internal Sprite Fin => fin;
        internal Sprite Thruster => thruster;
        internal override Sprite PrizeSprite => core;
        public override float Width => 1.3f;
        public Vector2 PushStart { get; private set; }
        public Vector2 PushDirection => Busy ? Forward : (Vector2)transform.right;
        public PencilTip AttachedTip => Target;

        PencilTip Acquire(Vector2 origin, Vector2 direction) =>
            FindTip(origin + direction * (Reach * .5f), new Vector2(Reach, Width));

        public Vector2 PreviewStart()
        {
            Vector2 origin = Busy ? Origin : (Vector2)transform.position;
            var tip = Busy ? candidate : Acquire(origin, PushDirection);
            return tip && tip.Movable ? tip.TipPosition : origin + PushDirection * Reach;
        }

        protected override void OnPencil(PencilTip tip)
        {
            PushStart = tip.TipPosition;
            base.OnPencil(tip);
        }

        protected override void Awake()
        {
            base.Awake();
            plates[0] = shape;
            plates[1] = shaft;
            for (int i = 2; i < plates.Length; i++)
                plates[i] = Instantiate(shape, transform);
            for (int i = 0; i < plates.Length; i++)
            {
                var part = plates[i];
                part.name = $"Plate {i+1}";
                part.localScale = new Vector3(.64f, .64f, 1);
                var image = part.GetComponent<SpriteRenderer>();
                image.sprite = i == 2 ? core : i == 0 || i == 4 ? fin : thruster;
                image.flipY = i > 2;
                image.color = Color.white;
                image.sortingOrder = 35 - Mathf.Abs(i - 2);
                part.gameObject.SetActive(false);
            }
        }

        protected override void Rest()
        {
            base.Rest();
            candidate = null;
            assembled = false;
            locked = 0;
            nextJet = 0;
            System.Array.Clear(nextPuff, 0, nextPuff.Length);
            shape.gameObject.SetActive(false);
            shaft.gameObject.SetActive(false);
            foreach (var plate in plates) if (plate) plate.gameObject.SetActive(false);
        }

        protected override void Begin()
        {
            // Acquire the tip for the animation only. The actual push waits for the last plate.
            candidate = Acquire(Origin, Forward);
        }

        protected override void Approach(float dt)
        {
            Vector2 end = candidate && candidate.Movable ? candidate.TipPosition : Origin + Forward * Reach;
            Assemble(end, Elapsed);
            if (Elapsed < flightTime + interval * (plates.Length - 1)) return;
            assembled = true;
            if (candidate && candidate.Movable) CheckBox(end, Vector2.one * .1f, 0);
            if (!Connected) Cancel();
        }

        protected override void Follow(Vector2 end)
        {
            if (assembled) Assemble(end, flightTime + interval * plates.Length);
        }

        protected override void OnDrive(Vector2 position, Vector2 direction)
        {
            if (Arcade)
            {
                if (AttachedTime / SpeedMultiplier >= nextJet)
                {
                    Arcade.Exhaust(position - direction * .46f, direction, 1.65f);
                    nextJet += ArcadeWeaponFx.PuffInterval;
                }
                return;
            }
            float flicker = Mathf.Sin(AttachedTime * 61);
            var jet = position - direction * .92f;
            Fx.Mark(jet, -direction, new Vector2(.86f + .26f * flicker, .18f),
                new Color(1,.32f,.04f,.86f), .092f, .36f);
            Fx.Mark(jet + direction * .14f, -direction, new Vector2(.65f, .075f),
                new Color(1,.91f,.33f,.95f), .075f, .2f, false, 34);
        }

        protected override void Finish(Vector2 end)
        {
            for (int i = 0; i < plates.Length; i++)
            {
                Vector2 away = Quaternion.Euler(0,0,(i-2)*39) * -Forward;
                Fx.Mark(plates[i].position, away, new Vector2(.26f,.16f),
                    i % 2 == 0 ? Accent : Color.cyan, .16f, .54f);
            }
            Cancel();
        }

        void Assemble(Vector2 end, float elapsed)
        {
            for (int i = 0; i < plates.Length; i++)
            {
                float t = Mathf.Clamp01((elapsed - i * interval) / flightTime);
                var part = plates[i];
                if (t > 0 && !part.gameObject.activeSelf && Sounds) Sounds.SuitPart(i == plates.Length - 1);
                part.gameObject.SetActive(t > 0);
                if (t <= 0) continue;
                float side = i % 2 == 0 ? 1 : -1;
                float angle = (i - 2) * 36;
                Vector2 start = Origin - Forward * (1.05f + i * .17f) + Side * side * .36f;
                float lockPulse = assembled ? .08f * Mathf.Exp(-AttachedTime * 7) * Mathf.Cos(AttachedTime * 30) : 0;
                int lane = Mathf.Abs(i - 2);
                Vector2 socket = end - Forward * ((lane == 1 ? .51f : .24f) - lockPulse)
                    + Side * ((2 - i) * .245f);
                part.position = Vector2.Lerp(start, socket, t * t)
                    + Side * (side * .65f * Mathf.Sin(t * Mathf.PI));
                part.localRotation = Quaternion.Euler(0, 0, (angle + 160 * side) * (1 - t) * (1 - t));
                if (t < 1)
                {
                    Vector2 velocity = (end - start) * (2*t) + Side * (side * 2.04f * Mathf.Cos(t * Mathf.PI));
                    if (Arcade)
                    {
                        if (t * flightTime / SpeedMultiplier >= nextPuff[i])
                        {
                            Arcade.Exhaust(part.position, velocity.normalized, .87f);
                            nextPuff[i] += ArcadeWeaponFx.PuffInterval;
                        }
                    }
                    else Fx.Mark(part.position, -velocity.normalized, new Vector2(.27f,.055f),
                        new Color(1,.5f,.09f,.62f), .085f, .12f);
                }
                else if (i >= locked)
                {
                    locked = i + 1;
                    Fx.Burst(part.position, -Forward, Accent, .36f);
                }
            }
        }
    }
}
