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

        // 다시 해 보라는 글은 적어도 이만큼 보여 준다.
        const float RetryReadTime = 1.6f;

        float quietTime, readUntil;
        bool running, helped;

        protected int Done { get; private set; }

        public string Title => title;
        public int Goal => goal;

        /// <summary>종이가 바뀌기 전에 시험지를 준비한다.</summary>
        public virtual IEnumerator Prepare() { yield break; }

        /// <summary>목표를 이룰 때까지 이어진다.</summary>
        public IEnumerator Play()
        {
            Done = 0;
            quietTime = readUntil = 0f;
            helped = false;
            Stage.Controls.TakeHurt();
            Stage.Controls.Allow(abilities);
            running = true;
            Murmur(firstMurmur);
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

        /// <summary>방금 띄운 글을 아직 읽는 중인지. 급하지 않은 글은 이때 띄우지 않는다.</summary>
        protected bool Reading => Time.time < readUntil;

        /// <param name="readTime">적어도 이만큼은 다른 안내에 밀리지 않게 한다.</param>
        protected void Say(string text, float readTime = 0f)
        {
            Spoken(readTime);
            View.Say(text);
        }

        protected void SayRetry(string text)
        {
            Spoken(RetryReadTime);
            View.SayRetry(text);
        }

        void Spoken(float readTime)
        {
            quietTime = 0f;
            helped = false;
            readUntil = Time.time + readTime;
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

            quietTime += Time.deltaTime;
            if (helped || string.IsNullOrEmpty(help) || quietTime < helpDelay) return;
            helped = true;
            View.Say(help);
            PointHelp();
        }
    }
}
