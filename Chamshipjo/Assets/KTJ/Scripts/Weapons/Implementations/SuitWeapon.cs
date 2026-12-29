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
        [SerializeField, Range(1, 180), Tooltip("조준 방향에서 이 각도 안에 있는 답 번호로 보정한다")] float assistAngle = 75;
        [SerializeField, Min(.1f)] float carrySpeed = 9;
        const float ChargeTime = .2f, HoldTime = .16f, CarryLimit = 1.6f;
        AnswerChoice[] choices = System.Array.Empty<AnswerChoice>();
        float choicesReadAt = float.NegativeInfinity;
        AnswerChoice choice;
        Vector2 goal;
        Vector2 heading;
        float arrivedAt;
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

        /// <summary>조준한 방향에서 가장 가까운 답 번호. X표가 쳐졌거나 이미 연필이 올라간 번호는 뺀다.</summary>
        AnswerChoice Pick(Vector2 from, Vector2 direction)
        {
            if (Time.time - choicesReadAt > .5f)
            {
                choicesReadAt = Time.time;
                choices = FindObjectsByType<AnswerChoice>();
            }
            AnswerChoice best = null;
            float bestScore = float.PositiveInfinity;
            foreach (var c in choices)
            {
                if (!c || c.Crossed) continue;
                Vector2 delta = c.Position - from;
                if (delta.magnitude < c.Radius * .5f) continue;
                float angle = Vector2.Angle(direction, delta);
                // 거의 같은 방향이면 가까운 번호를 고른다.
                float score = angle + delta.magnitude * 2;
                if (angle > assistAngle || score >= bestScore) continue;
                best = c;
                bestScore = score;
            }
            return best;
        }

        /// <summary>지금 쏘면 연필이 갈 답의 자리. 보정할 답이 없으면 false.</summary>
        public bool TryGoal(Vector2 from, out Vector2 point)
        {
            var target = Busy ? choice : Pick(from, PushDirection);
            point = target ? target.Position : default;
            return target;
        }

        protected override void OnPencil(PencilTip tip)
        {
            PushStart = tip.TipPosition;
            base.OnPencil(tip);
            if (!choice || choice.Crossed) choice = Pick(PushStart, Forward);
            goal = choice ? choice.Position : PushStart + Forward * MaxDistance;
            arrivedAt = -1;
        }

        // 슈트가 연필을 메고 답 번호까지 날아간다: 방향을 틀며 웅크렸다가, 가속하고, 도착하면 잠깐 붙들고 놓는다.
        protected override void Carry(Vector2 position, float dt)
        {
            float seconds = AttachedSeconds;
            float limit = choice ? CarryLimit : .9f;
            Vector2 route = goal - PushStart;
            Vector2 direction = route.sqrMagnitude > .0001f ? route.normalized : Forward;
            if (seconds < ChargeTime)
            {
                float t = seconds / ChargeTime;
                float turn = Vector2.SignedAngle(Forward, direction) * Mathf.SmoothStep(0, 1, t);
                heading = Quaternion.Euler(0, 0, turn) * Forward;
                Move(position, PushStart - direction * (.3f * t), 3, 8, dt);
                return;
            }
            heading = direction;
            if (arrivedAt < 0 && ((goal - position).magnitude < .12f || seconds > limit))
            {
                arrivedAt = seconds;
                if (seconds > limit) goal = position;
                Fx.Kick(heading, .12f);
                Fx.Burst(position, -heading, Accent, .7f);
            }
            if (arrivedAt >= 0 && seconds - arrivedAt >= HoldTime)
            {
                Finish(position);
                return;
            }
            float boost = Mathf.Clamp01((seconds - ChargeTime) / .28f);
            Move(position, goal, Mathf.Lerp(2, carrySpeed, boost * boost), 6, dt);
            if (arrivedAt < 0) Jet(position);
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
            choice = null;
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
            heading = Forward;
            choice = candidate ? Pick(candidate.TipPosition, Forward) : null;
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

        void Jet(Vector2 position)
        {
            if (Arcade)
            {
                if (AttachedSeconds < nextJet) return;
                // 양쪽 추진기에서 번갈아 뿜는다.
                float side = Mathf.FloorToInt(AttachedSeconds / ArcadeWeaponFx.PuffInterval) % 2 == 0 ? 1 : -1;
                Arcade.Exhaust(position - heading * .46f + Vector2.Perpendicular(heading) * (.245f * side), heading, 1.65f);
                nextJet = AttachedSeconds + ArcadeWeaponFx.PuffInterval;
                return;
            }
            float flicker = Mathf.Sin(AttachedTime * 61);
            var jet = position - heading * .92f;
            Fx.Mark(jet, -heading, new Vector2(.86f + .26f * flicker, .18f),
                new Color(1,.32f,.04f,.86f), .092f, .36f);
            Fx.Mark(jet + heading * .14f, -heading, new Vector2(.65f, .075f),
                new Color(1,.91f,.33f,.95f), .075f, .2f, false, 34);
        }

        protected override void Finish(Vector2 end)
        {
            for (int i = 0; i < plates.Length; i++)
            {
                Vector2 away = Quaternion.Euler(0,0,(i-2)*39) * -heading;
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
                Vector2 across = Vector2.Perpendicular(heading);
                Vector2 socket = end - heading * ((lane == 1 ? .51f : .24f) - lockPulse)
                    + across * ((2 - i) * .245f);
                // 날아가기 직전에 부품이 힘을 모으며 떤다.
                if (Connected && AttachedSeconds < ChargeTime)
                    socket += across * (.035f * Mathf.Sin(AttachedSeconds * 95 + i * 2));
                part.position = Vector2.Lerp(start, socket, t * t)
                    + Side * (side * .65f * Mathf.Sin(t * Mathf.PI));
                part.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(heading.y, heading.x) * Mathf.Rad2Deg
                    + (angle + 160 * side) * (1 - t) * (1 - t));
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
