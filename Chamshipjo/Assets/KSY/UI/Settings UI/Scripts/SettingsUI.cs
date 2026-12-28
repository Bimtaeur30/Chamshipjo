using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Random = UnityEngine.Random;

/// <summary>
/// 칠판 설정 화면. Open을 부르면 칠판이 떨어져 내려오고 분필로 항목이 써진다.
/// 비디오와 오디오를 바꾸면 지우개가 칠판을 지우고 새로 쓴다.
/// </summary>
public class SettingsUI : MonoBehaviour
{
    enum State { Closed, Opening, Open, Closing }

    [Header("칠판")]
    [Tooltip("통째로 오르내리는 칠판. 1920x1080이고 왼쪽 위가 기준이다.")]
    [SerializeField] RectTransform board;
    [Tooltip("뒤 화면을 어둡게 덮고 클릭을 막는다.")]
    [SerializeField] Image dim;
    [Tooltip("이름표와 페이지는 같은 순서여야 한다. 0번이 처음에 열린다.")]
    [SerializeField] SettingsUITab[] tabs;
    [SerializeField] GameObject[] pages;

    [Header("아래 버튼")]
    [SerializeField] SettingsUIBox resetBox;
    [SerializeField] SettingsUIBox saveBox;
    [SerializeField] SettingsUIBox backBox;
    [Tooltip("저장했을 때 그어지는 빨간 체크. 타이틀의 체크 그림을 함께 쓴다.")]
    [SerializeField] RawImage saveCheck;
    [SerializeField] string savedLabel = "저장됨";

    [Header("지우개와 효과")]
    [SerializeField] RectTransform eraser;
    [SerializeField] Graphic eraserShadow;
    [SerializeField] SettingsUISmear smear;
    [SerializeField] TitleUISpecks dust;
    [Tooltip("지우개에 맞은 버튼과 자석이 떨어지는 층.")]
    [SerializeField] RectTransform fallingLayer;
    [SerializeField] SettingsUISound sound;

    [Header("조절")]
    [Tooltip("클수록 움직임이 빨라진다.")]
    [SerializeField, Range(0.5f, 2f)] float speed = 1f;
    [Tooltip("도트 한 칸의 크기. 타이틀 화면과 같아야 한다.")]
    [SerializeField, Min(0.01f)] float pixelSize = 6f;
    [Tooltip("켜 두면 씬이 시작될 때 바로 열린다. 설정 화면만 따로 볼 때 쓴다.")]
    [SerializeField] bool openOnStart;

    [Header("연결")]
    [Tooltip("돌아가기를 눌러 닫히기 시작할 때.")]
    [SerializeField] UnityEvent onClose;
    [Tooltip("시작할 때와 값이 바뀔 때마다 0~1로 알려 준다. 배경음의 AudioSource > volume에 연결한다.")]
    [SerializeField] UnityEvent<float> onMusicVolume;
    [Tooltip("시작할 때와 값이 바뀔 때마다 0~1로 알려 준다.")]
    [SerializeField] UnityEvent<float> onEffectsVolume;

    const float LongestFrame = 0.05f;

    // 아래 거리는 칠판의 왼쪽 위에서 잰 도트 단위고, 아래로 갈수록 커진다.
    const float HiddenY = -190f;
    const float GoneY = -196f;
    const float DimStrength = 0.45f;
    const int DimSteps = 5;

    static readonly Vector2 EraserHome = new Vector2(98f, 134f);
    const float EraserWidth = 58f;
    const float EraserTop = 31f;
    const float BoardLeft = 18f, BoardRight = 302f;
    const float ValuesLeft = 140f;
    const float WrittenBeforeValues = 0.44f;

    const float WriteTime = 0.2f;
    const float WriteDelay = 0.045f;
    const float ChalkDustPerSecond = 33f;
    const float RubDustPerSecond = 42f;

    const float SavedTime = 1.3f;
    const float StrokeTime = 0.18f;
    const float SavedTextAt = 0.1f;
    const float CheckAt = 0.12f;
    const float SavedTextShift = 6f;

    // 체크 그림: 빈 칸, 그려지는 15장면, 지워지는 14장면, 부푸는 2장면
    const int CheckFrames = 32;
    const int CheckDrawn = 15;
    const int CheckErased = 29;
    const int CheckSwell = 30;

