using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

/// <summary>
/// 시험지 모양 시작 화면. 버튼을 누르면 연필이 그 보기로 가다가 다른 보기로 새고,
/// 요정이 연필을 쳐내면 원래 고른 보기에 찍는다.
/// </summary>
public class StartMenu : MonoBehaviour
{
    [SerializeField] AnswerButton[] buttons;

    [Header("화면")]
    [Tooltip("맞는 순간 흔들리는 부분. 아래의 연필과 요정도 이 안에 있어야 한다.")]
    [SerializeField] RectTransform stage;

    [Header("연필 (오브젝트의 위치가 연필심 끝)")]
    [SerializeField] RectTransform pencil;
    [SerializeField] RectTransform pencilShadow;

    [Header("요정")]
    [SerializeField] RectTransform fairy;
    [SerializeField] RectTransform fairyWing;
    [SerializeField] Image fairyBat;
    [SerializeField] Sprite batReadySprite;
    [SerializeField] Sprite batSwingSprite;
    [SerializeField] GameObject swingTrail;

    [Header("타격 효과")]
    [SerializeField] RectTransform hitBurst;

    [Header("조절")]
    [Tooltip("클수록 연출이 빨라진다.")]
    [SerializeField, Range(0.5f, 2f)] float speed = 1f;
    [Tooltip("도트 한 칸의 크기. 움직임을 이 간격에 맞춰 도트가 어긋나 보이지 않게 한다.")]
    [SerializeField, Min(0.01f)] float pixelSize = 4f;

    // 아래 거리는 도트 단위다. 연필은 왼쪽 아래로 뻗어 있어 뒤로 뺄 때 (-, -)로 움직인다.
    static readonly Vector2 HoverOffset = new Vector2(-12f, -13f);
    static readonly Vector2 WindUpOffset = new Vector2(-22f, -22f);
    static readonly Vector2 LeaveOffset = new Vector2(-16f, -17f);
    static readonly Vector2 ShadowOffset = new Vector2(5f, -14f);
    static readonly Vector2 HitPointFromTip = new Vector2(-7f, 13f);
    static readonly Vector2 FairyFromHitPoint = new Vector2(-19f, 4f);
    static readonly Vector2 MarkHalfSize = new Vector2(6f, 9f);
    const int ScribbleStrokes = 7;

    Vector2 pencilHome;
    Vector2 pencilTip;
    float pencilLift;
    float pencilAngle;
    Vector2 fairyHome;
    Vector2 fairyPosition;
    float shake;
    bool choosing;

    void Awake()
    {
        pencilHome = pencilTip = pencil.anchoredPosition;
        fairyHome = fairyPosition = fairy.anchoredPosition;
        hitBurst.gameObject.SetActive(false);
        swingTrail.SetActive(false);
    }

    void Start()
    {
        foreach (AnswerButton button in buttons)
        {
            AnswerButton chosen = button;
            button.Button.onClick.AddListener(() => Choose(chosen));
        }
    }

    void Update()
    {
        float time = Time.unscaledTime;

        Vector2 fairyBob = Vector2.up * Mathf.Sin(time * 4f) * 2f;
        fairy.anchoredPosition = Snap(fairyPosition + fairyBob * pixelSize);
        fairyWing.localScale = new Vector3(1f, Mathf.Repeat(time * 9f, 1f) < 0.5f ? 1f : 0.7f, 1f);

        Vector2 pencilBob = choosing ? Vector2.zero : Vector2.up * Mathf.Sin(time * 2.2f) * 1.5f;
        Vector2 tip = pencilTip + new Vector2(-0.4f, 1f) * (pencilLift * 6f * pixelSize) + pencilBob * pixelSize;
        pencil.anchoredPosition = Snap(tip);
        pencil.localEulerAngles = new Vector3(0f, 0f, pencilAngle);
        // 연필이 들릴수록 그림자는 종이 위에서 더 멀어진다.
        pencilShadow.anchoredPosition = Snap(pencilTip + ShadowOffset * ((1f + pencilLift * 0.6f) * pixelSize));
        pencilShadow.localEulerAngles = pencil.localEulerAngles;

        shake = Mathf.MoveTowards(shake, 0f, Time.unscaledDeltaTime * 22f);
        stage.anchoredPosition = Snap(Random.insideUnitCircle * (shake * pixelSize));
    }

