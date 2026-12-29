using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace KSY.Tutorial
{
    /// <summary>튜토리얼 안내 화면. 단계는 이 창구로만 글과 그림을 바꾼다.</summary>
    public class TutorialView : PixelUIAnimatedScreen
    {
        [SerializeField] TutorialQuest quest;
        [SerializeField] TutorialHints hints;
        [SerializeField] TutorialThumbUp thumb;
        [SerializeField] TutorialSkip skip;
        [SerializeField] TutorialHelp help;
        [SerializeField] TutorialEnding ending;
        [SerializeField] TutorialSound sound;

        [Header("이야기")]
        [SerializeField] TutorialNight night;
        [SerializeField] TutorialCaption caption;
        [SerializeField] TutorialCurtain curtain;
        [SerializeField] TutorialDialogue dialogue;
        [SerializeField] TutorialBubble bubble;
        [SerializeField] TutorialSparkle sparkle;
        [SerializeField] TutorialSpotlight spotlight;

        // 게임을 하느라 누르던 것 때문에 첫 말이 바로 넘어가지 않게, 이만큼은 받지 않는다.
        const float FirstGuard = 0.6f;
        const float NextGuard = 0.12f;

        protected override float Speed => base.Speed * TutorialClock.Speed;

        public TutorialNight Night => night;
        public TutorialCaption Caption => caption;

        public event Action Skipped
        {
            add => skip.Skipped += value;
            remove => skip.Skipped -= value;
        }

        /// <summary>요정이나 태준이가 게임 중에 한 말을 아직 읽는 중인지.</summary>
        public bool Reading => hints.Reading || bubble.Busy;

        void Awake()
        {
            ending.Setup();
            bubble.Popped += sound.Bubble;
            dialogue.Opened += sound.Talk;
            dialogue.Stamped += sound.Stamp;
            skip.Started += sound.Hold;
            skip.Skipped += help.Leave;
        }

        /// <param name="fairy">대화 상자가 가리지 말아야 할 요정.</param>
        public void Setup(Transform fairy) => dialogue.Setup(fairy);

        /// <summary>처음 모습으로 되돌린다.</summary>
        public void ResetScreen()
        {
            quest.Hide();
            hints.Drop();
            thumb.Hide();
            ending.Hide();
            skip.Restart();
            help.Show();
            caption.Hide();
            curtain.Hide();
            dialogue.Hide();
            bubble.Hide();
            sparkle.Clear();
            spotlight.Clear();
        }

        void Update()
        {
            if (TutorialClock.Stopped) return;
            float delta = Timeline.Delta;
            quest.Tick(delta);
            hints.Tick(delta);
            thumb.Tick(delta);
            skip.Tick(Time.unscaledDeltaTime);
            help.Tick(delta, skip.Held, skip.Progress);
        }

        /// <summary>새 단계의 할 일을 띄운다.</summary>
        /// <param name="tasks">하나면 goalCount만큼 되풀이하고, 여러 개면 차례로 한다.</param>
        public void Open(string title, string[] tasks, int goalCount)
        {
            quest.Open(title, tasks, goalCount);
        }

        /// <summary>요정의 말을 대화 상자로 차례로 들려준다. 클릭하거나 아무 키나 눌러야 넘어간다.</summary>
        public IEnumerator Tell(params string[] lines) => Explain(TutorialSpot.None, lines);

        /// <summary>봐야 할 곳을 짚으며 요정이 차례로 설명한다. 클릭하거나 아무 키나 눌러야 넘어간다.</summary>
        public IEnumerator Explain(TutorialSpot spot, params string[] lines)
        {
            hints.Drop();
            yield return WaitMurmur();
            if (!spot.Empty)
            {
                spotlight.Show(spot);
                sound.Circle();
            }
            for (int i = 0; i < lines.Length; i++)
            {
                dialogue.Ask(lines[i], spot);
                yield return WaitPress(i == 0 ? FirstGuard : NextGuard, () => dialogue.Finished, dialogue.Finish);
            }
            spotlight.Hide();
            dialogue.Close();
            while (dialogue.Busy) yield return null;
        }

        /// <summary>태준이의 말을 말풍선으로 들려준다. 클릭하거나 아무 키나 눌러야 넘어간다.</summary>
        public IEnumerator Listen(string text)
        {
            if (string.IsNullOrEmpty(text)) yield break;
            hints.Drop();
            dialogue.Close();
            while (bubble.Busy || dialogue.Busy) yield return null;
            bubble.Hold(text);
            yield return WaitPress(FirstGuard, () => bubble.Finished, bubble.Finish);
            bubble.Release();
            yield return WaitMurmur();
        }

        // 저절로 넘어가지 않는다. 글이 나오는 중에 누르면 먼저 글을 다 보여 주고, 다 나온 뒤에 누르면 넘어간다.
        IEnumerator WaitPress(float guard, Func<bool> finished, Action finish)
        {
            for (float time = 0f; ; time += TutorialClock.Delta)
            {
                yield return null;
                if (time < guard || !Pressed()) continue;
                if (finished()) break;
                finish();
            }
            sound.Press();
        }

        // 마우스 왼쪽 버튼이나 아무 키. 누르고 있던 키는 세지 않고, 건너뛰는 키와 일시정지를 여는 ESC는 뺀다.
        static bool Pressed()
        {
            if (TutorialClock.Stopped) return false;
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) return true;
            if (Keyboard.current == null) return false;
            foreach (KeyControl key in Keyboard.current.allKeys)
            {
                // 진짜 키가 아닌 것(한글 입력 상태)도 이 목록에 들어 있다.
                if (key.synthetic || key.keyCode == Key.Escape || TutorialSkip.Uses(key)) continue;
                if (key.wasPressedThisFrame) return true;
            }
            return false;
        }

        /// <summary>게임 중에 띄운 혼잣말이 들어갈 때까지 기다린다.</summary>
        public IEnumerator WaitMurmur()
        {
            while (bubble.Busy) yield return null;
        }

        /// <summary>게임을 하는 동안 태준이의 혼잣말을 말풍선으로 띄운다. 다 읽을 만큼 떠 있다가 저절로 들어간다.</summary>
        public void Murmur(string text) => bubble.Say(text);

        /// <summary>어두운 막으로 화면을 덮고, 그 위에 장면을 설명하는 글을 띄운다.</summary>
        public void CloseCurtain(string text)
        {
            curtain.Close();
            if (text.Length > 0) caption.Show(text);
        }

        /// <summary>막이 글과 함께 위로 걷힌다.</summary>
        public IEnumerator LiftCurtain()
        {
            sound.Rise();
            yield return curtain.Lift();
            caption.Hide();
            curtain.Hide();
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

        /// <summary>게임을 이어 가면서 요정이 짧게 말한다. 앞의 말을 읽을 시간이 지난 뒤에 바뀐다.</summary>
        /// <param name="spot">대화 상자가 가리지 말아야 할 곳.</param>
        public void Say(string text, TutorialSpot spot) => hints.Say(text, spot, false);

        /// <summary>요정이 게임 중에 하던 말을 그만둔다.</summary>
        public void Hush()
        {
            hints.Drop();
            dialogue.Close();
        }

        /// <summary>다시 해 보라는 말.</summary>
        public void SayRetry(string text) => hints.Say(text, TutorialSpot.None, true);

        public void ShowKeys(TutorialKey key) => quest.ShowKeys(key);

        /// <summary>모든 단계가 끝나 할 일이 화면 위로 사라진다.</summary>
        public void CloseQuest() => quest.Leave();

        /// <summary>할 일을 하나 해냈다.</summary>
        /// <param name="current">지금까지 해낸 수.</param>
        public void RaiseGoal(int current) => quest.Raise(current);

        /// <summary>해냈다고 따봉을 보여 주고, 사라질 때까지 기다린다.</summary>
        public IEnumerator Pass() => thumb.Play(Timeline, sound.Reveal);

        public void ShowEnding()
        {
            quest.Hide();
            hints.Drop();
            thumb.Hide();
            skip.Stop();
            help.Leave();
            caption.Hide();
            curtain.Hide();
            dialogue.Hide();
            bubble.Hide();
            sparkle.Clear();
            spotlight.Clear();
            night.Set(TutorialLight.Day);
            ending.Show();
        }
    }
}
