using System.Collections;
using Chamshipjo.Boss;
using Chamshipjo.Game;
using Exam;
using KSY.Tutorial;
using KTJ;
using TMPro;
using UnityEngine;

/// <summary>
/// 게임을 시작할 때마다 나오는 약 10초짜리 컷신.
/// 시험지 맨 위를 가까이 본 채로 이름을 쓰고, 천천히 내려가며 문제를 모두 보여 준다.
/// 마지막 문제에 "킬러문항" 도장이 찍히면 1번 문제로 다시 올라와 시험을 시작한다.
/// 그동안 미뉴에트가 게임 배경음으로 바뀐다. 튜토리얼처럼 C키를 꾹 눌러 건너뛴다.
/// </summary>
public class OpeningCutscene : MonoBehaviour
{
    [SerializeField] ExamSheet sheet;
    [SerializeField] BossController boss;
    [SerializeField] Player player;

    [Header("화면")]
    [Tooltip("이름을 쓸 때의 카메라 크기. 문제를 풀 때는 5다.")]
    [SerializeField, Min(0.5f)] float closeUpSize = 3.3f;
    [Tooltip("이름을 쓸 때 화면 가운데에 오는 자리. 시험지 위쪽 끝의 가운데가 (0, 0)이다.")]
    [SerializeField] Vector2 closeUpCenter = new(-2.3f, -4.2f);
    [Tooltip("글씨를 쓸 칸의 왼쪽 아래. 시험지 위쪽 끝의 가운데가 (0, 0)이다.")]
    [SerializeField] Vector2 nameCorner = new(-5.6f, -5.2f);
    [SerializeField] TMP_FontAsset killerFont;
    [SerializeField, Min(0f)] float killerImpact = 0.8f;

    [Header("시간(초)")]
    [Tooltip("손이 이름 칸으로 오는 시간")]
    [SerializeField, Min(0.1f)] float approachTime = 0.6f;
    [SerializeField, Min(0.1f)] float writeTime = 2.2f;
    [Tooltip("다 쓴 이름을 보여 주는 시간")]
    [SerializeField, Min(0f)] float admireTime = 0.2f;
    [Tooltip("마지막 문제까지 내려가는 시간")]
    [SerializeField, Min(0.1f)] float tourTime = 5f;
    [Tooltip("킬러문항 도장을 보여 주는 시간")]
    [SerializeField, Min(0.1f)] float killerTime = 1.3f;
    [Tooltip("1번 문제로 다시 올라오는 시간")]
    [SerializeField, Min(0.1f)] float returnTime = 1.2f;

    [Header("음악")]
    [Tooltip("미뉴에트. 반복하지 않는다.")]
    [SerializeField] AudioSource opening;
    [SerializeField] AudioLowPassFilter openingFilter;
    [Tooltip("게임 배경음. Play On Awake는 꺼 둔다.")]
    [SerializeField] AudioSource battle;
    [Tooltip("배경음이 시작하고 제 크기가 될 때까지의 시간(초). 두 마디의 길이다. 이때 시험을 시작한다.")]
    [SerializeField, Min(0.1f)] float battleLeadIn = 2.727f;
    [Tooltip("건너뛰었을 때 음악이 바뀌는 시간(초)")]
    [SerializeField, Min(0.1f)] float skipFadeTime = 0.8f;

    const float OpenCutoff = 22000f, MuffledCutoff = 500f;
    // 튜토리얼 씬의 건너뛰기 판을 옮긴 프리팹
    const string SkipPrefab = "OpeningSkip";
    const float SkipLeaveTime = 1f;

    PlayerInputReader input;
    BossSounds sounds;
    NameWriting writing;
    KillerStamp stamp;
    ExamCamera view;
    DeskPerspective perspective;
    Coroutine scene;
    TutorialSkip skip;
    TutorialHelp skipHelp;
    float openingVolume, battleVolume, clock;
    bool played, atQuestion;

