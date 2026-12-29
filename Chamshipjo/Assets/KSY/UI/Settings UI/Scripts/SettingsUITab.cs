using UnityEngine;
using UnityEngine.UI;

/// <summary>칠판 뒤에 꽂힌 이름표. 고른 쪽이 위로 솟고 색이 바뀐다.</summary>
public class SettingsUITab : MonoBehaviour
{
    [SerializeField] Button button;
    [SerializeField] Image face;
    [SerializeField] Sprite selectedFace;
    [SerializeField] Sprite normalFace;
    [Tooltip("글자가 들어 있는 부분. 고르면 한 도트 내려간다.")]
    [SerializeField] RectTransform content;
    [SerializeField] Graphic label;
    [SerializeField] Color selectedLabel = new Color32(0xf2, 0xf5, 0xea, 0xff);
    [SerializeField] Color normalLabel = new Color32(0xa9, 0xbd, 0xb2, 0xff);

    // 칠판 위에서 이름표 윗변까지의 거리 (도트)
    const float SelectedY = 4f;
    const float NormalY = 6f;
    const float HiddenY = 25f;
    const float HopTime = 0.18f;
    const float HopHeight = 4f;

    RectTransform rect;
    Vector2 contentHome;
    PixelUISpring height;
    float hopTime = float.PositiveInfinity;

    public Button Button => button;

    public void Setup()
    {
        rect = (RectTransform)transform;
        contentHome = content.anchoredPosition;
    }

    public void Hop() => hopTime = 0f;

    /// <summary>칠판 뒤로 완전히 숨긴다.</summary>
    public void Hide() => height.Reset(HiddenY);

    public void Select(bool selected, float pixelSize)
    {
        face.sprite = selected ? selectedFace : normalFace;
        label.color = selected ? selectedLabel : normalLabel;
        content.anchoredPosition = contentHome + new Vector2(0f, selected ? -pixelSize : 0f);
    }

    public void Tick(bool selected, bool hidden, float deltaTime, float pixelSize)
    {
        hopTime += deltaTime;
        height.Step(hidden ? HiddenY : selected ? SelectedY : NormalY, 5.5f, 0.6f, deltaTime);
        float y = Mathf.Round(height.Value - HopHeight * PixelUIEase.Arc(hopTime / HopTime));
        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -y * pixelSize);
    }
}