    static readonly Color32 ChalkColor = new Color32(0xee, 0xf3, 0xe6, 0xff);
    static readonly Color32 WoodColor = new Color32(0xe2, 0xae, 0x72, 0xff);
    static readonly Color32 YellowColor = new Color32(0xff, 0xe0, 0x7a, 0xff);

    readonly SettingsUIErase erase = new SettingsUIErase();

    SettingsUIRow[][] rows;
    State state = State.Closed;
    int wantedPage, shownPage;
    bool working, resetting;

    float boardY = HiddenY;
    float dimAmount;
    TitleUISpring shakeX, shakeY;
    Vector2 eraserAt = EraserHome;
    float eraserLift;
    float saveTime = float.PositiveInfinity;

    public SettingsUISound Sound => sound;
    public bool IsOpen => state != State.Closed;

    /// <summary>지워지는 중이거나 닫히는 중이면 항목을 바꿀 수 없다.</summary>
    public bool AcceptsInput => state == State.Open && shownPage == wantedPage;

    float Delta => Mathf.Min(Time.unscaledDeltaTime, LongestFrame) * speed;
    SettingsUIRow[] ShownRows => rows[shownPage];

    void Awake()
    {
        dust.Setup(pixelSize);
        smear.Setup(erase, pixelSize);
        rows = new SettingsUIRow[pages.Length][];
        for (int i = 0; i < pages.Length; i++)
        {
            rows[i] = pages[i].GetComponentsInChildren<SettingsUIRow>(true);
            foreach (SettingsUIRow row in rows[i]) row.Setup(this, board, fallingLayer, erase, pixelSize);
        }
        for (int i = 0; i < tabs.Length; i++)
        {
            int index = i;
            tabs[i].Setup();
            tabs[i].Button.onClick.AddListener(() => ShowPage(index));
        }
        resetBox.Setup();
        saveBox.Setup();
        backBox.Setup();
        resetBox.Button.onClick.AddListener(ResetPage);
        saveBox.Button.onClick.AddListener(Save);
        backBox.Button.onClick.AddListener(Close);
        HideAll();
    }

    void OnEnable() => SettingsUIData.Changed += TellVolumes;

    void Start()
    {
        TellVolumes();
        if (openOnStart) Open();
    }

    void OnDisable()
    {
        SettingsUIData.Changed -= TellVolumes;
        if (state == State.Closed) return;
        StopAllCoroutines();
        SettingsUIData.Revert();
        state = State.Closed;
    }

    void TellVolumes()
    {
        onMusicVolume.Invoke(SettingsUIData.MusicVolume);
        onEffectsVolume.Invoke(SettingsUIData.EffectsVolume);
    }

    void Update()
    {
        if (state == State.Closed)
        {
            // 열린 채로 꺼졌다가 다시 켜진 경우.
            if (board.gameObject.activeSelf) HideAll();
            return;
        }
        float delta = Delta;
        foreach (SettingsUIRow[] page in rows)
            foreach (SettingsUIRow row in page) row.Tick(delta);

        bool tabsHidden = boardY < 0f && state == State.Opening;
        for (int i = 0; i < tabs.Length; i++) tabs[i].Tick(i == wantedPage, tabsHidden, delta, pixelSize);
        resetBox.Tick(delta, pixelSize);
        saveBox.Tick(delta, pixelSize);
        backBox.Tick(delta, pixelSize);
        TickSaved(delta);
        dust.Tick(delta);
        smear.Tick(delta);
        shakeX.Step(0f, 8f, 0.6f, delta);
        shakeY.Step(0f, 8f, 0.6f, delta);
    }

    // 코루틴이 칠판과 지우개를 옮긴 다음에 자리를 잡아야 하므로 LateUpdate에서 놓는다.
    void LateUpdate()
    {
        if (state != State.Closed) PlaceBoard();
    }

    void PlaceBoard()
    {
        board.anchoredPosition = new Vector2(Mathf.Round(shakeX.Value), Mathf.Round(shakeY.Value) - Mathf.Round(boardY)) * pixelSize;
        eraser.anchoredPosition = new Vector2(Mathf.Round(eraserAt.x), Mathf.Round(eraserLift) - Mathf.Round(eraserAt.y)) * pixelSize;
        eraserShadow.enabled = eraserLift > 0f || eraserAt.y < EraserHome.y;
        Color shade = dim.color;
        shade.a = Mathf.Ceil(dimAmount * DimSteps) / DimSteps * DimStrength;
        dim.color = shade;
    }

