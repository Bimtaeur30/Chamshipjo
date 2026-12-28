using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 게임 클리어와 게임 오버에 쓰는 성적표 화면.
/// 성적표를 아래에서 쑥 내밀고, 기록 숫자를 굴려 하나씩 탁 멈춘 다음, 도장을 쾅 찍는다.
/// 게임 오버에서는 도장이 찍히는 순간 종이에 금이 간다.
/// </summary>
[RequireComponent(typeof(ResultSound))]
public class ResultReport : MonoBehaviour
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
    [SerializeField] RollingNumber secondsNumber;
    [SerializeField] JellyPart stamp;
    [Tooltip("도장이 찍힐 때 종이에 퍼지는 금. 비워 두면 금이 가지 않는다.")]
    [SerializeField] InkFrames crack;
    [Tooltip("성적표가 놓이거나 도장이 찍힐 때 위에서부터 차례로 출렁이는 부분.")]
    [SerializeField] JellyPart[] rippleParts;
    [Tooltip("연출이 끝난 뒤에 고를 수 있게 되는 답안지의 칸.")]
    [SerializeField] ResultAnswer[] answers;

    [Header("조절")]
    [Tooltip("클수록 연출이 빨라진다.")]
    [SerializeField, Range(0.5f, 2f)] float speed = 1f;

    // 아래 거리는 도트 단위다.
    const float HiddenDistance = 250f;
    const float PeekDistance = 182f;
    const float StampDistance = 190f;

    // 세 줄이 함께 구르기 시작해서 위에서부터 하나씩 멈춘다.
    const float FirstStop = 0.8f;
    const float StopInterval = 0.4f;

    // 도장 자리에서 시작한 금이 종이 끝까지 퍼지는 시간.
    const float CrackTime = 0.42f;

    // 다 그은 체크를 보여 주는 시간.
    const float ChosenDelay = 0.35f;

    JellyPart[] jellyParts;
    ResultSound sound;
    int stoppedRows;
    bool shown;
    Coroutine choosing;

    void Awake()
    {
        jellyParts = GetComponentsInChildren<JellyPart>(true);
        sound = GetComponent<ResultSound>();
        foreach (ResultAnswer answer in answers)
        {
            ResultAnswer chosen = answer;
            answer.Setup(sound);
            answer.Button.onClick.AddListener(() => Choose(chosen));
        }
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
        StartCoroutine(Play(solved, parried, seconds));
    }

    void Hide()
    {
        sound.StopAll();
        stoppedRows = 0;
        foreach (JellyPart part in jellyParts)
        {
            part.Speed = speed;
            part.Rest();
        }
        report.Pose(hop: -HiddenDistance);
        solvedNumber.SetValue(0);
        parriedNumber.SetValue(0);
        secondsNumber.SetValue(0);
        stamp.gameObject.SetActive(false);
        if (crack != null) crack.Hide();
        foreach (ResultAnswer answer in answers)
        {
            answer.ClearCheck();
            answer.SetInteractable(false);
        }
    }

    IEnumerator Play(int solved, int parried, int seconds)
    {
        // 씬을 막 불러온 프레임은 시간이 길게 잡혀 움직임이 건너뛰므로 잠깐 기다린다.
        yield return new WaitForSecondsRealtime(0.15f);

        yield return HandIn();
        yield return Wait(0.12f);

        // 뒤에 멈추는 줄일수록 더 세게 멈춘다.
        StartCoroutine(RollAndStop(0, solvedNumber, solved, FirstStop, 0.75f));
        StartCoroutine(RollAndStop(1, parriedNumber, parried, FirstStop + StopInterval, 1f));
        yield return RollAndStop(2, secondsNumber, seconds, FirstStop + StopInterval * 2f, 1.3f);
        yield return Wait(0.2f);

        yield return PressStamp();
        foreach (ResultAnswer answer in answers) answer.SetInteractable(true);
    }

    // 아래에서 빼꼼 내다보고 몸을 웅크렸다가, 쑥 올라와 출렁이며 놓인다.
    IEnumerator HandIn()
    {
        sound.PaperPeek();
        yield return Animate(0.18f, t => report.Pose(
            hop: Mathf.Lerp(-HiddenDistance, -PeekDistance, EaseOut(t)),
            tilt: -4f));
        yield return Animate(0.16f, t => report.Pose(
            hop: Mathf.Lerp(-PeekDistance, -PeekDistance - 14f, EaseInOut(t)),
            squash: 0.04f * EaseInOut(t),
            tilt: Mathf.Lerp(-4f, -6f, EaseInOut(t))));
        sound.PaperRise();
        yield return Animate(0.26f, t => report.Pose(
            hop: Mathf.Lerp(-PeekDistance - 14f, 0f, EaseLaunch(t)),
            squash: Mathf.Lerp(0.04f, -0.07f, EaseOut(t)),
            tilt: Mathf.Lerp(-6f, 0f, t)));

        // 올라오던 힘으로 지나쳤다가 돌아온다.
        sound.PaperLand();
        report.Kick(hop: 24f, squash: 0.06f, tilt: 4f);
        yield return Ripple(4f, -0.08f);
    }

    IEnumerator RollAndStop(int row, RollingNumber number, int value, float seconds, float impact)
    {
        // 세 줄이 함께 구르므로, 다음에 멈출 줄의 소리만 내야 또로로록 느려지는 것이 들린다.
        yield return number.Roll(value, seconds, speed, impact, () =>
        {
            if (row == stoppedRows) sound.RollTick();
        });
        stoppedRows++;
        sound.RollStop();
        report.Kick(hop: -5f * impact);
    }

    // 위에서 휙 날아와 힘을 모았다가 쾅 찍히고, 한 번 튀어 오른다.
    IEnumerator PressStamp()
    {
        stamp.Pose(hop: StampDistance, zoom: 0.6f, tilt: -24f);
        stamp.gameObject.SetActive(true);
        sound.StampFly();
        yield return Animate(0.2f, t => stamp.Pose(
            hop: Mathf.Lerp(StampDistance, 14f, EaseOut(t)),
            zoom: 0.6f,
            tilt: Mathf.Lerp(-24f, -10f, EaseOut(t))));
        yield return Animate(0.18f, t => stamp.Pose(
            hop: Mathf.Lerp(14f, 24f, EaseOut(t)),
            squash: Mathf.Lerp(0f, -0.06f, EaseOut(t)),
            zoom: Mathf.Lerp(0.6f, 0.85f, EaseOut(t)),
            tilt: Mathf.Lerp(-10f, -15f, EaseOut(t))));
        yield return Animate(0.08f, t => stamp.Pose(
            hop: Mathf.Lerp(24f, 0f, EaseIn(t)),
            squash: Mathf.Lerp(-0.06f, -0.16f, t),
            zoom: Mathf.Lerp(0.85f, 0f, EaseIn(t)),
            tilt: Mathf.Lerp(-15f, 0f, EaseIn(t))));

        // 찍히는 순간 납작하게 눌린 채로 아주 잠깐 멈춰야 묵직하게 느껴진다.
        sound.StampHit();
        if (crack != null)
        {
            sound.PaperCrack();
            StartCoroutine(Animate(CrackTime, t => crack.Show(EaseOut(t))));
        }
        stamp.Pose(squash: 0.26f);
        report.Shake(6f);
        report.Kick(hop: -12f, squash: 0.03f);
        yield return Wait(0.06f);

        stamp.Kick(hop: 9f);
        yield return Ripple(5f, -0.1f);
    }

    // 위에서부터 차례로 퍼져 나가는 출렁임.
    IEnumerator Ripple(float hop, float squash)
    {
        foreach (JellyPart part in rippleParts)
        {
            part.Kick(hop: hop, squash: squash);
            yield return Wait(0.04f);
        }
    }

    void Choose(ResultAnswer chosen)
    {
        // 체크하는 동안 다른 칸을 고르면 마지막에 고른 것만 실행한다.
        if (choosing != null) StopCoroutine(choosing);
        foreach (ResultAnswer answer in answers) answer.ClearCheck();
        choosing = StartCoroutine(CheckAndRun(chosen));
    }

    IEnumerator CheckAndRun(ResultAnswer chosen)
    {
        sound.DrawDown();
        bool goingUp = false;
        for (float time = 0f; time < ResultAnswer.CheckTime; time += Time.unscaledDeltaTime * speed)
        {
            if (!goingUp && time >= ResultAnswer.UpStart)
            {
                goingUp = true;
                sound.DrawUp();
            }
            chosen.DrawCheck(time);
            yield return null;
        }
        chosen.FinishCheck();
        sound.CheckPop();
        yield return Wait(ChosenDelay);
        chosen.InvokeChosen();
    }

    IEnumerator Wait(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds / speed);
    }

    IEnumerator Animate(float seconds, Action<float> step)
    {
        for (float time = 0f; time < seconds; time += Time.unscaledDeltaTime * speed)
        {
            step(time / seconds);
            yield return null;
        }
        step(1f);
    }

    static float EaseIn(float t) => t * t;
    static float EaseOut(float t) => 1f - (1f - t) * (1f - t) * (1f - t);
    static float EaseInOut(float t) => t * t * (3f - 2f * t);

    // 끝에서도 멈추지 않고 달리던 힘이 남아 있다.
    static float EaseLaunch(float t) => t * (1.3f - 0.3f * t);
}
