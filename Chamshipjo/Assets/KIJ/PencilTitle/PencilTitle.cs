using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace KIJ.PencilTitle
{
    public sealed class PencilTitle : MonoBehaviour
    {
        public RectTransform stage, pencil, palm, thumb, logo, prompt;
        public FairyPuppet fairy;
        public PaperImpact paper;
        public CanvasGroup flash;
        public AudioSource effects;
        public AudioClip tap, rip, slam;
        int nextBeat;

        public const float Period = 5.2f;
        const float IntroDuration = 3f;
        double startedAt;

        void OnEnable()
        {
            startedAt = Time.unscaledTimeAsDouble;
            nextBeat = 0;
        }

        void PlayBeats(double elapsed)
        {
            while (nextBeat < TearPath.Beats.Length && elapsed >= TearPath.Beats[nextBeat])
            {
                int cue = nextBeat++;
                if (!effects || elapsed - TearPath.Beats[cue] > .2f) continue;
                bool last = cue == TearPath.Taps;
                float volume = SettingsUIData.EffectsVolume;
                if (rip) effects.PlayOneShot(rip, volume * (last ? .48f : .22f));
                AudioClip accent = last ? slam : tap;
                if (accent) effects.PlayOneShot(accent, volume * (last ? .72f : .67f+.11f*cue));
            }
        }

        void Update()
        {
            double elapsed = Time.unscaledTimeAsDouble - startedAt;
            PlayBeats(elapsed);
            Sample(elapsed);
            var key = Keyboard.current;
            if ((key != null && (key.enterKey.wasPressedThisFrame || key.spaceKey.wasPressedThisFrame)) ||
                Mouse.current?.leftButton.wasPressedThisFrame == true ||
                Touchscreen.current?.primaryTouch.press.wasPressedThisFrame == true ||
                Gamepad.current?.buttonSouth.wasPressedThisFrame == true)
            {
                enabled = false;
                SceneManager.LoadScene("ExamTitle");
            }
        }

        static float Ease(float t, float from, float to) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, t));

        // Coordinates in the artwork are measured from the top left.
        static void Pose(RectTransform part, Vector2 point, float size, float angle, float stretch = 1)
        {
            part.anchoredPosition = new Vector2(point.x, -point.y);
            part.localRotation = Quaternion.Euler(0, 0, angle);
            part.sizeDelta = new Vector2(size * stretch, size / stretch);
        }

        public void Sample(double elapsed)
        {
            // Hold the completed tear and impact pose. Only idle motion wraps.
            float t = Mathf.Min((float)elapsed, IntroDuration);
            float loopTime = (float)(elapsed % Period);
            float beat = loopTime * (Mathf.PI * 2 / Period);
            float distance = TearPath.Distance(t);
            float drive = distance / TearPath.Legs;
            float wind = Ease(t,0,.14f) - Ease(t,.14f,.21f);
            float hit = Mathf.Max(0, t - TearPath.Hit);
            float shake = t < TearPath.Hit ? 0 : Mathf.Exp(-hit * 7);
            float idle = Ease(t, TearPath.Finish, 2.15f);
            float kick = 0, flinch = 0;
            for (int i=0; i<TearPath.Taps; i++)
            {
                float age = t - TearPath.Beats[i];
                if (age < 0 || age >= .18f) continue;
                kick = (1 + .18f*i) * Mathf.Cos(age*51) * Mathf.Exp(-age*22);
                flinch = Mathf.Sin(Mathf.PI*age/.18f);
            }
            float recoil = Mathf.Sin(hit * 19) * Mathf.Exp(-hit * 3.8f);
            float drift = Mathf.Sin(beat * 3);
            stage.anchoredPosition = new Vector2(3,-7)*kick + shake * new Vector2(23*Mathf.Cos(hit*97), 16*Mathf.Sin(hit*121));
            stage.localScale = Vector3.one * (1 + .05f * shake + .012f*Mathf.Abs(kick));

            logo.localScale = Vector3.one * (1 + .034f*recoil);
            Vector2 tip = TearPath.At(distance) + new Vector2(12,-96)*wind;
            float tilt = 6 * Mathf.Sin(Mathf.PI * .5f * distance) * (1-Ease(t,TearPath.Hit,TearPath.Release));
            float anticipation = Ease(t,.89f,1.03f) - Ease(t,1.03f,TearPath.Hit);
            // Rotate one straight shaft about the graphite tip. The wrist turns at the grip.
            float angle = 28.5f + 7*wind + tilt + 9*anticipation - 4*kick + 3*recoil + idle*(1.8f*Mathf.Sin(beat*2) + .6f*Mathf.Sin(beat*7));
            float length = 640 + 567*drive;
            pencil.anchoredPosition = new Vector2(tip.x, -tip.y);
            pencil.localRotation = Quaternion.Euler(0,0,angle);
            pencil.sizeDelta = new Vector2(length, length * (15f/152f));
            float wrist = -36 + 4*wind - tilt + 5*kick - 6*recoil + idle*3.2f*Mathf.Sin(beat*2-.85f);
            float grip = .61f + .008f*idle*Mathf.Sin(beat*5);
            Vector2 pinch = pencil.anchoredPosition + (Vector2)(pencil.localRotation * Vector3.right) * (grip*length);
            palm.anchoredPosition = thumb.anchoredPosition = pinch;
            palm.localRotation = thumb.localRotation = Quaternion.Euler(0,0,wrist);
            palm.sizeDelta = thumb.sizeDelta = Vector2.one * (.86f*length);

            float launch = Mathf.Clamp01((t-TearPath.Release)/.59f);
            float fly = 1 - Mathf.Pow(1-launch, 3);
            float squash = Ease(t, TearPath.Hit-.045f, TearPath.Hit) - Ease(t, TearPath.Release, TearPath.Release+.1f);
            float bounce = Mathf.Sin(launch*Mathf.PI);
            Vector2 pos = Vector2.Lerp(new Vector2(939,756), new Vector2(423,648), fly);
            pos.y += 14*drift - 17*flinch - 136*bounce + 57*squash;
            paper.Animate(t, loopTime, distance, tip, pos.x, fly);
            fairy.Animate(t, beat, fly);
            Pose(fairy.rectTransform, pos, 246+538*fly + 34*bounce,
                -9 + fly*22 + 3*drift + 24*bounce, 1-.17f*squash+.085f*bounce);
            flash.alpha = .36f*shake*shake;
            prompt.localScale = Vector3.one * (1+.025f*Mathf.Sin(beat*5)*(1-idle));
        }
    }
}
