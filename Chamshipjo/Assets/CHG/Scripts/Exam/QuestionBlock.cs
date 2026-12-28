using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Exam
{
    /// <summary>시험지 위의 문제 한 칸: 지문, 가로로 놓인 선택지, 채점 표시.</summary>
    public class QuestionBlock : MonoBehaviour
    {
        [SerializeField] TMP_Text passageText;
        [SerializeField] AnswerChoice[] choices;

        [Header("채점")]
        [SerializeField] PenStroke correctMark;
        [SerializeField] PenStroke wrongMark;
        [SerializeField, Min(0.01f)] float markDuration = 0.35f;

        PenStroke activeMark;
        float markTime;

        public IReadOnlyList<AnswerChoice> Choices => choices;

        void Update() => Tick(Time.deltaTime);

        public void Show(int number, QuestionData question)
        {
            gameObject.SetActive(true);
            passageText.text = $"{number}. {question.passage}";
            for (int i = 0; i < choices.Length; i++)
            {
                if (i < question.choices.Length) choices[i].Show(question.choices[i]);
                else choices[i].Hide();
            }

            activeMark = null;
            correctMark.Draw(0f);
            wrongMark.Draw(0f);
        }

        public void Hide() => gameObject.SetActive(false);

        /// <summary>정답이면 동그라미, 오답이면 빗금을 긋는다. 그은 표시는 시험지에 남는다.</summary>
        public void Grade(bool correct)
        {
            activeMark = correct ? correctMark : wrongMark;
            markTime = 0f;
        }

        public void ResetHolds()
        {
            foreach (AnswerChoice choice in choices) choice.ResetHold();
        }

        /// <summary>채점 표시를 한 프레임 그린다. 평소에는 Update가 부른다.</summary>
        public void Tick(float deltaTime)
        {
            if (activeMark == null) return;
            markTime += deltaTime;
            activeMark.Draw(markTime / markDuration);
            if (markTime >= markDuration) activeMark = null;
        }
    }
}
