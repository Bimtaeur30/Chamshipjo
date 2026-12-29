using System.Collections.Generic;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>학생이 아무렇게나 긋는 선. 그림이 아니라 단순한 선만 둔다. 새 선은 여기와 DoodlePath.Sketch 에 더한다.</summary>
    public enum DoodleShape { Straight, Arc, Bend, Wave, Zigzag, Loop }

    /// <summary>낙서 하나의 길. 시작점부터 잰 거리로 자리를 찾는다.</summary>
    public class DoodlePath
    {
        const float Size = 3.4f;                          // 가운데에서 가장 먼 끝까지
        const float Step = 0.2f;                          // 이만큼 잘게 나눠 손떨림을 준다

        readonly List<Vector2> points = new();
        readonly List<float> reached = new();    // 이 점까지의 거리

        public IReadOnlyList<Vector2> Points => points;
        public float Length => reached[^1];
        public Vector2 Start => points[0];
        public float ReachedAt(int index) => reached[index];

        /// <summary>through 를 지나가는 낙서를 아무 방향으로나 놓는다. 책상 밖으로는 나가지 않는다.</summary>
        public static DoodlePath Create(DoodleShape shape, Vector2 through, Rect arena)
        {
            var stroke = Sketch(shape);
            Fit(stroke, Size * Random.Range(0.85f, 1f));
            var turn = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            var flip = new Vector2(1f, Random.value < 0.5f ? -1f : 1f);
            for (int i = 0; i < stroke.Count; i++) stroke[i] = turn * Vector2.Scale(stroke[i], flip);

            var path = new DoodlePath();
            foreach (var point in ByHand(stroke))
            {
                path.reached.Add(path.points.Count == 0 ? 0f : path.reached[^1] + Vector2.Distance(path.points[^1], point));
                path.points.Add(point);
            }
            path.Place(through, arena);
            return path;
        }

        // 반듯한 선을 사람이 그은 선으로: 꺾이는 곳이 어긋나고 손이 떨린다.
        static List<Vector2> ByHand(List<Vector2> stroke)
        {
            if (stroke.Count <= 12)                       // 꺾은선은 꼭짓점을 어긋나게
                for (int i = 0; i < stroke.Count; i++) stroke[i] += Random.insideUnitCircle * 0.2f;

            float seed = Random.Range(0f, 500f), at = 0f;
            var drawn = new List<Vector2>();
            for (int i = 0; i < stroke.Count; i++)
            {
                var from = stroke[Mathf.Max(0, i - 1)];
                float span = Vector2.Distance(from, stroke[i]);
                int parts = Mathf.Max(1, Mathf.CeilToInt(span / Step));
                for (int k = i == 0 ? parts : 1; k <= parts; k++)
                {
                    float s = at + span * k / parts;
                    drawn.Add(Vector2.Lerp(from, stroke[i], (float)k / parts)
                        + Shiver(seed, s * 0.7f) * 0.45f + Shiver(seed + 90f, s * 2.6f) * 0.1f);
                }
                at += span;
            }
            return drawn;
        }

        static Vector2 Shiver(float seed, float at) =>
            new(Mathf.PerlinNoise(seed + at, seed) - 0.5f, Mathf.PerlinNoise(seed, seed + at + 40f) - 0.5f);

        // 선이 요정 위를 지나야 피할 이유가 생긴다.
        void Place(Vector2 through, Rect arena)
        {
            var offset = through - points[Random.Range(points.Count / 4, points.Count * 3 / 4)];
            Vector2 min = points[0], max = points[0];
            foreach (var p in points)
            {
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            offset.x = Inside(offset.x, min.x, max.x, arena.xMin, arena.xMax);
            offset.y = Inside(offset.y, min.y, max.y, arena.yMin, arena.yMax);
            for (int i = 0; i < points.Count; i++) points[i] += offset;
        }

        static float Inside(float offset, float min, float max, float low, float high) =>
            max - min >= high - low ? (low + high - min - max) * 0.5f : Mathf.Clamp(offset, low - min, high - max);

        public Vector2 At(float distance)
        {
            int i = Segment(distance);
            float span = reached[i] - reached[i - 1];
            return span <= 0f ? points[i] : Vector2.Lerp(points[i - 1], points[i], (distance - reached[i - 1]) / span);
        }

        public Vector2 Direction(float distance)
        {
            int i = Segment(distance);
            return (points[i] - points[i - 1]).normalized;
        }

        int Segment(float distance)
        {
            int i = 1;
            while (i < points.Count - 1 && reached[i] < distance) i++;
            return i;
        }

        /// <summary>확 꺾이는 점인지. 떨리는 정도는 아니다.</summary>
        public bool Sharp(int index) => index > 0 && index < points.Count - 1 &&
            Vector2.Angle(points[index] - points[index - 1], points[index + 1] - points[index]) > 50f;

        static void Fit(List<Vector2> stroke, float size)
        {
            Vector2 min = stroke[0], max = min;
            foreach (var p in stroke)
            {
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            var center = (min + max) * 0.5f;
            float scale = size * 2f / Mathf.Max(max.x - min.x, max.y - min.y);
            for (int i = 0; i < stroke.Count; i++) stroke[i] = (stroke[i] - center) * scale;
        }

        // 왼쪽에서 오른쪽으로 긋는 모양. 크기, 방향, 자리는 나중에 정한다.
        static List<Vector2> Sketch(DoodleShape shape)
        {
            const float tau = Mathf.PI * 2f;
            var stroke = new List<Vector2>();
            void Curve(int steps, System.Func<float, Vector2> at)
            {
                for (int i = 0; i <= steps; i++) stroke.Add(at((float)i / steps));
            }

            switch (shape)
            {
                case DoodleShape.Straight:    // 직선
                    stroke.Add(new Vector2(-1f, 0f));
                    stroke.Add(new Vector2(1f, 0f));
                    break;
                case DoodleShape.Arc:         // 한쪽으로 휜 곡선
                    float bulge = Random.Range(0.4f, 0.9f);
                    Curve(24, t => new Vector2(-Mathf.Cos(t * Mathf.PI), bulge * Mathf.Sin(t * Mathf.PI)));
                    break;
                case DoodleShape.Bend:        // S 자 곡선
                    float sway = Random.Range(0.35f, 0.55f);
                    Curve(28, t => new Vector2(-1f + 2f * t, sway * Mathf.Sin(t * tau)));
                    break;
                case DoodleShape.Wave:        // 구불구불한 선
                    float turns = Random.Range(2f, 3f);
                    Curve(48, t => new Vector2(-1f + 2f * t, 0.27f * Mathf.Sin(t * tau * turns)));
                    break;
                case DoodleShape.Zigzag:      // 지그재그
                    int corners = Random.Range(5, 8);
                    for (int i = 0; i < corners; i++)
                        stroke.Add(new Vector2(-1f + 2f * i / (corners - 1f), (i % 2 == 0 ? 1f : -1f) * Random.Range(0.25f, 0.45f)));
                    break;
                case DoodleShape.Loop:        // 한 번 꼬인 선
                    Curve(40, t => new Vector2(-1f + 2f * t + 0.62f * Mathf.Sin(t * tau), -0.38f * Mathf.Cos(t * tau)));
                    break;
            }
            return stroke;
        }
    }
}
