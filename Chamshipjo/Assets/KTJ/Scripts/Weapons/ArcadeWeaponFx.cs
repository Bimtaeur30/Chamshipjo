using UnityEngine;

namespace KTJ
{
    // Each sheet uses the frame order and pivot of its Aseprite export.
    [DisallowMultipleComponent]
    public sealed class ArcadeWeaponFx : MonoBehaviour
    {
        [SerializeField] Sprite[] cloneSmoke, gloveTaps, plungerWave, gearSnap;
        [SerializeField] Sprite[] suitSmoke, fairyGrow, chalkScatter;
        const float Fps = 30f;
        public const float PuffInterval = 2f / Fps;
        readonly Clip[] pool = new Clip[24];
        readonly System.Random random = new();
        int lastGrow = -1, lastHit = -1, cursor;

        sealed class Clip
        {
            public SpriteRenderer sprite, shadow;
            public SpriteRenderer[] edges;
            public bool outlined;
            public Sprite[] frames;
            public int first, end, current;
            public float start;
            public Vector2 position;
            public Transform anchor;
        }

        int Variant(ref int previous)
        {
            previous = previous < 0 ? random.Next(4) : (previous + random.Next(1, 4)) % 4;
            return previous;
        }

        public void ClonePuff(Vector2 point, Vector2 direction) =>
            Play(cloneSmoke, 0, 12, point, direction, 1.2f, 30);

        public void Exhaust(Vector2 point, Vector2 direction, float scale) =>
            Play(suitSmoke, 0, 12, point, direction, scale, 30);

        public bool Punch(Vector2 point, Vector2 direction, int punch, bool heavy) =>
            Play(gloveTaps, Mathf.Clamp(punch, 0, 4) * 8, 8, point, direction, heavy ? 1.82f : 1.22f);

        public bool Bat(Vector2 point, Vector2 direction) =>
            Play(chalkScatter, Variant(ref lastHit) * 9, 9, point, direction, 1.05f);

        public bool Attach(Transform tip, Vector2 direction, bool gear)
        {
            // The first two gear frames are anticipation. Frame 2 is the actual latch.
            return gear ? Play(gearSnap, 2, 6, tip.position, direction, 1.4f)
                        : Play(plungerWave, 0, 12, tip.position, direction, .97f, anchor: tip);
        }

        public void Grow(Transform upper, Transform lower, Vector2 direction)
        {
            int first = Variant(ref lastGrow) * 16;
            Play(fairyGrow, first, 16, upper.position, direction, .64f, 44, upper);
            Play(fairyGrow, first, 16, lower.position, direction, .64f, 44, lower);
        }

        Clip Create()
        {
            var sprite = new GameObject("Arcade FX").AddComponent<SpriteRenderer>();
            var shadow = new GameObject("Ink edge").AddComponent<SpriteRenderer>();
            sprite.transform.SetParent(transform, false);
            shadow.transform.SetParent(transform, false);
            shadow.color = new Color(.13f, .1f, .25f, .64f);
            return new Clip { sprite = sprite, shadow = shadow };
        }

        // Give the two pure white effects a one-pixel ink border on the white paper.
        static readonly Vector2[] Offsets = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };

        void SetOutline(Clip clip, bool visible)
        {
            if (visible && clip.edges == null)
            {
                clip.edges = new SpriteRenderer[Offsets.Length];
                for (int i = 0; i < Offsets.Length; i++)
                    clip.edges[i] = Instantiate(clip.shadow, transform);
            }
            clip.outlined = visible;
            if (clip.edges == null) return;
            foreach (var edge in clip.edges)
            {
                edge.enabled = visible;
                if (!visible) continue;
                edge.transform.rotation = clip.sprite.transform.rotation;
                edge.transform.localScale = clip.sprite.transform.localScale;
                edge.flipX = clip.sprite.flipX;
                edge.sortingOrder = clip.shadow.sortingOrder;
            }
        }

        bool Play(Sprite[] frames, int first, int count, Vector2 point, Vector2 direction,
            float scale, int order = 46, Transform anchor = null)
        {
            if (frames == null || frames.Length < first + count) return false;
            var clip = pool[cursor] ??= Create();
            cursor = (cursor + 1) % pool.Length;
            clip.frames = frames;
            clip.first = first;
            clip.current = -1;
            clip.end = first + count;
            clip.start = Time.time;
            clip.position = point;
            clip.anchor = anchor;
            bool left = direction.x < 0;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            var rotation = Quaternion.Euler(0, 0, angle - (left ? 180 : 0));
            clip.sprite.transform.rotation = clip.shadow.transform.rotation = rotation;
            clip.sprite.flipX = clip.shadow.flipX = left;
            clip.sprite.transform.localScale = clip.shadow.transform.localScale = new Vector3(scale, scale, 1);
            clip.sprite.sortingOrder = order;
            clip.shadow.sortingOrder = order - 1;
            clip.sprite.enabled = clip.shadow.enabled = true;
            SetOutline(clip, frames == plungerWave || frames == gearSnap);
            Draw(clip);
            return true;
        }

        void Draw(Clip clip)
        {
            int frame = clip.first + Mathf.FloorToInt((Time.time - clip.start) * Fps);
            if (frame >= clip.end || (clip.anchor && !clip.anchor.gameObject.activeInHierarchy))
            {
                clip.sprite.enabled = clip.shadow.enabled = false;
                SetOutline(clip, false);
                clip.anchor = null;
                return;
            }
            if (frame != clip.current)
            {
                clip.sprite.sprite = clip.shadow.sprite = clip.frames[frame];
                clip.current = frame;
            }
            // Anchored effects follow their target. Free effects stay at their spawn point.
            Vector2 point = clip.anchor ? (Vector2)clip.anchor.position : clip.position;
            clip.sprite.transform.position = point;
            clip.shadow.transform.position = point + new Vector2(.023f, -.034f);
            if (!clip.outlined) return;
            for (int i = 0; i < Offsets.Length; i++)
            {
                clip.edges[i].sprite = clip.sprite.sprite;
                clip.edges[i].transform.position = point + Offsets[i] * .032f;
            }
        }

        void LateUpdate()
        {
            foreach (var clip in pool)
                if (clip != null && clip.sprite.enabled) Draw(clip);
        }

        public void Clear()
        {
            foreach (var clip in pool)
            {
                if (clip == null) continue;
                clip.sprite.enabled = clip.shadow.enabled = false;
                SetOutline(clip, false);
                clip.anchor = null;
            }
        }

        void OnDisable() => Clear();
    }
}
