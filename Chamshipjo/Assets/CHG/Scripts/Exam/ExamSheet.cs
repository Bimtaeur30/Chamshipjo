using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Exam
{
    /// <summary>
    /// 시험 진행. 전체 시험지를 보여준 뒤 한 문제씩 확대해 연필 끝으로 답을 확정하고,
    /// 다 풀면 전체 시험지로 돌아와 한 문제씩 채점한다.
    ///
    /// 연결 방법
    ///  - 연필: PencilTip에 연필 끝 Transform을 넣는다. 학생이 노리는 위치는 StudentTargetPosition.
    ///  - 페이즈: StartExam()으로 시작한다. QuestionShown(문제가 화면에 도착함)이 올 때마다
    ///           보스 패턴을 진행하고, 끝나면 BeginAnswerPhase()를 부른다.
    ///           답이 확정되면 AnswerConfirmed가 오고 답안 페이즈는 자동으로 끝난다.
    ///  - 채점: 마지막 문제까지 풀면 QuestionGraded가 한 문제씩 오고, 끝나면 ExamFinished가 온다.
    /// </summary>
    public class ExamSheet : MonoBehaviour
    {
        enum Step { Idle, Intro, MovingToQuestion, Question, Answered, MovingToResult, Grading }

        [Header("문제")]
        [SerializeField] List<QuestionData> questions = new();

        [Header("판정")]
        [Tooltip("연필 끝 Transform")]
        [SerializeField] Transform pencilTip;
        [Tooltip("확정까지 원 안에 머물러야 하는 시간(초)")]
        [SerializeField, Min(0.1f)] float holdDuration = 3f;
        [Tooltip("원을 벗어났을 때 1초당 줄어드는 시간(초). 1이면 찬 속도 그대로 줄어든다.")]
        [SerializeField, Min(0f)] float drainRate = 1f;

        [Header("진행")]
        [Tooltip("시작할 때 전체 시험지를 보여주는 시간(초)")]
        [SerializeField, Min(0f)] float introDuration = 1f;
        [Tooltip("확정 후 마킹을 보여주고 아래로 내려가기까지의 시간(초)")]
        [SerializeField, Min(0f)] float nextQuestionDelay = 0.6f;
        [Tooltip("다 푼 뒤 한 문제씩 채점하는 간격(초)")]
        [SerializeField, Min(0f)] float gradeInterval = 0.8f;

        [Header("표시")]
        [SerializeField] ExamPage page;
        [SerializeField] ExamCamera view;
        [Tooltip("비워 두면 PC에 설치된 바탕체(없으면 맑은 고딕)를 쓴다. 빌드 전에 배포 가능한 한글 폰트를 넣을 것.")]
        [SerializeField] TMP_FontAsset font;
        [Tooltip("큰 제목 글꼴. 비워 두면 PC에 설치된 맑은 고딕 굵은 글꼴을 쓴다.")]
        [SerializeField] TMP_FontAsset titleFont;
        [SerializeField] TMP_Text titleText;

        readonly List<QuestionData> activeQuestions = new();
        Step step;
        float waitTimer;
        int gradedCount;

        /// <summary>시험이 시작됨. 아직 전체 시험지가 보이는 상태.</summary>
        public event Action ExamStarted;
        /// <summary>카메라가 문제에 도착해 풀 준비가 됨 (문제 인덱스, 0부터)</summary>
        public event Action<int> QuestionShown;
        /// <summary>답이 확정됨. 정답 여부(IsCorrect)는 채점 전까지 플레이어에게 보여주지 않는다.</summary>
        public event Action<AnswerResult> AnswerConfirmed;
        /// <summary>다 푼 뒤 전체 시험지에서 한 문제를 채점함. 1번부터 차례로 온다.</summary>
        public event Action<AnswerResult> QuestionGraded;
        /// <summary>마지막 문제까지 채점이 끝남 (총점)</summary>
        public event Action<int> ExamFinished;

        public Transform PencilTip { get => pencilTip; set => pencilTip = value; }
        public bool IsRunning => step != Step.Idle;
        public bool IsAnswerPhase { get; private set; }
        /// <summary>카메라가 멈춰 있고 문제를 풀 수 있는 상태인지</summary>
        public bool IsQuestionReady => step == Step.Question;
        /// <summary>연필 끝이 올라가 있는 원이 찬 정도 (0~1). 원 밖에 있으면 0.</summary>
        public float HoldProgress { get; private set; }
        public int QuestionIndex { get; private set; }
        public int QuestionCount => activeQuestions.Count;
        public ExamScore Score { get; private set; }
        public TMP_FontAsset Font => font;

        public QuestionData CurrentQuestion => IsRunning ? activeQuestions[QuestionIndex] : null;
        /// <summary>시험지 위의 문제 칸. 순서는 문제 인덱스와 같다.</summary>
        public IReadOnlyList<QuestionBlock> Blocks => page.Blocks;
        /// <summary>지금 풀고 있는 문제 칸</summary>
        public QuestionBlock CurrentBlock => Blocks[QuestionIndex];
        /// <summary>
        /// 지금 문제를 풀 때 화면에 보이는 영역 (월드 좌표). 문제마다 위치가 다르므로 플레이어와 보스의 활동 범위를 여기에 맞춘다.
        /// 카메라가 이동하기 시작할 때 다음 문제의 영역으로 바뀐다.
        /// </summary>
        public Rect QuestionArea => view.QuestionArea(CurrentBlock.transform.position);
        /// <summary>학생이 연필을 옮기려는 오답 원의 중심. QuestionShown 이후 답이 확정될 때까지 고정된다.</summary>
        public Vector2 StudentTargetPosition => CurrentBlock.Choices[CurrentQuestion.StudentIndex].Center;
        /// <summary>실제 정답 원의 중심. QuestionShown 이후 답이 확정될 때까지 고정된다.</summary>
        public Vector2 CorrectPosition => CurrentBlock.Choices[CurrentQuestion.CorrectIndex].Center;

        void Update() => Tick(Time.deltaTime);

        public void StartExam() => StartExam(questions);

        public void StartExam(IEnumerable<QuestionData> examQuestions)
        {
            step = Step.Idle;
            IsAnswerPhase = false;

            // 잘못된 문제 하나 때문에 시험이 멈추지 않도록 건너뛴다.
            activeQuestions.Clear();
            foreach (QuestionData question in examQuestions)
            {
                if (question == null)
                    Debug.LogError("[시험지] 비어 있는 문제 칸을 건너뜁니다.", this);
                else if (!question.IsValid(out string error))
                    Debug.LogError($"[시험지] {question.name}을(를) 건너뜁니다: {error}", question);
                else
                    activeQuestions.Add(question);
            }

            if (activeQuestions.Count == 0)
            {
                Debug.LogError("[시험지] 출제할 문제가 없습니다.", this);
                return;
            }

            if (view.Target == null)
            {
                Debug.LogError("[시험지] 시험지를 비출 카메라가 없습니다. 카메라에 MainCamera 태그를 달거나 ExamCamera에 넣어 주세요.", this);
                return;
            }

            Score = new ExamScore(activeQuestions.Count);
            QuestionIndex = 0;
            page.Build(activeQuestions);
            ApplyFont();
            view.SnapToWhole(page.Area);
            waitTimer = introDuration;
            step = Step.Intro;
            ExamStarted?.Invoke();
        }

        /// <summary>답안 선택 시작. 카메라가 움직이는 중에 불러도 문제가 도착한 뒤부터 판정한다.</summary>
        public void BeginAnswerPhase()
        {
            if (IsRunning) IsAnswerPhase = true;
        }

        /// <summary>답을 확정하지 않고 답안 선택을 중단한다.</summary>
        public void EndAnswerPhase()
        {
            IsAnswerPhase = false;
            // 이미 확정된 뒤라면 칠한 답은 남겨 둔다.
            if (step == Step.Question) CurrentBlock.ResetHolds();
        }

        /// <summary>한 프레임 진행. 평소에는 Update가 부른다.</summary>
        public void Tick(float deltaTime)
        {
            HoldProgress = 0f;
            switch (step)
            {
                case Step.Intro:
                    waitTimer -= deltaTime;
                    if (waitTimer <= 0f) GoToQuestion(0);
                    break;

                case Step.MovingToQuestion:
                    if (!view.Tick(deltaTime)) break;
                    step = Step.Question;
                    QuestionShown?.Invoke(QuestionIndex);
                    break;

                case Step.Question:
                    if (IsAnswerPhase && pencilTip != null) Judge(deltaTime);
                    break;

                case Step.Answered:
                    waitTimer -= deltaTime;
                    if (waitTimer > 0f) break;
                    if (QuestionIndex + 1 < activeQuestions.Count)
                    {
                        GoToQuestion(QuestionIndex + 1);
                    }
                    else
                    {
                        view.MoveToWhole(page.Area);
                        step = Step.MovingToResult;
                    }
                    break;

                case Step.MovingToResult:
                    if (!view.Tick(deltaTime)) break;
                    gradedCount = 0;
                    waitTimer = gradeInterval;
                    step = Step.Grading;
                    break;

                case Step.Grading:
                    waitTimer -= deltaTime;
                    if (waitTimer > 0f) break;
                    if (gradedCount < Score.Results.Count)
                    {
                        waitTimer = gradeInterval;
                        AnswerResult result = Score.Results[gradedCount];
                        gradedCount++; // ?.Invoke 안에 넣으면 듣는 쪽이 없을 때 늘어나지 않는다.
                        QuestionGraded?.Invoke(result);
                    }
                    else
                    {
                        step = Step.Idle;
                        IsAnswerPhase = false;
                        ExamFinished?.Invoke(Score.Score);
                    }
                    break;
            }
        }

        void GoToQuestion(int index)
        {
            QuestionIndex = index;
            view.MoveToQuestion(Blocks[index].transform.position);
            step = Step.MovingToQuestion;
        }

        void Judge(float deltaTime)
        {
            Vector2 tip = pencilTip.position;
            IReadOnlyList<AnswerChoice> choices = CurrentBlock.Choices;
            for (int i = 0; i < CurrentQuestion.choices.Length; i++)
            {
                bool inside = choices[i].Contains(tip);
                if (choices[i].TickHold(inside, deltaTime, holdDuration, drainRate))
                {
                    Confirm(i);
                    return;
                }

                if (inside) HoldProgress = choices[i].HeldTime / holdDuration;
            }
        }

        void Confirm(int chosenIndex)
        {
            // 이벤트를 받은 쪽이 곧바로 BeginAnswerPhase를 불러도 되도록 상태를 먼저 바꾼다.
            IsAnswerPhase = false;
            waitTimer = nextQuestionDelay;
            step = Step.Answered;
            CurrentBlock.Mark(chosenIndex);

            var result = new AnswerResult(QuestionIndex, chosenIndex, CurrentQuestion.CorrectIndex);
            Score.Add(result);
            AnswerConfirmed?.Invoke(result);
        }

        void ApplyFont()
        {
            if (font == null) font = LoadInstalledFont();
            if (font == null)
            {
                Debug.LogWarning("[시험지] 바탕체와 맑은 고딕이 모두 없습니다. ExamSheet의 Font에 한글 폰트를 넣어 주세요.", this);
                return;
            }

            foreach (TMP_Text text in GetComponentsInChildren<TMP_Text>(true)) text.font = font;

            if (titleFont == null) titleFont = TMP_FontAsset.CreateFontAsset("Malgun Gothic", "Bold");
            if (titleFont != null) titleText.font = titleFont;
        }

        static TMP_FontAsset LoadInstalledFont()
        {
            TMP_FontAsset gothic = TMP_FontAsset.CreateFontAsset("Malgun Gothic", "Regular");
            TMP_FontAsset serif = TMP_FontAsset.CreateFontAsset("Batang", "Regular");
            if (serif == null) return gothic;
            // 바탕체에 없는 글자는 맑은 고딕으로 보여준다.
            if (gothic != null) serif.fallbackFontAssetTable = new List<TMP_FontAsset> { gothic };
            return serif;
        }
    }
}