    void HideAll()
    {
        state = State.Closed;
        working = resetting = false;
        dimAmount = 0f;
        dim.gameObject.SetActive(false);
        board.gameObject.SetActive(false);
    }

    /// <summary>칠판을 내려 설정 화면을 연다. 이미 열려 있으면 아무 일도 하지 않는다.</summary>
    public void Open()
    {
        if (state != State.Closed) return;
        StartCoroutine(Opening());
    }

    /// <summary>저장하지 않은 변경을 되돌리고 칠판을 올려 닫는다.</summary>
    public void Close()
    {
        if (state != State.Open) return;
        backBox.Press();
        sound.Press();
        StopAllCoroutines();
        SettingsUIData.Revert();
        StartCoroutine(Closing());
    }

    IEnumerator Opening()
    {
        state = State.Opening;
        wantedPage = shownPage = 0;
        boardY = HiddenY;
        eraserAt = EraserHome;
        eraserLift = 0f;
        shakeX.Reset();
        shakeY.Reset();
        erase.Begin(false);
        smear.Clear();
        dust.Clear();
        EndSaved();
        for (int i = 0; i < pages.Length; i++)
        {
            pages[i].SetActive(i == shownPage);
            tabs[i].Select(i == wantedPage, pixelSize);
            tabs[i].Hide();
            foreach (SettingsUIRow row in rows[i])
            {
                row.Clear();
                row.Refresh();
            }
        }
        PlaceBoard();
        dim.gameObject.SetActive(true);
        board.gameObject.SetActive(true);

        yield return Animate(0.26f, t =>
        {
            boardY = HiddenY * (1f - t * t * t);
            dimAmount = t;
        });
        state = State.Open;
        Shake(new Vector2(0f, -5f));
        sound.BoardDrop();
        for (int x = 14; x < 310; x += 48)
            dust.Burst(new Vector2(x, -166f), 4, 90f, 80f, 95f, 0.4f, 2, x % 96 == 14 ? WoodColor : ChalkColor, 160f);

        yield return Work();
    }

    IEnumerator Closing()
    {
        state = State.Closing;
        working = resetting = false;
        onClose.Invoke();
        yield return Animate(0.09f, t => boardY = 6f * EaseOut(t));
        sound.BoardRise();
        yield return Animate(0.2f, t =>
        {
            boardY = Mathf.Lerp(6f, GoneY, t * t);
            dimAmount = 1f - t;
        });
        HideAll();
    }

    void ShowPage(int index)
    {
        if (state != State.Open) return;
        tabs[index].Hop();
        sound.Tab();
        if (index == wantedPage) return;
        wantedPage = index;
        for (int i = 0; i < tabs.Length; i++) tabs[i].Select(i == wantedPage, pixelSize);
        if (!working) StartCoroutine(Work());
    }

    void ResetPage()
    {
        if (state != State.Open) return;
        resetBox.Press();
        sound.Press();
        resetting = true;
        if (!working) StartCoroutine(Work());
    }

    // 지우개가 움직이는 중에 다른 이름표를 눌러도, 마지막에 누른 쪽이 써진다.
    IEnumerator Work()
    {
        working = true;
        while (shownPage != wantedPage || resetting || !ShownRowsComplete())
        {
            if (shownPage != wantedPage) yield return ErasePage();
            if (resetting) yield return EraseValues();
            Coroutine eraserReturning = StartCoroutine(ReturnEraser());
            yield return WriteRows();
            yield return eraserReturning;
        }
        working = false;
    }

    bool ShownRowsComplete()
    {
        foreach (SettingsUIRow row in ShownRows)
            if (!row.Complete) return false;
        return true;
    }

    IEnumerator ErasePage()
    {
        yield return Wipe(BoardLeft, BoardRight, 0.075f, true);
        pages[shownPage].SetActive(false);
        shownPage = wantedPage;
        pages[shownPage].SetActive(true);
        erase.Begin(false);
        foreach (SettingsUIRow row in ShownRows)
        {
            row.Refresh();
            row.Write(0f);
        }
    }

    IEnumerator EraseValues()
    {
        resetting = false;
        if (ShownRowsComplete()) yield return Wipe(ValuesLeft, BoardRight, 0.06f, false);
        erase.Begin(false);
        foreach (SettingsUIRow row in ShownRows)
        {
            SettingsUIData.Set(row.Key, SettingsUIData.GetDefault(row.Key));
            row.Refresh();
            row.Write(Mathf.Min(row.Written, WrittenBeforeValues));
        }
    }

