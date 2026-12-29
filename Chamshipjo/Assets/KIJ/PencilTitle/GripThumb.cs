using UnityEngine;
using UnityEngine.UI;

namespace KIJ.PencilTitle
{
    // The palm is behind the pencil. Draw just the thumb from the same sprite over it.
    public sealed class GripThumb : RawImage
    {
        static readonly Vector2[] Edge =
        {
            new(342,670), new(342,584), new(386,554), new(458,508),
            new(544,469), new(596,424), new(666,431), new(716,590),
            new(637,671), new(514,742), new(392,741), new(342,700)
        };

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r = rectTransform.rect;
            void Vertex(Vector2 p)
            {
                Vector2 uv = new(p.x / 1254, 1-p.y / 1254);
                mesh.AddVert(r.min + Vector2.Scale(r.size, uv), color, uv);
            }
            Vertex(new Vector2(512,590));
            foreach (Vector2 p in Edge) Vertex(p);
            for (int i = 0; i < Edge.Length; i++)
                mesh.AddTriangle(0, i+1, (i+1)%Edge.Length+1);
        }
    }
}
