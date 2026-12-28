using System;
using UnityEngine;
using UnityEngine.Audio;
using Random = UnityEngine.Random;

/// <summary>설정 화면의 효과음. 소리를 바꾸려면 인스펙터에서 해당 칸의 Clips만 갈아 끼우면 된다.</summary>
public class SettingsUISound : MonoBehaviour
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

    [Tooltip("효과음 전체 크기. 설정의 효과음 값이 여기에 곱해진다.")]
    [SerializeField, Range(0f, 1f)] float volume = 1f;
    [Tooltip("믹서를 쓸 때만 넣는다.")]
    [SerializeField] AudioMixerGroup output;

    [Header("칠판")]
    [SerializeField] Cue boardDrop;
    [SerializeField] Cue boardRise;
    [SerializeField] Cue tab;

    [Header("분필과 지우개")]
    [Tooltip("항목 한 줄을 쓸 때마다.")]
    [SerializeField] Cue chalk;
    [SerializeField] Cue rub;
    [Tooltip("지우개를 받침대에 내려놓을 때.")]
    [SerializeField] Cue eraserDown;

    [Header("버튼과 자석")]
    [SerializeField] Cue arrow;
    [Tooltip("둥근 버튼이 칠판에 붙을 때.")]
    [SerializeField] Cue pop;
    [Tooltip("지우개에 맞아 떨어질 때.")]
    [SerializeField] Cue knock;
    [SerializeField] Cue magnetGrab;
    [SerializeField] Cue magnetStick;
    [Tooltip("자석이 눈금을 하나 지날 때. 값이 클수록 음이 높아진다.")]
    [SerializeField] Cue step;

    [Header("아래 버튼")]
    [SerializeField] Cue press;
    [SerializeField] Cue saveStroke;
    [SerializeField] Cue savePop;

    // 앞 소리가 끊기지 않고 겹쳐 날 수 있게 여러 개를 돌려 쓴다.
    const int VoiceCount = 12;
    const float LowestStepPitch = 0.75f;
    const float HighestStepPitch = 1.35f;

    AudioSource[] voices;
    int nextVoice;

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

    public void BoardDrop() => Play(boardDrop);
    public void BoardRise() => Play(boardRise);
    public void Tab() => Play(tab);
    public void Chalk() => Play(chalk);
    public void Rub() => Play(rub);
    public void EraserDown() => Play(eraserDown);
    public void Arrow() => Play(arrow);
    public void Pop(float pitch) => Play(pop, pitch);
    public void Knock() => Play(knock);
    public void MagnetGrab() => Play(magnetGrab);
    public void MagnetStick() => Play(magnetStick);
    public void Step(float level) => Play(step, Mathf.Lerp(LowestStepPitch, HighestStepPitch, level));
    public void Press() => Play(press);
    public void SaveStroke() => Play(saveStroke);
    public void SavePop() => Play(savePop);

    void Play(Cue cue, float pitch = 1f)
    {
        if (cue.clips.Length == 0) return;
        AudioSource voice = voices[nextVoice];
        nextVoice = (nextVoice + 1) % voices.Length;
        voice.clip = cue.clips[cue.next];
        cue.next = (cue.next + 1) % cue.clips.Length;
        voice.volume = cue.volume * volume * SettingsUIData.EffectsVolume;
        voice.pitch = pitch * (1f + Random.Range(-cue.pitchSpread, cue.pitchSpread));
        voice.Play();
    }
}
