using System;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>효과음 한 가지. 소리를 바꾸려면 인스펙터에서 Clips만 갈아 끼우면 된다.</summary>
[Serializable]
public class PixelUISoundCue
{
    [Tooltip("여러 개를 넣으면 차례로 돌아가며 난다.")]
    [SerializeField] AudioClip[] clips = Array.Empty<AudioClip>();
    [SerializeField, Range(0f, 1f)] float volume = 1f;
    [Tooltip("낼 때마다 음높이를 이만큼 조금씩 다르게 한다. 같은 소리가 반복되는 느낌을 줄인다.")]
    [SerializeField, Range(0f, 0.3f)] float pitchSpread;

    [NonSerialized] int next;

    public bool IsEmpty => clips.Length == 0;

    public void PlayOn(AudioSource voice, float loudness, float pitch)
    {
        voice.clip = clips[next];
        next = (next + 1) % clips.Length;
        voice.volume = volume * loudness;
        voice.pitch = pitch * (1f + Random.Range(-pitchSpread, pitchSpread));
        voice.Play();
    }

    /// <summary>첫 번째 소리부터 다시 낸다.</summary>
    public void Restart() => next = 0;
}
