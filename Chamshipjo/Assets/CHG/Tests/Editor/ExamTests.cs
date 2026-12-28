using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Exam.Tests
{
    public class ExamTests
    {
        const string PrefabPath = "Assets/CHG/Prefabs/ExamSheet.prefab";
        const float Step = 0.1f;
        static readonly Vector3 Outside = new(100f, 100f, 0f);

        readonly List<Object> created = new();
        ExamSheet sheet;
        Transform tip;

        [SetUp]
        public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            sheet = Object.Instantiate(prefab).GetComponent<ExamSheet>();
            tip = new GameObject("Tip").transform;
            tip.position = Outside;
            sheet.PencilTip = tip;
            created.Add(sheet.gameObject);
            created.Add(tip.gameObject);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in created) Object.DestroyImmediate(o);
            created.Clear();
        }

        QuestionData Question(int correct = 1, int student = 2, int count = 5)
        {
            var q = ScriptableObject.CreateInstance<QuestionData>();
            q.passage = "문제";
            q.choices = new string[count];
            for (int i = 0; i < count; i++) q.choices[i] = $"보기{i + 1}";
            q.correctNumber = correct;
            q.studentNumber = student;
            created.Add(q);
            return q;
        }

        void Run(float seconds)
        {
            int steps = Mathf.RoundToInt(seconds / Step);
            for (int i = 0; i < steps; i++) sheet.Tick(Step);
        }

        // 전체 보기와 첫 확대가 끝나 1번 문제를 풀 수 있는 상태까지 진행한다.
        void Begin(IEnumerable<QuestionData> exam)
        {
            sheet.StartExam(exam);
            Run(2.2f);
        }

        void Answer(bool correctly)
        {
            sheet.BeginAnswerPhase();
            tip.position = correctly ? sheet.CorrectPosition : sheet.StudentTargetPosition;
            Run(3.1f);
            tip.position = Outside;
            Run(2.2f); // 채점 표시 + 화면 이동
        }

        [Test]
        public void Timer_DrainsGraduallyAndDoesNotConfirmOutside()
        {
            var timer = new HoldTimer();
            Assert.IsFalse(timer.Tick(true, 2f, 3f, 1f));
            Assert.IsFalse(timer.Tick(false, 0.5f, 3f, 1f));
            Assert.AreEqual(1.5f, timer.Elapsed, 1e-4f);
            Assert.IsFalse(timer.Tick(false, 10f, 3f, 1f));
            Assert.AreEqual(0f, timer.Elapsed);
            Assert.IsTrue(timer.Tick(true, 3f, 3f, 1f));
        }

        [TestCase(3, 1, 67)]
        [TestCase(3, 3, 0)]
        [TestCase(5, 0, 100)]
        public void Score_DeductsPerWrongAnswer(int total, int wrong, int expected)
        {
            var score = new ExamScore(total);
            for (int i = 0; i < total; i++) score.Add(new AnswerResult(i, i < wrong ? 1 : 0, 0));
            Assert.AreEqual(expected, score.Score);
        }

        [TestCase(1, 2, 5, true)]
        [TestCase(2, 2, 5, false)]
        [TestCase(6, 1, 5, false)]
        [TestCase(1, 0, 5, false)]
        [TestCase(1, 2, 1, false)]
        [TestCase(1, 2, 6, false)]
        public void Question_Validation(int correct, int student, int count, bool valid) =>
            Assert.AreEqual(valid, Question(correct, student, count).IsValid(out _));

        [Test]
        public void Confirms_OnlyAfterThreeSeconds_AndOnlyOnce()
        {
            var results = new List<AnswerResult>();
            sheet.AnswerConfirmed += results.Add;
            Begin(new[] { Question(), Question() });
            sheet.BeginAnswerPhase();
            tip.position = sheet.CorrectPosition;

            Run(2.9f);
            Assert.IsEmpty(results);
            Run(0.2f);
            Assert.AreEqual(1, results.Count);
            Assert.IsTrue(results[0].IsCorrect);

            Run(10f);
            Assert.AreEqual(1, results.Count, "페이즈가 끝났으면 다시 확정되면 안 된다");
            Assert.AreEqual(1, sheet.QuestionIndex);
        }

        [Test]
        public void LeavingCircle_DelaysConfirmInsteadOfResetting()
        {
            int confirmed = 0;
            sheet.AnswerConfirmed += _ => confirmed++;
            Begin(new[] { Question() });
            sheet.BeginAnswerPhase();

            tip.position = sheet.CorrectPosition;
            Run(2f);
            tip.position = Outside;
            Run(1f);
            tip.position = sheet.CorrectPosition;
            Run(1.8f);
            Assert.AreEqual(0, confirmed);
            Run(0.4f);
            Assert.AreEqual(1, confirmed);
        }

        [Test]
        public void IgnoresTip_OutsideAnswerPhase()
        {
            int confirmed = 0;
            sheet.AnswerConfirmed += _ => confirmed++;
            Begin(new[] { Question() });
            tip.position = sheet.CorrectPosition;
            Run(5f);
            Assert.AreEqual(0, confirmed);

            sheet.BeginAnswerPhase();
            Run(2f);
            sheet.EndAnswerPhase();
            sheet.BeginAnswerPhase();
            Run(2f);
            Assert.AreEqual(0, confirmed, "중단하면 유지 시간이 초기화되어야 한다");
        }

        [Test]
        public void WrongAnswer_DeductsAndContinuesToTheEnd()
        {
            int finalScore = -1;
            sheet.ExamFinished += s => finalScore = s;
            Begin(new[] { Question(), Question(3, 1), Question(2, 4, 4), Question() });

            Answer(true);
            Answer(false);
            Assert.AreEqual(75, sheet.Score.Score);
            Assert.AreEqual(2, sheet.QuestionIndex);
            Answer(true);
            Assert.AreEqual(-1, finalScore);
            Answer(true);

            Assert.AreEqual(75, finalScore);
            Assert.IsFalse(sheet.IsRunning);
            Assert.AreEqual(4, sheet.Score.Results.Count);
        }

        [Test]
        public void BeginAnswerPhase_FromConfirmEvent_AppliesToNextQuestion()
        {
            var results = new List<AnswerResult>();
            sheet.AnswerConfirmed += r => { results.Add(r); sheet.BeginAnswerPhase(); };
            Begin(new[] { Question(), Question() });
            sheet.BeginAnswerPhase();
            tip.position = sheet.CorrectPosition;
            Run(3.1f + 2.1f);
            tip.position = sheet.CorrectPosition;
            Run(3.1f);
            Assert.AreEqual(2, results.Count);
            Assert.AreEqual(1, results[1].QuestionIndex);
        }

        [Test]
        public void Prefab_HasPlayableQuestions()
        {
            // 비었거나 잘못된 문제가 있으면 StartExam이 에러 로그를 남겨 테스트가 실패한다.
            sheet.StartExam();
            Assert.IsTrue(sheet.IsRunning);
        }

        QuestionBlock[] Blocks => sheet.GetComponentsInChildren<QuestionBlock>(true);

        static bool MarkVisible(QuestionBlock block, string name) => block.transform.Find(name).GetComponent<LineRenderer>().enabled;

        ExamEffects Effects()
        {
            // 에디트 모드에서는 OnEnable이 불리지 않으므로 직접 연결한다.
            var effects = sheet.GetComponent<ExamEffects>();
            effects.Subscribe();
            return effects;
        }

        [Test]
        public void ShowsOnlyAsManyBlocksAndChoicesAsNeeded()
        {
            Begin(new[] { Question(count: 3), Question() });
            Assert.AreEqual(2, sheet.GetComponentsInChildren<QuestionBlock>().Length);
            Assert.AreEqual(3, Blocks[0].GetComponentsInChildren<AnswerChoice>().Length);
        }

        [Test]
        public void Layout_QuestionsGoDown_ChoicesGoAcross_WithoutOverlap()
        {
            Begin(new[] { Question(), Question(), Question() });
            var all = new List<AnswerChoice>();
            for (int b = 0; b < 3; b++)
            {
                IReadOnlyList<AnswerChoice> choices = Blocks[b].Choices;
                if (b > 0) Assert.Less(choices[0].Center.y, Blocks[b - 1].Choices[0].Center.y);
                Assert.AreEqual(QuestionData.MaxChoices, choices.Count);
                for (int i = 1; i < choices.Count; i++)
                {
                    Assert.AreEqual(choices[0].Center.y, choices[i].Center.y, 1e-4f);
                    Assert.Greater(choices[i].Center.x, choices[i - 1].Center.x);
                }
                all.AddRange(choices);
            }

            foreach (var a in all)
                foreach (var b in all)
                    if (a != b) Assert.IsFalse(a.Contains((a.Center + b.Center) / 2f));
        }

        [Test]
        public void EveryQuestion_IsZoomedToTheSameScreenPosition()
        {
            Begin(new[] { Question(), Question(), Question() });
            for (int i = 0; i < 3; i++)
            {
                Assert.IsTrue(sheet.IsQuestionReady);
                Assert.AreEqual(i, sheet.QuestionIndex);
                Assert.AreEqual(0f, sheet.CurrentBlock.transform.position.magnitude, 1e-3f);
                Assert.AreEqual(1f, sheet.CurrentBlock.transform.lossyScale.x, 1e-3f);
                Answer(true);
            }
        }

        [Test]
        public void StartsAndEndsWithWholeSheetVisible()
        {
            void AssertWholeSheetVisible()
            {
                Bounds paper = sheet.transform.Find("Page/Paper").GetComponent<SpriteRenderer>().bounds;
                Assert.LessOrEqual(paper.max.y, 5f);
                Assert.GreaterOrEqual(paper.min.y, -5f);
            }

            // 문제가 늘어도 한 장에 다 들어가야 한다.
            var exam = new List<QuestionData>();
            for (int i = 0; i < 8; i++) exam.Add(Question());
            sheet.StartExam(exam);
            AssertWholeSheetVisible();
            Assert.AreEqual(8, sheet.GetComponentsInChildren<QuestionBlock>().Length);
            Run(2.2f);
            for (int i = 0; i < 8; i++) Answer(true);
            Assert.IsFalse(sheet.IsRunning);
            AssertWholeSheetVisible();
        }

        [Test]
        public void DoesNotJudgeWhileSheetIsMoving()
        {
            int confirmed = 0;
            sheet.AnswerConfirmed += _ => confirmed++;
            sheet.StartExam(new[] { Question() });
            sheet.BeginAnswerPhase();
            for (int i = 0; i < 17; i++)
            {
                tip.position = sheet.CorrectPosition;
                sheet.Tick(Step);
            }
            Assert.IsFalse(sheet.IsQuestionReady);
            Assert.AreEqual(0f, sheet.CurrentBlock.Choices[0].HeldTime);

            Run(0.3f);
            tip.position = sheet.CorrectPosition;
            Run(3.1f);
            Assert.AreEqual(1, confirmed, "이동 중에 시작한 답안 페이즈가 도착 후 이어져야 한다");
        }

        [Test]
        public void SolvedQuestionKeepsMarks()
        {
            Effects();
            Begin(new[] { Question(), Question(), Question() });
            Answer(true);
            Blocks[0].Tick(1f);
            Answer(false);
            Blocks[1].Tick(1f);

            Assert.IsTrue(MarkVisible(Blocks[0], "CorrectMark"));
            Assert.IsFalse(MarkVisible(Blocks[0], "WrongMark"));
            Assert.IsTrue(MarkVisible(Blocks[1], "WrongMark"));
            Assert.IsFalse(MarkVisible(Blocks[2], "CorrectMark"));
            Assert.AreEqual(3f, Blocks[0].Choices[0].HeldTime, 1e-3f, "칠한 답이 남아 있어야 한다");
        }

        [Test]
        public void Restart_ClearsPreviousMarksAndExtraQuestions()
        {
            Effects();
            Begin(new[] { Question(), Question(), Question() });
            Answer(true);
            Blocks[0].Tick(1f);
            Begin(new[] { Question(), Question() });
            Assert.IsFalse(MarkVisible(Blocks[0], "CorrectMark"));
            Assert.AreEqual(0f, Blocks[0].Choices[0].HeldTime);
            Assert.AreEqual(2, sheet.GetComponentsInChildren<QuestionBlock>().Length);
        }

        [Test]
        public void ScoreShownAtEnd_AndClearedOnRestart()
        {
            ExamEffects effects = Effects();
            Transform score = sheet.transform.Find("Page/Score");
            var underline = sheet.transform.Find("Page/ScoreUnderline2").GetComponent<LineRenderer>();
            var exam = new[] { Question(), Question() };
            Begin(exam);
            Answer(true);
            Assert.IsFalse(score.gameObject.activeSelf);
            Answer(false);
            effects.Tick(1f);
            Assert.IsTrue(score.gameObject.activeSelf);
            Assert.AreEqual("50", score.GetComponent<TMPro.TMP_Text>().text);
            Assert.IsTrue(underline.enabled);

            Begin(exam);
            Assert.IsFalse(score.gameObject.activeSelf);
            Assert.IsFalse(underline.enabled);
        }

        [Test]
        public void InvalidQuestions_AreSkipped()
        {
            LogAssert.Expect(LogType.Error, new Regex("건너뜁니다"));
            Begin(new[] { Question(2, 2), Question() });
            Assert.AreEqual(1, sheet.QuestionCount);
        }
    }
}
