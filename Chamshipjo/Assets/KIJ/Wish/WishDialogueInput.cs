using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;

namespace KIJ.Wish
{
    public partial class WishStage
    {
        struct Reading
        {
            public bool Revealed, Waiting, Released;
            public float HeldSeconds, ExitTime, SeekTime;
            public Vector3 FromView;
        }

        Reading reading;
        float idleSeconds;

        void ResetPlayback(PlayableDirector director)
        {
            reading = default;
            idleSeconds = 0;
        }

        void Update()
        {
#if UNITY_EDITOR
            if (!Application.IsPlaying(gameObject))
            {
                RefreshEditorTransforms();
                return;
            }
#endif
            // 일시정지 화면을 누른 것으로 대사가 넘어가지 않게 한다.
            if (Time.timeScale == 0f) return;
            if (!clockSource || !clockSource.isActiveAndEnabled ||
                !dialoguePanel || !dialoguePanel.isActiveAndEnabled ||
                string.IsNullOrWhiteSpace(currentLine) || reading.Released)
                return;
            if (!reading.Waiting && clockSource.state != PlayState.Playing) return;

            // Let the first star reach the fairy before accepting dialogue input.
            if (currentPose == Beat.Magic && currentTime < currentShot.speechDelay) return;

            var keyboard = Keyboard.current;
            if (keyboard?.spaceKey.wasPressedThisFrame == true ||
                keyboard?.enterKey.wasPressedThisFrame == true ||
                keyboard?.numpadEnterKey.wasPressedThisFrame == true ||
                Mouse.current?.leftButton.wasPressedThisFrame == true)
            {
                if (dialoguePanel.LineComplete)
                {
                    dialoguePanel.PlayNext();
                    AdvanceDialogue();
                    return;
                }
                // Reveal only the text. Keep the current pose, audio and camera time.
                reading.Revealed = true;
                RefreshPose();
            }

            if (!reading.Waiting && currentTime + Time.deltaTime >= ReadingStop())
            {
                reading.Waiting = true;
                clockSource.Pause();
            }
            if (reading.Waiting)
            {
                // The arrow, breathing, floating dust and any remaining letters still animate.
                reading.HeldSeconds += Time.deltaTime;
                idleSeconds += Time.deltaTime;
                RefreshPose();
            }
        }

        float ReadingStop()
        {
            // Hold before the lens starts its blend and before the text fades out.
            // The last living-room line waits before the walk and its footstep track.
            if (currentPose == Beat.Leave) return Mathf.Min(.38f,currentDuration*.7f);
            return Mathf.Max(0,currentDuration - (currentPose == Beat.Pray ? .35f : .20f));
        }

        void AdvanceDialogue()
        {
            bool resume = reading.Waiting;
            reading.Revealed = true;
            reading.Released = true;
            reading.Waiting = false;
            reading.ExitTime = currentTime;

            // Skip the rest of the reading interval, retaining the outgoing press and
            // incoming bounce. Leave plays the entire walk and the silent room change.
            float skip = ReadingStop() - currentTime;
            if (currentPose != Beat.Leave && skip > .001f)
            {
                if (lens) reading.FromView = lens.Projection;
                reading.SeekTime = currentTime + skip;
                // Preserve wing phase and the drifting stars across a fast advance.
                if (WishClip.InSky(currentPose)) idleSeconds -= skip;
                clockSource.time += skip;
                clockSource.Evaluate();
            }
            if (resume) clockSource.Resume();
        }
    }
}
