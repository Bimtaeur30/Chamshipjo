using UnityEngine;

namespace KTJ
{
    // An empty clip keeps that attack silent.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public sealed class WeaponSounds : MonoBehaviour
    {
        [SerializeField] AudioClip jab, finisher, cloneAppear, plungerAttach, batSwing;
        [SerializeField] AudioClip hurt;
        AudioSource source;

        void Awake() => source = GetComponent<AudioSource>();

        public void Punch(bool heavy) => Play(heavy ? finisher : jab);
        public void CloneAppear() => Play(cloneAppear);
        public void PlungerAttach() => Play(plungerAttach);
        public void BatSwing() => Play(batSwing);
        public void Hurt() => Play(hurt);

        void Play(AudioClip clip)
        {
            if (clip) source.PlayOneShot(clip);
        }
    }
}
