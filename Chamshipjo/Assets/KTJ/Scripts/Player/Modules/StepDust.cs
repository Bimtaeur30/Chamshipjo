using UnityEngine;

namespace KTJ
{
    // Three puffs can overlap at 0.18–0.19 s intervals with a 0.4 s lifetime.
    internal sealed class StepDust
    {
        const int Frames = 12;
        const float Fps = 30f;
        const float ForwardOffset = .24f;
        readonly Sprite[] sheet;
        readonly System.Random random = new();
        readonly Puff[] pool = new Puff[3];
        int next, last = -1;

        sealed class Puff
        {
            public SpriteRenderer image;
            public Vector3 position;
            public float start;
            public int first;
        }

        public StepDust(SpriteRenderer body, Sprite[] frames)
        {
            sheet = frames;
            for (int i = 0; i < pool.Length; i++)
            {
                var image = new GameObject("Step Dust").AddComponent<SpriteRenderer>();
                image.transform.SetParent(body.transform.parent, false);
                image.sortingLayerID = body.sortingLayerID;
                image.sortingOrder = body.sortingOrder - 1;
                image.enabled = false;
                pool[i] = new Puff { image = image };
            }
        }

        public void Emit(Vector2 feet, Vector2 direction, bool leftFoot)
        {
            var puff = pool[next];
            next = (next + 1) % pool.Length;
            int variants = sheet.Length / Frames;
            last = last < 0 ? random.Next(variants) : (last + random.Next(1, variants)) % variants;
            puff.first = last * Frames;
            puff.start = Time.time;
            puff.position = feet + direction * ForwardOffset
                + Vector2.Perpendicular(direction) * (leftFoot ? .06f : -.06f);
            // The source travels left when walking right. Mirror before rotating for leftward steps.
            bool mirror = direction.x < 0 || (direction.x == 0 && leftFoot);
            puff.image.flipX = mirror;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            puff.image.transform.rotation = Quaternion.Euler(0, 0, angle - (mirror ? 180 : 0));
            puff.image.enabled = true;
        }

        public void Tick()
        {
            foreach (var puff in pool)
            {
                if (!puff.image.enabled) continue;
                int frame = Mathf.FloorToInt((Time.time - puff.start) * Fps);
                if (frame >= Frames)
                {
                    puff.image.enabled = false;
                    continue;
                }
                puff.image.transform.position = puff.position;
                puff.image.sprite = sheet[puff.first + frame];
            }
        }

        public void Clear()
        {
            foreach (var puff in pool) puff.image.enabled = false;
        }
    }
}
