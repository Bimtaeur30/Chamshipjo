using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>자 위의 자석을 끌어 0~100%를 정하는 항목.</summary>
public class SettingsUISlider : SettingsUIRow, IPointerDownHandler, IPointerUpHandler, IDragHandler, IInitializePotentialDragHandler
{
    [Tooltip("누르고 끌 수 있는 자리. 자와 같은 크기.")]
    [SerializeField] RectTransform track;
    [Tooltip("자석까지 그어지는 색연필 선.")]
    [SerializeField] RectTransform line;
    [SerializeField] Text percent;
    [SerializeField] TitleUILetters percentLetters;
    [SerializeField] SettingsUIPiece magnet;
    [SerializeField] Graphic magnetShadow;

    // 아래 거리는 도트 단위다.
    const float StepWidth = 9f;
    const float FirstStep = 8.5f;
    const float ZeroX = 158.5f;
    const float LineWidthAtZero = 2f;

    const float DropTime = 0.11f;
    const float DropHeight = 12f;
    const float LiftHeight = 5f;
    const float LiftedAbove = 2f;
    const float FlatTime = 0.07f;
    const float HopTime = 0.17f;
    const float HopDelay = 0.035f;
    const float HopHeight = 4f;
    const float AttachAt = 0.75f;

    const int RestFrame = 0, LiftedFrame = 1, FlatFrame = 2;

    TitleUISpring position;
    TitleUISpring lift;
    float dropTime = float.PositiveInfinity;
    float flatTime = float.PositiveInfinity;
    float hopTime = float.PositiveInfinity;
    bool grabbed;
    float grabbedAt;
    RectTransform shadowRect;
    Vector2 shadowHome;

    public override bool Complete => Written >= 1f && magnet.Attached;
    protected override bool Highlighted => base.Highlighted || grabbed;

    public override void Setup(SettingsUI owner, RectTransform board, Transform fallingLayer, SettingsUIErase erase, float pixelSize)
    {
        base.Setup(owner, board, fallingLayer, erase, pixelSize);
        magnet.Setup(fallingLayer, pixelSize);
        shadowRect = magnetShadow.rectTransform;
        shadowHome = shadowRect.anchoredPosition;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        grabbed = false;
    }

    // 살짝만 움직여도 바로 끌리게 한다.
    public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = false;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!Owner.AcceptsInput) return;
        if (!RectTransformUtility.RectangleContainsScreenPoint(track, eventData.position, eventData.pressEventCamera)) return;
        grabbed = true;
        Owner.Sound.MagnetGrab();
        Follow(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (grabbed && Owner.AcceptsInput) Follow(eventData);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!grabbed) return;
        grabbed = false;
        Stick();
    }

    void Follow(PointerEventData eventData)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(track, eventData.position, eventData.pressEventCamera, out Vector2 point);
        grabbedAt = Mathf.Clamp((point.x / PixelSize - FirstStep) / StepWidth, 0f, SettingsUIData.Levels);

        int level = Mathf.RoundToInt(grabbedAt);
        if (level == Value) return;
        bool up = level > Value;
        SettingsUIData.Set(Key, level);
        ShowPercent();
        hopTime = 0f;
        Owner.Sound.Step((float)level / SettingsUIData.Levels);

        Vector2 spot = new Vector2(ZeroX + level * StepWidth, -CenterLine);
        Owner.Puff(spot, 3, up ? 180f : 0f, 50f, 55f, 0.22f);
        if (level != 0 && level != SettingsUIData.Levels) return;
        Owner.Puff(spot, 7, up ? 0f : 180f, 70f, 90f, 0.3f);
        Owner.Shake(new Vector2(up ? 1f : -1f, 0f));
    }

    void ShowPercent() => percent.text = Value * SettingsUIData.Levels + "%";

    void Stick()
    {
        flatTime = 0f;
        Owner.Ring(new Vector2(ZeroX + Value * StepWidth, -CenterLine));
        Owner.Shake(new Vector2(0f, -1.5f));
        Owner.Sound.MagnetStick();
    }

    public override void Refresh()
    {
        ShowPercent();
        hopTime = 0f;
    }

    public override void AttachPieces(float written)
    {
        if (written < AttachAt || magnet.Attached) return;
        magnet.Attach();
        dropTime = 0f;
        position.Reset(Value * StepWidth);
        lift.Reset();
    }

    public override void Knock(float left, float right, float direction)
    {
        if (!magnet.Attached || !Reached(ZeroX + position.Value, left, right, direction)) return;
        magnet.Knock(direction);
        Owner.Sound.Knock();
    }

    public override void Clear()
    {
        base.Clear();
        magnet.Remove();
        position.Reset(Value * StepWidth);
        grabbed = false;
    }

    public override void Tick(float deltaTime)
    {
        base.Tick(deltaTime);
        flatTime += deltaTime;
        hopTime += deltaTime;
        if (magnet.Attached && dropTime < DropTime)
        {
            dropTime += deltaTime;
            if (dropTime >= DropTime) Stick();
        }

        if (grabbed) position.Step(grabbedAt * StepWidth, 16f, 1f, deltaTime);
        else position.Step(Value * StepWidth, 7f, 0.8f, deltaTime);
        lift.Step(grabbed ? LiftHeight : 0f, 8f, 1f, deltaTime);

        line.sizeDelta = new Vector2(Mathf.Max(0f, Mathf.Round(position.Value) + LineWidthAtZero) * PixelSize, line.sizeDelta.y);
        ShowMagnet();
        magnet.Tick(deltaTime);
        for (int i = 0; i < percentLetters.Count; i++)
        {
            float hop = HopHeight * SettingsUI.Arc((hopTime - i * HopDelay) / HopTime);
            percentLetters.Move(i, new Vector2(0f, Mathf.Round(hop) * PixelSize));
        }
    }

    void ShowMagnet()
    {
        magnetShadow.enabled = magnet.Attached;
        if (!magnet.Attached) return;

        float dropped = Mathf.Clamp01(dropTime / DropTime);
        float height = Mathf.Max(lift.Value, DropHeight * (1f - dropped * dropped));
        bool lifted = height > LiftedAbove;
        bool flat = !lifted && flatTime < FlatTime;
        magnet.Place(new Vector2(position.Value, height * 0.8f - (flat ? 2f : 0f)), lifted ? LiftedFrame : flat ? FlatFrame : RestFrame);

        // 들어 올릴수록 그림자가 오른쪽 아래로 벌어진다.
        Vector2 cast = new Vector2(Mathf.Round(position.Value + height * 0.6f), Mathf.Round(-height * 0.7f));
        shadowRect.anchoredPosition = shadowHome + cast * PixelSize;
    }
}
