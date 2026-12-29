using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KTJ
{
    // Each stroke is sampled at even intervals, so the plane flies at a steady speed.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ChalkPath : MaskableGraphic
    {
        struct Dot { public Vector2 point; public Color32 ink; public bool start; }
        readonly List<Dot> dots = new List<Dot>();
        int first;
        public int Count => dots.Count - first;
        public Vector2 Point(int index) => dots[first + index].point;

        public void Begin(Vector2 point, Color ink)
        {
            if (dots.Count > 7000) dots.RemoveRange(0, dots.Count - 5000);
            first = dots.Count;
            dots.Add(new Dot { point = point, ink = ink, start = true });
            SetVerticesDirty();
        }

        public void Draw(Vector2 point)
        {
            if (Count == 0) return;
            var last = dots[dots.Count - 1];
            var delta = point - last.point;
            int steps = Mathf.Min((int)(delta.magnitude / 3), 10500 - dots.Count);
            if (steps <= 0) return;
            var step = delta.normalized * 3;
            for (int i = 0; i < steps; i++)
            {
                last.point += step;
                last.start = false;
                dots.Add(last);
            }
            SetVerticesDirty();
        }

        public void Clear()
        {
            dots.Clear();
            first = 0;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            for (int i = 0; i < dots.Count; i++)
            {
                var dot = dots[i];
                Vector2 p = dot.point;
                float radius = dot.start ? 3 : 2.3f + .6f * Mathf.Sin(i * 43);
                var ink = dot.ink;
                ink.a = (byte)(175 + 65 * Mathf.Sin(i * 79));
                int k = vh.currentVertCount;
                vh.AddVert(p + new Vector2(-radius, -radius), ink, Vector2.zero);
                vh.AddVert(p + new Vector2(-radius, radius), ink, Vector2.zero);
                vh.AddVert(p + new Vector2(radius, radius), ink, Vector2.zero);
                vh.AddVert(p + new Vector2(radius, -radius), ink, Vector2.zero);
                vh.AddTriangle(k,k+1,k+2);
                vh.AddTriangle(k,k+2,k+3);
            }
        }
    }
}
