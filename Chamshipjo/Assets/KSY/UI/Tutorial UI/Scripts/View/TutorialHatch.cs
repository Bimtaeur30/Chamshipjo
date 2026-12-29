using UnityEngine;
using UnityEngine.UI;

namespace KSY.Tutorial
{
    /// <summary>
    /// 화면을 덮는 회색 빗금. 한곳만 동그랗게 비워 둔다. 구멍의 가장자리도 도트 칸에 맞는다.
    /// 오브젝트의 왼쪽 아래가 화면의 왼쪽 아래와 맞고, 피벗은 (0, 0)이어야 한다.
    /// </summary>
    public sealed class TutorialHatch : MaskableGraphic
    {
        [Tooltip("이어 붙이는 빗금 한 칸. Wrap Mode가 Repeat이어야 한다.")]
        [SerializeField] Texture tile;
        [Tooltip("빗금 한 칸의 크기. 도트 단위다.")]
        [SerializeField, Min(1)] int tileDots = 8;
        [SerializeField, Min(0.01f)] float pixelSize = 4f;

        Vector2 middle, radii;

        public override Texture mainTexture => tile != null ? tile : base.mainTexture;

        /// <summary>구멍의 자리와 크기를 바꾼다. 도트 단위다.</summary>
        public void Open(Vector2 newMiddle, Vector2 newRadii)
        {
            if (newMiddle == middle && newRadii == radii) return;
            middle = newMiddle;
            radii = newRadii;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect area = rectTransform.rect;
            int width = Mathf.CeilToInt(area.width / pixelSize), height = Mathf.CeilToInt(area.height / pixelSize);
            int bottom = Mathf.Clamp(Mathf.RoundToInt(middle.y - radii.y), 0, height);
            int top = Mathf.Clamp(Mathf.RoundToInt(middle.y + radii.y), bottom, height);

            Cover(mesh, 0, 0, width, bottom);
            Cover(mesh, 0, top, width, height);
            for (int y = bottom; y < top; y++)
            {
                float lift = (y + 0.5f - middle.y) / radii.y;
                float half = radii.x * Mathf.Sqrt(Mathf.Max(0f, 1f - lift * lift));
                Cover(mesh, 0, y, Mathf.Clamp(Mathf.RoundToInt(middle.x - half), 0, width), y + 1);
                Cover(mesh, Mathf.Clamp(Mathf.RoundToInt(middle.x + half), 0, width), y, width, y + 1);
            }
        }

        void Cover(VertexHelper mesh, int left, int bottom, int right, int top)
        {
            if (right <= left || top <= bottom) return;
            int first = mesh.currentVertCount;
            Corner(mesh, left, bottom);
            Corner(mesh, left, top);
            Corner(mesh, right, top);
            Corner(mesh, right, bottom);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first + 2, first + 3, first);
        }

        void Corner(VertexHelper mesh, int x, int y) =>
            mesh.AddVert(new Vector3(x, y) * pixelSize, color, new Vector2(x, y) / tileDots);
    }
}
