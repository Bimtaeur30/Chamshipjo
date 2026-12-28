using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>설정 항목 한 줄. 분필로 써지고 지워지는 것과 마우스를 올렸을 때의 반응을 맡는다.</summary>
public abstract class SettingsUIRow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] SettingsUIKey key;
    [SerializeField] Text label;
    [SerializeField] Color highlight = new Color32(0xff, 0xe0, 0x7a, 0xff);

    // 줄의 왼쪽 위에서 가운데 줄까지, 그리고 글씨가 써지는 폭 (도트)
    const float CenterFromTop = 8f;
    const float WriteWidth = 278f;
    const float NudgeDistance = 3f;

    SettingsUIWipe[] wipes;
    TitleUISpring nudge;
    Vector2 labelHome;
    Color labelColor;
    bool hovered;

    protected SettingsUI Owner { get; private set; }
    protected float PixelSize { get; private set; }

    public SettingsUIKey Key => key;
    protected int Value => SettingsUIData.Get(key);

    /// <summary>칠판 위에서 이 줄의 가운데 높이와 왼쪽 끝 (도트).</summary>
    protected float CenterLine { get; private set; }
    float leftEdge;

    /// <summary>얼마나 써졌는지 (0~1).</summary>
    public float Written { get; private set; }

    /// <summary>자석이나 버튼까지 모두 붙었으면 참.</summary>
    public abstract bool Complete { get; }

    protected virtual bool Highlighted => hovered;

    public virtual void Setup(SettingsUI owner, RectTransform board, Transform fallingLayer, SettingsUIErase erase, float pixelSize)
    {
        Owner = owner;
        PixelSize = pixelSize;
        Vector2 corner = ((RectTransform)transform).anchoredPosition / pixelSize;
        leftEdge = corner.x;
        CenterLine = -corner.y + CenterFromTop;
        labelHome = label.rectTransform.anchoredPosition;
        labelColor = label.color;
        wipes = GetComponentsInChildren<SettingsUIWipe>(true);
        foreach (SettingsUIWipe wipe in wipes) wipe.Setup(board, erase, pixelSize);
    }

    public void OnPointerEnter(PointerEventData eventData) => hovered = true;

    public void OnPointerExit(PointerEventData eventData) => hovered = false;

    protected virtual void OnDisable() => hovered = false;

    /// <summary>왼쪽부터 amount(0~1)만큼 쓴 모습으로 만든다. 지운 자리가 바뀌었을 때도 부른다.</summary>
    public void Write(float amount)
    {
        Written = amount;
        float edge = Mathf.Round(leftEdge + WriteWidth * amount);
        foreach (SettingsUIWipe wipe in wipes) wipe.Show(edge);
    }

    /// <summary>지금 분필이 닿아 있는 곳 (도트, 위가 +).</summary>
    public Vector2 ChalkPoint => new Vector2(leftEdge + WriteWidth * Written, -CenterLine);

    /// <summary>써진 만큼 자석과 버튼을 붙인다.</summary>
    public abstract void AttachPieces(float written);

    /// <summary>지우개(왼쪽 끝 left, 오른쪽 끝 right)에 닿은 자석과 버튼을 direction 쪽으로 떨어뜨린다.</summary>
    public abstract void Knock(float left, float right, float direction);

    public bool IsBetween(float top, float bottom) => CenterLine >= top && CenterLine < bottom;

    public virtual void Clear()
    {
        Write(0f);
        nudge.Reset();
    }

    /// <summary>값이 바깥에서 바뀌었을 때 보이는 것을 맞춘다.</summary>
    public abstract void Refresh();

    public virtual void Tick(float deltaTime)
    {
        nudge.Step(Highlighted ? NudgeDistance : 0f, 6f, 1f, deltaTime);
        float moved = Mathf.Round(nudge.Value);
        label.rectTransform.anchoredPosition = labelHome + new Vector2(moved * PixelSize, 0f);
        label.color = moved >= 2f ? highlight : labelColor;
    }

    protected static bool Reached(float x, float left, float right, float direction) => direction > 0f ? right >= x : left <= x;
}
