using System.Collections;
using UnityEngine;

/// <summary>
/// 게임 클리어와 게임 오버에 쓰는 성적표 화면.
/// 두 손이 성적표를 아래에서 쑥 밀어 올려 꼭 쥐고, 기록 숫자를 굴려 하나씩 탁 멈춘 다음, 도장을 쾅 찍고 떼면 잉크 자국이 남는다.
/// </summary>
[RequireComponent(typeof(ResultSound))]
public class ResultReport : PixelUIAnimatedScreen
{
    [Header("기록 (게임에서 Show를 부르면 그 값으로 바뀐다)")]
    [SerializeField, Min(0)] int solvedCount;
    [SerializeField, Min(0)] int parriedCount;
    [Tooltip("걸린 시간 또는 버틴 시간(초).")]
    [SerializeField, Min(0)] int playSeconds;
    [Tooltip("켜면 Show를 부르지 않아도 위의 값으로 바로 시작한다.")]
    [SerializeField] bool playOnStart = true;

    [Header("움직이는 부분")]
    [SerializeField] JellyPart report;
    [SerializeField] RollingNumber solvedNumber;
    [SerializeField] RollingNumber parriedNumber;
    [SerializeField] ResultTime playTime;
    [Tooltip("위에서 내려와 종이를 찍고 올라가는 도장.")]
    [SerializeField] JellyPart stampTool;
    [Tooltip("종이에 남는 잉크 자국. 도장이 닿는 순간 도장 밑에 생긴다.")]
    [SerializeField] GameObject stampMark;
    [Tooltip("성적표가 놓이거나 도장이 찍힐 때 위에서부터 차례로 출렁이는 부분.")]
    [SerializeField] JellyPart[] rippleParts;
    [Tooltip("연출이 끝난 뒤에 고를 수 있게 되는 답안지의 칸.")]
    [SerializeField] ResultAnswer[] answers;

    // 아래 거리는 도트 단위다.
    const float HiddenDistance = 250f;
    const float PeekDistance = 182f;
    const float StampDistance = 190f;

    // 도장을 누르는 각도. 잉크 자국 그림이 이만큼 기울어 있다.
    const float StampTilt = 6f;

    // 세 줄이 함께 구르기 시작해서 위에서부터 하나씩 멈춘다.
    const float FirstStop = 0.8f;
    const float StopInterval = 0.4f;

    JellyPart[] jellyParts;
    ResultSound sound;
    ResultHands hands;
    int stoppedRows;
    bool shown;
    ResultAnswerSheet answerSheet;

    void Awake()
    {
        jellyParts = GetComponentsInChildren<JellyPart>(true);
        sound = GetComponent<ResultSound>();
        hands = GetComponentInChildren<ResultHands>(true);
        answerSheet = new ResultAnswerSheet(this, answers, sound, Timeline);
        Hide();
    }

    void Start()
    {
        if (playOnStart && !shown) Show(solvedCount, parriedCount, playSeconds);
    }

    /// <summary>기록을 넣고 연출을 처음부터 보여 준다. 게임이 끝났을 때 부른다.</summary>
    public void Show(int solved, int parried, int seconds)
    {
        shown = true;
        StopAllCoroutines();
        Hide();
        playTime.Ready(seconds);
        StartCoroutine(Play(solved, parried, seconds));
    }

    void Hide()
    {
        sound.StopAll();
        stoppedRows = 0;
        foreach (JellyPart part in jellyParts)
        {
            part.Speed = Speed;
            part.Rest();
        }
        report.Pose(hop: -HiddenDistance);
        solvedNumber.SetValue(0);
        parriedNumber.SetValue(0);
        playTime.Ready(0);
        stampTool.gameObject.SetActive(false);
        stampMark.SetActive(false);
        answerSheet.Close();
    }

    IEnumerator Play(int solved, int parried, int seconds)
    {
        // 씬을 막 불러온 프레임은 시간이 길게 잡혀 움직임이 건너뛰므로 잠깐 기다린다.
        yield return new WaitForSecondsRealtime(0.15f);

        yield return HandIn();
        yield return Timeline.Wait(0.12f);

        // 뒤에 멈추는 줄일수록 더 세게 멈춘다.
        StartCoroutine(RollAndStop(solvedNumber.Roll(solved, FirstStop, 0.75f, Timeline, () => Tick(0)), 0.75f));
        StartCoroutine(RollAndStop(parriedNumber.Roll(parried, FirstStop + StopInterval, 1f, Timeline, () => Tick(1)), 1f));
        yield return RollAndStop(playTime.Roll(seconds, FirstStop + StopInterval * 2f, 1.3f, Timeline, () => Tick(2)), 1.3f);
        yield return Timeline.Wait(0.2f);

        yield return PressStamp();
        answerSheet.Open();
    }

