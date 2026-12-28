using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

/// <summary>
/// V 타이틀 화면. 메뉴를 누르면 연필 쥔 손이 그 네모 칸으로 날아가 콕 찍고 휙 그어 체크한다.
/// 이미 다른 칸에 체크가 있으면 연필을 돌려 지우개로 먼저 지운다.
/// </summary>
public class TitleUIMenu : MonoBehaviour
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
    [SerializeField] TitleUISpecks specks;
    [Tooltip("연필이 빠르게 돌 때의 잔상.")]
    [SerializeField] TitleUISpecks trail;
    [SerializeField] TitleUISound sound;

    [Header("조절")]
    [Tooltip("클수록 움직임이 빨라진다.")]
    [SerializeField, Range(0.5f, 2f)] float speed = 1.5f;
    [Tooltip("도트 한 칸의 크기. 움직임을 이 간격에 맞춰 도트가 어긋나 보이지 않게 한다.")]
    [SerializeField, Min(0.01f)] float pixelSize = 6f;
    [Tooltip("켜 두면 어떤 해상도에서도 도트 한 칸이 정수 픽셀이 되어 크기가 고르다. 남는 자리는 배경이 채운다.")]
    [SerializeField] bool wholePixels = true;

    // 아래 거리는 도트 단위다. 네모 칸의 왼쪽 위 모서리에서 잰 체크의 세 점이고, 체크 그림과 같은 모양이다.
    static readonly Vector2 CheckStart = new Vector2(1.5f, -5f);
    static readonly Vector2 CheckCorner = new Vector2(6.5f, -10f);
    static readonly Vector2 CheckEnd = new Vector2(15.5f, 0.5f);
    static readonly Vector2 CheckCenter = new Vector2(6f, -6f);

    // 지우개가 지나가는 길. 칸의 가운데를 짧고 묵직하게 오가며 내려온다.
    const float RubCenter = 7.5f;
    const float RubReach = 4.5f;
    const float RubHeight = 12f;
    const int RubStrokes = 3;

    const float LongestFrame = 0.05f;
    const int None = -1;

    static readonly Color32 Ink = new Color32(0xdc, 0x0a, 0x1e, 0xff);
    static readonly Color32 InkLight = new Color32(0xff, 0x5a, 0x5f, 0xff);
    static readonly Color32 Lead = new Color32(0x2a, 0x28, 0x38, 0xff);
    static readonly Color32 Dust = new Color32(0xe8, 0xb8, 0x7e, 0xff);
    static readonly Color32 YellowTrail = new Color32(0xff, 0xf0, 0xa8, 0xff);
    static readonly Color32 PinkTrail = new Color32(0xf7, 0xb0, 0xc4, 0xff);
    static readonly Color32[] Crumbs =
    {
        new Color32(0xe2, 0x52, 0x7a, 0xff), new Color32(0xf5, 0x8b, 0xa7, 0xff), new Color32(0xa9, 0x2e, 0x56, 0xff)
    };

    Vector2 home;
    Vector2[] corners;

    int wanted = None;
    int marked = None;
    bool working;

    TitleUISpring paperX, paperY;
    Vector2 paperPull;
    TitleUISpring lookX, lookY, lookLift;

    Vector2 lastGrip;
    float lastAngle;
    Vector2Int fittedScreen;

    float Delta => Mathf.Min(Time.unscaledDeltaTime, LongestFrame) * speed;

    void Awake()
    {
        home = hand.PlacedAt(pixelSize);
        specks.Setup(pixelSize);
        trail.Setup(pixelSize);
        foreach (TitleUIItem item in items) item.Setup(sound);
        FitScreen();
    }

    void Start()
    {
        corners = new Vector2[items.Length];
        for (int i = 0; i < items.Length; i++)
        {
            int index = i;
            items[i].Button.onClick.AddListener(() => Choose(index));
            Vector2 corner = Dots(stage.InverseTransformPoint(items[i].Box.position));
            corners[i] = new Vector2(Mathf.Round(corner.x), Mathf.Round(corner.y));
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
        float delta = Delta;
        foreach (TitleUIItem item in items) item.Tick(delta, pixelSize);
        specks.Tick(delta);
        trail.Tick(delta);
        paperX.Step(paperPull.x, 10f, 0.5f, delta);
        paperY.Step(paperPull.y, 10f, 0.5f, delta);
        paper.anchoredPosition = new Vector2(Mathf.Round(paperX.Value), Mathf.Round(paperY.Value)) * pixelSize;
        Rest(delta);
    }

    // 코루틴이 손을 옮긴 다음에 그려야 하므로 LateUpdate에서 그린다.
    void LateUpdate()
    {
        if (!working)
        {
            hand.Grip = home + new Vector2(lookX.Value, lookY.Value);
            hand.Lift = Mathf.Max(0f, lookLift.Value);
            hand.Angle = TitleUIHand.WriteAngle;
        }
        float delta = Delta;
        hand.Tick(delta);
        hand.Show(pixelSize);
        LeaveTrail(delta);
    }

    /// <summary>체크를 모두 지우고 처음 상태로 돌린다. 설정 창을 닫고 돌아올 때 쓴다.</summary>
    public void ResetMenu()
    {
        StopAllCoroutines();
        working = false;
        wanted = marked = None;
        hand.Grip = lastGrip = home;
        hand.Angle = lastAngle = TitleUIHand.WriteAngle;
        hand.Lift = 0f;
        paperPull = Vector2.zero;
        specks.Clear();
        trail.Clear();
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
        while (wanted != marked || hand.Grip != home)
        {
            if (wanted == marked)
            {
                yield return GoHome(flourish);
                flourish = false;
            }
            else if (marked != None) yield return Erase();
            else
            {
                yield return Mark();
                flourish = marked != None;
            }
        }
        lookX.Reset();
        lookY.Reset();
        lookLift.Reset();
        working = false;
        items[marked].InvokeChosen();
    }

    IEnumerator Mark()
    {
        int target = wanted;
        TitleUIItem item = items[target];
        Vector2 corner = corners[target];
        float write = NextTurn(TitleUIHand.WriteAngle, false);

        yield return Fly(corner + CheckStart - TitleUIHand.ToTip(write), write, 0.24f, 17f, sound.Fly, () => wanted != target);
        if (wanted != target) yield break;

        // 콕.
        sound.Tap();
        item.Press();
        hand.Bump(3f);
        KickPaper(0f, -3.4f);
        specks.Burst(corner + CheckStart, 7, 150f, 80f, 95f, 0.18f, 2, Lead);
        yield return Wait(0.07f);

        // 짧게 내리긋고, 모서리에서 꾹 멈췄다가,
        sound.DrawDown();
        yield return Animate(0.07f, t => Draw(item, corner, Vector2.Lerp(CheckStart, CheckCorner, t * t), write));
        yield return Wait(0.07f);

        // 휙 올려 긋는다.
        sound.DrawUp();
        yield return Animate(0.075f, t => Draw(item, corner, Vector2.Lerp(CheckCorner, CheckEnd, t * t), write + 5f * t));
        marked = target;
        sound.CheckPop();
        item.ShowDrawn(1f);
        item.Swell();
        item.Press();
        item.Hop(7f);
        KickPaper(1.2f, 3.6f);
        // 고르지 않은 메뉴도 충격에 같이 들썩인다.
        foreach (TitleUIItem other in items)
        {
            if (other == item) continue;
            other.Press();
            other.Hop(2f);
        }
        specks.Burst(corner + CheckCenter, 12, 0f, 180f, 125f, 0.24f, 3, Ink);
        specks.Burst(corner + CheckEnd, 11, 52f, 30f, 230f, 0.36f, 2, Ink, 420f);
        specks.Burst(corner + CheckEnd, 6, 60f, 50f, 150f, 0.3f, 1, InkLight, 420f);

        // 긋던 힘으로 손목이 넘어간다.
        Vector2 from = hand.Grip;
        yield return Animate(0.17f, t =>
        {
            float eased = EaseOut(t);
            hand.Grip = from + new Vector2(16f, 18f) * eased;
            hand.Angle = write + 5f + 10f * eased;
            hand.Lift = 11f * eased;
        });
    }

    void Draw(TitleUIItem item, Vector2 corner, Vector2 tip, float angle)
    {
        hand.Angle = angle;
        hand.Grip = corner + tip - TitleUIHand.ToTip(angle);
        item.ShowDrawn(Mathf.InverseLerp(CheckStart.x, CheckEnd.x, tip.x));
    }

    IEnumerator Erase()
    {
        TitleUIItem item = items[marked];
        Vector2 corner = corners[marked];
        float erase = NextTurn(TitleUIHand.EraseAngle, true);

        yield return Fly(corner + RubPoint(0f) - TitleUIHand.ToEraser(erase), erase, 0.32f, 15f, sound.Fly, () => wanted == marked);
        if (wanted == marked) yield break;

        // 꾹.
        sound.RubPress();
        item.Hold(true);
        hand.Bump(4f);
        KickPaper(0f, -3f);
        yield return Wait(0.05f);

        // 연필 각도는 그대로 두고, 갈수록 빠르게 세 번 문지른다. 종이가 손에 끌려 들썩인다.
        int stroke = 0;
        sound.Rub();
        yield return Animate(0.36f, t =>
        {
            float amount = Mathf.Lerp(t, t * t, 0.4f);
            float drag = Mathf.Sin(amount * RubStrokes * Mathf.PI);
            hand.Angle = erase;
            hand.Grip = corner + RubPoint(amount) - TitleUIHand.ToEraser(hand.Angle);
            item.ShowRubbed(amount);
            paperPull = new Vector2(-1.2f * drag, 0f);
            for (; stroke < Mathf.FloorToInt(amount * RubStrokes); stroke++)
            {
                ScatterCrumbs(corner + RubPoint((stroke + 1f) / RubStrokes), stroke % 2 == 0 ? -1f : 1f, corner.y);
                if (stroke + 1 < RubStrokes) sound.Rub();
            }
        });
        marked = None;
        paperPull = Vector2.zero;
        item.Hold(false);
        item.Press();
        item.Hop(3f);

        // 가루를 탁 털어 낸다.
        sound.Sweep();
        specks.Sweep(new Vector2(150f, -35f), 0.26f);
        Vector2 from = hand.Grip;
        yield return Animate(0.09f, t =>
        {
            float eased = EaseOut(t);
            hand.Grip = from + new Vector2(11f, 6f) * eased;
            hand.Angle = erase + 5f * eased;
            hand.Lift = 6f * eased;
        });
    }

    void ScatterCrumbs(Vector2 position, float side, float boxTop)
    {
        for (int i = 0; i < 8; i++)
        {
            Vector2 velocity = new Vector2(side * Random.Range(15f, 60f), Random.Range(25f, 70f));
            specks.Crumb(position, velocity, boxTop - Random.Range(15f, 20f), 2f, Crumbs[Random.Range(0, Crumbs.Length)]);
        }
    }

    IEnumerator GoHome(bool flourish)
    {
        // 체크하고 돌아올 때는 연필을 한 바퀴 핑그르르 돌린다.
        float write = NextTurn(TitleUIHand.WriteAngle, flourish);
        Action launchSound = sound.Fly;
        if (flourish) launchSound = sound.Spin;
        yield return Fly(home, write, flourish ? 0.38f : 0.26f, flourish ? 20f : 10f, launchSound, () => wanted != marked);
        if (wanted != marked) yield break;

        // 책상에 탁, 한 번에 멈춘다.
        hand.Angle = TitleUIHand.WriteAngle;
        lastAngle = hand.Angle;
        sound.Land();
        TapDesk(4f);
        yield return Animate(0.1f, t => hand.Lift = 12f * t * (1f - t));
    }

    void TapDesk(float strength)
    {
        hand.Bump(strength);
        specks.Burst(home + TitleUIHand.ToTip(TitleUIHand.WriteAngle), Mathf.CeilToInt(strength), 90f, 85f, 45f, 0.18f, 2, Dust);
    }

    /// <summary>
    /// 뒤로 쭉 당겼다가 휘어진 길로 빠르게 날아가, 지나치지 않고 바로 내려찍는다.
    /// stop이 참이 되면 그 자리에서 멈춘다.
    /// </summary>
    IEnumerator Fly(Vector2 target, float angle, float seconds, float height, Action launchSound, Func<bool> stop)
    {
        Vector2 from = hand.Grip;
        float fromAngle = hand.Angle;
        float fromLift = hand.Lift;
        Vector2 way = target - from;
        float distance = way.magnitude;

        if (fromLift < 4f && distance > 30f)
        {
            Vector2 back = way * (-10f / distance) + new Vector2(0f, -2f);
            for (float time = 0f; time < 0.09f; time += Delta)
            {
                if (stop()) yield break;
                float eased = EaseOut(time / 0.09f);
                hand.Grip = from + back * eased;
                hand.Angle = fromAngle - 5f * eased;
                hand.Lift = Mathf.Lerp(fromLift, 4f, eased);
                yield return null;
            }
            from = hand.Grip;
            fromAngle = hand.Angle;
            fromLift = hand.Lift;
        }

        launchSound();
        Vector2 bend = (from + target) * 0.5f + new Vector2(0f, distance * 0.24f);
        for (float time = 0f; time < seconds; time += Delta)
        {
            if (stop()) yield break;
            float t = time / seconds;
            hand.Grip = Curve(from, bend, target, EaseOut(t));
            hand.Angle = Mathf.Lerp(fromAngle, angle, EaseOut(t * 1.1f));
            // 다 와서 한 번에 내려온다.
            float drop = Mathf.InverseLerp(0.8f, 1f, t);
            hand.Lift = Mathf.Lerp(fromLift, height, EaseOut(t / 0.4f)) * (1f - drop * drop);
            yield return null;
        }
        hand.Grip = target;
        hand.Angle = angle;
        hand.Lift = 0f;
    }

    // 쉬는 동안: 마우스를 올린 메뉴 쪽으로 살짝 다가간다. 그 밖에는 완전히 멈춰 있다.
    void Rest(float delta)
    {
        if (working) return;

        int hovered = Array.FindIndex(items, item => item.Hovered);
        Vector2 look = Vector2.zero;
        if (hovered != None && hovered != marked)
        {
            Vector2 way = corners[hovered] + CheckStart - TitleUIHand.ToTip(TitleUIHand.WriteAngle) - home;
            look = way * (6f / way.magnitude);
        }
        lookX.Step(look.x, 3.6f, 1f, delta);
        lookY.Step(look.y, 3.6f, 1f, delta);
        lookLift.Step(look != Vector2.zero ? 3f : 0f, 3.6f, 1f, delta);
    }

    void LeaveTrail(float delta)
    {
        if (delta <= 0f) return;
        float turned = hand.Angle - lastAngle;
        Vector2 moved = hand.Grip - lastGrip;
        if (Mathf.Abs(turned) / delta > 500f)
        {
            Vector2 raise = new Vector2(-0.2f, 0.8f) * hand.Lift;
            int steps = Mathf.CeilToInt(Mathf.Abs(turned) / 2.5f);
            for (int i = 0; i < steps; i++)
            {
                float t = (float)i / steps;
                float angle = (lastAngle + turned * t) * Mathf.Deg2Rad;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 center = lastGrip + moved * t + raise;
                float life = 0.04f + 0.04f * t;
                trail.Trail(center + direction * 50f, life, 9, PinkTrail);
                trail.Trail(center - direction * 58f, life, 7, YellowTrail);
            }
        }
        lastGrip = hand.Grip;
        lastAngle = hand.Angle;
    }

    void KickPaper(float x, float y)
    {
        paperX.Kick(x * 90f);
        paperY.Kick(y * 90f);
    }

    void FitScreen()
    {
        Vector2Int screen = new Vector2Int(Screen.width, Screen.height);
        if (!wholePixels || screen == fittedScreen) return;
        fittedScreen = screen;

        Vector2 stageDots = Dots(stage.rect.size);
        Vector2 backgroundDots = Dots(background.rect.size);
        int dot = Mathf.FloorToInt(Mathf.Min(screen.x / stageDots.x, screen.y / stageDots.y));
        bool covered = dot >= 1 && screen.x <= backgroundDots.x * dot && screen.y <= backgroundDots.y * dot;

        // 배경이 화면을 다 덮지 못하는 비율이면 원래의 화면 맞춤을 쓴다.
        scaler.uiScaleMode = covered ? CanvasScaler.ScaleMode.ConstantPixelSize : CanvasScaler.ScaleMode.ScaleWithScreenSize;
        if (covered) scaler.scaleFactor = dot / pixelSize;
        // 창의 가로나 세로가 홀수면 가운데가 반 픽셀 어긋나므로 그만큼 옮긴다.
        stage.anchoredPosition = covered ? new Vector2(screen.x % 2, screen.y % 2) * (0.5f * pixelSize / dot) : Vector2.zero;
    }

    IEnumerator Animate(float seconds, Action<float> step)
    {
        for (float time = 0f; time < seconds; time += Delta)
        {
            step(time / seconds);
            yield return null;
        }
        step(1f);
    }

    IEnumerator Wait(float seconds) => Animate(seconds, t => { });

    /// <summary>지금 각도에서 이어지는 target 각도. forward면 항상 같은 방향으로 돌고, 아니면 가까운 쪽으로 돈다.</summary>
    float NextTurn(float target, bool forward)
    {
        float turn = Mathf.Repeat(target - hand.Angle, 360f);
        if (!forward && turn > 180f) turn -= 360f;
        return hand.Angle + turn;
    }

    static Vector2 RubPoint(float t) =>
        new Vector2(RubCenter + RubReach * Mathf.Cos(t * RubStrokes * Mathf.PI), -RubHeight * t);

    Vector2 Dots(Vector2 length) => length / pixelSize;

    static Vector2 Curve(Vector2 from, Vector2 bend, Vector2 to, float t) =>
        from * ((1f - t) * (1f - t)) + bend * (2f * (1f - t) * t) + to * (t * t);

    static float EaseOut(float t)
    {
        float left = 1f - Mathf.Clamp01(t);
        return 1f - left * left * left;
    }
}
