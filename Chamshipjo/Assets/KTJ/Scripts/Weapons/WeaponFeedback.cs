using Chamshipjo.Boss;
using UnityEngine;

namespace KTJ
{
    // Short-lived strokes use the player's existing circle and square sprites.
    public sealed class WeaponFeedback : MonoBehaviour
    {
        struct Stroke
        {
            public SpriteRenderer image;
            public Vector2 from, drift, size;
            public Color tint;
            public float born, life;
        }

        readonly Stroke[] strokes = new Stroke[64];
        int cursor;
        Sprite circle, square;
        Transform body;
        Vector3 rest, size;
        Quaternion rotation;
        Vector2 recoil;
        float kickedAt;
        readonly ImpactRipple ripple = new();
        readonly HandRecoil hand = new();
        static readonly Color Mint = new Color32(106, 255, 192, 255);
        float nextGlint;

        void Awake()
        {
            var visual = GetComponent<PlayerVisual>();
            circle = visual.EffectCircle;
            square = visual.Direction.sprite;
            body = visual.Body.transform;
            rest = body.localPosition;
            size = body.localScale;
            rotation = body.localRotation;
            ripple.Init(transform, visual.Body.sharedMaterial);
        }

        public void Kick(Vector2 direction, float amount)
        {
            recoil = direction * amount;
            kickedAt = Time.time;
        }

        public void Clear()
        {
            hand.Reset();
            ripple.Hide();
            SetBodyPose(Vector2.zero, Vector3.one);
            foreach (var stroke in strokes)
                if (stroke.image) stroke.image.enabled = false;
        }

        // Apply a temporary pose from the resting transform, even mid-recoil.
        internal void SetBodyPose(Vector2 offset, Vector3 scale)
        {
            recoil = Vector2.zero;
            body.localPosition = rest + (Vector3)offset;
            body.localScale = Vector3.Scale(size, scale);
            body.localRotation = rotation;
        }

        public void Hit(PencilTip tip, Vector2 direction, Color tint, float strength, bool custom = false)
        {
            Kick(-direction, .135f * strength);
            hand.Strike(tip, direction, strength);
            if (custom) return;
            Vector2 point = tip.TipPosition;
            Burst(point, direction, tint, strength);
            if (strength < .7f) return;
            ripple.Play(point, tint, strength);
            // Short, asymmetric ink strokes radiate in the direction of the hit.
            for (int i = -2; i <= 2; i++)
            {
                Vector2 ray = Quaternion.Euler(0, 0, i * 24) * direction;
                float length = (.64f - .12f * Mathf.Abs(i)) * strength;
                Mark(point + ray * .18f, ray, new Vector2(length, .063f),
                    new Color(.16f, .12f, .23f, .9f), .19f, length * 1.46f, false, 40);
            }
        }

        public void Mark(Vector2 point, Vector2 direction, Vector2 dimensions, Color tint,
            float lifetime, float drift = 0, bool round = false, int order = 32)
        {
            ref var stroke = ref strokes[cursor];
            cursor = (cursor + 1) % strokes.Length;
            if (!stroke.image)
            {
                stroke.image = new GameObject("Motion stroke").AddComponent<SpriteRenderer>();
                stroke.image.transform.SetParent(transform, false);
            }
            var image = stroke.image;
            image.enabled = true;
            image.sprite = round ? circle : square;
            image.sortingOrder = order;
            image.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            stroke.from = point;
            stroke.drift = direction * drift;
            stroke.born = Time.time;
            stroke.life = lifetime;
            stroke.size = dimensions;
            stroke.tint = tint;
            Draw(ref stroke);
        }

        internal void BoostGlint(Vector2 grip)
        {
            if (Time.time < nextGlint) return;
            nextGlint = Time.time + .065f;
            Vector2 axis = new Vector2(Mathf.Cos(Time.time*36), Mathf.Sin(Time.time*36));
            Vector2 point = grip + axis * .29f;
            Mark(point, Vector2.up, new Vector2(.26f,.065f), Mint, .18f, .15f, order: 43);
            Mark(point, Vector2.right, new Vector2(.16f,.06f), Color.white, .14f, order: 44);
        }

