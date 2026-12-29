using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>시작할 때 마지막 문제 위에 쾅 찍히는 빨간 "킬러문항" 도장. 게임 화면의 가운데에 찍히고 오른쪽 판은 가리지 않는다.</summary>
public class KillerStamp : MonoBehaviour
{
    const string Label = "킬러문항";
    /// <summary>나타나서 찍히기까지의 시간(초)</summary>
    public const float SlamTime = 0.13f;
    const float LeaveTime = 0.16f, FlashTime = 0.045f;
    const float PlayWidth = 1280f, FontSize = 190f, Border = 16f, Gap = 12f, Tilt = 7f;
    static readonly Vector2 Size = new(920f, 300f);
    static readonly Color Red = new Color32(232, 48, 47, 255), Paper = new Color32(255, 253, 245, 255);

    RectTransform view, stamp;
    CanvasGroup group;
    Image flash;
    Camera cam;
    float time, stay;

    /// <summary>찍힌 충격으로 게임 화면이 확대되는 정도</summary>
    public float Punch => time < SlamTime ? 0f : 0.1f * Mathf.Exp(-7f * (time - SlamTime));
    public bool Slammed => time >= SlamTime;

    /// <param name="stay">찍힌 뒤 사라지기 시작할 때까지의 시간(초)</param>
    public static KillerStamp Show(TMP_FontAsset font, float stay)
    {
        var canvas = new GameObject("Killer Stamp", typeof(Canvas), typeof(CanvasScaler)).GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;
        var killer = canvas.gameObject.AddComponent<KillerStamp>();
        killer.stay = stay;
        killer.Build(font);
        return killer;
    }

    void Build(TMP_FontAsset font)
    {
        cam = Camera.main;
        view = NewRect("View", transform);
        view.gameObject.AddComponent<RectMask2D>();
        stamp = NewRect("Stamp", view);
        stamp.localRotation = Quaternion.Euler(0f, 0f, Tilt);
        group = stamp.gameObject.AddComponent<CanvasGroup>();

        // 빨간 테두리 두 줄. 바깥쪽이 더 굵다.
        NewBox("Edge", Red, 0f);
        NewBox("Paper", Paper, Border);
        NewBox("Line", Red, Border + Gap);
        NewBox("Paper", Paper, Border + Gap + Border / 2f);

        var text = NewRect("Label", stamp).gameObject.AddComponent<TextMeshProUGUI>();
        text.rectTransform.sizeDelta = Size;
        text.font = font;
        text.fontSize = FontSize;
        text.color = Red;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        text.text = Label;

        flash = NewRect("Flash", view).gameObject.AddComponent<Image>();
        flash.color = new Color(Paper.r, Paper.g, Paper.b, 0.6f);
        flash.raycastTarget = false;
        flash.rectTransform.anchorMin = Vector2.zero;
        flash.rectTransform.anchorMax = Vector2.one;
        flash.rectTransform.sizeDelta = Vector2.zero;
        Pose();
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    void NewBox(string name, Color color, float inset)
    {
        var box = NewRect(name, stamp).gameObject.AddComponent<Image>();
        box.color = color;
        box.raycastTarget = false;
        box.rectTransform.sizeDelta = Size - Vector2.one * (inset * 2f);
    }

    void Update()
    {
        time += Time.deltaTime;
        if (time >= SlamTime + stay + LeaveTime) Destroy(gameObject);
    }

    // 게임 화면의 너비가 정해진 뒤에 맞춘다.
    void LateUpdate() => Pose();

    void Pose()
    {
        Rect screen = cam ? cam.rect : new Rect(0f, 0f, 1f, 1f);
        view.anchorMin = screen.min;
        view.anchorMax = screen.max;
        view.sizeDelta = Vector2.zero;

        float down = Mathf.Clamp01(time / SlamTime), since = time - SlamTime;
        float leave = Mathf.Clamp01((since - stay) / LeaveTime);
        float jelly = since < 0f ? 0f : 0.09f * Mathf.Exp(-8f * since) * Mathf.Cos(since * 32f);
        float fit = Mathf.Min(1f, view.rect.width / PlayWidth);
        stamp.localScale = Vector3.one * (fit * (Mathf.Lerp(2.6f, 1f, down * down) + jelly + leave * 0.25f));
        group.alpha = Mathf.Clamp01(down * 2f) * (1f - leave);
        flash.enabled = since >= 0f && since < FlashTime;
    }
}
