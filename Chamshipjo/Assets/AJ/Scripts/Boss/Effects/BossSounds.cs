using System;
using System.Collections;
using UnityEngine;

namespace Chamshipjo.Boss
{
    public enum BossSound
    {
        HandRaise,
        HandSlam,
        PencilLift,
        HandSmack,
        SweepRip,
        PatchDrop,
        TapeStick,
        PencilSlam,
        PencilScratch,
        PaperSplit,
        EraserRub,
        PencilPoke,
        PencilSnap,
        PencilCreak,
    }

    /// <summary>공격 패턴의 효과음. Boss 오브젝트에 붙인다. 비워 둔 소리는 나지 않는다.</summary>
    public class BossSounds : MonoBehaviour
    {
        [Serializable]
        struct Entry
        {
            public BossSound sound;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume;
        }

        [SerializeField, Tooltip("한 번 나는 소리")] AudioSource once;
        [SerializeField, Tooltip("긋거나 지우는 동안 이어지는 소리")] AudioSource sustained;
        [SerializeField] Entry[] sounds;

        public void Play(BossSound sound)
        {
            var entry = Find(sound);
            if (entry.clip) once.PlayOneShot(entry.clip, entry.volume);
        }

        /// <summary>seconds 뒤에 소리가 끝나도록 기다렸다가 낸다.</summary>
        public IEnumerator PlayBefore(BossSound sound, float seconds)
        {
            var clip = Find(sound).clip;
            if (!clip) yield break;
            yield return new WaitForSeconds(Mathf.Max(0f, seconds - clip.length));
            Play(sound);
        }

        /// <summary>StopSustained 를 부를 때까지 되풀이한다.</summary>
        public void Sustain(BossSound sound)
        {
            var entry = Find(sound);
            sustained.clip = entry.clip;
            sustained.volume = entry.volume;
            sustained.loop = true;
            if (sustained.clip) sustained.Play();
        }

        public void StopSustained() => sustained.Stop();

        // 무기를 얻는 등 게임이 멈추면 손도 멈추므로 이어지는 소리도 멈춘다.
        void Update()
        {
            if (Time.timeScale == 0f) sustained.Pause();
            else sustained.UnPause();
        }

        Entry Find(BossSound sound)
        {
            foreach (var entry in sounds)
                if (entry.sound == sound) return entry;
            return default;
        }
    }
}