    // 아래에서 빼꼼 내다보고 몸을 웅크렸다가, 손이 종이를 쑥 밀어 올리고, 도착하면 꼭 쥔 채 출렁인다.
    IEnumerator HandIn()
    {
        sound.PaperPeek();
        yield return Timeline.Animate(0.18f, t => report.Pose(
            hop: Mathf.Lerp(-HiddenDistance, -PeekDistance, PixelUIEase.Out(t)),
            tilt: -4f));
        yield return Timeline.Animate(0.16f, t => report.Pose(
            hop: Mathf.Lerp(-PeekDistance, -PeekDistance - 14f, PixelUIEase.InOut(t)),
            squash: 0.04f * PixelUIEase.InOut(t),
            tilt: Mathf.Lerp(-4f, -6f, PixelUIEase.InOut(t))));
        sound.PaperRise();
        yield return Timeline.Animate(0.26f, t =>
        {
            report.Pose(
                hop: Mathf.Lerp(-PeekDistance - 14f, 0f, EaseLaunch(t)),
                squash: Mathf.Lerp(0.04f, -0.07f, PixelUIEase.Out(t)),
                tilt: Mathf.Lerp(-6f, 0f, t));
            hands.Pose(open: 1f, hop: PixelUIEase.Out(t));
        });

        // 올라오던 힘으로 종이가 살짝 지나쳤다가 돌아오고, 손은 꼭 쥔다.
        sound.PaperLand();
        report.Kick(hop: 8f, squash: 0.02f, tilt: 1f);
        hands.Kick(open: -0.8f);
        yield return Ripple(4f, -0.08f);
    }

    IEnumerator RollAndStop(IEnumerator roll, float impact)
    {
        yield return roll;
        stoppedRows++;
        sound.RollStop();
        report.Kick(hop: -2f * impact);
    }

    // 세 줄이 함께 구르므로, 다음에 멈출 줄의 소리만 내야 또로로록 느려지는 것이 들린다.
    void Tick(int row)
    {
        if (row == stoppedRows) sound.RollTick();
    }

    // 도장이 위에서 휙 내려와 힘을 모았다가 쾅 누르고, 떼면 잉크 자국만 남는다.
    // 손은 꽉 쥐고 버티다가 찍히는 충격에 벌어진다.
    IEnumerator PressStamp()
    {
        stampTool.Pose(hop: StampDistance, zoom: 0.3f, tilt: -16f);
        stampTool.gameObject.SetActive(true);
        sound.StampFly();
        yield return Timeline.Animate(0.2f, t => stampTool.Pose(
            hop: Mathf.Lerp(StampDistance, 22f, PixelUIEase.Out(t)),
            zoom: Mathf.Lerp(0.3f, 0.15f, PixelUIEase.Out(t)),
            tilt: Mathf.Lerp(-16f, -4f, PixelUIEase.Out(t))));
        yield return Timeline.Animate(0.18f, t =>
        {
            stampTool.Pose(
                hop: Mathf.Lerp(22f, 36f, PixelUIEase.Out(t)),
                squash: Mathf.Lerp(0f, -0.05f, PixelUIEase.Out(t)),
                zoom: Mathf.Lerp(0.15f, 0.25f, PixelUIEase.Out(t)),
                tilt: Mathf.Lerp(-4f, -8f, PixelUIEase.Out(t)));
            hands.Pose(open: -0.6f * PixelUIEase.InOut(t));
        });
        yield return Timeline.Animate(0.08f, t => stampTool.Pose(
            hop: Mathf.Lerp(36f, 0f, PixelUIEase.In(t)),
            squash: Mathf.Lerp(-0.05f, -0.1f, t),
            zoom: Mathf.Lerp(0.25f, 0f, PixelUIEase.In(t)),
            tilt: Mathf.Lerp(-8f, StampTilt, PixelUIEase.In(t))));

        // 눌린 채로 아주 잠깐 멈춰야 묵직하게 느껴진다. 자국은 도장에 가려진 이때 생긴다.
        sound.StampHit();
        stampMark.SetActive(true);
        stampTool.Pose(squash: 0.09f, tilt: StampTilt);
        report.Shake(2f);
        report.Kick(hop: -6f, squash: 0.015f);
        hands.Kick(open: 1f);
        StartCoroutine(Ripple(5f, -0.1f));
        yield return Timeline.Wait(0.12f);

        // 종이에서 쩍 떨어진 다음 위로 빠진다.
        yield return Timeline.Animate(0.1f, t => stampTool.Pose(
            hop: Mathf.Lerp(0f, 10f, PixelUIEase.Out(t)),
            squash: Mathf.Lerp(0.09f, -0.08f, PixelUIEase.Out(t)),
            tilt: StampTilt));
        yield return Timeline.Animate(0.26f, t => stampTool.Pose(
            hop: Mathf.Lerp(10f, StampDistance, PixelUIEase.In(t)),
            squash: Mathf.Lerp(-0.08f, 0f, t),
            zoom: Mathf.Lerp(0f, 0.3f, PixelUIEase.In(t)),
            tilt: Mathf.Lerp(StampTilt, -10f, PixelUIEase.In(t))));
        stampTool.gameObject.SetActive(false);
    }

    // 위에서부터 차례로 퍼져 나가는 출렁임.
    IEnumerator Ripple(float hop, float squash)
    {
        foreach (JellyPart part in rippleParts)
        {
            part.Kick(hop: hop, squash: squash);
            yield return Timeline.Wait(0.04f);
        }
    }

    // 끝에서도 멈추지 않고 달리던 힘이 남아 있다.
    static float EaseLaunch(float t) => t * (1.3f - 0.3f * t);
}
