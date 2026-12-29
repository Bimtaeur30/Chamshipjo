using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 어두워진 화면을 검은 띠가 가르고, Ready?가 속도선을 타고 날아와 꽂혔다가 튕겨 나가면 GO!가 더 크게 꽂힌다.
/// 물음표는 다음 박자에 한 번 더 튀어 오른다. 게임 화면만 덮고 오른쪽 판은 가리지 않는다.
/// </summary>
public class ReadyText : MonoBehaviour
{
    /// <summary>띠가 열리기 시작해서 Ready?가 꽂히기까지의 시간(초)</summary>
    public const float SlamTime = 0.24f;
    const float BandTime = 0.16f, RushTime = 0.13f, RushStart = -0.16f, RushGap = 0.016f;
    const float Beat = 0.341f; // 배경음의 한 박자
    /// <summary>Ready?가 꽂히고 GO!가 꽂히기까지의 시간(초). 배경음의 한 마디다.</summary>
    public const float GoTime = Beat * 4f;
    const float ReadyLeave = 1.16f, GoLeave = 0.5f, LeaveTime = 0.2f, LeaveGap = 0.012f;
    const float FlashTime = 0.045f;

    const float FontSize = 235f, MarkFontSize = 263f, GoFontSize = 330f;
    const float PlayWidth = 1280f, BandLength = 1900f, BandHalf = 230f, BandEdge = 26f, Tilt = 6.6f;
    const int Ghosts = 3, Streaks = 34;
    static readonly Color Face = new Color32(255, 214, 66, 255), Ink = new Color32(32, 23, 26, 255);
    static readonly Color Red = new Color32(232, 48, 47, 255), Paper = new Color32(255, 253, 245, 255);
    static readonly Color DarkStreak = new Color32(61, 47, 52, 255), LightStreak = new Color32(107, 90, 95, 255);

    class Word
    {
        public Letter[] letters;
        // 꽂히고 튕겨 나가기까지의 시간
        public float stay;
    }

    class Letter
    {
        public TextMeshProUGUI text;
        public TextMeshProUGUI[] ghosts;
        public Vector2 home;
        public float baseline;
        public Vector3[] shape, ghostShape;
    }

    struct Streak
    {
        public RectTransform rect;
        public float start, speed, y;
    }

    RectTransform view, content, band;
    Image shade, flash;
    Word readyWord, goWord;
    readonly Streak[] streaks = new Streak[Streaks];
    Material dark, light;
    Camera cam;
    bool popped;
    float time;

    /// <summary>Ready?가 꽂힌 뒤 지난 시간(초). 꽂히기 전에는 음수다.</summary>
    public float SinceSlam => time - SlamTime;
    /// <summary>꽂힌 충격으로 게임 화면이 확대되는 정도</summary>
    public float Punch => Kick(SinceSlam, 0.07f) + Kick(SinceSlam - GoTime, 0.1f);

    public static ReadyText Show(string ready, string go, TMP_FontAsset font)
    {
        var canvas = new GameObject("Ready", typeof(Canvas), typeof(CanvasScaler)).GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;
        var text = canvas.gameObject.AddComponent<ReadyText>();
        text.Build(ready, go, font);
        return text;
    }

    void Build(string ready, string go, TMP_FontAsset font)
    {
        cam = Camera.main;
        view = NewRect("View", transform);
        view.gameObject.AddComponent<RectMask2D>();
        shade = NewImage("Shade", view, new Color(0.063f, 0.03f, 0.047f));
        Fill(shade.rectTransform);
        content = NewRect("Content", view);
        content.localRotation = Quaternion.Euler(0f, 0f, Tilt);

        band = NewRect("Band", content);
        NewImage("Edge", band, Red).rectTransform.sizeDelta = new Vector2(BandLength, (BandHalf + BandEdge) * 2f);
        NewImage("Ink", band, Ink).rectTransform.sizeDelta = new Vector2(BandLength, BandHalf * 2f);
        for (int i = 0; i < Streaks; i++)
        {
            Image streak = NewImage("Streak", band, i % 5 == 0 ? Red : i % 3 == 0 ? LightStreak : DarkStreak);
            float height = i % 4 == 0 ? 14f : 8f, room = BandHalf - height;
            streak.rectTransform.sizeDelta = new Vector2(Random.Range(160f, 580f), height);
            streaks[i] = new Streak
            {
                rect = streak.rectTransform,
                start = Random.Range(0f, 3000f),
                speed = Random.Range(2600f, 6000f),
                y = Mathf.Round(Random.Range(-room, room) / 8f) * 8f,
            };
        }

        dark = Outlined(font, Ink);
        light = Outlined(font, Paper);
        readyWord = NewWord(ready, font, dark, FontSize, MarkFontSize, ReadyLeave);
        goWord = NewWord(go, font, light, GoFontSize, GoFontSize, GoLeave);
        foreach (Letter letter in goWord.letters) letter.text.color = Red;

        flash = NewImage("Flash", view, new Color(Paper.r, Paper.g, Paper.b, 0.8f));
        Fill(flash.rectTransform);
        Pose();
    }

