using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 전환 효과로 화면을 덮은 뒤 씬을 바꾸고 다시 연다. 새 씬은 화면이 다 열릴 때까지 멈춰 있다가 시작한다.
/// SceneLoader.Load("씬이름")으로 부른다.
/// 처음 부를 때 Resources의 프리팹으로 만들어지고 씬이 바뀌어도 남으므로 씬에 놓지 않아도 된다.
/// </summary>
public class SceneLoader : MonoBehaviour
{
    const string PrefabName = "SceneLoader";
    // 로딩 직후처럼 프레임이 크게 끊겨도 움직임이 통째로 건너뛰지 않게 한다.
    const float MaxFrameTime = 0.05f;

    // Star Neon Spin은 68.7%에서 닫히고 70.5%부터 별이 다시 커지는 효과가 시작된다.
    const float CoveredProgress = 0.7f;

    static SceneLoader instance;

    [Tooltip("화면을 덮는 효과. 직접 재생하므로 Play On Start는 꺼 둔다.")]
    [SerializeField] StarTransitionMotion transition;
    [Tooltip("화면을 덮을 때와 다시 열 때 한 번씩 나는 소리.")]
    [SerializeField] AudioSource sound;
    [SerializeField] AudioClip transitionSound;

    bool loading;
    bool opening;
    string requested;

    /// <summary>화면을 덮는 중이거나 덮은 채 새 씬을 불러오는 중인지. 배경음이 이동안 줄어든다.</summary>
    public static bool Covering => instance != null && instance.loading && !instance.opening;

    /// <summary>
    /// 씬을 바꾼다. 화면을 덮고 새 씬을 불러오는 중이면 무시한다.
    /// 화면이 열리는 동안에는 다른 씬으로 가는 요청만 기억해 두었다가 다 열린 뒤에 바꾼다.
    /// </summary>
    /// <param name="sceneName">Build Profiles의 씬 목록에 들어 있는 씬 이름</param>
    public static void Load(string sceneName)
    {
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"'{sceneName}' 씬을 불러올 수 없습니다. 이름이 맞는지, Build Profiles의 씬 목록에 있는지 확인하세요.");
            return;
        }

        if (instance == null)
        {
            instance = Instantiate(Resources.Load<SceneLoader>(PrefabName));
            DontDestroyOnLoad(instance.gameObject);
        }

        if (!instance.loading) instance.StartCoroutine(instance.Run(sceneName));
        else if (instance.opening && sceneName != SceneManager.GetActiveScene().name)
            instance.requested = sceneName;
    }

    IEnumerator Run(string sceneName)
    {
        loading = true;
        yield return Animate(0f, CoveredProgress);
        // 새 씬이 가려진 채로 먼저 진행되지 않도록 다 열릴 때까지 시간을 멈춘다.
        Time.timeScale = 0f;
        yield return SceneManager.LoadSceneAsync(sceneName);
        opening = true;
        yield return Animate(CoveredProgress, 0f);
        Time.timeScale = 1f;
        loading = opening = false;

        if (requested == null) yield break;
        string next = requested;
        requested = null;
        Load(next);
    }

    // 시간이 멈춰 있어도 움직이도록 timeScale의 영향을 받지 않는 시간을 쓴다.
    IEnumerator Animate(float from, float to)
    {
        // 일시정지 화면에서 나갈 때도 들리게 한다.
        sound.ignoreListenerPause = true;
        sound.PlayOneShot(transitionSound, SettingsUIData.EffectsVolume);
        float duration = transition.Duration * Mathf.Abs(to - from);
        for (float time = 0f; time < duration; time += Mathf.Min(Time.unscaledDeltaTime, MaxFrameTime))
        {
            transition.SetProgress(Mathf.Lerp(from, to, time / duration));
            yield return null;
        }
        transition.SetProgress(to);
    }
}
