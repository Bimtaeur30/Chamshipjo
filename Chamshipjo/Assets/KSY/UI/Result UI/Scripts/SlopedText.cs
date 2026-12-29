using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 글자를 한 자씩 도트 단위로 올려 비스듬한 줄에 얹는다. 글자를 돌리지 않으므로 도트가 뭉개지지 않는다.
/// 기울어진 도장의 띠에 얹는 Text에 붙인다.
/// </summary>
[RequireComponent(typeof(Text))]
public class SlopedText : BaseMeshEffect
{
    const int VerticesPerLetter = 4;

    [Tooltip("줄의 기울기. 양수면 오른쪽이 올라간다.")]
    [SerializeField, Range(-20f, 20f)] float degrees = 6f;
    [Tooltip("도트 한 칸의 크기.")]
    [SerializeField, Min(0.01f)] float pixelSize = 4f;

    public override void ModifyMesh(VertexHelper mesh)
    {
        if (!IsActive()) return;

        float slope = Mathf.Tan(degrees * Mathf.Deg2Rad) / pixelSize;
        float middle = graphic.rectTransform.rect.center.x;
        UIVertex vertex = default;

        for (int first = 0; first + VerticesPerLetter <= mesh.currentVertCount; first += VerticesPerLetter)
        {
            float left = float.MaxValue, right = float.MinValue;
            for (int i = first; i < first + VerticesPerLetter; i++)
            {
                mesh.PopulateUIVertex(ref vertex, i);
                left = Mathf.Min(left, vertex.position.x);
                right = Mathf.Max(right, vertex.position.x);
            }

            Vector3 rise = Vector3.up * (Mathf.Round(((left + right) * 0.5f - middle) * slope) * pixelSize);
            for (int i = first; i < first + VerticesPerLetter; i++)
            {
                mesh.PopulateUIVertex(ref vertex, i);
                vertex.position += rise;
                mesh.SetUIVertex(vertex, i);
            }
        }
    }
}
