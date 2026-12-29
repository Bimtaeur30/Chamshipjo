using System;
using System.Collections;
using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>
    /// 튜토리얼의 단계 하나. 안내 글은 요정의 혼잣말이고, 말풍선은 한결이의 혼잣말이다.
    /// 새 단계는 이것을 상속해 Run만 만들고 TutorialDirector의 Steps 목록에 넣는다.
    /// 안내 글은 모두 인스펙터에서 바꿀 수 있다.
    /// </summary>
    public abstract class TutorialStep : TutorialPart
    {
        [SerializeField] string title;
        [Tooltip("한동안 목표가 오르지 않으면 보여 주는 글. 비우면 도와주지 않는다.")]
        [SerializeField, TextArea] string help;
        [SerializeField, Min(0f)] float helpDelay = 8f;
        [Tooltip("몇 번 해내야 하는지. 0이면 목표 수를 숨긴다.")]
        [SerializeField, Min(0)] int goal = 1;
        [Tooltip("이 단계에서 여는 조작. 이동과 대시는 언제나 된다.")]
        [SerializeField] TutorialAbility abilities;

        [Header("한결이의 혼잣말")]
        [Tooltip("단계가 시작할 때. 비우면 말하지 않는다.")]
        [SerializeField] string firstMurmur;
        [Tooltip("단계가 끝날 때. 비우면 말하지 않는다.")]
        [SerializeField] string lastMurmur;

        float quietTime;
        bool running, helped, listening;

        protected int Done { get; private set; }

        public string Title => title;
        public int Goal => goal;

        /// <summary>종이가 바뀌기 전에 시험지를 준비한다.</summary>
        public virtual IEnumerator Prepare() { yield break; }

        /// <summary>목표를 이룰 때까지 이어진다.</summary>
        public IEnumerator Play()
        {
            Done = 0;
            listening = false;
            Stage.Controls.TakeHurt();
            Stage.Controls.Allow(abilities);
            // 한결이가 다 말한 뒤에 요정이 설명한다. 둘이 한꺼번에 말하면 읽을 수 없다.
            yield return Listen(firstMurmur);
            running = true;
            yield return Run();
            Murmur(lastMurmur);
            Stop();
            Stage.CleanUp();
        }

        public override void Stop() => running = false;

        protected abstract IEnumerator Run();

        /// <summary>하는 동안 매 프레임.</summary>
        protected virtual void Tick() { }

        /// <summary>도움말이 나올 때 화살표로 가리킬 것이 있으면 여기서 가리킨다.</summary>
        protected virtual void PointHelp() { }

        /// <summary>게임을 이어 가면서 띄우는 짧은 글. 앞의 글을 읽을 시간이 지난 뒤에 바뀐다.</summary>
        protected void Say(string text)
        {
            Touch();
            View.Say(text);
        }

        protected void SayRetry(string text)
        {
            Touch();
            View.SayRetry(text);
        }

        /// <summary>게임을 멈추고, 봐야 할 곳을 노란 동그라미로 짚으며 설명한다. 눌러야 넘어간다.</summary>
        /// <param name="spot">게임이 멈춘 순간에 짚을 곳. 움직이는 것을 짚을 수 있게 그때 물어본다.</param>
        protected IEnumerator Explain(Func<TutorialSpot> spot, params string[] lines)
        {
            yield return Read();
            yield return ExplainNow(spot, lines);
        }

        /// <summary>앞의 글을 읽을 시간을 기다리지 않고 바로 설명한다. 때를 놓치면 안 될 때만 쓴다.</summary>
        protected IEnumerator ExplainNow(Func<TutorialSpot> spot, params string[] lines)
        {
            yield return Stage.Pause();
            yield return View.Explain(spot(), lines);
            Stage.Resume();
            Touch();
        }

        /// <summary>한결이의 말을 듣는다. 눌러야 넘어가고, 그동안 도움말은 나오지 않는다.</summary>
        protected IEnumerator Listen(string text)
        {
            listening = true;
            yield return View.Listen(text);
            listening = false;
            Touch();
        }

        /// <summary>지금 떠 있는 글을 읽을 시간을 준다.</summary>
        protected IEnumerator Read()
        {
            while (View.Reading) yield return null;
        }

        // 방금 무언가를 알려 주었으니 도움말은 처음부터 다시 기다린다.
        void Touch()
        {
            quietTime = 0f;
            helped = false;
        }

        /// <summary>목표를 하나 이뤘다.</summary>
        protected void Advance()
        {
            Done++;
            quietTime = 0f;
            View.RaiseGoal(Mathf.Min(Done, goal), goal);
        }

        void Update()
        {
            if (!running) return;
            Tick();
            if (listening) return;

            quietTime += Time.deltaTime;
            if (helped || string.IsNullOrEmpty(help) || quietTime < helpDelay) return;
            helped = true;
            View.Say(help);
            PointHelp();
        }
    }
}
