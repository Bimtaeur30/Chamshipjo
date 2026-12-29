using System.Collections;
using Chamshipjo.Boss;
using Chamshipjo.Game;
using Exam;
using KTJ;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// 게임을 시작할 때마다 나오는 약 7초짜리 컷신.
/// 시험지 위쪽으로 다가가 이름을 쓰고, 1번 문제로 내려와 Ready가 찍히면 시험을 시작한다.
/// 그동안 미뉴에트가 게임 배경음으로 바뀐다. Space, Enter, 클릭으로 건너뛴다.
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
    [SerializeField] TMP_FontAsset readyFont;
    [SerializeField, Min(0f)] float readyImpact = 0.5f;

    [Header("시간(초)")]
    [SerializeField, Min(0.1f)] float approachTime = 1.6f;
    [SerializeField, Min(0.1f)] float writeTime = 2.6f;
    [Tooltip("다 쓴 이름을 보여 주는 시간")]
    [SerializeField, Min(0f)] float admireTime = 0.2f;
    [Tooltip("Ready가 찍히고 시험을 시작하기까지")]
    [SerializeField, Min(0f)] float readyTime = 1.2f;

    [Header("음악")]
    [Tooltip("미뉴에트. 반복하지 않는다.")]
    [SerializeField] AudioSource opening;
    [SerializeField] AudioLowPassFilter openingFilter;
    [Tooltip("게임 배경음. Play On Awake는 꺼 둔다.")]
    [SerializeField] AudioSource battle;
    [Tooltip("배경음이 시작하고 Ready가 찍힐 박자까지의 시간(초). 두 마디의 길이다.")]
    [SerializeField, Min(0.1f)] float battleLeadIn = 2.727f;
    [Tooltip("건너뛰었을 때 음악이 바뀌는 시간(초)")]
    [SerializeField, Min(0.1f)] float skipFadeTime = 0.8f;

    const float OpenCutoff = 22000f, MuffledCutoff = 500f;

    PlayerInputReader input;
    BossSounds sounds;
    NameWriting writing;
    ReadyText ready;
    DeskPerspective perspective;
    Coroutine scene;
    float openingVolume, battleVolume, clock;
    bool played;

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
        // 씬 전환이 열리는 동안에도 음악은 먼저 들린다. 장면은 시간이 다시 흐를 때 시작한다.
        opening.Play();
        scene = StartCoroutine(Play());
    }

    void Update()
    {
        if (scene == null || Time.timeScale == 0f) return;
        // 일시정지를 풀면 조작이 다시 켜지므로 매 프레임 끈다.
        input.enabled = false;
        clock += Time.deltaTime;
        if (SkipPressed()) Skip();
    }

    static bool SkipPressed()
    {
        Keyboard keys = Keyboard.current;
        if (keys != null && (keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame)) return true;
        // 오른쪽 판을 끌거나 버튼을 누르는 것은 건너뛰기가 아니다.
        return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame
            && !(EventSystem.current && EventSystem.current.IsPointerOverGameObject());
    }

    IEnumerator Play()
    {
        HandActor hand = boss.RightHand;
        var view = sheet.GetComponent<ExamCamera>();
        Rect paper = sheet.Page.Area;
        var top = new Vector2(paper.center.x, paper.yMax);
        writing = NameWriting.Create(sheet.Page.transform.Find("Header"), nameCorner, 2);
        while (Time.timeScale == 0f) yield return null;
        clock = 0f;
        float writeAt = approachTime, leaveAt = writeAt + writeTime + admireTime;
        float readyAt = leaveAt + view.MoveDuration + ReadyText.SlamTime;
        StartCoroutine(ChangeMusic(readyAt));

        // 시험지 위쪽으로 다가가는 동안 손도 이름 칸으로 온다.
        view.MoveTo(top + closeUpCenter, closeUpSize, approachTime);
        Vector2 from = hand.Position;
        float moved = 0f;
        while (clock < writeAt)
        {
            float t = Mathf.SmoothStep(0f, 1f, clock / approachTime);
            // 카메라는 처음이 가장 빠르다. 전체 시험지가 잠깐 보이도록 천천히 출발시킨다.
            float move = clock * clock / approachTime;
            view.Tick(move - moved);
            moved = move;
            hand.Place(Vector2.Lerp(from, writing.Tip, t), Mathf.Sin(t * Mathf.PI) * 0.4f);
            yield return null;
        }
        view.Tick(approachTime);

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

        view.MoveToQuestion(sheet.Blocks[0].transform.position);
        StartCoroutine(hand.ReturnHome(view.MoveDuration * 0.8f));
        while (!view.Tick(Time.deltaTime)) yield return null;

        // 화면의 시계가 아니라 배경음의 박자에 맞춰 찍는다.
        while (Time.timeScale == 0f || (battle.isPlaying && battle.time < battleLeadIn - ReadyText.SlamTime)) yield return null;
        ready = ReadyText.Show("Ready?", readyFont);
        perspective = FindAnyObjectByType<DeskPerspective>();
        while (ready && ready.SinceSlam < 0f) yield return null;
        boss.NotifyImpact(readyImpact);
        sounds.Play(BossSound.HandSlam);
        while (ready && ready.SinceSlam < readyTime)
        {
            if (perspective) perspective.Punch = ready.Punch;
            yield return null;
        }
        End(true);
    }

    /// <summary>미뉴에트는 멀어지듯 먹먹해지고, 배경음은 Ready가 찍히는 박자에 제 크기가 된다.</summary>
    IEnumerator ChangeMusic(float readyAt)
    {
        while (clock < readyAt - battleLeadIn) yield return null;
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

    void Skip()
    {
        StopAllCoroutines();
        writing.Write(1f);
        sounds.StopSustained();
        if (ready) Destroy(ready.gameObject);
        StartCoroutine(boss.RightHand.ReturnHome(0.4f));
        StartCoroutine(Fade(skipFadeTime));
        End(false);
    }

    void End(bool atQuestion)
    {
        scene = null;
        if (perspective) perspective.Punch = 0f;
        input.enabled = true;
        sheet.EndIntro(atQuestion);
    }
}
