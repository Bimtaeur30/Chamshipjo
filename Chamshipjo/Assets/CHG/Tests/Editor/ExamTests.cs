using System.Collections.Generic;
using System.IO;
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
            Run(2.5f);
        }

        void Answer(bool correctly)
        {
            sheet.BeginAnswerPhase();
            tip.position = correctly ? sheet.CorrectPosition : sheet.StudentTargetPosition;
            Run(3.1f);
            tip.position = Outside;
            Run(2.6f); // 마킹 + 채점 + 화면 이동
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
        [TestCase(1, 0, 5, true)] // 0은 무작위 오답
        [TestCase(1, -1, 5, false)]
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
            sheet.QuestionGraded += _ => Assert.AreEqual(-1, finalScore, "채점이 끝나기 전에 총점이 나오면 안 된다");
            Answer(true);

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
            RunUntil(() => sheet.QuestionIndex == 1);
            tip.position = sheet.CorrectPosition;
            RunUntil(() => results.Count == 2);
            Assert.AreEqual(1, results[1].QuestionIndex);
        }

        [Test]
        public void Prefab_HasPlayableQuestions()
        {
            // 비었거나 잘못된 문제가 있으면 StartExam이 에러 로그를 남겨 테스트가 실패한다.
            sheet.StartExam();
            Assert.IsTrue(sheet.IsRunning);
        }

        // 받은 문제표의 정답. 01번부터 순서대로.
        const string AnswerKey = "오리,3번,짧다,3,4,8,6,8,9,^,^_^,2개,ㅣ,ㅜ,고,8,다,세 시야";

        List<QuestionData> Pool()
        {
            var list = new SerializedObject(sheet).FindProperty("questions");
            var pool = new List<QuestionData>();
            for (int i = 0; i < list.arraySize; i++) pool.Add((QuestionData)list.GetArrayElementAtIndex(i).objectReferenceValue);
            return pool;
        }

        [Test]
        public void Pool_MatchesTheAnswerKey()
        {
            var answers = new List<string>();
            foreach (QuestionData q in Pool())
            {
                Assert.IsTrue(q.IsValid(out string error), $"{q.name}: {error}");
                CollectionAssert.AllItemsAreUnique(q.choices, q.name);
                answers.Add(q.choices[q.CorrectIndex]);
            }
            CollectionAssert.AreEqual(AnswerKey.Split(','), answers);
        }

        [Test]
        public void Pool_EveryPassageHoldsItsWeaponLetter()
        {
            foreach (QuestionData q in Pool())
            {
                Assert.AreEqual(1, q.weaponLetter.Length, q.name);
                StringAssert.Contains(q.weaponLetter, q.passage, q.name);
            }
        }

        [Test]
        public void RandomExam_NeverFlipsQuestionsAboutDirection()
        {
            CollectionAssert.AreEquivalent(new[] { "Plunger14" }, Pool().FindAll(q => q.avoidLayouts != 0).ConvertAll(q => q.name));
            const System.Reflection.BindingFlags hidden = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            typeof(ExamSheet).GetField("questionsPerExam", hidden).SetValue(sheet, 8);
            int early = 0;
            for (int round = 0; round < 200; round++)
            {
                sheet.StartExam();
                var active = (List<QuestionData>)typeof(ExamSheet).GetField("activeQuestions", hidden).GetValue(sheet);
                Assert.AreEqual(8, active.Count);
                CollectionAssert.AllItemsAreUnique(active);
                // 7번은 답만, 8번은 시험지가 통째로 뒤집힌다.
                Assert.AreNotEqual("Plunger14", active[6].name);
                Assert.AreEqual(ChoiceLayout.Row, active[7].avoidLayouts, active[7].name);
                if (active.Exists(q => q.name == "Plunger14")) early++;
            }
            Assert.Greater(early, 0, "1~6번에는 그대로 나와야 한다");
        }

        [Test]
        public void RandomExam_MeetsEveryWeaponFirst()
        {
            var letters = new HashSet<string>(Pool().ConvertAll(q => q.weaponLetter));
            Assert.AreEqual(6, letters.Count);
            for (int round = 0; round < 20; round++)
            {
                sheet.StartExam();
                var active = (List<QuestionData>)typeof(ExamSheet).GetField("activeQuestions",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(sheet);
                CollectionAssert.AllItemsAreUnique(active);
                Assert.IsTrue(letters.SetEquals(active.GetRange(0, letters.Count).ConvertAll(q => q.weaponLetter)));
            }
        }

        [Test]
        public void StartExam_DrawsEightDifferentQuestions_NewOnesEachTime()
        {
            var seen = new HashSet<string>();
            var exams = new HashSet<string>();
            for (int n = 0; n < 60; n++)
            {
                sheet.StartExam();
                Assert.AreEqual(8, sheet.QuestionCount);
                var passages = new List<string>();
                for (int i = 0; i < 8; i++)
                    passages.Add(Regex.Replace(Blocks[i].transform.Find("Passage").GetComponent<TMPro.TMP_Text>().text, @"^Q\d+\. ", ""));
                CollectionAssert.AllItemsAreUnique(passages);
                seen.UnionWith(passages);
                exams.Add(string.Join("|", passages));
            }
            Assert.AreEqual(60, exams.Count, "같은 시험이 또 나왔다");
            Assert.AreEqual(18, seen.Count, "한 번도 나오지 않는 문제가 있다");
        }

        [Test]
        public void StudentAnswer_WhenRandom_IsAnyWrongChoice_AndStaysDuringTheQuestion()
        {
            var picked = new HashSet<int>();
            QuestionData question = Question(3, 0);
            for (int n = 0; n < 100; n++) picked.Add(question.PickStudentIndex());
            CollectionAssert.AreEquivalent(new[] { 0, 1, 3, 4 }, picked);
            Assert.AreEqual(1, Question(3, 2).PickStudentIndex());

            Begin(new[] { question });
            Vector2 target = sheet.StudentTargetPosition;
            Assert.AreNotEqual(sheet.CorrectPosition, target);
            sheet.BeginAnswerPhase();
            for (int n = 0; n < 20; n++) { sheet.Tick(Step); Assert.AreEqual(target, sheet.StudentTargetPosition); }
        }

        [Test]
        public void PoolPassages_BreakBetweenWords_AndStayClearOfTheCircles()
        {
            const float circle = 0.91f; // 차오르는 테두리 바깥까지의 반지름
            sheet.StartExam();
            QuestionBlock block = Blocks[0];
            var passage = block.transform.Find("Passage").GetComponent<TMPro.TMP_Text>();
            foreach (QuestionData q in Pool())
                foreach (ChoiceLayout layout in new[] { ChoiceLayout.Row, ChoiceLayout.Scattered, ChoiceLayout.Scattered, ChoiceLayout.Scattered })
                {
                    block.Show(10, q, layout);
                    passage.ForceMeshUpdate();
                    Assert.LessOrEqual(passage.textInfo.lineCount, 2, q.name);
                    Assert.IsFalse(passage.isTextOverflowing, q.name);
                    for (int line = 0; line < passage.textInfo.lineCount - 1; line++)
                        Assert.IsTrue(char.IsWhiteSpace((char)passage.textInfo.characterInfo[passage.textInfo.lineInfo[line].lastCharacterIndex].character), $"{q.name}: 단어 중간에서 줄이 바뀐다");
                    float bottom = passage.transform.TransformPoint(passage.textBounds.min).y;
                    foreach (AnswerChoice c in block.Choices)
                        Assert.Greater(bottom, c.Center.y + circle + 0.1f, $"{q.name} {layout}: 지문이 원에 닿는다");
                }
        }

        QuestionBlock[] Blocks => sheet.GetComponentsInChildren<QuestionBlock>(true);

        static bool MarkVisible(QuestionBlock block, string name) => block.transform.Find(name).GetComponent<SpriteRenderer>().enabled;

        static MarkAnimation Check(AnswerChoice choice) => choice.transform.Find("Check").GetComponent<MarkAnimation>();

        static bool Checked(AnswerChoice choice) => Check(choice).GetComponent<SpriteRenderer>().enabled;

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

        static float Burst(AnswerChoice choice) => GaugeValue(choice, "_Burst");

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
            CollectionAssert.AreEqual(Xs(0), Xs(2), "번호는 늘 1번부터 놓인다");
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
        public void LastTwoQuestions_FlipOnlyTheChoices_ThenTheWholeQuestion()
        {
            var exam = new List<QuestionData>();
            for (int i = 0; i < 10; i++) exam.Add(Question());
            Begin(exam);
            for (int b = 0; b < 10; b++)
            {
                Assert.AreEqual(b == 9 ? -1f : 1f, Blocks[b].transform.Find("Passage").up.y, 1e-3f, $"{b + 1}번 지문");
                foreach (AnswerChoice c in Blocks[b].Choices)
                    Assert.Greater(c.transform.up.y * (b >= 8 ? -1f : 1f), 0.9f, $"{b + 1}번 답");
            }
        }

        [Test]
        public void ChoicesUpsideDown_LabelsStayClearOfThePassage()
        {
            sheet.StartExam();
            QuestionBlock block = Blocks[0];
            var passage = block.transform.Find("Passage").GetComponent<TMPro.TMP_Text>();
            float closest = float.MaxValue;
            foreach (QuestionData q in Pool())
                foreach (ChoiceLayout places in new[] { ChoiceLayout.Row, ChoiceLayout.Scattered, ChoiceLayout.Scattered, ChoiceLayout.Scattered, ChoiceLayout.Scattered })
                {
                    block.Show(10, q, places | ChoiceLayout.ChoicesUpsideDown);
                    passage.ForceMeshUpdate();
                    float bottom = passage.transform.TransformPoint(passage.textBounds.min).y;
                    foreach (AnswerChoice c in block.Choices)
                    {
                        if (!c.gameObject.activeSelf) continue;
                        var label = c.transform.Find("Label").GetComponent<TMPro.TMP_Text>();
                        label.ForceMeshUpdate();
                        closest = Mathf.Min(closest, bottom - Reach(label.transform, Corners(label.textBounds), 1f));
                    }
                }
            Assert.Greater(closest, 0.1f, "뒤집힌 답이 지문에 닿는다");
        }

        static Vector3[] Corners(Bounds b) => new[] { b.min, b.max, new Vector3(b.min.x, b.max.y), new Vector3(b.max.x, b.min.y) };

        readonly Dictionary<Sprite, Bounds> inks = new();

        // 그림에서 투명한 여백을 뺀, 실제로 칠해진 영역 (스프라이트 기준 단위)
        Bounds Ink(Sprite sprite)
        {
            if (inks.TryGetValue(sprite, out Bounds ink)) return ink;

            var image = new Texture2D(2, 2);
            created.Add(image);
            image.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(sprite.texture)));
            Rect cell = sprite.rect;
            Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
            for (int y = 0; y < cell.height; y++)
                for (int x = 0; x < cell.width; x++)
                {
                    if (image.GetPixel((int)cell.x + x, (int)cell.y + y).a == 0f) continue;
                    min = Vector2.Min(min, new Vector2(x, y));
                    max = Vector2.Max(max, new Vector2(x + 1, y + 1));
                }
            ink.SetMinMax((min - sprite.pivot) / sprite.pixelsPerUnit, (max - sprite.pivot) / sprite.pixelsPerUnit);
            return inks[sprite] = ink;
        }

        // 점들이 위(1)나 아래(-1)로 가장 멀리 닿는 월드 높이. 아래쪽은 부호를 뒤집어 준다.
        static float Reach(Transform space, IEnumerable<Vector3> points, float direction)
        {
            float reach = float.MinValue;
            foreach (Vector3 p in points) reach = Mathf.Max(reach, space.TransformPoint(p).y * direction);
            return reach;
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
        public void Fonts_TitleUsesDnf_EverythingElseUsesMona()
        {
            sheet.StartExam();
            int titles = 0;
            foreach (var text in sheet.GetComponentsInChildren<TMPro.TMP_Text>(true))
            {
                bool isTitle = text.name == "Title";
                if (isTitle) titles++;
                Assert.AreEqual($"Assets/CHG/Font/{(isTitle ? "DNFBitBitv2" : "Mona12TextKR")} SDF.asset", AssetDatabase.GetAssetPath(text.font), text.name);
                string words = Regex.Replace(text.text + "0123456789", "<.*?>", "");
                Assert.IsTrue(text.font.HasCharacters(words, out uint[] _, false, true), $"폰트에 없는 글자가 있다: {words}");
            }
            Assert.AreEqual(1, titles);
        }

        [Test]
        public void Question_OnScreen_ShowsNoPartOfItsNeighbours()
        {
            const float circle = 0.91f; // 차오르는 테두리 바깥까지의 반지름
            const float seen = 5.42f; // 카메라를 10도 눕혔을 때 문제 중심에서 화면 위아래 끝까지. 정면이면 5
            float closest = float.MaxValue;
            for (int n = 0; n < 40; n++)
            {
                sheet.StartExam();
                for (int i = 0; i < sheet.QuestionCount; i++)
                    for (int side = -1; side <= 1; side += 2) // 아래(-1)와 위(1)
                    {
                        int k = i - side;
                        if (k < 0 || k >= sheet.QuestionCount) continue;

                        float reach = float.MinValue;
                        foreach (AnswerChoice c in Blocks[i].Choices)
                        {
                            reach = Mathf.Max(reach, c.Center.y * side + circle);
                            // 어느 답을 골랐든 그은 체크가 시험지에 남는다.
                            MarkAnimation check = Check(c);
                            check.Play();
                            check.Tick(1f);
                            reach = Mathf.Max(reach, Reach(check.transform, Corners(Ink(check.GetComponent<SpriteRenderer>().sprite)), side));
                        }
                        foreach (var text in Blocks[i].GetComponentsInChildren<TMPro.TMP_Text>())
                        {
                            text.ForceMeshUpdate();
                            reach = Mathf.Max(reach, Reach(text.transform, Corners(text.textBounds), side));
                        }
                        closest = Mathf.Min(closest, Blocks[k].transform.position.y * side - seen - reach);
                    }
            }
            Assert.Greater(closest, 0f, "문제를 풀 때 옆 문제가 화면에 걸쳐 보인다");
        }

        [Test]
        public void Scattered_LongLabels_DoNotTouchOtherCircles([Values("광개토대왕", "광개토대왕릉비 비문")] string words, [Values(ChoiceLayout.Scattered, ChoiceLayout.Scattered | ChoiceLayout.ChoicesUpsideDown)] ChoiceLayout layout)
        {
            const float circle = 0.91f; // 차오르는 테두리 바깥까지의 반지름
            QuestionData question = Question();
            for (int i = 0; i < 5; i++) question.choices[i] = words;
            Begin(new[] { question });
            QuestionBlock block = Blocks[0];
            float closest = float.MaxValue;
            for (int n = 0; n < 300; n++)
            {
                block.Show(1, question, layout);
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
            block.Show(1, question, ChoiceLayout.Scattered | ChoiceLayout.ChoicesUpsideDown);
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
                Assert.AreEqual(0f, Vector2.Distance(block, sheet.transform.position + Vector3.down * (10.5f * i)), 1e-3f);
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
        public void MoveStarted_ComesBeforeEachQuestion_WithTheTimeUntilItArrives()
        {
            var events = new List<string>();
            float announced = 0f, waited = 0f;
            sheet.QuestionMoveStarted += (i, seconds) =>
            {
                Assert.IsFalse(sheet.IsQuestionReady);
                Assert.AreEqual(0f, Vector2.Distance(Blocks[i].transform.position, sheet.QuestionArea.center), 1e-3f, "움직이기 시작할 때 이미 다음 문제의 영역이어야 한다");
                events.Add($"move {i}");
                announced = seconds;
                waited = 0f;
            };
            sheet.QuestionShown += i =>
            {
                events.Add($"shown {i}");
                Assert.AreEqual(announced, waited, Step + 1e-3f, "알려준 시간에 도착해야 한다");
            };
            sheet.QuestionGraded += _ => events.Add("graded");
            sheet.StartExam(new[] { Question(), Question() });
            sheet.AnswerConfirmed += _ => tip.position = Outside;
            RunUntil(() =>
            {
                waited += Step;
                if (sheet.IsQuestionReady)
                {
                    sheet.BeginAnswerPhase();
                    tip.position = sheet.CorrectPosition;
                }
                return events.Count == 6;
            });
            CollectionAssert.AreEqual(new[] { "move 0", "shown 0", "graded", "move 1", "shown 1", "graded" }, events);
        }

        [Test]
        public void StartsWithWholeSheetVisible_EvenWithManyQuestions()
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

        }

        [Test]
        public void Exam_EndsWhereTheLastQuestionWasGraded_WithoutShowingTheScore()
        {
            ExamEffects effects = Effects();
            var exam = new List<QuestionData>();
            for (int i = 0; i < 10; i++) exam.Add(Question());
            int graded = 0, total = -1;
            float waited = 0f;
            sheet.QuestionGraded += _ => graded++;
            sheet.ExamFinished += s => total = s;
            Begin(exam);
            for (int i = 0; i < 9; i++) Answer(i != 1);
            sheet.BeginAnswerPhase();
            tip.position = sheet.StudentTargetPosition;
            RunUntil(() => { effects.Tick(Step); return graded == 10; });
            RunUntil(() =>
            {
                effects.Tick(Step);
                waited += Step;
                Assert.AreEqual(0f, Vector2.Distance(Blocks[9].transform.position, Eye.transform.position), 1e-3f, "마지막 채점 뒤에 카메라가 움직인다");
                return total >= 0;
            });
            Assert.AreEqual(80, total);
            Assert.Less(waited, 1.2f, "채점이 끝나면 바로 끝나야 한다");
            Assert.IsFalse(sheet.IsRunning);
            Assert.IsTrue(MarkVisible(Blocks[9], "WrongMark"));
            foreach (var text in sheet.GetComponentsInChildren<TMPro.TMP_Text>()) Assert.AreNotEqual("80", text.text, "시험지에 점수가 보인다");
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

            Run(0.6f);
            tip.position = sheet.CorrectPosition;
            Run(3.1f);
            Assert.AreEqual(1, confirmed, "이동 중에 시작한 답안 페이즈가 도착 후 이어져야 한다");
        }

        // 실제로 그려진 화면에서 그 자리의 색을 읽는다.
        Color ColorOnScreen(Vector3 spot)
        {
            var screen = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var image = new Texture2D(960, 540, TextureFormat.RGB24, false);
            created.Add(screen);
            created.Add(image);
            bool async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false; // 셰이더가 준비되기 전의 임시 색이 찍히지 않게 한다.
            Camera camera = Eye;
            camera.targetTexture = screen;
            camera.Render();
            Vector3 pixel = camera.WorldToScreenPoint(spot);
            camera.targetTexture = null;
            ShaderUtil.allowAsyncCompilation = async;
            RenderTexture.active = screen;
            image.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
            RenderTexture.active = null;
            return image.GetPixel(Mathf.RoundToInt(pixel.x), Mathf.RoundToInt(pixel.y));
        }

        [Test]
        public void Gauge_ClosesInOnTheCircle_AndGetsClearer_AsItFills()
        {
            Begin(new[] { Question() });
            AnswerChoice choice = sheet.CurrentBlock.Choices[0];
            var gauge = choice.transform.Find("Gauge").GetComponent<SpriteRenderer>();
            Material material = gauge.sharedMaterial;
            Color color = material.GetColor("_RingColor");
            float startRadius = material.GetFloat("_StartRadius"), endRadius = material.GetFloat("_Radius"), startAlpha = material.GetFloat("_StartAlpha");
            Assert.Greater(startRadius, endRadius, "바깥에서 안으로 조여들어야 한다");
            Assert.Less(startAlpha, 1f, "처음에는 흐려야 한다");
            Assert.LessOrEqual(startRadius + material.GetFloat("_Thickness") / 2f, 1f, "스프라이트 밖으로 잘리면 안 된다");

            // 조준원이 그 정도로 찼을 때 지나는 자리 (12시 조금 뒤)
            Vector3 Spot(float progress)
            {
                const float turn = 0.05f * 2f * Mathf.PI;
                float radius = Mathf.Lerp(startRadius, endRadius, progress) * gauge.bounds.extents.y;
                return gauge.transform.position + new Vector3(Mathf.Sin(turn), Mathf.Cos(turn)) * radius;
            }

            void AssertSame(Color expected, Color seen, string message)
            {
                Assert.AreEqual(expected.r, seen.r, 0.03f, message);
                Assert.AreEqual(expected.g, seen.g, 0.03f, message);
                Assert.AreEqual(expected.b, seen.b, 0.03f, message);
            }

            sheet.BeginAnswerPhase();
            tip.position = choice.Center;
            float last = 0f;
            foreach (float charge in new[] { 0.1f, 0.5f, 0.9f })
            {
                while (sheet.HoldProgress < charge) sheet.Tick(0.02f);
                float progress = Charged(choice);
                Color seen = ColorOnScreen(Spot(progress)), left = ColorOnScreen(Spot(last));
                gauge.enabled = false;
                Color behind = ColorOnScreen(Spot(progress)), leftBehind = ColorOnScreen(Spot(last));
                gauge.enabled = true;

                AssertSame(Color.Lerp(behind.linear, color.linear, Mathf.Lerp(startAlpha, 1f, progress)).gamma, seen, $"{charge}");
                if (last > 0f) AssertSame(leftBehind, left, $"{charge}: 지나온 자리에는 남지 않아야 한다");
                last = progress;
            }
        }

        [Test]
        public void Circle_UsesTheSamePixelsAsItsNumber_AndTheGaugeCoversIt()
        {
            Begin(new[] { Question() });
            Transform choice = Blocks[0].Choices[0].transform;
            var ring = choice.Find("Ring").GetComponent<SpriteRenderer>();
            var gauge = choice.Find("Gauge").GetComponent<SpriteRenderer>();
            Material material = gauge.sharedMaterial;
            float fontPixel = choice.Find("Number").GetComponent<TMPro.TMP_Text>().fontSize * 0.1f / 12f; // Mona12는 12픽셀 폰트이고 글자 크기 10이 월드 1이다.
            Assert.AreEqual(fontPixel, ring.transform.lossyScale.x / ring.sprite.pixelsPerUnit, 1e-4f, "동그라미");
            Assert.AreEqual(fontPixel, gauge.bounds.size.x / material.GetFloat("_Pixels"), 1e-4f, "조준원");
            Assert.AreEqual(FilterMode.Point, ring.sprite.texture.filterMode);

            // 동그라미의 모든 픽셀이 다 조여든 조준원이 칠하는 범위 안에 있어야 다 찼을 때 검은 선이 남지 않는다.
            var image = new Texture2D(2, 2);
            created.Add(image);
            image.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(ring.sprite)));
            float half = material.GetFloat("_Pixels") / 2f, radius = material.GetFloat("_Radius") * half, reach = material.GetFloat("_Thickness") * half / 2f;
            int inked = 0, center = image.width / 2;
            for (int y = 0; y < image.height; y++)
                for (int x = 0; x < image.width; x++)
                {
                    if (image.GetPixel(x, y).a < 0.5f) continue;
                    inked++;
                    Assert.LessOrEqual(Mathf.Abs(new Vector2(x - center, y - center).magnitude - radius), reach, $"({x}, {y})");
                }
            Assert.Greater(inked, 60);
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
            Assert.AreEqual(0f, Burst(choice));
            Assert.IsFalse(Checked(choice), "확정되기 전에 체크가 보이면 안 된다");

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
            Assert.AreEqual(1f, Burst(chosen), "조준원은 사라져야 한다");
            Assert.IsTrue(Checked(chosen), "고른 답에 체크가 남아야 한다");
            Assert.IsFalse(Checked(other));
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
        public void Grade_AppearsRightAfterEachAnswer_AndStays()
        {
            Effects();
            int graded = 0;
            float waited = 0f;
            bool finished = false;
            sheet.AnswerConfirmed += _ =>
            {
                waited = 0f;
                Assert.AreEqual(graded, sheet.QuestionIndex);
            };
            sheet.QuestionGraded += r =>
            {
                Assert.AreEqual(graded, r.QuestionIndex);
                Assert.Less(waited, 0.6f, "답이 확정되면 바로 채점해야 한다");
                graded++;
            };
            sheet.ExamFinished += _ => finished = true;
            Begin(new[] { Question(), Question(), Question() });

            string[] expected = { "O--", "OX-", "OXO" };
            for (int i = 0; i < 3; i++)
            {
                sheet.BeginAnswerPhase();
                tip.position = i == 1 ? sheet.StudentTargetPosition : sheet.CorrectPosition;
                RunUntil(() => { waited += Step; return graded == i + 1; });
                Assert.AreEqual(expected[i], Grades());
                Assert.IsFalse(sheet.IsQuestionReady);
                Assert.IsFalse(finished, "마지막 채점을 보여준 뒤에 끝나야 한다");
                tip.position = Outside;
                if (i < 2) RunUntil(() => sheet.IsQuestionReady);
            }
            RunUntil(() => finished);
            Assert.AreEqual("OXO", Grades());
            Assert.IsTrue(Blocks[1].Choices[1].IsMarked, "고른 답이 남아 있어야 한다");
        }

        [Test]
        public void Grading_StaysOnTheQuestion_UntilItsMarkIsDrawn()
        {
            Effects();
            const float step = 0.02f;
            int graded = 0;
            bool finished = false;
            float drawing = 0f;
            void AssertDrawn()
            {
                if (graded > 0) Assert.Greater(drawing, 0.4f, "표시를 다 긋기 전에 넘어간다");
            }
            sheet.QuestionGraded += r =>
            {
                graded++;
                drawing = 0f;
                Assert.AreEqual(5f, Eye.orthographicSize, 1e-3f, "풀 때와 같은 크기로 확대되어야 한다");
                Assert.AreEqual(0f, Vector2.Distance(Blocks[r.QuestionIndex].transform.position, eye.transform.position), 1e-3f);
                tip.position = Outside;
            };
            sheet.QuestionMoveStarted += (_, _) => AssertDrawn();
            sheet.ExamFinished += _ =>
            {
                AssertDrawn();
                finished = true;
            };
            Begin(new[] { Question(), Question(), Question() });
            for (int i = 0; i < 2000 && !finished; i++)
            {
                if (sheet.IsQuestionReady)
                {
                    sheet.BeginAnswerPhase();
                    tip.position = sheet.QuestionIndex == 1 ? sheet.StudentTargetPosition : sheet.CorrectPosition;
                }
                sheet.Tick(step);
                drawing += step;
            }
            Assert.IsTrue(finished);
            Assert.AreEqual(3, graded);
            Assert.AreEqual("OXO", Grades());
        }

        // 보상을 고르는 동안에도 채점은 보여주고, 다 고른 뒤에 한 번만 넘어갈 준비를 알린다.
        [Test]
        public void PausedTransition_StillGrades_AndGetsReadyOnce([Values(0.1f, 2f)] float pause)
        {
            Effects();
            int graded = 0, ready = 0;
            sheet.AnswerConfirmed += _ => sheet.PauseTransition();
            sheet.QuestionGraded += _ => graded++;
            sheet.TransitionReady += () => ready++;
            Begin(new[] { Question(), Question() });
            sheet.BeginAnswerPhase();
            tip.position = sheet.CorrectPosition;
            RunUntil(() => sheet.TransitionPaused);
            tip.position = Outside;
            Run(pause);
            Assert.AreEqual(0, ready);
            Assert.AreEqual(0, sheet.QuestionIndex, "멈춘 동안 다음 문제로 넘어간다");
            sheet.ResumeTransition();
            RunUntil(() => sheet.IsQuestionReady);
            Assert.AreEqual(1, sheet.QuestionIndex);
            Assert.AreEqual(1, graded);
            Assert.AreEqual(1, ready);
        }

        [Test]
        public void Marks_PlayOneHandwritingToTheEnd_AndVaryEachTime()
        {
            Begin(new[] { Question() });
            var marks = new[] { Check(Blocks[0].Choices[0]), Blocks[0].transform.Find("CorrectMark").GetComponent<MarkAnimation>(), Blocks[0].transform.Find("WrongMark").GetComponent<MarkAnimation>() };
            var sheets = new[] { "answer-tick", "grade-circle", "grade-slash" };
            for (int m = 0; m < 3; m++)
            {
                var image = marks[m].GetComponent<SpriteRenderer>();
                var ends = new HashSet<string>();
                for (int n = 0; n < 150; n++)
                {
                    marks[m].Play();
                    for (int frame = 0; frame < 14; frame++)
                    {
                        string[] parts = image.sprite.name.Split('_'); // 이름_필체_순서
                        Assert.AreEqual(sheets[m], parts[0]);
                        Assert.AreEqual(Mathf.Min(frame, 10), int.Parse(parts[2]));
                        marks[m].Tick(1.001f / 30f);
                    }
                    ends.Add(image.sprite.name);
                }
                Assert.AreEqual(8, ends.Count, sheets[m]);
            }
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
                if (i > 0) Assert.AreEqual(Blocks[i - 1].transform.position.y - 10.5f, p.y, 1e-3f);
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
            float step = view.MoveDuration / 10f + 1e-4f;
            for (int i = 0; i < 10; i++)
            {
                arrived = view.Tick(step);
                Assert.AreEqual(5f, Eye.orthographicSize, 1e-3f, "문제끼리 이동할 때는 크기가 그대로여야 한다");
                float gone = Vector2.Distance(from, Eye.transform.position) / Vector2.Distance(from, to);
                if (i == 2) Assert.Greater(gone, 0.5f, "초반에 절반 넘게 이동해야 한다");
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
            Assert.IsFalse(MarkVisible(block, correct ? "WrongMark" : "CorrectMark"));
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
            Assert.AreEqual(0f, last, 1e-4f, "시험이 끝날 때는 멎어 있어야 한다");
        }

        // 구김은 문제 한 칸마다 깨끗한 줄에서 이어지므로, 종이 길이가 칸 단위로 맞으면 어디서도 잘리지 않는다.
        [Test]
        public void Paper_RepeatsItsPicture_WithoutStretchingOrCuttingCreases([Values(3, 7, 10, 14)] int count)
        {
            var exam = new List<QuestionData>();
            for (int i = 0; i < count; i++) exam.Add(Question());
            sheet.StartExam(exam);

            var paper = sheet.transform.Find("Page/Paper").GetComponent<SpriteRenderer>();
            Sprite sprite = paper.sprite;
            Assert.AreEqual(SpriteDrawMode.Tiled, paper.drawMode);
            Assert.AreEqual(Vector3.one, paper.transform.lossyScale);
            Assert.AreEqual(paper.size.x, sprite.bounds.size.x, 1e-3f, "가로는 그림 한 장과 같아야 한다");
            Assert.AreEqual(FilterMode.Point, sprite.texture.filterMode);

            const float cell = 70f; // 문제 한 칸의 픽셀 수
            float bottom = sprite.border.y, top = sprite.border.w, middle = paper.size.y * sprite.pixelsPerUnit - bottom - top;
            Assert.AreEqual(Mathf.Round(middle / cell), middle / cell, 1e-3f, "가운데가 칸 단위로 끝나야 한다");

            var image = new Texture2D(2, 2);
            created.Add(image);
            image.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(sprite)));
            Assert.AreEqual(image.height, sprite.texture.height, "가져올 때 줄어들면 안 된다");
            int first = image.height - 1 - (int)top;
            for (int y = first; y > bottom; y -= (int)cell)
                Assert.AreEqual(image.GetPixels(0, first, image.width, 1), image.GetPixels(0, y, image.width, 1), $"{y}번째 줄에 구김이 걸쳐 있다");
        }

        // 순서가 같으면 카메라와의 거리로 정해져서, 원근 카메라에서는 그림자가 종이를 덮을 수 있다.
        [Test]
        public void Shadow_IsAlwaysDrawnBehindThePaper()
        {
            var paper = sheet.transform.Find("Page/Paper").GetComponent<SpriteRenderer>();
            var shadow = sheet.transform.Find("Page/Shadow").GetComponent<SpriteRenderer>();
            Assert.AreEqual(paper.sortingLayerID, shadow.sortingLayerID);
            Assert.Less(shadow.sortingOrder, paper.sortingOrder);
        }

        [Test]
        public void PenSound_PlaysForTheCheckAndEachGrade()
        {
            Effects();
            var pen = sheet.GetComponent<AudioSource>();
            var played = new List<string>();
            sheet.AnswerConfirmed += _ => played.Add(pen.clip.name);
            sheet.QuestionGraded += _ => played.Add(pen.clip.name);
            Begin(new[] { Question(), Question() });
            Assert.IsNull(pen.clip, "답을 고르기 전에는 소리가 나면 안 된다");
            Answer(true);
            Answer(false);
            RunUntil(() => played.Count == 4);
            Assert.AreEqual(new[] { "AnswerCheck", "GradeCircle", "AnswerCheck", "GradeSlash" }, played);
            Assert.IsFalse(pen.playOnAwake);
            Assert.IsFalse(pen.loop);
            Assert.AreEqual(0f, pen.spatialBlend, "카메라 위치와 상관없이 같은 크기로 들려야 한다");
        }

        [TestCase(true)]
        [TestCase(false)]
        public void FillSound_FollowsTheGauge_ForRightAndWrongAlike(bool correct)
        {
            ExamEffects effects = Effects();
            var fill = sheet.GetComponents<AudioSource>()[1];
            void Fill(float seconds)
            {
                Run(seconds);
                effects.Tick(Step);
            }
            Begin(new[] { Question(), Question() });
            sheet.BeginAnswerPhase();
            tip.position = correct ? sheet.CorrectPosition : sheet.StudentTargetPosition;
            Fill(0.1f);
            Assert.IsFalse(fill.isPlaying, "스치기만 했을 때는 나지 않아야 한다");
            Fill(0.9f);
            Assert.IsTrue(fill.isPlaying);
            Assert.AreEqual("PencilFill", fill.clip.name);
            Assert.AreEqual(Mathf.Lerp(0.9f, 1.6f, 1f / 3f), fill.pitch, 0.01f);
            float quiet = fill.volume;
            Fill(1f);
            Assert.AreEqual(Mathf.Lerp(0.9f, 1.6f, 2f / 3f), fill.pitch, 0.01f);
            Assert.Greater(fill.volume, quiet);

            effects.Tick(0f);
            Assert.IsFalse(fill.isPlaying, "게임이 멈추면 소리도 멈춰야 한다");
            Fill(0.1f);
            Assert.IsTrue(fill.isPlaying);

            tip.position = Outside;
            Fill(0.1f);
            Assert.IsFalse(fill.isPlaying, "원을 벗어나면 멈춰야 한다");
            tip.position = correct ? sheet.CorrectPosition : sheet.StudentTargetPosition;
            Fill(0.1f);
            Assert.Greater(fill.pitch, 1.3f, "다시 올리면 남은 게이지에서 이어져야 한다");
            Fill(1.2f);
            Assert.IsFalse(sheet.IsQuestionReady, "답이 확정되어야 한다");
            Assert.IsFalse(fill.isPlaying, "확정되면 멈춰야 한다");
            Assert.IsTrue(fill.loop);
            Assert.IsFalse(fill.playOnAwake);
            Assert.AreEqual(0f, fill.spatialBlend);
        }

        [Test]
        public void Restart_WhileGrading_StartsClean()
        {
            Effects();
            int graded = 0;
            sheet.QuestionGraded += _ => graded++;
            Begin(new[] { Question(), Question(), Question() });
            sheet.BeginAnswerPhase();
            tip.position = sheet.CorrectPosition;
            RunUntil(() => graded > 0);
            Assert.AreEqual("O--", Grades());
            tip.position = Outside;

            graded = 0;
            Begin(new[] { Question(), Question() });
            Run(3f);
            Assert.AreEqual(0, graded);
            Assert.AreEqual("---", Grades());
            Assert.IsFalse(Blocks[0].Choices[0].IsMarked);
            foreach (AnswerChoice c in Blocks[0].Choices) Assert.IsFalse(Checked(c), "지난 시험의 체크가 남아 있다");
            Assert.AreEqual(0f, Charged(Blocks[0].Choices[0]));
            Assert.AreEqual(2, sheet.GetComponentsInChildren<QuestionBlock>().Length);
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
        public void Table_StaysInPlaceUnderThePaper_WhileTheCameraMoves()
        {
            var view = new SerializedObject(sheet.GetComponent<ExamCamera>());
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath("Assets/OHY/Art_OHY/Desk_Background-Sheet.png"))
            {
                if (o.name.EndsWith("_DeskTile")) view.FindProperty("tableSprite").objectReferenceValue = o;
                if (o.name.EndsWith("_FloorTile")) view.FindProperty("floorSprite").objectReferenceValue = o;
            }
            view.ApplyModifiedPropertiesWithoutUndo();

            sheet.StartExam(new[] { Question(), Question(), Question() });
            var desk = sheet.transform.Find("Desk").GetComponent<SpriteRenderer>();
            var floor = desk.transform.Find("Floor").GetComponent<SpriteRenderer>();
            Rect paper = sheet.Page.Area;
            Bounds table = desk.bounds, ground = floor.bounds;
            Assert.AreEqual(60f, table.size.x, 0.01f);
            Assert.AreEqual(paper.yMax + 2f, table.max.y, 0.01f);
            Assert.Less(table.min.y, Eye.transform.position.y - Eye.orthographicSize, "물러났을 때 책상의 아래쪽 끝이 보인다");
            Assert.Greater(ground.size.x, Eye.orthographicSize * Eye.aspect * 2f, "물러났을 때 바닥이 모자란다");
            Assert.Less(floor.sortingOrder, desk.sortingOrder);

            Run(2.5f);
            Assert.AreEqual(table, desk.bounds, "카메라가 움직여도 책상은 그대로 있어야 한다");
            Assert.AreEqual(ground, floor.bounds);

            sheet.StartExam(new[] { Question() });
            Assert.AreEqual(60f, desk.bounds.size.x, 0.01f, "시험을 다시 시작해도 책상의 폭은 같아야 한다");
            Assert.AreEqual(sheet.Page.Area.yMax + 2f, desk.bounds.max.y, 0.01f);

            // 긴 시험지로 바꾸고 물러난 만큼 키우면 화면에서는 바꾸기 전과 같은 자리, 같은 크기여야 한다.
            var camera = sheet.GetComponent<ExamCamera>();
            float before = camera.WholeSize(sheet.Page.Area);
            Vector2 topBefore = ((Vector2)desk.bounds.max - sheet.Page.Area.center) / before;
            sheet.StartExam(new[] { Question(), Question(), Question() });
            float after = camera.WholeSize(sheet.Page.Area);
            camera.ScaleTable(after / before);
            Vector2 topAfter = ((Vector2)desk.bounds.max - sheet.Page.Area.center) / after;
            Assert.AreEqual(0f, Vector2.Distance(topBefore, topAfter), 1e-3f);
            camera.ScaleTable(1f);
            Assert.AreEqual(60f, desk.bounds.size.x, 0.01f);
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
