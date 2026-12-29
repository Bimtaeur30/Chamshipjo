using UnityEngine;
using UnityEngine.UI;

namespace OHY.Scripts
{
    /// <summary>시험지, 책상, 여백의 펜 자국을 설정 화면 기준 좌표로 그린다.</summary>
    public sealed class ExamPaper : MaskableGraphic
    {
        static readonly Color32 Ink = new Color32(34, 32, 30, 255);
        static readonly Color32 Pen = new Color32(51, 73, 98, 255);

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r = rectTransform.rect;
            void Quad(float l, float t, float w, float h, Color32 tint, float slope = 0)
            {
                int i = mesh.currentVertCount;
                float x = r.xMin + l, y = r.yMax - t;
                mesh.AddVert(new Vector3(x - slope, y - h), tint, Vector2.zero);
                mesh.AddVert(new Vector3(x, y), tint, Vector2.zero);
                mesh.AddVert(new Vector3(x + w, y), tint, Vector2.zero);
                mesh.AddVert(new Vector3(x + w + slope, y - h), tint, Vector2.zero);
                mesh.AddTriangle(i, i + 1, i + 2);
                mesh.AddTriangle(i, i + 2, i + 3);
            }

            Quad(0, 0, 1280, 1080, new Color32(193, 158, 117, 255));
            Quad(142, 0, 1032, 1080, new Color32(160, 127, 91, 255), 100);
            Quad(124, 0, 1032, 1080, new Color32(240, 237, 225, 255), 100);
            Quad(164, 219, 952, 7, Ink);
            Quad(308, 188, 232, 4, Ink);
            Quad(880, 188, 194, 4, Ink);

            // 공책 귀퉁이에 그린 별과 채점 표시.
            void Stroke(int x, int y, int x2, int y2, int size, Color32 tint)
            {
                int length = Mathf.Max(Mathf.Abs(x2 - x), Mathf.Abs(y2 - y));
                for (int j = 0; j <= length; j += 2)
                {
                    float f = (float)j / length;
                    Quad(Mathf.Round(Mathf.Lerp(x, x2, f) / 2) * 2,
                        Mathf.Round(Mathf.Lerp(y, y2, f) / 2) * 2, size, size, tint);
                }
            }
            Stroke(1034, 970, 1076, 882, 5, Pen);
            Stroke(1076, 882, 1090, 978, 5, Pen);
            Stroke(1090, 978, 1010, 909, 5, Pen);
            Stroke(1010, 909, 1118, 930, 5, Pen);
            Stroke(1118, 930, 1028, 969, 5, Pen);
            Stroke(1120, 886, 1134, 872, 4, Pen);
            Stroke(1131, 900, 1154, 892, 4, Pen);
            Color32 red = new Color32(210, 61, 39, 255);
            Stroke(884, 85, 905, 111, 9, red);
            Stroke(905, 111, 961, 39, 9, red);
            Stroke(905, 112, 941, 58, 6, red);
        }
    }
}
