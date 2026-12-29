using UnityEngine;

namespace KTJ
{
    // An empty clip keeps that attack silent.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public sealed class WeaponSounds : MonoBehaviour
    {
        [SerializeField] AudioClip jab, finisher, cloneAppear, plungerAttach, batSwing;
        [SerializeField] AudioClip grappleFire, suitPart, handPush;
        [SerializeField] AudioClip timing, miss, reward, hit, hurt, death, dash, doodle, pageTurn;
        [SerializeField] AudioClip[] sketches;
        const float Normal = .5f, Loud = 1;
        AudioSource source;

        void Awake() => source = GetComponent<AudioSource>();

        public void Punch(bool heavy) => Play(heavy ? finisher : jab);
        public void CloneAppear() => Play(cloneAppear, Loud);
        public void PlungerAttach() => Play(plungerAttach, Loud);
        public void BatSwing() => Play(batSwing);
        public void GrappleFire() => Play(grappleFire);
        public void SuitPart(bool last) => Play(suitPart, last ? Normal : Normal * .7f);
        public void HandPush() => Play(handPush, Loud);
        // Each of the three timed presses sounds a step higher.
        public void Timing(int hits) => Play(timing, pitch: hits == 1 ? 1 : hits == 2 ? 1.26f : 1.5f);
        public void Miss() => Play(miss);
        public void Reward() => Play(reward);
        public void Hit() => Play(hit);
        public void Hurt(bool dead) => Play(dead ? death : hurt);
        public void Dash() => Play(dash);
        public void Doodle() => Play(doodle);
        public void PageTurn() => Play(pageTurn);
        // Each doodle on the back of the exam gets its own scribble.
        public void Sketch(int index) => Play(sketches[index % sketches.Length]);

        void Play(AudioClip clip, float volume = Normal, float pitch = 1)
        {
            if (!clip) return;
            source.pitch = pitch;
            source.PlayOneShot(clip, volume);
        }
    }
}
