using System;
using UnityEngine;
using UnityEngine.Audio;
using Random = UnityEngine.Random;

/// <summary>
/// 게임 클리어와 게임 오버 화면의 효과음. ResultReport와 같은 오브젝트에 붙인다.
/// 소리를 바꾸려면 인스펙터에서 해당 칸의 Clips만 갈아 끼우면 된다.
/// </summary>
public class ResultSound : MonoBehaviour
{
    [Serializable]
    class Cue
    {
        [Tooltip("여러 개를 넣으면 차례로 돌아가며 난다.")]
        public AudioClip[] clips = Array.Empty<AudioClip>();
        [Range(0f, 1f)] public float volume = 1f;
        [Tooltip("낼 때마다 음높이를 이만큼 조금씩 다르게 한다. 같은 소리가 반복되는 느낌을 줄인다.")]
        [Range(0f, 0.3f)] public float pitchSpread;

        [NonSerialized] public int next;
    }

    [Tooltip("효과음 전체 크기. 설정 창의 소리 조절도 여기에 연결하면 된다.")]
    [SerializeField, Range(0f, 1f)] float volume = 1f;
    [Tooltip("믹서를 쓸 때만 넣는다.")]
    [SerializeField] AudioMixerGroup output;

    [Header("성적표")]
    [SerializeField] Cue paperPeek;
    [SerializeField] Cue paperRise;
    [SerializeField] Cue paperLand;

    [Header("숫자")]
    [SerializeField] Cue rollTick;
    [Tooltip("위의 줄부터 차례로. 뒤로 갈수록 묵직하다.")]
    [SerializeField] Cue rollStop;

    [Header("도장")]
    [SerializeField] Cue stampFly;
    [SerializeField] Cue stampHit;
    [Tooltip("종이에 금이 갈 때. 게임 오버에만 난다.")]
    [SerializeField] Cue paperCrack;

    [Header("버튼")]
    [SerializeField] Cue hover;
    [SerializeField] Cue clickAnswer;
    [SerializeField] Cue clickGround;
    [SerializeField] Cue drawDown;
    [SerializeField] Cue drawUp;
    [SerializeField] Cue checkPop;

    // 앞 소리가 끊기지 않고 겹쳐 날 수 있게 여러 개를 돌려 쓴다.
    const int VoiceCount = 12;
    // 숫자가 아주 빠르게 지나갈 때 소리가 뭉개지지 않게 이 간격보다 자주 내지 않는다.
    const float ShortestTick = 0.045f;

    AudioSource[] voices;
    int nextVoice;
    float lastTick;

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

    public void PaperPeek() => Play(paperPeek);
    public void PaperRise() => Play(paperRise);
    public void PaperLand() => Play(paperLand);
    public void RollStop() => Play(rollStop);
    public void StampFly() => Play(stampFly);
    public void StampHit() => Play(stampHit);
    public void PaperCrack() => Play(paperCrack);
    public void Hover() => Play(hover);
    public void ClickAnswer() => Play(clickAnswer);
    public void ClickGround() => Play(clickGround);
    public void DrawDown() => Play(drawDown);
    public void DrawUp() => Play(drawUp);
    public void CheckPop() => Play(checkPop);

    public void RollTick()
    {
        if (Time.unscaledTime - lastTick < ShortestTick) return;
        lastTick = Time.unscaledTime;
        Play(rollTick);
    }

    /// <summary>나던 소리를 모두 멈춘다. 연출을 처음부터 다시 보여 줄 때 쓴다.</summary>
    public void StopAll()
    {
        // 이 오브젝트보다 먼저 깨어난 곳에서 부르면 아직 멈출 소리가 없다.
        if (voices == null) return;
        foreach (AudioSource voice in voices) voice.Stop();
        rollStop.next = 0;
        lastTick = 0f;
    }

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
