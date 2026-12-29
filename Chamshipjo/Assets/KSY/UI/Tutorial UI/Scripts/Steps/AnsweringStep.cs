using System.Collections;
using UnityEngine;
using Spot = KSY.Tutorial.TutorialChoices.Spot;

namespace KSY.Tutorial
{
    /// <summary>연필을 정답 원에 넣어 답을 정하는 단계의 바탕. 연필이 어디 있는지에 따라 안내 글을 바꾼다.</summary>
    public abstract class AnsweringStep : TutorialStep
    {
        protected const string ChooseAttack = "PencilChoose_Calm";

        [Header("연필이 있는 곳에 따라")]
        [SerializeField, TextArea] string inWrong = "앗, [틀린 답]으로 간다!\n연필을 쳐내자.";
        [SerializeField, TextArea] string inCorrect = "좋아! [3초]만 지키자.";
        [SerializeField, TextArea] string leftCorrect = "다시 넣자!\n원 가까이 밀면 걸려서 멈춰.";
        [SerializeField, TextArea] string wrongStopped = "휴, [틀린 답]이 될 뻔했어!\n다시 해 보자.";
        [Tooltip("연필이 스쳐 지나갈 때 글이 깜빡이지 않게, 이만큼 머문 뒤에 바꾼다.")]
        [SerializeField, Min(0f)] float settleTime = 0.2f;
        [Tooltip("정답 원에서 벗어났을 때 기다리는 시간. 바로 다시 들어오면 글을 바꾸지 않는다.")]
        [SerializeField, Min(0f)] float leaveTime = 0.7f;

        Spot shown, seen;
        float seenTime;
        IEnumerator lesson;

        /// <summary>답이 정해질 때까지 공격을 되풀이한다.</summary>
        protected IEnumerator UntilConfirmed(string attack, float speed)
        {
            BeginWatch();
            while (!Stage.Confirmed)
            {
                if (!Stage.Attacks.Playing) Stage.Attacks.Begin(attack, speed);
                yield return Watch();
            }
        }

        /// <summary>공격 없이, 놓아 둔 연필로 답이 정해질 때까지 기다린다.</summary>
        protected IEnumerator UntilConfirmed()
        {
            BeginWatch();
            while (!Stage.Confirmed) yield return Watch();
        }

        /// <summary>연필이 다른 곳으로 옮겨 가 자리를 잡았을 때.</summary>
        protected virtual void OnSpotChanged(Spot from, Spot to)
        {
            if (to == Spot.Wrong) Say(inWrong);
            else if (to == Spot.Correct) Say(inCorrect);
            else if (from == Spot.Correct) Say(leftCorrect);
        }

        /// <summary>답이 정해지기를 기다리다가 게임을 멈추고 설명해야 할 때 부른다.</summary>
        protected void Teach(IEnumerator explanation) => lesson = explanation;

        /// <summary>앞의 글을 읽는 중이라도 바로 알려 줘야 하는지.</summary>
        protected virtual bool Urgent(Spot spot) => false;

        /// <summary>답이 정해지기를 기다리는 동안 매 프레임.</summary>
        protected virtual void OnWatch() { }

        void BeginWatch()
        {
            shown = seen = Spot.Outside;
            seenTime = 0f;
            lesson = null;
            Stage.Choices.TakeWrongStopped();
            Stage.Choices.TakeCorrectStopped();
        }

        IEnumerator Watch()
        {
            Spot now = Stage.Choices.SpotAt(Stage.Pencil.Position);
            seenTime = now == seen ? seenTime + Time.deltaTime : 0f;
            seen = now;
            float patience = shown == Spot.Correct ? leaveTime : settleTime;
            if ((!View.Reading || Urgent(seen)) && seen != shown && seenTime >= patience)
            {
                Spot from = shown;
                shown = seen;
                OnSpotChanged(from, shown);
            }
            if (Stage.Choices.TakeWrongStopped()) SayRetry(wrongStopped);
            OnWatch();

            if (lesson == null)
            {
                yield return null;
                yield break;
            }
            IEnumerator explanation = lesson;
            lesson = null;
            yield return explanation;
        }
    }
}
