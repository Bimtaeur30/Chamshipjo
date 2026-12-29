using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KSY.Tutorial
{
    /// <summary>튜토리얼 안내 화면. 단계는 이 창구로만 글과 그림을 바꾼다.</summary>
    public class TutorialView : PixelUIAnimatedScreen
    {
        [SerializeField] TutorialNote note;
        [SerializeField] TutorialProgress progress;
        [SerializeField] TutorialStamp stamp;
        [SerializeField] TutorialSkip skip;
        [SerializeField] TutorialEnding ending;
        [SerializeField] TutorialSound sound;

        [Header("이야기")]
        [SerializeField] TutorialNight night;
        [SerializeField] TutorialCaption caption;
        [SerializeField] TutorialBubble bubble;
        [SerializeField] TutorialSparkle sparkle;
        [SerializeField] string fairyName = "요정";
        [Tooltip("아무것도 누르지 않아도 다음 말로 넘어가기까지, 글이 다 나온 뒤의 시간.")]
        [SerializeField, Min(0.5f)] float readTime = 2.6f;

        public TutorialNight Night => night;
        public TutorialCaption Caption => caption;

        /// <summary>도장이 종이에 닿는 순간.</summary>
        public event Action Stamped;

        public event Action Skipped
        {
            add => skip.Skipped += value;
            remove => skip.Skipped -= value;
        }

        void Awake() => ending.Setup(sound);

        /// <summary>처음 모습으로 되돌린다.</summary>
        public void ResetScreen()
        {
            note.Hide();
            stamp.Hide();
            ending.Hide();
            skip.Show(true);
            skip.ResetHold();
            progress.gameObject.SetActive(true);
            progress.Set(0);
            caption.Hide();
            bubble.Hide();
            sparkle.Clear();
        }

        void Update()
        {
            float delta = Timeline.Delta;
            note.Tick(delta);
            progress.Tick(delta);
            stamp.Tick(delta);
            ending.Tick(delta);
            skip.Tick(Time.unscaledDeltaTime);
        }

        /// <summary>새 단계의 종이를 내린다.</summary>
        /// <param name="step">0부터 센 단계. 종이에는 1부터 적힌다.</param>
        public void Open(int step, string title, int goalCount)
        {
            progress.Set(step);
            note.Open(step, title, goalCount);
        }

        /// <summary>요정의 말을 차례로 들려준다. Space나 마우스로 넘길 수 있다.</summary>
        public IEnumerator Tell(string[] lines)
        {
            note.OpenStory(fairyName);
            foreach (string line in lines)
            {
                note.Say(line);
                note.ShowKeys(TutorialKey.Next);
                yield return null;
                yield return WaitRead();
            }
        }

        IEnumerator WaitRead()
        {
            for (float time = 0f; time < readTime; time += note.Finished ? Time.unscaledDeltaTime : 0f)
            {
                // 글이 나오는 중에 누르면 먼저 글을 다 보여 주고, 다 나온 뒤에 누르면 넘어간다.
                if (NextPressed)
                {
                    if (note.Finished)
                    {
                        sound.Press();
                        yield break;
                    }
                    note.FinishText();
                }
                yield return null;
            }
        }

        static bool NextPressed =>
            (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) ||
            (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);

        /// <summary>한결이의 혼잣말을 말풍선으로 띄운다.</summary>
        public void Murmur(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            bubble.Say(text);
            sound.Bubble();
        }

        /// <summary>스탠드 스위치 소리.</summary>
        public void ClickLamp() => sound.Lamp();

        /// <summary>요정이 별가루를 흘리며 난다. Twinkle을 부를 때까지 따라다닌다.</summary>
        public void Trail(Transform body)
        {
            sparkle.Follow(body);
            sound.Fly();
        }

        /// <summary>게임 안의 한자리에서 별가루가 터진다.</summary>
        public void Twinkle(Vector2 position)
        {
            sparkle.Stop();
            sparkle.Burst(position);
        }

        public void ShowNote(bool show) => note.Show(show);

        /// <summary>안내 글을 바꾼다. [ ] 로 감싼 말은 빨갛게 나온다.</summary>
        public void Say(string text) => note.Say(text);

        /// <summary>다시 해 보라는 글.</summary>
        public void SayRetry(string text) => note.SayRetry(text);

        public void ShowKeys(TutorialKey key) => note.ShowKeys(key);

        public void RaiseGoal(int current, int goalCount) => note.RaiseGoal(current, goalCount);

        /// <summary>통과 도장을 찍고, 도장이 사라질 때까지 기다린다.</summary>
        public IEnumerator Pass(int step)
        {
            sound.StampFly();
            yield return stamp.Play(step + 1, Timeline, () =>
            {
                sound.Stamp();
                note.Jolt();
                Stamped?.Invoke();
            }, () =>
            {
                sound.Reveal();
                note.Cheer();
                progress.Complete(step);
            });
        }

        public void ShowEnding()
        {
            note.Show(false);
            stamp.Hide();
            skip.Show(false);
            progress.gameObject.SetActive(false);
            caption.Hide();
            bubble.Hide();
            sparkle.Clear();
            night.Set(TutorialLight.Day);
            ending.Show();
        }
    }
}
