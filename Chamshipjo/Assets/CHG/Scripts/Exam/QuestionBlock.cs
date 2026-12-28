using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

namespace Exam
{
    /// <summary>시험지 위의 문제 한 칸: 지문, 선택지, 채점 표시.</summary>
    public class QuestionBlock : MonoBehaviour
    {
        [SerializeField] TMP_Text passageText;
        [SerializeField] AnswerChoice[] choices;
        [SerializeField] GradeEffect gradeEffect;
        [SerializeField] QuestionLayout layout;

        public IReadOnlyList<AnswerChoice> Choices => choices;
        public TMP_Text Passage => passageText;

        public void Show(int number, QuestionData question, ChoiceLayout choiceLayout = ChoiceLayout.Row)
        {
            gameObject.SetActive(true);
            passageText.text = $"Q{number}. {KeepWordsWhole(question.passage)}";
            for (int i = 0; i < choices.Length; i++)
            {
                if (i < question.choices.Length) choices[i].Show(question.choices[i]);
                else choices[i].Hide();
            }

            layout.Apply(choiceLayout, question.choices.Length);
            gradeEffect.Clear();
        }

        // 한글은 단어 중간에서도 줄이 바뀌므로 띄어쓰기에서만 바뀌게 묶는다.
        static string KeepWordsWhole(string text) => Regex.Replace(text, @"(<[^>]*>|\S)+", "<nobr>$0</nobr>");

        public void Hide() => gameObject.SetActive(false);

        /// <summary>정답이면 동그라미, 오답이면 빗금을 긋는다. 그은 표시는 시험지에 남는다.</summary>
        public void Grade(bool correct) => gradeEffect.Play(correct);

        /// <summary>동그라미·빗금의 진하기를 바꾼다 (0~1).</summary>
        public void FadeGrade(float alpha) => gradeEffect.FadeMark(alpha);

        public void ResetHolds()
        {
            foreach (AnswerChoice choice in choices) choice.ResetHold();
        }

        /// <summary>고른 답을 칠한다. 다른 원에 남아 있던 게이지는 지운다.</summary>
        public void Mark(int choiceIndex)
        {
            ResetHolds();
            choices[choiceIndex].Mark();
        }
    }
}
