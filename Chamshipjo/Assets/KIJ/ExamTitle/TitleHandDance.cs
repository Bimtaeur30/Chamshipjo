using UnityEngine;
using static UnityEngine.Mathf;

namespace KIJ.ExamTitle
{
    internal sealed class TitleHandDance
    {
        readonly AudioSource music;
        readonly Hand left, right;
        readonly float entranceStart;

        public TitleHandDance(Transform stage, Sprite openHand, AudioSource music)
        {
            this.music = music;
            left = new Hand(stage, openHand, false);
            right = new Hand(stage, openHand, true);
            entranceStart = Time.unscaledTime + .4f;
        }

        public void Tick()
        {
            // Title_Sound.wav starts on the downbeat. Its 32 bars of 3/4 loop at 120 BPM.
            const float beatsPerSecond = 120f / 60f;
            float beat = music.timeSamples * beatsPerSecond / music.clip.frequency;
            float phase = beat * PI / 3f;
            float pulse = .5f + .5f * Cos(2f * PI * beat);
            float sway = -Cos(phase);
            float roll = -Cos(phase - .18f); // Let the fingertips follow the wrist.
            float flick = Sin(2f * PI * beat - .45f);

            // Open both hands together on the fourth downbeat of each phrase.
            float fan = SmoothStep(0, 1, 1 - Abs(Repeat(beat, 12) - 9) / 1.5f);
            float drop = SmoothStep(8, 0, (Time.unscaledTime - entranceStart) / .62f);
            left.Pose(sway, roll, pulse, flick, fan, drop);
            right.Pose(sway, roll, pulse, flick, fan, drop);
        }

        sealed class Hand
        {
            readonly float side;
            readonly Transform palm;
            readonly SpriteRenderer shadow;

            public Hand(Transform stage, Sprite sprite, bool right)
            {
                side = right ? 1 : -1;
                string name = right ? "Right hand" : "Left hand";
                palm = Make(name, 40).transform;
                shadow = Make(name + " shadow", 8);

                SpriteRenderer Make(string label, int order)
                {
                    var renderer = new GameObject(label).AddComponent<SpriteRenderer>();
                    renderer.transform.SetParent(stage, false);
                    renderer.sprite = sprite;
                    renderer.flipX = right;
                    renderer.sortingOrder = order;
                    return renderer;
                }
            }

            public void Pose(float sway, float roll, float pulse, float flick, float fan, float drop)
            {
                float swing = Lerp(sway, side, fan);
                float lead = .5f + .5f * side * swing;
                float lift = .1f + .29f * pulse + .48f * lead * lead;
                float angle = side * (5 + 3.5f * flick) - 16 * Lerp(roll, side, fan);
                var rotation = Quaternion.Euler(0, 0, angle);

                // Keep the inward sweep clear of the fairy beside the first menu item.
                var wrist = new Vector3(side * 7.5f + .3f * swing, -6.72f + .32f * lead + .15f * pulse - drop);
                // The gameplay sprite pivots in the palm, about 28 pixels above the wrist.
                var toPalm = rotation * Vector3.up * 1.12f;
                float scale = 1 + .25f * lift;
                palm.SetLocalPositionAndRotation(wrist + toPalm * scale + Vector3.up * (1.2f * lift), rotation);
                palm.localScale = Vector3.one * scale;
                shadow.transform.SetLocalPositionAndRotation(wrist + toPalm, rotation);
                shadow.color = new Color(0, 0, 0, Lerp(.4f, .2f, lift));
            }
        }
    }
}