    /// <summary>찍은 자국을 지우고 처음 상태로 돌린다. 설정 창을 닫고 돌아올 때 쓴다.</summary>
    public void ResetMenu()
    {
        StopAllCoroutines();
        choosing = false;
        pencilTip = pencilHome;
        pencilLift = pencilAngle = shake = 0f;
        fairyPosition = fairyHome;
        fairyBat.sprite = batReadySprite;
        hitBurst.gameObject.SetActive(false);
        swingTrail.SetActive(false);
        foreach (AnswerButton button in buttons)
        {
            button.Clear();
            button.Button.interactable = true;
        }
    }

    void Choose(AnswerButton chosen)
    {
        if (choosing) return;
        choosing = true;
        foreach (AnswerButton button in buttons) button.Button.interactable = false;
        StartCoroutine(PlayChoice(chosen, PickDecoy(chosen)));
    }

    AnswerButton PickDecoy(AnswerButton chosen)
    {
        int offset = Random.Range(1, buttons.Length);
        return buttons[(Array.IndexOf(buttons, chosen) + offset) % buttons.Length];
    }

    IEnumerator PlayChoice(AnswerButton chosen, AnswerButton decoy)
    {
        Vector2 chosenPoint = PointInStage(chosen.MarkPoint);
        Vector2 decoyPoint = PointInStage(decoy.MarkPoint);

        // 고른 보기로 가는 척한다.
        yield return MovePencil(chosenPoint + Pixels(HoverOffset), 0.38f, 1f, 0f, EaseInOut);
        yield return Wiggle(0.14f, 3f);

        // 다른 보기로 슬쩍 새서 찍을 준비를 한다.
        yield return MovePencil(decoyPoint + Pixels(HoverOffset), 0.24f, 1f, 5f, EaseInOut);
        Vector2 contactTip = decoyPoint + Pixels(HoverOffset) * 0.35f;
        Vector2 fairyStrike = contactTip + Pixels(HitPointFromTip + FairyFromHitPoint);
        StartCoroutine(MoveFairy(fairyStrike + Pixels(new Vector2(-16f, 8f)), 0.26f, EaseOut));
        yield return MovePencil(decoyPoint + Pixels(WindUpOffset), 0.2f, 1.3f, 7f, EaseOut);
        yield return Wiggle(0.14f, 1.5f);

        // 닿기 직전에 요정이 쳐낸다.
        StartCoroutine(MoveFairy(fairyStrike, 0.07f, EaseIn));
        yield return MovePencil(contactTip, 0.08f, 0.25f, 2f, EaseIn);
        yield return Hit(contactTip + Pixels(HitPointFromTip));

        // 튕겨 나가 고른 보기로 날아간다.
        StartCoroutine(FinishSwing());
        yield return KnockPencil(chosenPoint + Pixels(HoverOffset), 0.36f);
        yield return MovePencil(chosenPoint + Pixels(new Vector2(-MarkHalfSize.x, MarkHalfSize.y)), 0.07f, 0f, 0f, EaseIn);

        chosen.ShowSelected();
        shake = 1.5f;
        yield return Scribble(chosen, chosenPoint);

        StartCoroutine(FairyHop());
        yield return MovePencil(chosenPoint + Pixels(LeaveOffset), 0.22f, 0.5f, 0f, EaseOut);
        yield return new WaitForSecondsRealtime(0.2f / speed);
        chosen.InvokeChosen();
    }

