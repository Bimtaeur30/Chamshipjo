using System.Collections.Generic;
using UnityEngine;

namespace KTJ
{
    // 요정과 염력에 걸린 연필심을 잇는 마법 줄. 1픽셀 선 두 가닥이 DNA처럼 꼬이면서 지글거리고, 둘레에 1픽셀 검은 외곽선이 있다.
    internal sealed class ArmTether
    {
        // 요정 그림의 1픽셀 (16 PPU x 0.64배)
        const float Pixel = .04f;
        const float Step = Pixel * 2;       // 점 사이 간격
        const float Radius = .15f;          // 꼬인 다발의 반지름
        const float Wavelength = 1.1f;      // 한 바퀴 꼬이는 길이
        const float Jitter = .03f;
        const float Fps = 18;               // 지글거리는 속도
        const float BodyGap = .3f;          // 요정 얼굴을 가리지 않게 띄우는 거리
        const int MaxSamples = 150;

        static readonly Color32 Outline = new(0, 0, 0, 255);
        static readonly Color32[] Tints = { new(150, 70, 255, 255), new(224, 140, 255, 255) };
        static readonly Vector2Int[] Sides = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        readonly GameObject node;
        readonly Mesh mesh;
        readonly float phase;
        readonly Dictionary<Vector2Int, Color32> dots = new();
        readonly HashSet<Vector2Int> edge = new();
        readonly List<Vector3> vertices = new();
        readonly List<Color32> colors = new();
        readonly List<int> triangles = new();

        public ArmTether(Material material, int order, float phase)
        {
            this.phase = phase;
            node = new GameObject("Arm Tether");
            mesh = new Mesh { name = "Arm Tether" };
            mesh.MarkDynamic();
            node.AddComponent<MeshFilter>().sharedMesh = mesh;
            var view = node.AddComponent<MeshRenderer>();
            view.sharedMaterial = material;
            view.sortingOrder = order;
            Hide();
        }

        public void Draw(Vector2 from, Vector2 to)
        {
            Vector2 delta = to - from;
            float distance = delta.magnitude - BodyGap;
            if (distance < .2f)
            {
                Hide();
                return;
            }

            Vector2 along = delta.normalized;
            Vector2 across = Vector2.Perpendicular(along);
            from += along * BodyGap;
            int samples = Mathf.Clamp(Mathf.CeilToInt(distance / Step) + 1, 2, MaxSamples);
            int frame = Mathf.FloorToInt(Time.time * Fps);
            dots.Clear();
            for (int s = 0; s < Tints.Length; s++)
            {
                Vector2Int last = default;
                for (int i = 0; i < samples; i++)
                {
                    float d = i / (samples - 1f) * distance;
                    // 양 끝은 몸과 연필심에 모인다.
                    float spread = Mathf.Clamp01(Mathf.Min(d, distance - d) / .35f);
                    float angle = d * Mathf.PI * 2 / Wavelength - frame * .42f + phase + s * Mathf.PI;
                    float side = Mathf.Sin(angle) * Radius + Noise(frame, s, i) * Jitter;
                    Vector2Int dot = Vector2Int.RoundToInt((from + along * d + across * (side * spread)) / Pixel);
                    if (i == 0) last = dot;
                    Connect(last, dot, Tints[s]);
                    last = dot;
                }
            }
            Build();
            node.SetActive(true);
        }

        // 빈틈이 없게 가로, 세로로 한 칸씩 이어 찍는다.
        void Connect(Vector2Int a, Vector2Int b, Color32 tint)
        {
            dots[a] = tint;
            while (a != b)
            {
                if (Mathf.Abs(b.x - a.x) >= Mathf.Abs(b.y - a.y)) a.x += b.x > a.x ? 1 : -1;
                else a.y += b.y > a.y ? 1 : -1;
                dots[a] = tint;
            }
        }

        void Build()
        {
            vertices.Clear();
            colors.Clear();
            triangles.Clear();
            edge.Clear();
            foreach (var dot in dots.Keys)
                foreach (var side in Sides)
                    if (!dots.ContainsKey(dot + side) && edge.Add(dot + side)) Quad(dot + side, Outline);
            foreach (var pair in dots) Quad(pair.Key, pair.Value);

            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
        }

        void Quad(Vector2Int dot, Color32 tint)
        {
            int first = vertices.Count;
            float x = (dot.x - .5f) * Pixel, y = (dot.y - .5f) * Pixel;
            vertices.Add(new Vector3(x, y));
            vertices.Add(new Vector3(x, y + Pixel));
            vertices.Add(new Vector3(x + Pixel, y + Pixel));
            vertices.Add(new Vector3(x + Pixel, y));
            for (int i = 0; i < 4; i++) colors.Add(tint);
            triangles.Add(first);
            triangles.Add(first + 1);
            triangles.Add(first + 2);
            triangles.Add(first);
            triangles.Add(first + 2);
            triangles.Add(first + 3);
        }

        // 같은 프레임 동안에는 같은 값이 나오는 -1~1 난수
        static float Noise(int frame, int strand, int i)
        {
            float n = Mathf.Sin((frame % 997) * 12.9898f + strand * 78.233f + i * 37.719f) * 43758.547f;
            return (n - Mathf.Floor(n)) * 2 - 1;
        }

        public void Hide()
        {
            if (node) node.SetActive(false);
        }

        public void Destroy()
        {
            if (mesh) Object.Destroy(mesh);
            if (node) Object.Destroy(node);
        }
    }
}
