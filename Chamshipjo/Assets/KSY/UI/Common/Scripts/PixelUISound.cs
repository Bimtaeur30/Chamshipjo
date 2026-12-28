using UnityEngine;
using UnityEngine.Audio;

/// <summary>화면 하나의 효과음을 내는 바탕. 화면마다 상속받아 어떤 소리가 있는지만 정한다.</summary>
public abstract class PixelUISound : MonoBehaviour
{
    [Tooltip("효과음 전체 크기.")]
    [SerializeField, Range(0f, 1f)] float volume = 1f;
    [Tooltip("믹서를 쓸 때만 넣는다.")]
    [SerializeField] AudioMixerGroup output;

    // 앞 소리가 끊기지 않고 겹쳐 날 수 있게 여러 개를 돌려 쓴다.
    const int VoiceCount = 12;

    AudioSource[] voices;
    int nextVoice;

    /// <summary>설정 화면의 효과음 크기를 여기에 연결한다 (0~1).</summary>
    public float Volume
    {
        get => volume;
        set => volume = Mathf.Clamp01(value);
    }

    /// <summary>모든 소리에 곱해지는 크기.</summary>
    protected virtual float Loudness => volume;

    void Awake()
    {
        voices = new AudioSource[VoiceCount];
        for (int i = 0; i < voices.Length; i++)
        {
            voices[i] = gameObject.AddComponent<AudioSource>();
            voices[i].playOnAwake = false;
            voices[i].spatialBlend = 0f;
            voices[i].outputAudioMixerGroup = output;
        }
    }

    /// <summary>나던 소리를 모두 멈춘다.</summary>
    public virtual void StopAll()
    {
        // 이 오브젝트보다 먼저 깨어난 곳에서 부르면 아직 멈출 소리가 없다.
        if (voices == null) return;
        foreach (AudioSource voice in voices) voice.Stop();
    }

    protected void Play(PixelUISoundCue cue, float pitch = 1f)
    {
        if (cue.IsEmpty) return;
        AudioSource voice = voices[nextVoice];
        nextVoice = (nextVoice + 1) % voices.Length;
        cue.PlayOn(voice, Loudness, pitch);
    }
}
