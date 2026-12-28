using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>초기화, 저장하기, 돌아가기 버튼. 올리면 테두리가 밝아지고 누르면 오므라들었다가 펴진다.</summary>
public class SettingsUIBox : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] Button button;
    [SerializeField] RectTransform frame;
    [SerializeField] Image fill;
    [SerializeField] SettingsUIOutline edge;
    [SerializeField] Text label;
    [SerializeField] TitleUILetters letters;
    [Tooltip("눌렀을 때 테두리를 따라 그어지는 선. 저장하기에만 있다.")]
    [SerializeField] SettingsUIOutline stroke;

    [Header("색")]
    [SerializeField] Color normalEdge = new Color32(0x0a, 0x1a, 0x14, 0xff);
    [SerializeField] Color brightEdge = new Color32(0xee, 0xf3, 0xe6, 0xff);
    [SerializeField] Color markedText = new Color32(0xff, 0xe0, 0x7a, 0xff);

    const float NormalAlpha = 0.5f;
    const float HoverAlpha = 0.32f;
    const float PressAlpha = 0.75f;
    const float PressTime = 0.1f;
    const float LetterDelay = 0.035f;
    const float HopTime = 0.17f;
    const float HopHeight = 5f;

    // 누른 뒤 시간에 따라 안쪽으로 들어가는 도트 수
    static readonly float[] ShrinkUntil = { 0.06f, 0.1f, 0.16f };
    static readonly float[] ShrinkBy = { 2f, 1f, -1f };

    Vector2 size;
    Vector2 labelHome;
    Color normalText;
    string normalLabel;
    bool hovered;
    float pressTime = float.PositiveInfinity;
    float hopTime = float.PositiveInfinity;

    public Button Button => button;

    public void Setup()
    {
        size = frame.sizeDelta;
        labelHome = label.rectTransform.anchoredPosition;
        normalText = label.color;
        normalLabel = label.text;
        Unmark();
    }

    public void OnPointerEnter(PointerEventData eventData) => hovered = true;

    public void OnPointerExit(PointerEventData eventData) => hovered = false;

    void OnDisable() => hovered = false;

    public void Press() => pressTime = 0f;

    /// <summary>글자를 바꾸고 노란색으로 표시한다. shift는 체크가 들어갈 자리를 비우는 거리다.</summary>
    public void Mark(string text, float shift)
    {
        label.text = text;
        label.color = markedText;
        label.rectTransform.anchoredPosition = labelHome + new Vector2(shift, 0f);
        hopTime = 0f;
    }

    public void Unmark()
    {
        label.text = normalLabel;
        label.color = normalText;
        label.rectTransform.anchoredPosition = labelHome;
        if (stroke != null) stroke.enabled = false;
    }

    /// <summary>테두리를 따라 amount(0~1)만큼 긋는다.</summary>
    public void Stroke(float amount)
    {
        stroke.enabled = true;
        stroke.Amount = amount;
    }

    public void Tick(float deltaTime, float pixelSize)
    {
        pressTime += deltaTime;
        hopTime += deltaTime;

        float shrink = 0f;
        for (int i = ShrinkUntil.Length - 1; i >= 0; i--)
            if (pressTime < ShrinkUntil[i]) shrink = ShrinkBy[i];
        frame.sizeDelta = size - Vector2.one * (2f * shrink * pixelSize);

        Color tint = fill.color;
        tint.a = pressTime < PressTime ? PressAlpha : hovered ? HoverAlpha : NormalAlpha;
        fill.color = tint;
        edge.color = hovered ? brightEdge : normalEdge;

        for (int i = 0; i < letters.Count; i++)
        {
            float hop = HopHeight * SettingsUI.Arc((hopTime - i * LetterDelay) / HopTime);
            letters.Move(i, new Vector2(0f, Mathf.Round(hop) * pixelSize));
        }
    }
}