    // 지우개를 집어 올려 위에서부터 네 번 쓱싹 문지른다. everything이면 버튼과 자석도 치고 지나간다.
    IEnumerator Wipe(float left, float right, float strokeTime, bool everything)
    {
        SettingsUIRow[] page = ShownRows;
        Vector2 from = eraserAt;
        erase.Begin(everything);
        yield return Animate(0.09f, t =>
        {
            eraserAt = Vector2.Lerp(from, new Vector2(left, EraserTop), EaseOut(t));
            eraserLift = 5f * Mathf.Sin(Mathf.PI * t);
        });
        for (int band = 0; band < SettingsUIErase.BandCount; band++)
        {
            bool rightward = band % 2 == 0;
            float start = rightward ? left : right - EraserWidth;
            float end = rightward ? right - EraserWidth : left;
            float direction = rightward ? 1f : -1f;
            float y = EraserTop + SettingsUIErase.BandHeight * band;
            if (band > 0)
                yield return Animate(0.018f, t => eraserAt = new Vector2(start, Mathf.Lerp(y - SettingsUIErase.BandHeight, y, t)));

            sound.Rub();
            int current = band;
            yield return Animate(strokeTime, t =>
            {
                float before = eraserAt.x;
                eraserAt = new Vector2(Mathf.Lerp(start, end, EaseInOut(t)), y);
                erase.Wipe(current, Mathf.Min(before, eraserAt.x), Mathf.Max(before, eraserAt.x) + EraserWidth);
                smear.Refresh();
                foreach (SettingsUIRow row in page)
                {
                    row.Write(row.Written);
                    if (everything && row.IsBetween(SettingsUIErase.BandTop(current), SettingsUIErase.BandBottom(current)))
                        row.Knock(eraserAt.x, eraserAt.x + EraserWidth, direction);
                }
                if (Random.Range(0f, 1f) < RubDustPerSecond * Delta)
                    Puff(new Vector2(eraserAt.x + (rightward ? EraserWidth - 2f : 2f), -y - Random.Range(4f, 20f)), 1, rightward ? 20f : 160f, 50f, 70f, 0.35f);
            });
            Shake(new Vector2(0.65f * direction, 0f));
        }
    }

    IEnumerator ReturnEraser()
    {
        if (eraserAt == EraserHome) yield break;
        Vector2 from = eraserAt;
        yield return Animate(0.17f, t =>
        {
            float hop = 14f * Mathf.Sin(Mathf.PI * t);
            eraserAt = new Vector2(Mathf.Lerp(from.x, EraserHome.x, EaseOut(t)), Mathf.Lerp(from.y, EraserHome.y, t * t) - hop);
            eraserLift = 4f * (1f - t);
        });
        eraserAt = EraserHome;
        eraserLift = 0f;
        Shake(new Vector2(0f, -1.4f));
        Puff(new Vector2(EraserHome.x + EraserWidth * 0.5f, -152f), 8, 90f, 75f, 60f, 0.28f);
        sound.EraserDown();
    }

    // 줄마다 조금씩 늦게, 왼쪽부터 분필로 써 나간다.
    IEnumerator WriteRows()
    {
        SettingsUIRow[] page = ShownRows;
        int started = 0;
        float from = 1f;
        foreach (SettingsUIRow row in page) from = Mathf.Min(from, row.Written);

        float total = WriteTime + WriteDelay * page.Length;
        for (float time = 0f; time < total; time += Delta)
        {
            if (shownPage != wantedPage) yield break;
            for (int i = 0; i < page.Length; i++)
            {
                float progress = Mathf.Clamp01((time - i * WriteDelay) / WriteTime);
                if (progress <= 0f) continue;
                if (started <= i)
                {
                    started = i + 1;
                    sound.Chalk();
                }
                SettingsUIRow row = page[i];
                if (row.Written < 1f) row.Write(Mathf.Max(row.Written, Mathf.Lerp(from, 1f, progress)));
                row.AttachPieces(progress);
                if (progress < 1f && Random.Range(0f, 1f) < ChalkDustPerSecond * Delta)
                    Puff(row.ChalkPoint + new Vector2(0f, Random.Range(-5f, 5f)), 1, 60f, 60f, 45f, 0.25f);
            }
            yield return null;
        }
        foreach (SettingsUIRow row in page)
        {
            row.Write(1f);
            row.AttachPieces(1f);
        }
    }

