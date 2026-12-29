using UnityEngine;

/// <summary>대사를 말하는 사람. 목소리가 저마다 다르다.</summary>
public enum TalkSpeaker { None, Mother, Taejun, Fairy }

/// <summary>
/// 대사가 한 글자씩 나올 때 옹알거리는 말소리. 글자의 모음에 맞는 짧은 음절(Resources/TalkVoice)을 고른다.
/// 처음 말할 때 스스로 생기므로 씬에 놓지 않아도 된다. 대화창이 달라도 한 번에 한 사람만 말한다.
/// </summary>
public sealed class TalkVoice : MonoBehaviour
{
    // 다른 효과음에 묻히지도, 대사 내내 시끄럽지도 않은 크기.
    const float Volume = 0.5f;
    // 글자는 프레임에 맞춰 나오므로 간격이 이만큼 모자라도 낸다.
    const float GapSlack = 0.012f;
    // 앞 음절의 끝이 뚝 끊기지 않게 번갈아 쓴다.
    const int SourceCount = 2;

    const int FirstHangul = 0xAC00, LastHangul = 0xD7A3, FinalCount = 28, VowelCount = 21;

    static readonly string[] Files = { "", "mom", "son", "fairy" };
    // 말소리 사이의 최소 간격(초). 글자가 더 빨리 나오면 건너뛴다.
    static readonly float[] Gaps = { 0f, 0.1f, 0.085f, 0.07f };
    static readonly string[] Sounds = { "a", "e", "i", "o", "u", "eo", "eu" };
    // ㅏㅐㅑㅒㅓㅔㅕㅖㅗㅘㅙㅚㅛㅜㅝㅞㅟㅠㅡㅢㅣ 에 맞는 Sounds의 번호
    static readonly int[] Vowels = { 0, 1, 0, 1, 5, 1, 5, 1, 3, 0, 1, 1, 3, 4, 5, 1, 2, 4, 6, 2, 2 };

    static TalkVoice instance;

    readonly AudioClip[,] clips = new AudioClip[Files.Length, Sounds.Length];
    readonly AudioSource[] sources = new AudioSource[SourceCount];
    int next;
    float lastTime = float.NegativeInfinity;
    Object talker;

    /// <summary>방금 나타난 글자를 소리 낸다. 공백과 문장부호이거나 앞 소리와 너무 가까우면 내지 않는다.</summary>
    /// <param name="owner">글자를 보여 주는 쪽. Stop을 부를 때 같은 것을 넘긴다.</param>
    /// <param name="loudness">기본 크기의 몇 배로 말할지.</param>
    public static void Say(Object owner, TalkSpeaker speaker, string text, int index, float loudness = 1f)
    {
        // 일시정지 중에 낸 소리는 풀리는 순간 한꺼번에 나므로 아예 내지 않는다.
        if (speaker == TalkSpeaker.None || AudioListener.pause || !Speakable(text[index])) return;
        if (!instance)
        {
            var body = new GameObject(nameof(TalkVoice));
            DontDestroyOnLoad(body);
            instance = body.AddComponent<TalkVoice>();
        }
        instance.Play(owner, (int)speaker, text, index, loudness);
    }

    /// <summary>owner가 말하던 중이면 바로 멈춘다.</summary>
    public static void Stop(Object owner)
    {
        if (!instance || !ReferenceEquals(instance.talker, owner)) return;
        instance.talker = null;
        foreach (AudioSource source in instance.sources) source.Stop();
    }

    /// <summary>대화창에 적힌 이름으로 목소리를 찾는다.</summary>
    public static TalkSpeaker Find(string speaker) => speaker switch
    {
        "엄마" => TalkSpeaker.Mother,
        "태준" => TalkSpeaker.Taejun,
        "요정" => TalkSpeaker.Fairy,
        _ => TalkSpeaker.None,
    };

    void Awake()
    {
        for (int i = 0; i < sources.Length; i++)
        {
            sources[i] = gameObject.AddComponent<AudioSource>();
            sources[i].playOnAwake = false;
            sources[i].spatialBlend = 0f;
        }
        for (int i = 1; i < Files.Length; i++)
            for (int j = 0; j < Sounds.Length; j++)
                clips[i, j] = Resources.Load<AudioClip>($"TalkVoice/{Files[i]}_{Sounds[j]}");
    }

    void Play(Object owner, int speaker, string text, int index, float loudness)
    {
        // 튜토리얼은 설명하는 동안 게임 시간을 멈추므로 실제 시간으로 잰다.
        float now = Time.unscaledTime;
        if (now - lastTime < Gaps[speaker] - GapSlack) return;
        lastTime = now;
        talker = owner;

        AudioSource source = sources[next];
        next = (next + 1) % sources.Length;
        source.clip = clips[speaker, Sound(text[index])];
        source.volume = Volume * loudness * SettingsUIData.EffectsVolume;
        source.pitch = Pitch(text, index);
        source.Play();
    }

    static bool Speakable(char letter) => IsHangul(letter) || char.IsDigit(letter);

    static bool IsHangul(char letter) => letter >= FirstHangul && letter <= LastHangul;

    static int Sound(char letter) =>
        IsHangul(letter) ? Vowels[(letter - FirstHangul) / FinalCount % VowelCount] : System.Array.IndexOf(Sounds, "i");

    // 글자마다 높이가 조금씩 다르고, 묻는 말은 끝의 두 글자가 올라간다.
    static float Pitch(string text, int index)
    {
        float pitch = 0.94f + 0.12f * (text[index] * 7919 % 101) / 100f;
        if (!text.EndsWith("?")) return pitch;
        int left = 0;
        for (int i = index + 1; i < text.Length; i++)
            if (Speakable(text[i])) left++;
        return left == 0 ? pitch * 1.18f : left == 1 ? pitch * 1.07f : pitch;
    }
}
