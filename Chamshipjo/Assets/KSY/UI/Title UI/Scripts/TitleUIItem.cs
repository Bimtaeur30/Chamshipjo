using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>V 타이틀의 메뉴 한 줄. 눌리는 네모 칸, 그 안의 체크, 한 글자씩 튀는 글씨를 맡는다.</summary>
public class TitleUIItem : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler
{
    // 체크 그림의 순서: 빈 칸, 그려지는 장면, 지워지는 장면, 부풀었다 가라앉는 장면.
    const int DrawFrames = 15;
    const int RubFrames = 14;
    const int SwellFrames = 2;
    const int CheckFrames = 1 + DrawFrames + RubFrames + SwellFrames;
    const float SwellFrameTime = 0.065f;

    // 네모 칸 그림의 순서는 옆면의 높이 0~3이다. 0이면 완전히 눌린 모습, 2가 평소.
    const int BoxFrames = 4;
    const int RestDepth = 2;
    static readonly int[] PressSteps = { 0, 0, 1, 3, 3, 1, 2 };
    const float PressStepTime = 0.032f;

    const float LetterDelay = 0.045f;
    const float FirstHop = 0.2f;
    const float SecondHop = 0.13f;

    [SerializeField] Button button;
    [Tooltip("오브젝트의 위치가 네모 칸의 왼쪽 위 모서리.")]
    [SerializeField] RawImage box;
    [SerializeField] RawImage check;
    [Tooltip("메뉴 글씨. 내용은 같은 오브젝트의 Text에서 바꾼다.")]
    [SerializeField] TitleUILetters letters;

    [Tooltip("체크를 마치고 손이 제자리로 돌아온 뒤 실행된다. 씬 이동, 설정 창, 종료를 여기에 연결한다.")]
    [SerializeField] UnityEvent onChosen;

    public Button Button => button;
    public RectTransform Box => box.rectTransform;
    public bool Hovered { get; private set; }

    TitleUISound sound;
    Vector2 checkHome;
    int checkFrame;
    float swellTime = float.PositiveInfinity;
    float pressTime = float.PositiveInfinity;
    float hopTime = float.PositiveInfinity;
    float hopHeight;
    bool held;
    TitleUISpring nudge;

    void Awake()
    {
        checkHome = check.rectTransform.anchoredPosition;
    }

    void OnDisable() => Hovered = false;

    /// <summary>TitleUIMenu가 시작할 때 효과음을 넘겨준다.</summary>
    public void Setup(TitleUISound titleSound) => sound = titleSound;

    public void OnPointerEnter(PointerEventData eventData)
    {
        Hovered = true;
        sound.Hover();
    }

    public void OnPointerExit(PointerEventData eventData) => Hovered = false;

    public void OnPointerDown(PointerEventData eventData) => sound.ClickItem();

    public void ResetItem()
    {
        checkFrame = 0;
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
    public void ShowDrawn(float amount) => checkFrame = Mathf.CeilToInt(Mathf.Clamp01(amount) * DrawFrames);

    /// <summary>체크를 위에서부터 amount(0~1)만큼 지운 모습.</summary>
    public void ShowRubbed(float amount) =>
        checkFrame = amount >= 1f ? 0 : DrawFrames + Mathf.CeilToInt(Mathf.Clamp01(amount) * RubFrames);

    public void InvokeChosen() => onChosen.Invoke();

    public void Tick(float deltaTime, float pixelSize)
    {
        swellTime += deltaTime;
        pressTime += deltaTime;
        hopTime += deltaTime;
        nudge.Step(Hovered ? 3f : 0f, 5f, 0.4f, deltaTime);

        int step = Mathf.FloorToInt(Mathf.Min(pressTime / PressStepTime, PressSteps.Length));
        int depth = step < PressSteps.Length ? PressSteps[step] : held ? 0 : Hovered ? RestDepth + 1 : RestDepth;
        box.uvRect = new Rect((float)depth / BoxFrames, 0f, 1f / BoxFrames, 1f);

        int swell = Mathf.FloorToInt(Mathf.Min(swellTime / SwellFrameTime, SwellFrames));
        int frame = swell < SwellFrames ? 1 + DrawFrames + RubFrames + swell : checkFrame;
        check.enabled = frame > 0;
        check.uvRect = new Rect((float)frame / CheckFrames, 0f, 1f / CheckFrames, 1f);
        // 체크는 칸의 윗면에 그려져 있어서 칸과 함께 오르내린다.
        check.rectTransform.anchoredPosition = checkHome + Vector2.up * ((depth - RestDepth) * pixelSize);

        for (int i = 0; i < letters.Count; i++)
        {
            Vector2 offset = new Vector2(nudge.Value, HopOffset(hopTime - i * LetterDelay) * hopHeight);
            letters.Move(i, new Vector2(Mathf.Round(offset.x), Mathf.Round(offset.y)) * pixelSize);
        }
    }

    // 크게 한 번, 작게 한 번 튄다.
    static float HopOffset(float time)
    {
        if (time <= 0f || time >= FirstHop + SecondHop) return 0f;
        return time < FirstHop ? Arc(time / FirstHop) : 0.35f * Arc((time - FirstHop) / SecondHop);
    }

    static float Arc(float t) => 4f * t * (1f - t);
}