    void Save()
    {
        if (state != State.Open) return;
        EndSaved();
        SettingsUIData.Save();
        saveTime = 0f;
        saveBox.Press();
        sound.Press();
        sound.SaveStroke();
    }

    // 테두리를 노란 분필로 긋고, "저장됨"과 빨간 체크를 보여 준 뒤 원래대로 돌아온다.
    void TickSaved(float deltaTime)
    {
        if (saveTime >= SavedTime) return;
        float before = saveTime;
        saveTime += deltaTime;
        if (saveTime >= SavedTime)
        {
            EndSaved();
            return;
        }

        saveBox.Stroke(Mathf.Clamp01(saveTime / StrokeTime));
        if (before < SavedTextAt && saveTime >= SavedTextAt) saveBox.Mark(savedLabel, SavedTextShift * pixelSize);
        if (before < StrokeTime && saveTime >= StrokeTime)
        {
            Shake(new Vector2(0f, -1.6f));
            dust.Burst(new Vector2(197f, -142f), 12, 90f, 180f, 95f, 0.3f, 2, YellowColor, 160f);
            sound.SavePop();
        }
        ShowCheck(saveTime - CheckAt);
    }

    void EndSaved()
    {
        saveTime = float.PositiveInfinity;
        saveBox.Unmark();
        saveCheck.enabled = false;
    }

    void ShowCheck(float time)
    {
        saveCheck.enabled = time > 0f;
        if (time <= 0f) return;
        int frame;
        if (time < 0.12f) frame = Mathf.CeilToInt(time / 0.12f * CheckDrawn);
        else if (time < 0.18f) frame = CheckSwell;
        else if (time < 0.23f) frame = CheckSwell + 1;
        else if (time < 0.95f) frame = CheckDrawn;
        else frame = Mathf.Min(CheckErased, CheckDrawn + Mathf.CeilToInt((time - 0.95f) / 0.2f * (CheckErased - CheckDrawn)));
        saveCheck.uvRect = new Rect((float)frame / CheckFrames, 0f, 1f / CheckFrames, 1f);
    }

    /// <summary>칠판을 한 번 툭 민다. 도트 단위고 위와 오른쪽이 +다.</summary>
    public void Shake(Vector2 strength)
    {
        shakeX.Kick(strength.x * 70f);
        shakeY.Kick(strength.y * 70f);
    }

    /// <summary>분필 가루를 흩뿌린다. position은 칠판의 왼쪽 위에서 잰 도트고 위가 +다.</summary>
    public void Puff(Vector2 position, int count, float direction, float spread, float strength, float life) =>
        dust.Burst(position, count, direction, spread, strength, life, 2, ChalkColor, 160f);

    /// <summary>자석이 탁 붙을 때 사방으로 퍼지는 가루.</summary>
    public void Ring(Vector2 position)
    {
        const int count = 10;
        const float radius = 6f;
        for (int i = 0; i < count; i++)
        {
            float degrees = 360f * i / count;
            Vector2 around = new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));
            dust.Burst(position + around * radius, 1, degrees, 0f, 90f, 0.18f, 2, ChalkColor);
        }
    }

    IEnumerator Animate(float seconds, System.Action<float> step)
    {
        for (float time = 0f; time < seconds; time += Delta)
        {
            step(time / seconds);
            yield return null;
        }
        step(1f);
    }

    /// <summary>0에서 1까지 갔다가 돌아오는 포물선. 0~1 밖에서는 0이다.</summary>
    public static float Arc(float t) => t <= 0f || t >= 1f ? 0f : 4f * t * (1f - t);

    /// <summary>목표를 살짝 지나쳤다가 돌아온다.</summary>
    public static float Overshoot(float t)
    {
        const float amount = 1.9f;
        float left = Mathf.Clamp01(t) - 1f;
        return 1f + left * left * ((amount + 1f) * left + amount);
    }

    static float EaseOut(float t)
    {
        float left = 1f - Mathf.Clamp01(t);
        return 1f - left * left * left;
    }

    static float EaseInOut(float t) => t < 0.5f ? 2f * t * t : 1f - 2f * (1f - t) * (1f - t);
}
