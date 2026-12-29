using UnityEngine;

/// <summary>
/// 씬의 배경음. 같은 오브젝트의 AudioSource를 서서히 키우며 시작하고, 다음 씬으로 넘어가며 화면이 덮이는 동안 서서히 줄인다.
/// 크기는 AudioSource의 Volume에 설정 화면의 배경음 크기를 곱한 값이다.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class SceneMusic : MonoBehaviour
{
    // 로딩 직후처럼 프레임이 크게 끊겨도 소리가 갑자기 커지지 않게 한다.
    const float MaxFrameTime = 0.05f;

    [Tooltip("다 커지거나 다 줄어드는 데 걸리는 시간(초).")]
    [SerializeField, Min(0.01f)] float fadeTime = 1.2f;

    AudioSource source;
    float volume, level;

    void Awake()
    {
        source = GetComponent<AudioSource>();
        volume = source.volume;
        source.volume = 0f;
    }

    // 씬 전환 중에는 게임 시간이 멈춰 있으므로 실제 시간으로 잰다.
    void Update()
    {
        float target = SceneLoader.Covering ? 0f : 1f;
        level = Mathf.MoveTowards(level, target, Mathf.Min(Time.unscaledDeltaTime, MaxFrameTime) / fadeTime);
        source.volume = volume * level * SettingsUIData.MusicVolume;
    }
}
