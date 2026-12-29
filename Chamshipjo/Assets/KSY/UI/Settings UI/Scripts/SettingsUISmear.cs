using UnityEngine;
using UnityEngine.UI;

/// <summary>지우개가 지나간 자리에 잠깐 남는 뿌연 분필 자국.</summary>
public class SettingsUISmear : MaskableGraphic
{
    const int LinesPerBand = 6;
    const float LineGap = 4f;
    const float FirstLine = 4f;
    const float SideInset = 4f;
    const float HoldTime = 0.05f;
    const float FadeTime = 0.4f;
    const int FadeSteps = 4;

    readonly Vector2[] ranges = new Vector2[SettingsUIErasedArea.BandCount];

    SettingsUIErasedArea erase;
    float pixelSize;
    float age = float.PositiveInfinity;
    float strength;

    public void Setup(SettingsUIErasedArea eraseMarks, float dotSize)
    {
        erase = eraseMarks;
        pixelSize = dotSize;
    }

    /// <summary>지금까지 문지른 자리에 자국을 남긴다.</summary>
    public void Refresh()
    {
        for (int band = 0; band < ranges.Length; band++) ranges[band] = erase.Range(band);
        age = 0f;
        SetVerticesDirty();
    }

    public void Clear() => age = float.PositiveInfinity;

    public void Tick(float deltaTime)
    {
        age += deltaTime;
        float fade = Mathf.Clamp01(1f - (age - HoldTime) / FadeTime);
        // 부드럽게 흐려지면 도트 느낌이 깨지므로 몇 단계로 끊어서 사라진다.
        float stepped = Mathf.Ceil(fade * FadeSteps) / FadeSteps;
        if (stepped == strength) return;
        strength = stepped;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (strength <= 0f) return;

        Color tint = color;
        tint.a *= strength;
        for (int band = 0; band < ranges.Length; band++)
        {
            Vector2 range = ranges[band];
            float left = range.x + SideInset, right = range.y - SideInset;
            if (right <= left) continue;
            for (int i = 0; i < LinesPerBand; i++)
            {
                float y = SettingsUIErasedArea.BandTop(band) + FirstLine + i * LineGap + (i * 7 + band) % 3;
                int first = mesh.currentVertCount;
                mesh.AddVert(new Vector3(left, -y - 1f) * pixelSize, tint, Vector2.zero);
                mesh.AddVert(new Vector3(left, -y) * pixelSize, tint, Vector2.zero);
                mesh.AddVert(new Vector3(right, -y) * pixelSize, tint, Vector2.zero);
                mesh.AddVert(new Vector3(right, -y - 1f) * pixelSize, tint, Vector2.zero);
                mesh.AddTriangle(first, first + 1, first + 2);
                mesh.AddTriangle(first + 2, first + 3, first);
            }
        }
    }
}