    IEnumerator MovePencil(Vector2 target, float seconds, float lift, float angle, Func<float, float> ease)
    {
        Vector2 fromTip = pencilTip;
        float fromLift = pencilLift;
        float fromAngle = pencilAngle;
        yield return Animate(seconds, t =>
        {
            float eased = ease(t);
            pencilTip = Vector2.LerpUnclamped(fromTip, target, eased);
            pencilLift = Mathf.Lerp(fromLift, lift, eased);
            pencilAngle = Mathf.Lerp(fromAngle, angle, eased);
        });
    }

    IEnumerator Wiggle(float seconds, float degrees)
    {
        float baseAngle = pencilAngle;
        yield return Animate(seconds, t => pencilAngle = baseAngle + Mathf.Sin(t * Mathf.PI * 4f) * degrees * (1f - t));
    }

    IEnumerator Hit(Vector2 hitPoint)
    {
        fairyBat.sprite = batSwingSprite;
        swingTrail.SetActive(true);
        hitBurst.anchoredPosition = Snap(hitPoint);
        hitBurst.gameObject.SetActive(true);
        pencilAngle = -7f;
        shake = 5f;
        yield return Animate(0.1f, t => hitBurst.localScale = Vector3.one * Mathf.Lerp(0.5f, 1.15f, EaseOut(t)));
        hitBurst.localScale = Vector3.one;
    }

    IEnumerator FinishSwing()
    {
        yield return new WaitForSecondsRealtime(0.06f / speed);
        swingTrail.SetActive(false);
        yield return new WaitForSecondsRealtime(0.1f / speed);
        hitBurst.gameObject.SetActive(false);
        yield return MoveFairy(fairyHome, 0.4f, EaseInOut);
    }

    IEnumerator KnockPencil(Vector2 target, float seconds)
    {
        Vector2 from = pencilTip;
        float fromLift = pencilLift;
        yield return Animate(seconds, t =>
        {
            pencilTip = Vector2.LerpUnclamped(from, target, EaseOut(t));
            pencilLift = Mathf.Lerp(fromLift, 1f, t) + Mathf.Sin(t * Mathf.PI) * 3f;
            pencilAngle = -7f * (1f - t) - Mathf.Sin(t * Mathf.PI * 2f) * 11f * (1f - t);
        });
    }

    IEnumerator Scribble(AnswerButton chosen, Vector2 center)
    {
        yield return Animate(0.45f, t =>
        {
            float side = Mathf.PingPong(t * ScribbleStrokes, 1f) * 2f - 1f;
            float height = 1f - t * 2f;
            pencilTip = center + Pixels(new Vector2(side * MarkHalfSize.x, height * MarkHalfSize.y));
            pencilAngle = side * 1.5f;
            chosen.SetMarkAmount(t);
        });
    }

    IEnumerator MoveFairy(Vector2 target, float seconds, Func<float, float> ease)
    {
        Vector2 from = fairyPosition;
        yield return Animate(seconds, t => fairyPosition = Vector2.LerpUnclamped(from, target, ease(t)));
    }

    IEnumerator FairyHop()
    {
        fairyBat.sprite = batReadySprite;
        Vector2 from = fairyPosition;
        yield return Animate(0.4f, t => fairyPosition = from + Vector2.up * (Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2f)) * 7f * pixelSize));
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

    Vector2 PointInStage(RectTransform point) => stage.InverseTransformPoint(point.position);

    Vector2 Pixels(Vector2 pixels) => pixels * pixelSize;

    Vector2 Snap(Vector2 position) =>
        new Vector2(Mathf.Round(position.x / pixelSize), Mathf.Round(position.y / pixelSize)) * pixelSize;

    static float EaseIn(float t) => t * t * t;
    static float EaseOut(float t) => 1f - (1f - t) * (1f - t) * (1f - t);
    static float EaseInOut(float t) => t < 0.5f ? 4f * t * t * t : 1f - 4f * (1f - t) * (1f - t) * (1f - t);
}