        internal void StaticArc(Vector2 from, Vector2 to)
        {
            Vector2 normal = Vector2.Perpendicular(to - from).normalized;
            if ((to-from).sqrMagnitude < .16f) return;
            Vector2 a = Vector2.Lerp(from, to, .14f);
            float bend = Mathf.Sin(Time.time * 18) >= 0 ? .12f : -.12f;
            for (int i = 1; i <= 4; i++)
            {
                Vector2 b = Vector2.Lerp(from, to, .14f + .21f*i);
                if (i < 4) b += normal * (i % 2 == 0 ? -bend : bend);
                Vector2 center = (a + b)*.5f, ray = b-a;
                Mark(center, ray, new Vector2(ray.magnitude+.04f,.085f), new Color32(51,74,147,255), .12f, order: 38);
                Mark(center, ray, new Vector2(ray.magnitude+.02f,.04f), Mint, .1f, order: 39);
                a = b;
            }
        }

        internal void CarbonCopy(Vector2 point, Vector2 direction)
        {
            Vector2 slash = Quaternion.Euler(0,0,55) * direction;
            for (int i = 0; i < 2; i++)
            {
                Vector2 center = point + direction * (.25f + i*.26f);
                Mark(center, slash, new Vector2(.94f,.15f), Color.black, .21f, .2f, order: 45);
                Mark(center, slash, new Vector2(.85f,.055f), Color.cyan, .17f, .2f, order: 46);
            }
        }

        public void Burst(Vector2 point, Vector2 direction, Color tint, float strength)
        {
            int count = strength > .8f ? 10 : 6;
            for (int i = 0; i < count; i++)
            {
                Vector2 ray = Quaternion.Euler(0, 0, 360f * i / count + 17) * direction;
                float length = strength * (i % 2 == 0 ? .39f : .23f);
                Mark(point + ray * .09f, ray, new Vector2(length, .085f * strength),
                    i % 2 == 0 ? tint : new Color(1,.57f,.035f), .15f, length * 1.65f, false, 42);
            }
            Mark(point, direction, Vector2.one * (.52f * strength), tint, .095f, 0, true, 41);
            Mark(point, direction, Vector2.one * (.42f * strength), Color.white, .075f, 0, true, 43);
        }

        static void Draw(ref Stroke stroke)
        {
            float t = Mathf.Clamp01((Time.time - stroke.born) / stroke.life);
            var image = stroke.image;
            if (t >= 1)
            {
                image.enabled = false;
                return;
            }
            float fade = (1 - t) * (1 - t);
            image.transform.position = stroke.from + stroke.drift * (1 - fade);
            image.transform.localScale = new Vector3(stroke.size.x * (1 - t * .45f), stroke.size.y * (1 - t), 1);
            var color = stroke.tint;
            color.a *= 1 - t;
            image.color = color;
        }

        void LateUpdate()
        {
            hand.Tick();
            ripple.Tick();
            for (int i = 0; i < strokes.Length; i++)
                if (strokes[i].image && strokes[i].image.enabled) Draw(ref strokes[i]);

            if (recoil == Vector2.zero) return;
            float t = Mathf.Clamp01((Time.time - kickedAt) / .21f);
            float pulse = Mathf.Cos(t * 8.7f) * (1 - t) * (1 - t);
            float squash = recoil.magnitude * pulse * 1.35f;
            body.localPosition = rest + (Vector3)(recoil * pulse);
            body.localScale = Vector3.Scale(size, new Vector3(1 - squash, 1 + squash, 1));
            body.localRotation = rotation * Quaternion.Euler(0, 0, -recoil.x * pulse * 60f);
            if (t >= 1)
            {
                recoil = Vector2.zero;
                body.localRotation = rotation;
            }
        }

        void OnDisable() => hand.Reset();
    }
}
