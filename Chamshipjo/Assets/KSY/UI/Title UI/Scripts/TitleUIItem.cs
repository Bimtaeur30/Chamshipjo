using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>타이틀의 메뉴 한 줄. 눌리는 네모 칸, 그 안의 체크, 한 글자씩 튀는 글씨를 맡는다.</summary>
public class TitleUIItem : PixelUIMenuItem<TitleUISound>
{
    const float SwellFrameTime = 0.065f;

    // 네모 칸 그림의 순서는 옆면의 높이 0~3이다. 0이면 완전히 눌린 모습, 2가 평소.
    const int BoxFrames = 4;
    const int RestDepth = 2;
    static readonly int[] PressSteps = { 0, 0, 1, 3, 3, 1, 2 };
    const float PressStepTime = 0.032f;

    const float LetterDelay = 0.045f;
    const float FirstHop = 0.2f;
    const float SecondHop = 0.13f;

    [Tooltip("오브젝트의 위치가 네모 칸의 왼쪽 위 모서리.")]
    [SerializeField] RawImage box;
    [SerializeField] RawImage check;
    [Tooltip("메뉴 글씨. 내용은 같은 오브젝트의 Text에서 바꾼다.")]
    [SerializeField] PixelUILetters letters;

    /// <summary>화면 가운데에서 네모 칸의 왼쪽 위 모서리까지 (도트).</summary>
    public Vector2 Corner { get; private set; }

    Vector2 checkHome;
    int checkFrame;
    float swellTime = float.PositiveInfinity;
    float pressTime = float.PositiveInfinity;
    float hopTime = float.PositiveInfinity;
    float hopHeight;
    bool held;
    PixelUISpring nudge;

    void Awake()
    {
        checkHome = check.rectTransform.anchoredPosition;
    }

    /// <summary>시험지가 들썩이기 전에 칸의 자리를 기억해 둔다.</summary>
    public void RememberCorner(RectTransform stage, float pixelSize) =>
        Corner = PixelUIDots.Round(stage.InverseTransformPoint(box.rectTransform.position) / pixelSize);

    public override void OnPointerDown(PointerEventData eventData) => Sound.ClickItem();

    protected override void OnHoverChanged()
    {
        if (Hovered) Sound.Hover();
    }

    public void ResetItem()
    {
        checkFrame = PixelUICheckFrames.Empty;
        swellTime = pressTime = hopTime = float.PositiveInfinity;
        held = false;
        nudge.Reset();
    }

    /// <summary>칸이 쏙 눌렸다가 톡 튀어나온다.</summary>
    public void Press() => pressTime = 0f;

    /// <summary>손이 문지르는 동안 칸을 눌러 둔다.</summary>
    public void Hold(bool on) => held = on;

    /// <summary>글자가 왼쪽부터 차례로 통통 튄다.</summary>
    public void Hop(float height)
    {
        hopTime = 0f;
        hopHeight = height;
    }

    /// <summary>막 그은 체크가 한 번 부풀었다가 제 모양이 된다.</summary>
    public void Swell() => swellTime = 0f;

    /// <summary>체크를 왼쪽부터 amount(0~1)만큼 그린 모습.</summary>
    public void ShowDrawn(float amount) => checkFrame = PixelUICheckFrames.Drawn(amount);

    /// <summary>체크를 위에서부터 amount(0~1)만큼 지운 모습.</summary>
    public void ShowRubbed(float amount) => checkFrame = PixelUICheckFrames.Rubbed(amount);

    public void Tick(float deltaTime, float pixelSize)
    {
        swellTime += deltaTime;
        pressTime += deltaTime;
        hopTime += deltaTime;
        nudge.Step(Hovered ? 3f : 0f, 5f, 0.4f, deltaTime);

        int depth = PixelUIFrames.Step(PressSteps, pressTime, PressStepTime, held ? 0 : Hovered ? RestDepth + 1 : RestDepth);
        box.uvRect = PixelUIFrames.Cell(depth, BoxFrames);

        int swell = Mathf.FloorToInt(Mathf.Min(swellTime / SwellFrameTime, PixelUICheckFrames.SwellFrames));
        int frame = swell < PixelUICheckFrames.SwellFrames ? PixelUICheckFrames.Swell(swell) : checkFrame;
        check.enabled = frame != PixelUICheckFrames.Empty;
        check.uvRect = PixelUICheckFrames.Cell(frame);
        // 체크는 칸의 윗면에 그려져 있어서 칸과 함께 오르내린다.
        check.rectTransform.anchoredPosition = checkHome + Vector2.up * ((depth - RestDepth) * pixelSize);

        for (int i = 0; i < letters.Count; i++)
        {
            Vector2 offset = new Vector2(nudge.Value, HopOffset(hopTime - i * LetterDelay) * hopHeight);
            letters.Move(i, PixelUIDots.Round(offset) * pixelSize);
        }
    }

    // 크게 한 번, 작게 한 번 튄다.
    static float HopOffset(float time) =>
        time < FirstHop ? PixelUIEase.Arc(time / FirstHop) : 0.35f * PixelUIEase.Arc((time - FirstHop) / SecondHop);
}