    void Awake()
    {
        input = player.GetComponentInChildren<PlayerInputReader>();
        sounds = boss.GetComponent<BossSounds>();
        openingVolume = opening.volume;
        battleVolume = battle.volume;
    }

    void OnEnable() => sheet.ExamStarted += OnExamStarted;

    void OnDisable()
    {
        if (sheet) sheet.ExamStarted -= OnExamStarted;
    }

    void OnExamStarted()
    {
        if (played) return;
        played = true;
        sheet.HoldIntro();
        // 씬 전환이 열리기 전부터 맨 위를 가까이 비춘다.
        view = sheet.GetComponent<ExamCamera>();
        Look(PaperTop + closeUpCenter, closeUpSize);
        // 씬 전환이 열리는 동안에도 음악은 먼저 들린다. 장면은 시간이 다시 흐를 때 시작한다.
        opening.Play();
        scene = StartCoroutine(Play());
    }

    void Update()
    {
        // 판은 장면이 끝난 뒤에도 화면 위로 사라질 때까지 움직인다.
        if (skipHelp) skipHelp.Tick(TutorialClock.Delta, skip.Held, skip.Progress);
        if (scene == null || Time.timeScale == 0f) return;
        // 일시정지를 풀면 조작이 다시 켜지므로 매 프레임 끈다.
        input.enabled = false;
        clock += Time.deltaTime;
        if (skip) skip.Tick(Time.unscaledDeltaTime);
    }

    void Skip()
    {
        StopAllCoroutines();
        writing.Write(1f);
        sounds.StopSustained();
        if (stamp) Destroy(stamp.gameObject);
        StartCoroutine(boss.RightHand.ReturnHome(0.4f));
        StartCoroutine(Fade(skipFadeTime));
        End();
    }

    /// <summary>튜토리얼과 같은 건너뛰기 판을 화면 왼쪽 위에 띄운다.</summary>
    void ShowSkip()
    {
        skip = Instantiate(Resources.Load<TutorialSkip>(SkipPrefab));
        skipHelp = skip.GetComponentInChildren<TutorialHelp>();
        var sound = skip.GetComponent<TutorialSound>();
        sound.Volume = SettingsUIData.EffectsVolume;
        skip.Started += sound.Hold;
        skip.Skipped += Skip;
        skip.Restart();
        skipHelp.Show();
    }

    void HideSkip()
    {
        if (!skip) return;
        skip.Stop();
        skipHelp.Leave();
        Destroy(skip.gameObject, SkipLeaveTime);
    }

