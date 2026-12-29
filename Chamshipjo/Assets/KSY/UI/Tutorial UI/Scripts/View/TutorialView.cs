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
        [SerializeField] TutorialSpotlight spotlight;
        [SerializeField] string fairyName = "요정";

        // 게임을 하느라 누르던 것 때문에 설명이 바로 넘어가지 않게, 글이 바뀐 뒤 이만큼은 받지 않는다.
        const float ClickGuard = 0.9f;
        const float SpaceGuard = 0.2f;

        public TutorialNight Night => night;
        public TutorialCaption Caption => caption;

        /// <summary>도장이 종이에 닿는 순간.</summary>
        public event Action Stamped;

        public event Action Skipped
        {
            add => skip.Skipped += value;
            remove => skip.Skipped -= value;
        }

        /// <summary>안내 글을 아직 읽는 중인지.</summary>
        public bool Reading => note.Reading;
        /// <summary>안내 글이 다 나오고 훑어볼 시간이 지났는지.</summary>
        public bool Glanced => note.Glanced;

        void Awake()
        {
            ending.Setup(sound);
            bubble.Popped += sound.Bubble;
        }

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
            spotlight.Clear();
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

        /// <summary>요정의 말을 차례로 들려준다. Space나 마우스를 눌러야 넘어간다.</summary>
        public IEnumerator Tell(string[] lines)
        {
            note.OpenStory(fairyName);
            yield return Explain(TutorialSpot.None, lines);
        }

        /// <summary>봐야 할 곳을 짚으며 차례로 설명한다. Space나 마우스를 눌러야 넘어간다.</summary>
        public IEnumerator Explain(TutorialSpot spot, params string[] lines)
        {
            while (!note.Ready) yield return null;
            if (!spot.Empty)
            {
                spotlight.Show(spot);
                sound.Circle();
            }
            foreach (string line in lines)
            {
                note.Explain(line);
                yield return WaitNext(() => note.Finished, note.FinishText);
                note.MarkRead();
            }
            spotlight.Hide();
        }

        // 저절로 넘어가지 않는다. 글이 나오는 중에 누르면 먼저 글을 다 보여 주고, 다 나온 뒤에 누르면 넘어간다.
        IEnumerator WaitNext(Func<bool> finished, Action finish)
        {
            for (float time = 0f; ; time += Time.unscaledDeltaTime)
            {
                yield return null;
                if (!NextPressed(time)) continue;
                if (finished()) break;
                finish();
            }
            sound.Press();
        }

        static bool NextPressed(float time) =>
            (time >= SpaceGuard && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) ||
            (time >= ClickGuard && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);

        /// <summary>게임을 하는 동안 한결이의 혼잣말을 말풍선으로 띄운다. 다 읽을 만큼 떠 있다가 저절로 들어간다.</summary>
        public void Murmur(string text) => bubble.Say(text);

        /// <summary>한결이의 말을 들려준다. Space나 마우스를 눌러야 넘어간다.</summary>
        public IEnumerator Listen(string text)
        {
            if (string.IsNullOrEmpty(text)) yield break;
            yield return WaitMurmur();
            bubble.Hold(text);
            yield return WaitNext(() => bubble.Finished, bubble.Finish);
            bubble.Release();
            yield return WaitMurmur();
        }

        /// <summary>게임 중에 띄운 혼잣말이 들어갈 때까지 기다린다.</summary>
        public IEnumerator WaitMurmur()
        {
            while (bubble.Busy) yield return null;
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

        /// <summary>안내 글을 바꾼다. 앞의 글을 읽을 시간이 지난 뒤에 바뀐다. [ ] 로 감싼 말은 빨갛게 나온다.</summary>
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
            spotlight.Clear();
            night.Set(TutorialLight.Day);
            ending.Show();
        }
    }
}
