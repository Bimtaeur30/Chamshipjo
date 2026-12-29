using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Chamshipjo.Boss;
using Chamshipjo.Game;
using Exam;
using KTJ;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 오답이면 틀렸다는 표시를 그은 뒤, 다음 문제로 넘어가지 않고 시험지를 찢는다. 다 찢으면 요정이 쓰러져 게임 오버가 된다.
/// 찢는 연출은 PaperRip이, 게임 오버와 다시 시작(R)은 BossExamFlow가 한다.
/// PaperRip은 책상까지 찍힌 화면을 찢으므로, 종이만 찍은 사진으로 바꿔 끼워 책상은 그대로 남긴다.
/// </summary>
[DefaultExecutionOrder(1200)] // 카메라가 다 정해진 뒤(PlayfieldCameraFit 1100)에 찍는다.
public class WrongAnswerRip : MonoBehaviour
{
    [SerializeField] ExamSheet sheet;
    [SerializeField] BossExamFlow flow;
    [SerializeField] Player player;
    [SerializeField] QuestionTransition transition;
    [Tooltip("틀렸다는 표시를 긋기 시작하고 찢기 시작할 때까지의 시간(초). 표시를 긋는 시간(약 0.4초)도 들어간다.")]
    [SerializeField, Min(0f)] float gradeShowTime = 0.6f;

    [System.Serializable]
    struct Cue
    {
        [Tooltip("찢는 장면이 시작되고 소리가 날 때까지의 시간(초). 시간이 같은 소리는 함께 난다.")]
        public float at;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume;
        [Range(0.5f, 2f)] public float pitch;
    }

    [Header("효과음")]
    [Tooltip("번갈아 쓴다. 높낮이가 다른 두 소리가 겹칠 수 있어 두 개가 필요하다.")]
    [SerializeField] AudioSource[] voices;
    [Tooltip("시간 순서대로")]
    [SerializeField] Cue[] cues;

    // PaperRip.Play를 부르고 화면을 멈춰 장면을 시작할 때까지의 시간
    const float RipStartDelay = 0.2f;
    // 화면이 튀는 순간이 예정보다 이만큼 이르거나 늦어도 그 순간에 맞춰 소리를 낸다.
    const float CueEarly = 0.05f, CueLate = 0.15f;

    // 종이에 실려 같이 찢기는 것들. 찢은 뒤에는 다시 시작할 때까지 숨긴다.
    readonly List<Renderer> onPaper = new();
    Renderer shadow;
    PaperRip rip;
    RenderTexture photo;
    bool ripping, damageEnabled;
    DeskPerspective desk;
    float cueClock, lastPunch;
    int nextCue, nextVoice;

    void OnEnable()
    {
        sheet.AnswerConfirmed += OnAnswerConfirmed;
        sheet.QuestionGraded += OnQuestionGraded;
        sheet.ExamStarted += Restore;
    }

    void OnDisable()
    {
        sheet.AnswerConfirmed -= OnAnswerConfirmed;
        sheet.QuestionGraded -= OnQuestionGraded;
        sheet.ExamStarted -= Restore;
        Restore();
    }

    void OnAnswerConfirmed(AnswerResult result)
    {
        if (result.IsCorrect || ripping || player.State == PlayerState.Dead) return;
        ripping = true;
        damageEnabled = player.DamageEnabled;
        transition.enabled = false;
        StartCoroutine(HoldPlayer());
    }

    IEnumerator HoldPlayer()
    {
        // 같은 이벤트를 받은 BossExamFlow가 유물 고르기를 시작했을 수 있으므로, 그 뒤에 취소한다.
        yield return null;
        if (flow.TryGetComponent(out RelicPickup relics)) relics.Hide();
        player.SetMovementEnabled(false);
        player.SetAttackEnabled(false);
    }

    void OnQuestionGraded(AnswerResult result)
    {
        if (!ripping) return;
        sheet.enabled = false; // 다음 문제로 넘어가지 않게 멈춘다.
        StartCoroutine(Rip());
    }

    IEnumerator Rip()
    {
        yield return new WaitForSeconds(gradeShowTime);

        FindPaper();
        rip = flow.GetComponent<PaperRip>();
        rip.Play();
        flow.TryGetComponent(out desk);
        cueClock = -RipStartDelay;
        nextCue = 0;
        while (rip.Playing) yield return null;

        // 방금 맞아서 무적인 동안에는 피해가 들어가지 않는다.
        player.SetDamageEnabled(true);
        while (player.State != PlayerState.Dead)
        {
            player.TakeDamage(PlayerHealth.Limit);
            yield return null;
        }
    }

    void LateUpdate()
    {
        if (!ripping || !rip || !rip.Playing) return;
        if (!photo) SwapPaper();
        PlayCues();
    }

