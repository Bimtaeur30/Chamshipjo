using UnityEngine;

namespace KTJ
{
    // The expanding ring stays at the contact point after the pencil leaves it.
    internal sealed class ImpactRipple
    {
        const int Count = 40;
        LineRenderer ring;
        Color tint;
        float born, size;
        Vector2 center;

        public void Init(Transform parent, Material material)
        {
            var node = new GameObject("Impact ripple");
            node.transform.SetParent(parent, false);
            ring = node.AddComponent<LineRenderer>();
            ring.sharedMaterial = material;
            ring.sortingOrder = 39;
            ring.loop = true;
            ring.useWorldSpace = false;
            ring.positionCount = Count;
            for (int i = 0; i < Count; i++)
            {
                float angle = 2 * Mathf.PI * i / Count;
                ring.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)));
            }
            Hide();
        }

        public void Play(Vector2 point, Color color, float strength)
        {
            center = point;
            tint = color;
            size = strength;
            born = Time.time;
            ring.enabled = true;
            Tick();
        }

        public void Hide() => ring.enabled = false;

        public void Tick()
        {
            if (!ring.enabled) return;
            float t = Mathf.Clamp01((Time.time - born) / .21f);
            if (t >= 1)
            {
                Hide();
                return;
            }
            float radius = size * (.13f + .72f * (1 - (1 - t) * (1 - t)));
            ring.transform.position = center;
            ring.transform.localScale = Vector3.one * radius;
            ring.widthMultiplier = .075f * (1 - t) / radius;
            tint.a = .87f * (1 - t);
            ring.startColor = ring.endColor = tint;
        }
    }
}
