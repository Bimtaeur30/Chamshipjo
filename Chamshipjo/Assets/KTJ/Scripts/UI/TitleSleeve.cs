using UnityEngine;
using UnityEngine.UI;

namespace KTJ
{
    // Draw a stepped jacket silhouette between the shoulder, elbow and moving cuff.
    public sealed class TitleSleeve : MaskableGraphic
    {
        [SerializeField] RectTransform hand;
        [SerializeField] float side;
        Vector2 cuff;

        Vector2 Wrist => rectTransform.InverseTransformPoint(hand.TransformPoint(new Vector3(-37, -21)));

        void LateUpdate()
        {
            if ((Wrist - cuff).sqrMagnitude > 4) SetVerticesDirty();
        }

        static float Distance(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1));
            return (p - (a + t * ab)).magnitude;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (!hand) return;
            cuff = Wrist;
            var shoulder = new Vector2(side * 151, 245);
            var elbow = new Vector2(side * Mathf.Max(221, Mathf.Abs(cuff.x) + 21), 169 + (cuff.y - 130) * .46f);
            const int dot = 12;
            for (int y = 36; y < 300; y += dot)
            for (int j = 72; j < 336; j += dot)
            {
                int x = side > 0 ? j : -j - dot;
                var p = new Vector2(x + 6, y + 6);
                float distance = Mathf.Min(Distance(p, shoulder, elbow), Distance(p, elbow, cuff));
                if (distance > 49) continue;
                Color32 color = distance > 38 ? new Color32(32,23,36,255)
                    : p.y < elbow.y - 13 ? new Color32(43,52,79,255)
                    : distance > 24 ? new Color32(78,101,147,255) : new Color32(60,70,106,255);
                int i = mesh.currentVertCount;
                mesh.AddVert(new Vector3(x,y),color,Vector2.zero);
                mesh.AddVert(new Vector3(x,y+dot),color,Vector2.zero);
                mesh.AddVert(new Vector3(x+dot,y+dot),color,Vector2.zero);
                mesh.AddVert(new Vector3(x+dot,y),color,Vector2.zero);
                mesh.AddTriangle(i,i+1,i+2);
                mesh.AddTriangle(i,i+2,i+3);
            }
        }
    }
}
