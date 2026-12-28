using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 타이틀 화면. 메뉴를 누르면 연필 쥔 손이 그 네모 칸으로 날아가 콕 찍고 휙 그어 체크한다.
/// 이미 다른 칸에 체크가 있으면 연필을 돌려 지우개로 먼저 지운다.
/// </summary>
public class TitleUIMenu : PixelUIAnimatedScreen
{
    [SerializeField] TitleUIItem[] items;

    [Header("화면")]
    [Tooltip("1920x1080 크기의 기준 영역. 손과 메뉴가 모두 이 안에 있어야 한다.")]
    [SerializeField] RectTransform stage;
    [Tooltip("찍거나 문지를 때 들썩이는 시험지. 메뉴와 제목이 이 안에 있다.")]
    [SerializeField] RectTransform paper;
    [SerializeField] RectTransform background;
    [SerializeField] CanvasScaler scaler;

    [Header("손과 효과")]
    [SerializeField] TitleUIHand hand;
    [Tooltip("종이 위에 튀는 잉크와 지우개 가루.")]
    [SerializeField] PixelUISpecks specks;
    [Tooltip("연필이 빠르게 돌 때의 잔상.")]
    [SerializeField] PixelUISpecks trail;
    [SerializeField] TitleUISound sound;

    [Header("도트")]
    [Tooltip("도트 한 칸의 크기. 움직임을 이 간격에 맞춰 도트가 어긋나 보이지 않게 한다.")]
    [SerializeField, Min(0.01f)] float pixelSize = 6f;
    [Tooltip("켜 두면 어떤 해상도에서도 도트 한 칸이 정수 픽셀이 되어 크기가 고르다. 남는 자리는 배경이 채운다.")]
    [SerializeField] bool wholePixels = true;

    const int None = -1;

    // 마우스를 올린 메뉴 쪽으로 다가가는 거리와 드는 높이 (도트).
    const float LookDistance = 6f;
    const float LookLift = 3f;
    const float LookStiffness = 3.6f;

    PixelUIPixelFit screenFit;
    TitleUIPaper shakingPaper;
    TitleUITrail pencilTrail;
    TitleUIPenWork pen;

    int wanted = None;
    int marked = None;
    bool working;

    PixelUISpring lookX, lookY, lookLift;

    void Awake()
    {
        specks.Setup(pixelSize);
        trail.Setup(pixelSize);
        screenFit = new PixelUIPixelFit(scaler, stage, background, pixelSize);
        shakingPaper = new TitleUIPaper(paper, pixelSize);
        pencilTrail = new TitleUITrail(hand, trail);
        pen = new TitleUIPenWork(hand, shakingPaper, pencilTrail, specks, sound, Timeline, hand.PlacedAt(pixelSize));
        foreach (TitleUIItem item in items) item.Setup(sound);
        FitScreen();
    }

    void Start()
    {
        for (int i = 0; i < items.Length; i++)
        {
            int index = i;
            items[i].RememberCorner(stage, pixelSize);
            items[i].Button.onClick.AddListener(() => Choose(index));
        }
        ResetMenu();
    }

    void OnDisable()
    {
        if (working) ResetMenu();
    }

    void Update()
    {
        FitScreen();
        float delta = Timeline.Delta;
        foreach (TitleUIItem item in items) item.Tick(delta, pixelSize);
        specks.Tick(delta);
        pencilTrail.Tick(delta);
        shakingPaper.Tick(delta);
        if (!working) LookAtHovered(delta);
    }

    // 코루틴이 손을 옮긴 다음에 그려야 하므로 LateUpdate에서 그린다.
    void LateUpdate()
    {
        if (!working) pen.Rest(new Vector2(lookX.Value, lookY.Value), Mathf.Max(0f, lookLift.Value));
        float delta = Timeline.Delta;
        hand.Tick(delta);
        hand.Show(pixelSize);
        pencilTrail.Follow(delta);
    }

    /// <summary>체크를 모두 지우고 처음 상태로 돌린다. 설정 창을 닫고 돌아올 때 쓴다.</summary>
    public void ResetMenu()
    {
        StopAllCoroutines();
        working = false;
        wanted = marked = None;
        pen.Rest();
        pencilTrail.Clear();
        shakingPaper.Pull = Vector2.zero;
        specks.Clear();
        foreach (TitleUIItem item in items) item.ResetItem();
    }

    // 손이 움직이는 중에 눌러도 받는다. 마지막에 누른 것이 최종 선택이 된다.
    void Choose(int index)
    {
        wanted = index;
        items[index].Press();
        items[index].Hop(2f);
        if (!working) StartCoroutine(Work());
    }

    IEnumerator Work()
    {
        working = true;
        bool flourish = false;
        while (wanted != marked || !pen.IsHome)
        {
            if (wanted == marked)
            {
                yield return pen.GoHome(flourish, () => wanted != marked);
                flourish = false;
            }
            else if (marked != None) yield return pen.Erase(items[marked], () => wanted == marked, () => marked = None);
            else
            {
                int target = wanted;
                yield return pen.Mark(items[target], () => wanted != target, () => FinishMark(target));
                flourish = marked != None;
            }
        }
        lookX.Reset();
        lookY.Reset();
        lookLift.Reset();
        working = false;
        items[marked].InvokeChosen();
    }

    void FinishMark(int target)
    {
        marked = target;
        // 고르지 않은 메뉴도 충격에 같이 들썩인다.
        for (int i = 0; i < items.Length; i++)
        {
            if (i == target) continue;
            items[i].Press();
            items[i].Hop(2f);
        }
    }

    // 쉬는 동안: 마우스를 올린 메뉴 쪽으로 살짝 다가간다. 그 밖에는 완전히 멈춰 있다.
    void LookAtHovered(float delta)
    {
        int hovered = Array.FindIndex(items, item => item.Hovered);
        bool looking = hovered != None && hovered != marked;
        Vector2 look = Vector2.zero;
        if (looking)
        {
            Vector2 way = pen.WayTo(items[hovered]);
            look = way * (LookDistance / way.magnitude);
        }
        lookX.Step(look.x, LookStiffness, 1f, delta);
        lookY.Step(look.y, LookStiffness, 1f, delta);
        lookLift.Step(looking ? LookLift : 0f, LookStiffness, 1f, delta);
    }

    void FitScreen()
    {
        if (wholePixels) screenFit.Fit();
    }
}
