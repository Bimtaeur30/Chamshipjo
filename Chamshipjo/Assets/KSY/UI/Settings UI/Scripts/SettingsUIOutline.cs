using UnityEngine;
using UnityEngine.UI;

/// <summary>네모의 안쪽 가장자리를 따라 그린 한 줄. 왼쪽 위에서 시계 방향으로 일부만 그을 수 있다.</summary>
public class SettingsUIOutline : MaskableGraphic
{
    [SerializeField, Min(0.01f)] float thickness = 6f;

    float amount = 1f;

    /// <summary>둘레 가운데 그어진 만큼 (0~1).</summary>
    public float Amount
    {
        set
        {
            if (amount == value) return;
            amount = value;
            SetVerticesDirty();
        }
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = rectTransform.rect;
        float left = rect.xMin, right = rect.xMax, bottom = rect.yMin, top = rect.yMax;
        // 도트 단위로 끊어서 늘어나게 한다.
        float remaining = Mathf.Round(amount * 2f * (rect.width + rect.height) / thickness) * thickness;

        float length = Take(ref remaining, rect.width);
        AddBar(mesh, left, left + length, top - thickness, top);
        length = Take(ref remaining, rect.height);
        AddBar(mesh, right - thickness, right, top - length, top);
        length = Take(ref remaining, rect.width);
        AddBar(mesh, right - length, right, bottom, bottom + thickness);
        length = Take(ref remaining, rect.height);
        AddBar(mesh, left, left + thickness, bottom, bottom + length);
    }

    static float Take(ref float remaining, float side)
    {
        float length = Mathf.Clamp(remaining, 0f, side);
        remaining -= length;
        return length;
    }

    void AddBar(VertexHelper mesh, float left, float right, float bottom, float top)
    {
        if (right <= left || top <= bottom) return;
        int first = mesh.currentVertCount;
        mesh.AddVert(new Vector3(left, bottom), color, Vector2.zero);
        mesh.AddVert(new Vector3(left, top), color, Vector2.zero);
        mesh.AddVert(new Vector3(right, top), color, Vector2.zero);
        mesh.AddVert(new Vector3(right, bottom), color, Vector2.zero);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first + 2, first + 3, first);
    }
}
