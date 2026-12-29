using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KSY.Tutorial
{
    /// <summary>글자를 도트로 빈틈없이 두른다. 박스 없이 하얀 시험지 위에 띄워도 읽히게 한다.</summary>
    [RequireComponent(typeof(Text))]
    public sealed class TutorialOutline : BaseMeshEffect
    {
        [SerializeField] Color32 color = new Color32(26, 18, 48, 255);
        [Tooltip("테두리의 두께. 도트 단위다.")]
        [SerializeField, Range(1, 3)] int thickness = 2;
        [SerializeField, Min(0f)] float pixelSize = 4f;

        readonly List<UIVertex> letters = new List<UIVertex>();
        readonly UIVertex[] quad = new UIVertex[4];

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive()) return;
            letters.Clear();
            for (int i = 0; i < mesh.currentVertCount; i++)
            {
                UIVertex vertex = default;
                mesh.PopulateUIVertex(ref vertex, i);
                letters.Add(vertex);
            }

            mesh.Clear();
            for (int x = -thickness; x <= thickness; x++)
                for (int y = -thickness; y <= thickness; y++)
                    if (Covers(x, y)) Add(mesh, new Vector3(x, y) * pixelSize, true);
            Add(mesh, Vector3.zero, false);
        }

        // 두꺼운 테두리는 모서리의 한 도트를 깎아 둥글린다.
        bool Covers(int x, int y)
        {
            if (x == 0 && y == 0) return false;
            return thickness == 1 || Mathf.Abs(x) < thickness || Mathf.Abs(y) < thickness;
        }

        // Text의 메시는 한 글자에 꼭짓점이 네 개씩이다.
        void Add(VertexHelper mesh, Vector3 offset, bool edge)
        {
            for (int i = 0; i + 3 < letters.Count; i += 4)
            {
                for (int corner = 0; corner < 4; corner++)
                {
                    UIVertex vertex = letters[i + corner];
                    vertex.position += offset;
                    if (edge) vertex.color = new Color32(color.r, color.g, color.b, vertex.color.a);
                    quad[corner] = vertex;
                }
                mesh.AddUIVertexQuad(quad);
            }
        }
    }
}
