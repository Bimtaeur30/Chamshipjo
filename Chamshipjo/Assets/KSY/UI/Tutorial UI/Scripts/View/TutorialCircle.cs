using System;
using UnityEngine;
using UnityEngine.UI;

namespace KSY.Tutorial
{
    /// <summary>
    /// 노란 색연필로 쓱 그린 동그라미. 끝이 처음과 살짝 겹치게 지나가고, 군데군데 색이 옅다.
    /// 오브젝트의 왼쪽 아래가 화면의 왼쪽 아래와 맞고, 피벗은 (0, 0)이어야 한다.
    /// </summary>
    public sealed class TutorialCircle : MaskableGraphic
    {
        const byte Blank = 0, Edge = 1, Ink = 2, Faint = 3;

        [SerializeField, Min(0.01f)] float pixelSize = 4f;
        [Tooltip("선의 굵기. 도트 단위다.")]
        [SerializeField, Range(1f, 8f)] float thickness = 4f;
        [Tooltip("옅은 곳의 색. 진한 색은 Color에서 바꾼다.")]
        [SerializeField] Color32 faint = new Color32(255, 226, 122, 255);
        [SerializeField] Color32 edge = new Color32(42, 40, 56, 255);
        [Tooltip("긋기 시작하는 곳과 다 그을 때까지 도는 각도.")]
        [SerializeField] float startAngle = 64f;
        [SerializeField, Range(360f, 460f)] float sweep = 382f;
        [Tooltip("처음에는 이만큼 바깥에서 시작해 안쪽으로 감겨 들어온다. 도트 단위다.")]
        [SerializeField, Min(0f)] float spiral = 2.5f;

        byte[] cells = Array.Empty<byte>();
        Vector2 middle, radii;
        float drawn;
        int left, bottom, width, height;

        /// <summary>동그라미의 자리와 크기, 지금까지 그은 정도(0~1). 자리와 크기는 도트 단위다.</summary>
        public void Draw(Vector2 newMiddle, Vector2 newRadii, float amount)
        {
            if (newMiddle == middle && newRadii == radii && amount == drawn) return;
            middle = newMiddle;
            radii = newRadii;
            drawn = amount;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (drawn <= 0f) return;
            Clear();
            Stroke();
            Outline();
            for (int y = 0; y < height; y++) AddRow(mesh, y);
        }

        void Clear()
        {
            int margin = Mathf.CeilToInt(spiral + thickness) + 2;
            left = Mathf.FloorToInt(middle.x - radii.x) - margin;
            bottom = Mathf.FloorToInt(middle.y - radii.y) - margin;
            width = Mathf.CeilToInt(radii.x * 2f) + margin * 2 + 1;
            height = Mathf.CeilToInt(radii.y * 2f) + margin * 2 + 1;
            if (cells.Length < width * height) cells = new byte[width * height];
            else Array.Clear(cells, 0, cells.Length);
        }

        void Stroke()
        {
            // 반 도트마다 붓을 찍어 끊어진 곳이 없게 한다.
            int steps = Mathf.CeilToInt(sweep * Mathf.Deg2Rad * Mathf.Max(radii.x, radii.y) * 2f);
            int last = Mathf.RoundToInt(steps * drawn);
            for (int i = 0; i <= last; i++)
            {
                float progress = (float)i / steps;
                float angle = (startAngle + sweep * progress) * Mathf.Deg2Rad;
                float away = Mathf.Lerp(spiral, -spiral * 0.4f, progress) + 0.8f * Mathf.Sin(angle * 2f + 0.7f);
                Stamp(middle.x + Mathf.Cos(angle) * (radii.x + away), middle.y + Mathf.Sin(angle) * (radii.y + away));
            }
        }

        void Stamp(float x, float y)
        {
            float reach = thickness * 0.5f;
            for (int row = Mathf.FloorToInt(y - reach); row <= y + reach; row++)
                for (int column = Mathf.FloorToInt(x - reach); column <= x + reach; column++)
                {
                    float dx = column + 0.5f - x, dy = row + 0.5f - y;
                    if (dx * dx + dy * dy <= reach * reach) cells[Index(column - left, row - bottom)] = Grain(column, row);
                }
        }

        // 종이 결에 걸려 옅어진 곳. 자리마다 정해져 있어서 그리는 동안 반짝이지 않는다.
        static byte Grain(int x, int y) => ((x * 73856093) ^ (y * 19349663)) % 7 == 0 ? Faint : Ink;

        void Outline()
        {
            for (int y = 1; y < height - 1; y++)
                for (int x = 1; x < width - 1; x++)
                    if (cells[Index(x, y)] == Blank && (Inked(x - 1, y) || Inked(x + 1, y) || Inked(x, y - 1) || Inked(x, y + 1)))
                        cells[Index(x, y)] = Edge;
        }

        bool Inked(int x, int y) => cells[Index(x, y)] >= Ink;

        int Index(int x, int y) => y * width + x;

        // 색이 같은 칸은 하나로 이어 그린다.
        void AddRow(VertexHelper mesh, int y)
        {
            for (int x = 0; x < width;)
            {
                byte cell = cells[Index(x, y)];
                int from = x;
                while (x < width && cells[Index(x, y)] == cell) x++;
                if (cell != Blank) Add(mesh, from, x, y, cell == Edge ? edge : cell == Faint ? faint : (Color32)color);
            }
        }

        void Add(VertexHelper mesh, int from, int to, int y, Color32 paint)
        {
            float x0 = (left + from) * pixelSize, x1 = (left + to) * pixelSize;
            float y0 = (bottom + y) * pixelSize, y1 = y0 + pixelSize;
            int first = mesh.currentVertCount;
            mesh.AddVert(new Vector3(x0, y0), paint, Vector2.zero);
            mesh.AddVert(new Vector3(x0, y1), paint, Vector2.zero);
            mesh.AddVert(new Vector3(x1, y1), paint, Vector2.zero);
            mesh.AddVert(new Vector3(x1, y0), paint, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first + 2, first + 3, first);
        }
    }
}
