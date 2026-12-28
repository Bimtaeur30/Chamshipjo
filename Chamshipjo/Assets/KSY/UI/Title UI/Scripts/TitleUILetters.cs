using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 같은 오브젝트의 Text를 한 글자씩 따로 움직인다. 글자 내용은 Text에서 자유롭게 바꿔도 된다.
/// </summary>
[RequireComponent(typeof(Text))]
public class TitleUILetters : BaseMeshEffect
{
    const int LetterVertices = 4;

    Vector2[] offsets = new Vector2[0];

    public int Count => ((Text)graphic).text.Length;

    /// <summary>왼쪽에서 index번째 글자를 제자리에서 offset만큼 옮긴다.</summary>
    public void Move(int index, Vector2 offset)
    {
        if (offsets.Length != Count) System.Array.Resize(ref offsets, Count);
        if (offsets[index] == offset) return;
        offsets[index] = offset;
        graphic.SetVerticesDirty();
    }

    public override void ModifyMesh(VertexHelper mesh)
    {
        if (!IsActive()) return;
        UIVertex vertex = default;
        int count = Mathf.Min(mesh.currentVertCount, offsets.Length * LetterVertices);
        for (int i = 0; i < count; i++)
        {
            mesh.PopulateUIVertex(ref vertex, i);
            vertex.position += (Vector3)offsets[i / LetterVertices];
            mesh.SetUIVertex(vertex, i);
        }
    }
}