    Word NewWord(string text, TMP_FontAsset font, Material material, float fontSize, float lastSize, float stay)
    {
        var letters = new Letter[text.Length];
        float x = 0f;
        for (int i = 0; i < text.Length; i++)
        {
            float size = i == text.Length - 1 ? lastSize : fontSize;
            var letter = new Letter { ghosts = new TextMeshProUGUI[Ghosts] };
            for (int g = 0; g < Ghosts; g++)
            {
                letter.ghosts[g] = NewText(text[i], font, font.material, size);
                letter.ghosts[g].color = new Color(Face.r, Face.g, Face.b, 0.16f);
            }
            letter.text = NewText(text[i], font, material, size);
            float width = letter.text.GetPreferredValues().x;
            letter.home = new Vector2(x + width / 2f, -size * 0.36f);
            x += width + size * 0.025f;
            letters[i] = letter;
            Capture(letter);
        }
        foreach (Letter letter in letters) letter.home.x -= x / 2f;
        // 잔상은 모든 글자의 뒤에 있어야 한다.
        foreach (Letter letter in letters) letter.text.transform.SetAsLastSibling();
        return new Word { letters = letters, stay = stay };
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    static Image NewImage(string name, Transform parent, Color color)
    {
        var image = NewRect(name, parent).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    static void Fill(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;
    }

    TextMeshProUGUI NewText(char character, TMP_FontAsset font, Material material, float size)
    {
        var text = NewRect(character.ToString(), content).gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.fontSharedMaterial = material;
        text.fontSize = size;
        text.color = Face;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        text.text = character.ToString();
        return text;
    }

    static Material Outlined(TMP_FontAsset font, Color outline)
    {
        var material = new Material(font.material);
        material.EnableKeyword("OUTLINE_ON");
        material.EnableKeyword("UNDERLAY_ON");
        material.SetFloat(ShaderUtilities.ID_FaceDilate, 0.25f);
        material.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.3f);
        material.SetColor(ShaderUtilities.ID_OutlineColor, outline);
        material.SetColor(ShaderUtilities.ID_UnderlayColor, outline);
        material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.9f);
        material.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.45f);
        return material;
    }

    // 기울이고 찌그러뜨리기 전의 글자 모양을 적어 둔다.
    static void Capture(Letter letter)
    {
        letter.text.ForceMeshUpdate();
        letter.baseline = letter.text.textInfo.characterInfo[0].baseLine;
        letter.shape = (Vector3[])letter.text.textInfo.meshInfo[0].vertices.Clone();
        foreach (TextMeshProUGUI ghost in letter.ghosts) ghost.ForceMeshUpdate();
        letter.ghostShape = (Vector3[])letter.ghosts[0].textInfo.meshInfo[0].vertices.Clone();
    }

    void Update()
    {
        time += Time.deltaTime;
        if (SinceSlam >= GoTime + GoLeave + LeaveTime + 0.05f) Destroy(gameObject);
    }

    // 게임 화면의 너비가 정해진 뒤에 맞춘다.
    void LateUpdate() => Pose();

    void Pose()
    {
        float t = SinceSlam, go = t - GoTime;
        Rect screen = cam ? cam.rect : new Rect(0f, 0f, 1f, 1f);
        view.anchorMin = screen.min;
        view.anchorMax = screen.max;
        view.sizeDelta = Vector2.zero;
        content.localScale = Vector3.one * Mathf.Min(1f, view.rect.width / PlayWidth);
        content.anchoredPosition = new Vector2(0f, 20f);

        float open = Mathf.Clamp01(time / BandTime), leave = Mathf.Clamp01((go - GoLeave) / LeaveTime);
        shade.color = new Color(shade.color.r, shade.color.g, shade.color.b, 0.6f * open * (1f - leave));
        flash.enabled = (t >= 0f && t < FlashTime) || (go >= 0f && go < FlashTime);
        band.localScale = new Vector3(1f, Mathf.Max(0f, OutBack(open) * (1f - leave * leave) * (1f + Jelly(t, 0.22f, 7f, 26f) + Jelly(go, 0.3f, 7f, 26f))), 1f);
        foreach (Streak streak in streaks)
            streak.rect.anchoredPosition = new Vector2(Mathf.Repeat(streak.start + time * streak.speed, 3000f) - 1500f, streak.y);

        if (!popped && t >= Beat) Pop(readyWord.letters[^1]);
        Pose(readyWord, t);
        Pose(goWord, go);
    }

    void Pose(Word word, float t)
    {
        int last = word.letters.Length - 1;
        for (int i = 0; i <= last; i++) Pose(word.letters[i], t, word.stay, last - i, word == readyWord && i == last);
    }

    // 물음표가 빨갛게 바뀌며 튀어 오른다.
    void Pop(Letter letter)
    {
        popped = true;
        letter.text.fontSharedMaterial = light;
        letter.text.color = Red;
        Capture(letter);
    }

    /// <param name="order">앞선 글자부터 0. 앞선 글자가 먼저 꽂히고 먼저 나간다.</param>
    /// <param name="t">이 글자의 말이 꽂힌 뒤 지난 시간</param>
    void Pose(Letter letter, float t, float stay, int order, bool mark)
    {
        float rush = Mathf.Clamp01((t - RushStart - order * RushGap) / RushTime);
        float fly = Mathf.Clamp01((t - stay - order * LeaveGap) / (LeaveTime * 0.75f));
        float x = Mathf.Lerp(-1900f, 0f, 1f - (1f - rush) * (1f - rush)) + fly * fly * 2100f;
        x += Mathf.Clamp01(t / stay) * 34f - 17f; // 멈춘 동안에도 조금씩 밀려간다.
        float lean = (1f - rush) * 1.1f + (fly > 0f ? 0.5f : 0f) - Jelly(t - order * 0.02f, 0.42f, 6.5f, 24f);
        float squash = mark ? Jelly(t - Beat, 0.45f, 5.5f, 23f) : 0f;
        var scale = new Vector2(1f + squash * 0.8f + (mark && popped ? 0.08f : 0f), 1f - squash);

        bool shown = rush > 0f && fly < 1f, moving = shown && (rush < 1f || fly > 0f);
        letter.text.enabled = shown;
        if (shown) Shape(letter, letter.text, letter.shape, x, lean, scale);
        for (int i = 0; i < Ghosts; i++)
        {
            letter.ghosts[i].enabled = moving;
            if (moving) Shape(letter, letter.ghosts[i], letter.ghostShape, x - (i + 1) * 110f, lean, scale);
        }
    }

    // 글자의 바닥을 축으로 찌그러뜨리고, 띠의 가운데를 축으로 기울인다.
    static void Shape(Letter letter, TextMeshProUGUI text, Vector3[] shape, float x, float lean, Vector2 scale)
    {
        text.rectTransform.anchoredPosition = letter.home + new Vector2(x, 0f);
        TMP_MeshInfo mesh = text.textInfo.meshInfo[0];
        for (int i = 0; i < 4; i++)
        {
            float y = (shape[i].y - letter.baseline) * scale.y;
            mesh.vertices[i] = new Vector3(shape[i].x * scale.x + lean * (letter.home.y + y), y, 0f);
        }
        text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
    }

    static float Kick(float age, float amount) => age < 0f ? 0f : amount * Mathf.Exp(-7f * age);

    static float OutBack(float t) => 1f + 2.7f * Mathf.Pow(t - 1f, 3f) + 1.7f * Mathf.Pow(t - 1f, 2f);

    static float Jelly(float age, float amount, float damping, float speed) =>
        age < 0f ? 0f : amount * Mathf.Exp(-damping * age) * Mathf.Cos(age * speed);

    void OnDestroy()
    {
        Destroy(dark);
        Destroy(light);
    }
}