    /// <summary>
    /// 움켜쥐고 찢고 구기고 치는 순간마다 PaperRip이 화면을 튀게 하므로 그때 소리를 낸다.
    /// 시간으로만 내면 프레임이 느릴수록 장면보다 앞서간다. 튀는 것을 놓치면 시간으로 낸다.
    /// </summary>
    void PlayCues()
    {
        cueClock += Time.unscaledDeltaTime;
        float punch = desk ? desk.Punch : 0f;
        bool hit = punch > lastPunch;
        lastPunch = punch;
        if (nextCue >= cues.Length) return;

        float at = cues[nextCue].at;
        hit &= cueClock >= at - CueEarly;
        if (!hit && cueClock < at + CueLate) return;
        if (hit) cueClock = at;
        for (; nextCue < cues.Length && cues[nextCue].at <= at; nextCue++)
        {
            AudioSource voice = voices[nextVoice++ % voices.Length];
            voice.clip = cues[nextCue].clip;
            voice.volume = cues[nextCue].volume;
            voice.pitch = cues[nextCue].pitch;
            voice.Play();
        }
    }

    // PaperRip이 화면을 찍어 두 조각을 만든 그 프레임에 바꿔 끼운다.
    void SwapPaper()
    {
        MeshRenderer[] pieces = FindObjectsByType<MeshRenderer>();
        MeshRenderer[] halves = pieces.Where(p => p.name == "Paper").ToArray();
        MeshRenderer table = pieces.FirstOrDefault(p => p.name == "Desk");
        if (halves.Length == 0 || !table) return;

        photo = Photograph(Camera.main);
        foreach (MeshRenderer half in halves) half.sharedMaterial.mainTexture = photo;
        table.enabled = false;
        foreach (Renderer r in onPaper)
            if (r) r.forceRenderingOff = true;
    }

    /// <summary>
    /// 지금 보이는 모든 것. 글꼴 이미지가 여러 장이면 TMP가 둘째 장부터의 글자를 숨은 자식 오브젝트로 그리는데,
    /// FindObjectsByType은 그것을 찾지 못하므로 자식까지 따로 모은다.
    /// </summary>
    static IEnumerable<Renderer> VisibleRenderers() => FindObjectsByType<Renderer>()
        .SelectMany(r => r.GetComponentsInChildren<Renderer>()).Distinct()
        .Where(r => r.enabled && !r.forceRenderingOff);

    /// <summary>책상과 바닥, 손, 요정을 뺀 지금 보이는 모든 것. 보스가 시험지에 남긴 자국도 들어간다.</summary>
    void FindPaper()
    {
        onPaper.Clear();
        shadow = sheet.Page.transform.Find("Shadow").GetComponent<Renderer>();
        Transform desk = sheet.transform.Find("Desk");
        foreach (Renderer r in VisibleRenderers())
            if (!(desk && r.transform.IsChildOf(desk)) && !r.transform.IsChildOf(player.transform) && !r.GetComponentInParent<HandActor>())
                onPaper.Add(r);
    }

    /// <summary>종이만 투명한 배경에 찍는다. 그림자는 책상에 지는 것이라 뺀다.</summary>
    RenderTexture Photograph(Camera view)
    {
        List<Renderer> hidden = VisibleRenderers().Where(r => r == shadow || !onPaper.Contains(r)).ToList();
        foreach (Renderer r in hidden) r.forceRenderingOff = true;

        var shot = new RenderTexture(view.pixelWidth, view.pixelHeight, 24, RenderTextureFormat.ARGB32);
        Rect area = view.rect;
        Color background = view.backgroundColor;
        // 카메라가 화면 일부만 쓰고 있어도 보이는 범위는 그대로 두고 사진 전체에 찍는다.
        view.aspect = (float)shot.width / shot.height;
        view.rect = new Rect(0f, 0f, 1f, 1f);
        view.backgroundColor = Color.clear;
        RenderPipeline.SubmitRenderRequest(view, new RenderPipeline.StandardRequest { destination = shot });
        view.backgroundColor = background;
        view.rect = area;
        view.ResetAspect();

        foreach (Renderer r in hidden) r.forceRenderingOff = false;
        return shot;
    }

    void Restore()
    {
        if (!ripping) return;
        ripping = false;
        StopAllCoroutines();
        foreach (AudioSource voice in voices)
            if (voice) voice.Stop();
        foreach (Renderer r in onPaper)
            if (r) r.forceRenderingOff = false;
        onPaper.Clear();
        if (photo) Destroy(photo);
        photo = null;
        // Play를 끄는 중이면 먼저 사라졌을 수 있다.
        if (sheet) sheet.enabled = true;
        if (transition) transition.enabled = true;
        if (!player) return;
        player.SetMovementEnabled(true);
        player.SetAttackEnabled(true);
        player.SetDamageEnabled(damageEnabled);
    }
}
