using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// 칠판 설정 화면. 열고 닫는 것과 페이지를 바꾸는 순서를 맡는다. Open을 부르면 칠판이 떨어져 내려오고 분필로 항목이 써진다.
/// 비디오와 오디오를 바꾸면 지우개가 칠판을 지우고 새로 쓴다.
/// </summary>
public class SettingsUI : PixelUIAnimatedScreen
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
    [SerializeField] PixelUISpecks dust;
    [Tooltip("지우개에 맞은 버튼과 자석이 떨어지는 층.")]
    [SerializeField] RectTransform fallingLayer;
    [SerializeField] SettingsUISound sound;

    [Header("도트")]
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

    // 아래 거리는 칠판의 왼쪽 위에서 잰 도트 단위고, 아래로 갈수록 커진다.
    const float HiddenY = -190f;
    const float GoneY = -196f;
    const float DimStrength = 0.55f;
    const int DimSteps = 5;

    const float BoardLeft = 26f, BoardRight = 300f;
    const float ValuesLeft = 146f;
    const float WrittenBeforeValues = 0.44f;

    static readonly Color32 WoodColor = new Color32(0xe2, 0xae, 0x72, 0xff);

    SettingsUIBoard chalkboard;
    SettingsUIEraser blackboardEraser;
    SettingsUIChalk chalk;
    SettingsUISaveMark saveMark;

    SettingsUIRow[][] rows;
    State state = State.Closed;
    int wantedPage, shownPage;
    bool working, resetting;
    float dimAmount;

    public bool IsOpen => state != State.Closed;

    SettingsUIRow[] ShownRows => rows[shownPage];

    void Awake()
    {
        chalkboard = new SettingsUIBoard(board, fallingLayer, dust, sound, pixelSize, () => state == State.Open && shownPage == wantedPage);
        blackboardEraser = new SettingsUIEraser(chalkboard, eraser, eraserShadow, smear, Timeline);
        chalk = new SettingsUIChalk(chalkboard, Timeline);
        saveMark = new SettingsUISaveMark(chalkboard, saveBox, saveCheck, savedLabel);
        SetupPages();
        SetupBox(resetBox, ResetPage);
        SetupBox(saveBox, Save);
        SetupBox(backBox, Close);
        HideAll();
    }

    void SetupPages()
    {
        rows = new SettingsUIRow[pages.Length][];
        for (int i = 0; i < pages.Length; i++)
        {
            rows[i] = pages[i].GetComponentsInChildren<SettingsUIRow>(true);
            foreach (SettingsUIRow row in rows[i]) row.Setup(chalkboard);
        }
        for (int i = 0; i < tabs.Length; i++)
        {
            int index = i;
            tabs[i].Setup();
            tabs[i].Button.onClick.AddListener(() => ShowPage(index));
        }
    }

    static void SetupBox(SettingsUIBox box, UnityAction onClick)
    {
        box.Setup();
        box.Button.onClick.AddListener(onClick);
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
        float delta = Timeline.Delta;
        foreach (SettingsUIRow[] page in rows)
            foreach (SettingsUIRow row in page) row.Tick(delta);

        bool tabsHidden = chalkboard.Y < 0f && state == State.Opening;
        for (int i = 0; i < tabs.Length; i++) tabs[i].Tick(i == wantedPage, tabsHidden, delta, pixelSize);
        resetBox.Tick(delta, pixelSize);
        saveBox.Tick(delta, pixelSize);
        backBox.Tick(delta, pixelSize);
        saveMark.Tick(delta);
        chalkboard.Tick(delta);
        blackboardEraser.Tick(delta);
    }

    // 코루틴이 칠판과 지우개를 옮긴 다음에 자리를 잡아야 하므로 LateUpdate에서 놓는다.
    void LateUpdate()
    {
        if (state != State.Closed) Place();
    }

    void Place()
    {
        chalkboard.Place();
        blackboardEraser.Place();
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
        chalkboard.Y = HiddenY;
        chalkboard.Clear();
        blackboardEraser.Clear();
        saveMark.Hide();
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
        Place();
        dim.gameObject.SetActive(true);
        board.gameObject.SetActive(true);

        yield return Timeline.Animate(0.26f, t =>
        {
            chalkboard.Y = HiddenY * (1f - t * t * t);
            dimAmount = t;
        });
        state = State.Open;
        chalkboard.Shake(new Vector2(0f, -5f));
        sound.BoardDrop();
        for (int x = 14; x < 310; x += 48)
            chalkboard.Puff(new Vector2(x, -172f), 4, 90f, 80f, 95f, 0.4f, x % 96 == 14 ? WoodColor : SettingsUIBoard.ChalkColor);

        yield return Work();
    }

    IEnumerator Closing()
    {
        state = State.Closing;
        working = resetting = false;
        onClose.Invoke();
        yield return Timeline.Animate(0.09f, t => chalkboard.Y = 6f * PixelUIEase.Out(t));
        sound.BoardRise();
        yield return Timeline.Animate(0.2f, t =>
        {
            chalkboard.Y = Mathf.Lerp(6f, GoneY, t * t);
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
            Coroutine eraserReturning = StartCoroutine(blackboardEraser.Return());
            yield return chalk.Write(ShownRows, () => shownPage != wantedPage);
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
        yield return blackboardEraser.Wipe(ShownRows, BoardLeft, BoardRight, 0.06f, true);
        pages[shownPage].SetActive(false);
        shownPage = wantedPage;
        pages[shownPage].SetActive(true);
        chalkboard.Erase.Begin(false);
        foreach (SettingsUIRow row in ShownRows)
        {
            row.Refresh();
            row.Write(0f);
        }
    }

    IEnumerator EraseValues()
    {
        resetting = false;
        if (ShownRowsComplete()) yield return blackboardEraser.Wipe(ShownRows, ValuesLeft, BoardRight, 0.048f, false);
        chalkboard.Erase.Begin(false);
        foreach (SettingsUIRow row in ShownRows)
        {
            SettingsUIData.Set(row.Key, SettingsUIData.GetDefault(row.Key));
            row.Refresh();
            row.Write(Mathf.Min(row.Written, WrittenBeforeValues));
        }
    }

    void Save()
    {
        if (state != State.Open) return;
        SettingsUIData.Save();
        saveBox.Press();
        sound.Press();
        saveMark.Show();
    }
}