    IEnumerator Play()
    {
        HandActor hand = boss.RightHand;
        writing = NameWriting.Create(sheet.Page.transform.Find("Header"), nameCorner, 2);
        while (Time.timeScale == 0f) yield return null;
        clock = 0f;
        ShowSkip();
        float writeAt = approachTime, leaveAt = writeAt + writeTime + admireTime;
        float killerAt = leaveAt + tourTime, returnAt = killerAt + killerTime, startAt = returnAt + returnTime;
        StartCoroutine(ChangeMusic(startAt));

        Vector2 from = hand.Position;
        while (clock < writeAt)
        {
            float t = Mathf.SmoothStep(0f, 1f, clock / approachTime);
            hand.Place(Vector2.Lerp(from, writing.Tip, t), Mathf.Sin(t * Mathf.PI) * 0.4f);
            yield return null;
        }

        sounds.Sustain(BossSound.PencilScratch);
        while (clock < writeAt + writeTime)
        {
            writing.Write((clock - writeAt) / writeTime);
            hand.Place(writing.Tip, writing.Lift * 0.18f);
            yield return null;
        }
        writing.Write(1f);
        hand.Place(writing.Tip, 0f);
        sounds.StopSustained();
        while (clock < leaveAt) yield return null;

        // 천천히 내려가며 어떤 문제가 있는지 보여 준다.
        StartCoroutine(hand.ReturnHome(0.8f));
        Vector2 top = PaperTop + closeUpCenter, first = sheet.Blocks[0].transform.position, last = sheet.Blocks[^1].transform.position;
        float questionSize = view.QuestionArea(first).height / 2f;
        while (clock < killerAt)
        {
            float t = (clock - leaveAt) / tourTime, widen = Mathf.SmoothStep(0f, 1f, t * 5f);
            Look(new Vector2(Mathf.Lerp(top.x, last.x, widen), Mathf.Lerp(top.y, last.y, Glide(t))), Mathf.Lerp(closeUpSize, questionSize, widen));
            yield return null;
        }
        Look(last, questionSize);

        // 마지막 문제는 킬러문항이다.
        perspective = FindAnyObjectByType<DeskPerspective>();
        stamp = KillerStamp.Show(killerFont, killerTime - KillerStamp.SlamTime - 0.2f);
        bool slammed = false;
        while (clock < returnAt)
        {
            if (stamp && stamp.Slammed && !slammed)
            {
                slammed = true;
                boss.NotifyImpact(killerImpact);
                sounds.Play(BossSound.HandSlam);
            }
            if (perspective) perspective.Punch = stamp ? stamp.Punch : 0f;
            yield return null;
        }
        if (perspective) perspective.Punch = 0f;

        while (clock < startAt)
        {
            Look(Vector2.Lerp(last, first, Mathf.SmoothStep(0f, 1f, (clock - returnAt) / returnTime)), questionSize);
            yield return null;
        }
        Look(first, questionSize);
        atQuestion = true;
        End();
    }

    /// <summary>시험지 위쪽 끝의 가운데</summary>
    Vector2 PaperTop => new(sheet.Page.Area.center.x, sheet.Page.Area.yMax);

    /// <summary>카메라를 바로 그 자리에 둔다.</summary>
    void Look(Vector2 center, float size)
    {
        view.MoveTo(center, size, 1f);
        view.Tick(1f);
    }

    // 처음과 끝의 15%에서만 빨라지고 느려진다. 그 사이에는 고른 속도로 내려간다.
    static float Glide(float t)
    {
        const float Ease = 0.15f;
        t = Mathf.Clamp01(t);
        if (t > 0.5f) return 1f - Glide(1f - t);
        return (t < Ease ? t * t / (2f * Ease) : t - Ease / 2f) / (1f - Ease);
    }

    /// <summary>미뉴에트는 멀어지듯 먹먹해지고, 배경음은 시험을 시작할 때 제 크기가 된다.</summary>
    IEnumerator ChangeMusic(float startAt)
    {
        while (clock < startAt - battleLeadIn) yield return null;
        yield return Fade(battleLeadIn);
    }

    IEnumerator Fade(float seconds)
    {
        float openingFrom = opening.volume, battleFrom = battle.isPlaying ? battle.volume : 0f;
        float cutoffFrom = openingFilter.cutoffFrequency;
        battle.volume = battleFrom;
        if (!battle.isPlaying) battle.Play();
        for (float time = 0f; time < seconds; time += Time.deltaTime)
        {
            float t = time / seconds;
            battle.volume = Mathf.Lerp(battleFrom, battleVolume, Mathf.Pow(t, 1.7f));
            opening.volume = openingFrom * Mathf.Cos(t * Mathf.PI / 2f);
            openingFilter.cutoffFrequency = cutoffFrom * Mathf.Pow(MuffledCutoff / cutoffFrom, t);
            yield return null;
        }
        battle.volume = battleVolume;
        opening.Stop();
        opening.volume = openingVolume;
        openingFilter.cutoffFrequency = OpenCutoff;
    }

    void End()
    {
        scene = null;
        HideSkip();
        if (perspective) perspective.Punch = 0f;
        input.enabled = true;
        // 1번 문제에 닿기 전에 건너뛰면 그 자리에서 1번 문제로 간다.
        sheet.EndIntro(atQuestion);
    }
}
