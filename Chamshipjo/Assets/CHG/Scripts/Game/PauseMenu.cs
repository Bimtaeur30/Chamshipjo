using Chamshipjo.Game;
using KTJ;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// ESC로 여닫는 일시정지 메뉴. 열려 있는 동안 게임 시간, 소리, 플레이어 입력을 멈춘다.
/// 프리팹을 게임 씬에 놓기만 하면 된다.
/// </summary>
public class PauseMenu : MonoBehaviour
{
    [Tooltip("메뉴를 열 때만 켜지는 판")]
    [SerializeField] GameObject board;
    [SerializeField] Button resumeButton;
    [SerializeField] Button restartButton;
    [SerializeField] Button quitButton;

    Player player;
    PlayerInputReader input;

    public bool IsOpen { get; private set; }

    void Awake()
    {
        board.SetActive(false);
        player = FindAnyObjectByType<Player>();
        if (player) input = player.GetComponentInChildren<PlayerInputReader>();
        resumeButton.onClick.AddListener(Close);
        restartButton.onClick.AddListener(Restart);
        quitButton.onClick.AddListener(Quit);
    }

    void Start()
    {
        // 버튼이 눌리려면 필요하다. 게임 씬에는 없어서 없을 때만 만든다.
        if (EventSystem.current) return;
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)).transform.SetParent(transform);
    }

    void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
        if (IsOpen) Close();
        else if (CanOpen()) Open();
    }

    void LateUpdate()
    {
        // 타격감 연출은 실제 시간으로 기다렸다가 시간을 되돌리므로, 메뉴가 떠 있으면 다시 멈춘다.
        if (IsOpen) Time.timeScale = 0f;
    }

    void OnDisable() => Close();

    /// <summary>시험지 찢기, 무기와 유물 뽑기, 씬 전환은 스스로 시간을 멈추고 움직이므로 그동안에는 열지 않는다.</summary>
    bool CanOpen()
    {
        if (Time.timeScale == 0f) return false;
        PaperRip rip = FindAnyObjectByType<PaperRip>();
        if (rip && rip.Playing) return false;
        QuestionHookPickup pickup = FindAnyObjectByType<QuestionHookPickup>();
        return !pickup || !pickup.Active;
    }

    void Open()
    {
        IsOpen = true;
        board.SetActive(true);
        Time.timeScale = 0f;
        AudioListener.pause = true;
        if (input) input.enabled = false;
    }

    void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        if (board) board.SetActive(false);
        // 느려진 순간에 열었더라도 1로 되돌린다. 아직 느려야 하면 그 연출이 다시 늦춘다.
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (input) input.enabled = true;
    }

    void Restart()
    {
        Close();
        Scene scene = SceneManager.GetActiveScene();
#if UNITY_EDITOR
        // 에디터에서는 빌드 목록에 없는 씬도 다시 불러올 수 있다.
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
        SceneManager.LoadScene(scene.buildIndex);
#endif
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
