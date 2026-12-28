using System;
using UnityEngine;
using UnityEngine.Audio;
using Random = UnityEngine.Random;

/// <summary>타이틀 화면의 효과음. 소리를 바꾸려면 인스펙터에서 해당 칸의 Clips만 갈아 끼우면 된다.</summary>
public class TitleUISound : MonoBehaviour
{
    [Serializable]
    class Cue
    {
        [Tooltip("여러 개를 넣으면 차례로 돌아가며 난다.")]
        public AudioClip[] clips;
        [Range(0f, 1f)] public float volume = 1f;
        [Tooltip("낼 때마다 음높이를 이만큼 조금씩 다르게 한다. 같은 소리가 반복되는 느낌을 줄인다.")]
        [Range(0f, 0.3f)] public float pitchSpread;

        [NonSerialized] public int next;
    }

    [Tooltip("효과음 전체 크기. 설정 창의 소리 조절도 여기에 연결하면 된다.")]
    [SerializeField, Range(0f, 1f)] float volume = 1f;
    [Tooltip("믹서를 쓸 때만 넣는다.")]
    [SerializeField] AudioMixerGroup output;

    [Header("마우스")]
    [SerializeField] Cue hover;
    [SerializeField] Cue clickItem;
    [SerializeField] Cue clickGround;

    [Header("손")]
    [SerializeField] Cue fly;
    [Tooltip("체크하고 돌아오며 연필을 한 바퀴 돌릴 때.")]
    [SerializeField] Cue spin;
    [Tooltip("책상에 돌아와 내려놓을 때.")]
    [SerializeField] Cue land;

    [Header("체크")]
    [SerializeField] Cue tap;
    [SerializeField] Cue drawDown;
    [SerializeField] Cue drawUp;
    [SerializeField] Cue checkPop;

    [Header("지우개")]
    [SerializeField] Cue rubPress;
    [SerializeField] Cue rub;
    [SerializeField] Cue sweep;

    // 앞 소리가 끊기지 않고 겹쳐 날 수 있게 여러 개를 돌려 쓴다.
    const int VoiceCount = 10;

    AudioSource[] voices;
    int nextVoice;

    public float Volume
    {
        get => volume;
        set => volume = Mathf.Clamp01(value);
    }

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

    public void Hover() => Play(hover);
    public void ClickItem() => Play(clickItem);
    public void ClickGround() => Play(clickGround);
    public void Fly() => Play(fly);
    public void Spin() => Play(spin);
    public void Land() => Play(land);
    public void Tap() => Play(tap);
    public void DrawDown() => Play(drawDown);
    public void DrawUp() => Play(drawUp);
    public void CheckPop() => Play(checkPop);
    public void RubPress() => Play(rubPress);
    public void Rub() => Play(rub);
    public void Sweep() => Play(sweep);

    void Play(Cue cue)
    {
        if (cue.clips.Length == 0) return;
        AudioSource voice = voices[nextVoice];
        nextVoice = (nextVoice + 1) % voices.Length;
        voice.clip = cue.clips[cue.next];
        cue.next = (cue.next + 1) % cue.clips.Length;
        voice.volume = cue.volume * volume;
        voice.pitch = 1f + Random.Range(-cue.pitchSpread, cue.pitchSpread);
        voice.Play();
    }
}
