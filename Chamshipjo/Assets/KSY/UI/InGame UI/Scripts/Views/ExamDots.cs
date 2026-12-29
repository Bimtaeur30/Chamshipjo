using UnityEngine;
using UnityEngine.UI;

namespace KSY.InGame
{
    public sealed class ExamDots : MaskableGraphic
    {
        int count = 10, solved, current = 1;
        static readonly Color32 Marker = new(232, 12, 22, 255);

        public void Show(int total, int completed, int number)
        {
            count = total;
            solved = completed;
            current = number;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            float x = rect.xMin;
            float y = rect.center.y;
            Box(mesh, x, y-36, rect.width, 72, Color.black);
            Box(mesh, x+4, y-32, rect.width-8, 64, color);
            for (int dash = 0; dash < 6; dash++)
                Box(mesh, x+62, y-33+dash*12, 4, 6, Color.black);
            Box(mesh, rect.xMax-16, y+20, 8, 8, Marker);
            if (count <= 0) return;

            float step = (rect.width - 96) / count;
            float pixel = Mathf.Min(2.5f, step / 14);
            for (int i = 0; i < count; i++)
            {
                float cx = Mathf.Round(x + 76 + step * (i + .5f));
                Dot(mesh, cx, y, pixel, i < solved);
                if (i + 1 != current || solved >= count) continue;
                for (int row = 0; row < 4; row++)
                    Box(mesh, cx - (row + .5f)*pixel, y + (7+row)*pixel,
                        (2*row+1)*pixel, pixel, Marker);
            }
        }

        // 답이 확정된 칸만 검은색으로 채운다.
        static void Dot(VertexHelper mesh, float x, float y, float pixel, bool filled)
        {
            for (int row = -5; row < 5; row++)
            {
                float dy = row + .5f;
                float outer = Mathf.Round(Mathf.Sqrt(25 - dy*dy)) * pixel;
                float inner = filled ? 0 : Mathf.Round(Mathf.Sqrt(Mathf.Max(0, 9 - dy*dy))) * pixel;
                float bottom = y + row * pixel;
                if (inner == 0) Box(mesh, x-outer, bottom, 2*outer, pixel, Color.black);
                else
                {
                    Box(mesh, x-outer, bottom, outer-inner, pixel, Color.black);
                    Box(mesh, x+inner, bottom, outer-inner, pixel, Color.black);
                }
            }
        }

        static void Box(VertexHelper mesh, float x, float y, float w, float h, Color32 tint)
        {
            int n = mesh.currentVertCount;
            mesh.AddVert(new Vector3(x, y), tint, Vector2.zero);
            mesh.AddVert(new Vector3(x, y+h), tint, Vector2.zero);
            mesh.AddVert(new Vector3(x+w, y+h), tint, Vector2.zero);
            mesh.AddVert(new Vector3(x+w, y), tint, Vector2.zero);
            mesh.AddTriangle(n, n+1, n+2);
            mesh.AddTriangle(n, n+2, n+3);
        }
    }
}
