using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Unity.Cinemachine;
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
        Camera eye;
        CinemachineBrain brain;
        static int frame;

        [SetUp]
        public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            sheet = Object.Instantiate(prefab).GetComponent<ExamSheet>();
            tip = new GameObject("Tip").transform;
            tip.position = Outside;
            sheet.PencilTip = tip;
            eye = new GameObject("Eye").AddComponent<Camera>();
            eye.orthographic = true;
            eye.aspect = 16f / 9f;
            eye.transform.position = Vector3.back * 10f;
            CinemachineCore.CurrentTimeOverride = 1f; // 시네머신의 시계도 테스트가 직접 진행한다.
            brain = eye.gameObject.AddComponent<CinemachineBrain>();
            brain.UpdateMethod = CinemachineBrain.UpdateMethods.ManualUpdate;
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);
            sheet.GetComponent<ExamCamera>().Target = eye;
            created.Add(eye.gameObject);
            created.Add(sheet.gameObject);
            created.Add(tip.gameObject);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in created) Object.DestroyImmediate(o);
            created.Clear();
            CinemachineCore.CurrentTimeOverride = -1f;
            CinemachineImpulseManager.Instance.Clear();
        }

        // 시네머신이 실제 카메라를 옮기게 한 뒤 그 카메라를 준다. 시간은 흐르지 않아 흔들리지 않는다.
        Camera Eye
        {
            get
            {
                brain.ManualUpdate(++frame, -1f);
                return eye;
            }
        }

        // 흔들림을 한 프레임 진행하고 카메라가 제자리에서 벗어난 거리를 잰다 (문제를 풀 때의 월드 단위).
        float Shake(float deltaTime)
        {
            var view = sheet.GetComponent<ExamCamera>();
            CinemachineCore.CurrentTimeOverride += deltaTime;
            sheet.GetComponent<ExamCameraShake>().Tick(deltaTime);
            brain.ManualUpdate(++frame, deltaTime);
            Vector2 home = sheet.GetComponentInChildren<CinemachineCamera>().transform.position;
            return Vector2.Distance(home, eye.transform.position) / view.Widening;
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
            Run(2.2f); // 마킹 + 화면 이동
        }

        void RunUntil(System.Func<bool> condition)
        {
            for (int i = 0; i < 200 && !condition(); i++) sheet.Tick(Step);
            Assert.IsTrue(condition(), "20초가 지나도 조건이 맞지 않는다");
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
            Answer(true);
            Assert.AreEqual(-1, finalScore, "채점이 끝나기 전에 총점이 나오면 안 된다");

            RunUntil(() => !sheet.IsRunning);
            Assert.AreEqual(75, finalScore);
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

        // 셰이더에 실제로 넘어간 값. 안 보이는 상태면 0.
        static float GaugeValue(AnswerChoice choice, string name)
        {
            var paint = choice.transform.Find("Gauge").GetComponent<SpriteRenderer>();
            if (!paint.enabled) return 0f;
            var properties = new MaterialPropertyBlock();
            paint.GetPropertyBlock(properties);
            return properties.GetFloat(name);
        }

        static float Charged(AnswerChoice choice) => GaugeValue(choice, "_Progress");

        static float Marked(AnswerChoice choice) => GaugeValue(choice, "_Marked");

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
        public void Layout_FirstOneInARow_WithoutOverlap()
        {
            Begin(new[] { Question(), Question(), Question() });
            var all = new List<AnswerChoice>();
            for (int b = 0; b < 3; b++)
            {
                IReadOnlyList<AnswerChoice> choices = Blocks[b].Choices;
                Assert.AreEqual(QuestionData.MaxChoices, choices.Count);
                for (int i = 1; b == 0 && i < choices.Count; i++)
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
        public void ChoiceLayout_GetsTrickierTowardTheEnd()
        {
            Begin(new[] { Question(), Question(), Question(), Question(), Question() });
            float[] Xs(int b) { var x = new float[5]; for (int i = 0; i < 5; i++) x[i] = Blocks[b].Choices[i].transform.localPosition.x; return x; }
            bool InOneLine(int b) { foreach (var c in Blocks[b].Choices) if (Mathf.Abs(c.transform.localPosition.y - Blocks[b].Choices[0].transform.localPosition.y) > 1e-4f) return false; return true; }
            float Turn(int b) => Mathf.Abs(Mathf.DeltaAngle(0f, Blocks[b].transform.localEulerAngles.z));

            CollectionAssert.IsOrdered(Xs(0));
            CollectionAssert.IsOrdered(Xs(1));
            float[] reversed = Xs(2);
            System.Array.Reverse(reversed);
            CollectionAssert.AreEqual(Xs(0), reversed);
            for (int b = 0; b < 5; b++)
            {
                Assert.AreEqual(b < 3, InOneLine(b), $"{b + 1}번 문제");
                Assert.AreEqual(b == 4 ? 180f : 0f, Turn(b), 1e-3f, $"{b + 1}번 문제");
            }
        }

        [Test]
        public void ChoiceLayout_ReachesTheLastOne_WhateverTheQuestionCount([Values(2, 3, 8)] int count)
        {
            var exam = new List<QuestionData>();
            for (int i = 0; i < count; i++) exam.Add(Question());
            sheet.StartExam(exam);
            Assert.AreEqual(1f, Blocks[0].transform.up.y, 1e-3f);
            Assert.AreEqual(-1f, Blocks[count - 1].transform.up.y, 1e-3f);
        }

        [Test]
        public void Scattered_NeverOverlapsOrLeavesTheBlock([Values(2, 3, 4, 5)] int count)
        {
            Begin(new[] { Question(count: count) });
            QuestionBlock block = Blocks[0];
            QuestionData question = Question(count: count);
            for (int n = 0; n < 200; n++)
            {
                block.Show(1, question, ChoiceLayout.Scattered);
                for (int i = 0; i < count; i++)
                {
                    Vector3 p = block.Choices[i].transform.localPosition;
                    Assert.LessOrEqual(Mathf.Abs(p.x), 6f);
                    Assert.That(p.y, Is.InRange(-1.8f, 1.1f));
                    for (int j = 0; j < i; j++)
                        Assert.Greater(Vector3.Distance(p, block.Choices[j].transform.localPosition), 2.4f, "원과 옆 선택지의 글자가 겹친다");
                }
            }
        }

        [Test]
        public void Fonts_TitleAndScoreUseDnf_EverythingElseUsesMona()
        {
            sheet.StartExam();
            int titles = 0;
            foreach (var text in sheet.GetComponentsInChildren<TMPro.TMP_Text>(true))
            {
                bool isTitle = text.name is "Title" or "Score";
                if (isTitle) titles++;
                Assert.AreEqual(isTitle ? "DNF Bit Bit v2" : "Mona12 Text KR", text.font.faceInfo.familyName, text.name);
                string words = Regex.Replace(text.text + "0123456789", "<.*?>", "");
                Assert.IsTrue(text.font.HasCharacters(words, out uint[] _, false, true), $"폰트에 없는 글자가 있다: {words}");
            }
            Assert.AreEqual(2, titles);
        }

        [Test]
        public void Question_OnScreen_ShowsNoPartOfItsNeighbours()
        {
            const float circle = 0.87f; // 차오르는 테두리 바깥까지의 반지름
            float closest = float.MaxValue;
            for (int n = 0; n < 40; n++)
            {
                sheet.StartExam();
                for (int i = 0; i < sheet.QuestionCount; i++)
                {
                    float center = Blocks[i].transform.position.y, reach = 0f;
                    foreach (AnswerChoice c in Blocks[i].Choices) reach = Mathf.Max(reach, Mathf.Abs(c.Center.y - center) + circle);
                    foreach (var text in Blocks[i].GetComponentsInChildren<TMPro.TMP_Text>())
                    {
                        text.ForceMeshUpdate();
                        Bounds b = text.textBounds;
                        foreach (var corner in new[] { b.min, b.max, new Vector3(b.min.x, b.max.y), new Vector3(b.max.x, b.min.y) })
                            reach = Mathf.Max(reach, Mathf.Abs(text.transform.TransformPoint(corner).y - center));
                    }
                    for (int k = i - 1; k <= i + 1; k += 2)
                        if (k >= 0 && k < sheet.QuestionCount)
                            closest = Mathf.Min(closest, Mathf.Abs(Blocks[k].transform.position.y - center) - 5f - reach);
                }
            }
            Assert.Greater(closest, 0f, "문제를 풀 때 옆 문제가 화면에 걸쳐 보인다");
        }

        [Test]
        public void Scattered_LongLabels_DoNotTouchOtherCircles([Values("광개토대왕", "광개토대왕릉비 비문")] string words)
        {
            const float circle = 0.87f; // 차오르는 테두리 바깥까지의 반지름
            QuestionData question = Question();
            for (int i = 0; i < 5; i++) question.choices[i] = words;
            Begin(new[] { question });
            QuestionBlock block = Blocks[0];
            float closest = float.MaxValue;
            for (int n = 0; n < 300; n++)
            {
                block.Show(1, question, ChoiceLayout.Scattered);
                foreach (AnswerChoice owner in block.Choices)
                {
                    var label = owner.transform.Find("Label").GetComponent<TMPro.TMP_Text>();
                    label.ForceMeshUpdate();
                    foreach (AnswerChoice other in block.Choices)
                    {
                        if (other == owner) continue;
                        Vector3 center = label.transform.InverseTransformPoint(other.transform.position);
                        closest = Mathf.Min(closest, Mathf.Sqrt(label.textBounds.SqrDistance(center)) - circle);
                    }
                }
            }
            Assert.Greater(closest, 0f, "글자가 옆 원에 닿는다");
        }

        [Test]
        public void EveryLayout_JudgesTheChoiceUnderThePencil()
        {
            var confirmed = new List<AnswerResult>();
            sheet.AnswerConfirmed += confirmed.Add;
            Begin(new[] { Question(1, 2), Question(2, 3), Question(3, 4), Question(4, 5), Question(5, 1) });
            for (int i = 0; i < 5; i++) Answer(i % 2 == 0);
            Assert.AreEqual(5, confirmed.Count);
            for (int i = 0; i < 5; i++) Assert.AreEqual(i % 2 == 0 ? i : (i + 1) % 5, confirmed[i].ChosenIndex, $"{i + 1}번 문제");
        }

        [Test]
        public void ShowingInARowAgain_RestoresTheOriginalPlaces()
        {
            Begin(new[] { Question() });
            QuestionBlock block = Blocks[0];
            QuestionData question = Question();
            List<Vector3> Places()
            {
                var places = new List<Vector3>();
                foreach (Transform t in block.transform) { places.Add(t.localPosition); places.Add(t.localEulerAngles); }
                return places;
            }
            List<Vector3> before = Places();
            block.Show(1, question, ChoiceLayout.Scattered | ChoiceLayout.UpsideDown);
            CollectionAssert.AreNotEqual(before, Places());
            block.Show(1, question);
            CollectionAssert.AreEqual(before, Places());
            Assert.AreEqual(Quaternion.identity, block.transform.localRotation);
        }

        [Test]
        public void Camera_VisitsEveryQuestion_WhileTheSheetStays()
        {
            Begin(new[] { Question(), Question(), Question() });
            var page = sheet.GetComponentInChildren<ExamPage>().transform;
            Vector3 pagePosition = page.position;
            for (int i = 0; i < 3; i++)
            {
                Assert.IsTrue(sheet.IsQuestionReady);
                Assert.AreEqual(i, sheet.QuestionIndex);
                Vector2 block = sheet.CurrentBlock.transform.position;
                Assert.AreEqual(0f, Vector2.Distance(block, sheet.transform.position + Vector3.down * (9f * i)), 1e-3f);
                Assert.AreEqual(0f, Vector2.Distance(block, Eye.transform.position), 1e-3f);
                Assert.AreEqual(-10f, Eye.transform.position.z, 1e-3f);
                Assert.AreEqual(5f, Eye.orthographicSize, 1e-3f);
                Assert.AreEqual(0f, Vector2.Distance(block, sheet.QuestionArea.center), 1e-3f);
                Assert.AreEqual(10f, sheet.QuestionArea.height, 1e-3f);
                Assert.AreEqual(pagePosition, page.position);
                Assert.AreEqual(Vector3.one, page.lossyScale);
                Answer(true);
            }
        }

        [Test]
        public void StartsAndEndsWithWholeSheetVisible()
        {
            void AssertWholeSheetVisible()
            {
                Bounds paper = sheet.transform.Find("Page/Paper").GetComponent<SpriteRenderer>().bounds;
                Vector2 min = Eye.WorldToViewportPoint(paper.min), max = Eye.WorldToViewportPoint(paper.max);
                Assert.Greater(min.x, 0f);
                Assert.Greater(min.y, 0f);
                Assert.Less(max.x, 1f);
                Assert.Less(max.y, 1f);
            }

            // 문제가 늘어도 한 장에 다 들어가야 한다.
            var exam = new List<QuestionData>();
            for (int i = 0; i < 8; i++) exam.Add(Question());
            sheet.StartExam(exam);
            AssertWholeSheetVisible();
            Assert.AreEqual(8, sheet.GetComponentsInChildren<QuestionBlock>().Length);

            int graded = 0;
            sheet.QuestionGraded += _ => { graded++; AssertWholeSheetVisible(); };
            Run(2.2f);
            for (int i = 0; i < 8; i++) Answer(true);
            RunUntil(() => !sheet.IsRunning);
            Assert.AreEqual(8, graded);
            AssertWholeSheetVisible();
        }

        [Test]
        public void DoesNotJudgeWhileCameraIsMoving()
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
        public void Gauge_RunsWhileHeld_AndUnwindsWhenLeft()
        {
            Begin(new[] { Question() });
            AnswerChoice choice = Blocks[0].Choices[0];
            Assert.AreEqual(0f, Charged(choice));

            sheet.BeginAnswerPhase();
            tip.position = sheet.CorrectPosition;
            Run(1.5f);
            Assert.AreEqual(0.5f, Charged(choice), 1e-3f);
            Assert.AreEqual(0f, Marked(choice), "차오르는 동안 원 안쪽은 그대로여야 한다");

            tip.position = Outside;
            Run(0.9f);
            Assert.AreEqual(0.2f, Charged(choice), 1e-3f);
            Run(1f);
            Assert.AreEqual(0f, Charged(choice));
        }

        [Test]
        public void CameraShakes_OnlyWhileCharging_AndHarderNearTheEnd()
        {
            float Widest(float seconds)
            {
                float widest = 0f;
                for (int i = 0; i < seconds / 0.02f; i++)
                {
                    sheet.Tick(0.02f);
                    widest = Mathf.Max(widest, Shake(0.02f));
                }
                return widest;
            }

            Begin(new[] { Question() });
            sheet.BeginAnswerPhase();
            Assert.AreEqual(0f, Widest(1f), 1e-4f, "원 밖에서는 흔들리면 안 된다");

            tip.position = sheet.CorrectPosition;
            float early = Widest(1f);
            Assert.Greater(early, 0f);
            Assert.Greater(Widest(1.5f), early);

            tip.position = Outside;
            Widest(0.3f);
            Assert.AreEqual(0f, Widest(0.3f), 1e-4f, "벗어나면 게이지가 남아 있어도 멈춰야 한다");

            tip.position = sheet.CorrectPosition;
            Widest(1.5f);
            Assert.IsTrue(Blocks[0].Choices[0].IsMarked);
            Assert.AreEqual(0f, Widest(0.3f), 1e-4f, "확정되면 멈춰야 한다");
        }

        [Test]
        public void Confirm_LeavesOnlyTheMark()
        {
            // 벗어나도 줄지 않는 설정이면 다른 원에 게이지가 남은 채로 확정될 수 있다.
            var settings = new SerializedObject(sheet);
            settings.FindProperty("drainRate").floatValue = 0f;
            settings.ApplyModifiedPropertiesWithoutUndo();

            Begin(new[] { Question() });
            sheet.BeginAnswerPhase();
            AnswerChoice chosen = Blocks[0].Choices[0], other = Blocks[0].Choices[1];
            tip.position = other.Center;
            Run(1f);
            Assert.Greater(Charged(other), 0f);
            tip.position = chosen.Center;
            Run(3.1f);

            Assert.IsTrue(chosen.IsMarked);
            Assert.IsFalse(other.IsMarked);
            Assert.AreEqual(0f, Charged(other), "다른 원의 게이지는 지워져야 한다");
            chosen.Tick(1f);
            Assert.AreEqual(1f, Marked(chosen));
        }

        // 채점 표시가 있는 문제는 O나 X, 없는 문제는 -로 나타낸다.
        string Grades()
        {
            string grades = "";
            foreach (QuestionBlock block in Blocks)
            {
                block.GetComponent<GradeEffect>().Tick(1f);
                bool correct = MarkVisible(block, "CorrectMark"), wrong = MarkVisible(block, "WrongMark");
                grades += correct && wrong ? "?" : correct ? "O" : wrong ? "X" : "-";
            }
            return grades;
        }

        [Test]
        public void Grades_AppearOneByOne_AfterEveryQuestionIsSolved()
        {
            Effects();
            int graded = 0;
            bool finished = false;
            sheet.QuestionGraded += _ => graded++;
            sheet.ExamFinished += _ => finished = true;
            Begin(new[] { Question(), Question(), Question() });

            Answer(true);
            Answer(false);
            Assert.AreEqual("---", Grades(), "다 풀기 전에 정답 여부가 보이면 안 된다");
            sheet.BeginAnswerPhase();
            tip.position = sheet.CorrectPosition;
            Run(3.1f);
            Assert.AreEqual("---", Grades());

            RunUntil(() => graded == 1);
            Assert.AreEqual("O--", Grades());
            RunUntil(() => graded == 2);
            Assert.AreEqual("OX-", Grades());
            RunUntil(() => graded == 3);
            Assert.AreEqual("OXO", Grades());
            Assert.IsFalse(finished, "마지막 채점을 보여준 뒤에 끝나야 한다");
            RunUntil(() => finished);
            Assert.IsTrue(Blocks[1].Choices[1].IsMarked, "고른 답이 남아 있어야 한다");
        }

        [TestCase(1)]
        [TestCase(5)]
        public void Paper_HoldsEveryQuestionInOneColumn(int count)
        {
            var exam = new List<QuestionData>();
            for (int i = 0; i < count; i++) exam.Add(Question());
            sheet.StartExam(exam);

            Bounds paper = sheet.transform.Find("Page/Paper").GetComponent<SpriteRenderer>().bounds;
            for (int i = 0; i < count; i++)
            {
                Vector3 p = Blocks[i].transform.position;
                Assert.AreEqual(paper.center.x, p.x, 1e-3f);
                if (i > 0) Assert.AreEqual(Blocks[i - 1].transform.position.y - 9f, p.y, 1e-3f);
                foreach (AnswerChoice c in Blocks[i].Choices) Assert.IsTrue(paper.Contains((Vector3)c.Center + Vector3.forward * paper.center.z));
            }
        }

        [Test]
        public void Camera_MovesFastFirst_ThenSlowsDown()
        {
            sheet.StartExam(new[] { Question(), Question() });
            var view = sheet.GetComponent<ExamCamera>();
            Vector2 from = Blocks[0].transform.position, to = Blocks[1].transform.position;
            view.MoveToQuestion(from);
            view.Tick(10f);
            view.MoveToQuestion(to);
            float last = 0f, lastStep = float.MaxValue;
            bool arrived = false;
            for (int i = 0; i < 10; i++)
            {
                arrived = view.Tick(0.1001f);
                Assert.AreEqual(5f, Eye.orthographicSize, 1e-3f, "문제끼리 이동할 때는 크기가 그대로여야 한다");
                float gone = Vector2.Distance(from, Eye.transform.position) / Vector2.Distance(from, to);
                if (i == 2) Assert.Greater(gone, 0.6f, "초반에 대부분 이동해야 한다");
                Assert.Less(gone - last, lastStep, "갈수록 느려져야 한다");
                lastStep = gone - last;
                last = gone;
            }
            Assert.IsTrue(arrived);
            Assert.AreEqual(1f, last, 1e-4f);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void GradeEffect_PlaysThenLeavesOnlyTheMark(bool correct)
        {
            Begin(new[] { Question() });
            QuestionBlock block = Blocks[0];
            var effect = block.GetComponent<GradeEffect>();
            var sparkle = block.GetComponentInChildren<ParticleSystem>();
            Vector3 home = block.transform.localPosition;

            block.Grade(correct);
            Assert.AreEqual(correct, sparkle.isPlaying, "반짝이는 맞았을 때만 나온다");
            float moved = 0f, grown = 0f;
            for (int i = 0; i < 10; i++)
            {
                effect.Tick(0.03f);
                moved = Mathf.Max(moved, Vector3.Distance(block.transform.localPosition, home));
                grown = Mathf.Max(grown, block.transform.localScale.x - 1f);
            }
            Assert.AreEqual(correct, grown > 0f, "맞았을 때만 커진다");
            Assert.AreEqual(!correct, moved > 0f, "틀렸을 때만 흔들린다");

            effect.Tick(1f);
            Assert.AreEqual(home, block.transform.localPosition);
            Assert.AreEqual(Vector3.one, block.transform.localScale);
            string mark = correct ? "CorrectMark" : "WrongMark";
            Assert.IsTrue(MarkVisible(block, mark));
            Color ink = block.transform.Find(mark).GetComponent<LineRenderer>().startColor;
            Assert.AreEqual(correct, ink.g > ink.r, "맞으면 초록, 틀리면 빨강");
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Restart_InTheMiddleOfTheEffect_PutsTheBlockBack(bool correct)
        {
            var exam = new[] { Question() };
            Begin(exam);
            QuestionBlock block = Blocks[0];
            var effect = block.GetComponent<GradeEffect>();
            Vector3 home = block.transform.localPosition;
            block.Grade(correct);
            effect.Tick(0.05f);
            Assert.IsTrue(block.transform.localPosition != home || block.transform.localScale != Vector3.one, "연출 도중이어야 한다");

            Begin(exam);
            effect.Tick(0.05f);
            Assert.AreEqual(home, block.transform.localPosition);
            Assert.AreEqual(Vector3.one, block.transform.localScale);
            Assert.IsFalse(block.GetComponentInChildren<ParticleSystem>().isPlaying);
            Assert.AreEqual("-", Grades());
        }

        [Test]
        public void CameraKicks_OnlyWhenGradedWrong()
        {
            Effects();
            float last = 0f;
            var widest = new List<float>();
            sheet.QuestionGraded += _ => widest.Add(0f);
            Begin(new[] { Question(), Question() });
            Answer(true);
            sheet.BeginAnswerPhase();
            tip.position = sheet.StudentTargetPosition;
            Run(3.1f);

            for (int i = 0; i < 1000 && sheet.IsRunning; i++)
            {
                sheet.Tick(0.02f);
                last = Shake(0.02f);
                if (widest.Count > 0) widest[^1] = Mathf.Max(widest[^1], last);
            }
            Assert.AreEqual(2, widest.Count);
            Assert.AreEqual(0f, widest[0], 1e-4f, "맞았을 때는 화면이 흔들리면 안 된다");
            Assert.Greater(widest[1], 0f);
            Assert.AreEqual(0f, last, 1e-4f, "점수가 나올 때는 멎어 있어야 한다");
        }

        [Test]
        public void Restart_WhileGrading_StartsClean()
        {
            Effects();
            int graded = 0;
            sheet.QuestionGraded += _ => graded++;
            Begin(new[] { Question(), Question(), Question() });
            for (int i = 0; i < 3; i++) Answer(true);
            RunUntil(() => graded > 0);
            Assert.AreNotEqual("---", Grades());

            graded = 0;
            Begin(new[] { Question(), Question() });
            Run(3f);
            Assert.AreEqual(0, graded);
            Assert.AreEqual("---", Grades());
            Assert.IsFalse(Blocks[0].Choices[0].IsMarked);
            Assert.AreEqual(0f, Charged(Blocks[0].Choices[0]));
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
            Answer(false);
            Assert.IsFalse(score.gameObject.activeSelf, "채점이 끝나기 전에 점수가 보이면 안 된다");
            for (int i = 0; i < 2000 && sheet.IsRunning; i++)
            {
                Assert.IsFalse(score.gameObject.activeSelf, "채점하는 동안에는 점수가 보이면 안 된다");
                sheet.Tick(0.02f);
                effects.Tick(0.02f);
            }
            effects.Tick(1f);
            Assert.IsTrue(score.gameObject.activeSelf);
            Assert.AreEqual("50", score.GetComponent<TMPro.TMP_Text>().text);
            Assert.IsTrue(underline.enabled);

            Begin(exam);
            Assert.IsFalse(score.gameObject.activeSelf);
            Assert.IsFalse(underline.enabled);
        }

        [Test]
        public void Camera_IsLeftAlone_UntilTheExamStarts()
        {
            Object.DestroyImmediate(brain);
            eye.transform.position = new Vector3(3f, 2f, -10f);
            Assert.IsNull(sheet.GetComponentInChildren<CinemachineCamera>(), "시작하기 전에는 시네머신 카메라가 꺼져 있어야 한다");
            Assert.IsFalse(eye.TryGetComponent(out CinemachineBrain _));

            sheet.StartExam(new[] { Question() });
            Assert.IsNotNull(sheet.GetComponentInChildren<CinemachineCamera>());
            Assert.IsTrue(eye.TryGetComponent(out brain), "씬에 준비가 없어도 메인 카메라가 시네머신을 따라가야 한다");
            Assert.AreEqual(CinemachineBlendDefinition.Styles.Cut, brain.DefaultBlend.Style);
            brain.UpdateMethod = CinemachineBrain.UpdateMethods.ManualUpdate;
            Vector2 whole = sheet.GetComponentInChildren<ExamPage>().Area.center;
            Assert.AreEqual(0f, Vector2.Distance(whole, Eye.transform.position), 1e-3f);
            Assert.AreEqual(-10f, eye.transform.position.z, 1e-3f);
        }

        [Test]
        public void Shake_ComesFromCinemachine_WithTheExpectedWidth()
        {
            Begin(new[] { Question() });
            sheet.GetComponent<ExamCameraShake>().Kick(0.2f, 0.35f);
            float widest = 0f, last = 0f;
            for (int i = 0; i < 25; i++)
            {
                last = Shake(0.02f);
                widest = Mathf.Max(widest, last);
                Assert.AreEqual(0f, eye.transform.eulerAngles.z, 1e-3f, "화면이 돌아가면 안 된다");
            }
            Assert.That(widest, Is.InRange(0.15f, 0.21f));
            Assert.AreEqual(0f, last, 1e-4f, "정한 시간이 지나면 멎어야 한다");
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
