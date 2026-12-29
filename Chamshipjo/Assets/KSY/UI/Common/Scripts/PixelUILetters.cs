using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 같은 오브젝트의 Text를 한 글자씩 따로 움직인다. 글자 내용은 Text에서 자유롭게 바꿔도 된다.
/// </summary>
[RequireComponent(typeof(Text))]
public class PixelUILetters : BaseMeshEffect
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

    /// <summary>글자가 왼쪽부터 delay씩 늦게 통통 튄다. time은 튀기 시작한 뒤의 시간이고 height는 도트 단위다.</summary>
    public void Hop(float time, float delay, float duration, float height, float pixelSize)
    {
        for (int i = 0; i < Count; i++)
        {
            float hop = height * PixelUIEase.Arc((time - i * delay) / duration);
            Move(i, new Vector2(0f, Mathf.Round(hop) * pixelSize));
        }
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
