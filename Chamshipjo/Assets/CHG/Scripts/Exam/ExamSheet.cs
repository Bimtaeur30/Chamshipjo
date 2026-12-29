using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Exam
{
    /// <summary>
    /// 시험 진행. 전체 시험지를 보여준 뒤 한 문제씩 확대해 연필 끝으로 답을 확정하고,
    /// 확정되면 그 자리에서 바로 채점한 뒤 다음 문제로 넘어간다.
    ///
    /// 연결 방법
    ///  - 연필: PencilTip에 연필 끝 Transform을 넣는다. 학생이 노리는 위치는 StudentTargetPosition.
    ///  - 페이즈: StartExam()으로 시작한다. QuestionShown(문제가 화면에 도착함)이 올 때마다
    ///           보스 패턴을 진행하고, 끝나면 BeginAnswerPhase()를 부른다.
    ///           답이 확정되면 AnswerConfirmed가 오고 답안 페이즈는 자동으로 끝난다.
    ///  - 채점: 답이 확정되고 곧 QuestionGraded가 온다. 마지막 문제까지 채점하면 ExamFinished가 총점과 함께 온다.
    ///           시험지에는 점수를 쓰지 않는다. 점수는 결과 화면에서 보여준다.
    /// </summary>
    public class ExamSheet : MonoBehaviour
    {
        enum Step { Idle, Intro, MovingToQuestion, Question, Answered, Graded }

        [Header("문제")]
        [Tooltip("낼 수 있는 모든 문제. 시험마다 여기서 겹치지 않게 뽑는다.")]
        [SerializeField] List<QuestionData> questions = new();
        [Tooltip("한 시험에 나오는 문제 수")]
        [SerializeField, Min(1)] int questionsPerExam = 10;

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
        [Tooltip("답이 확정되고 채점 표시를 긋기까지의 시간(초). 고른 답에 체크를 긋는 시간이다.")]
        [SerializeField, Min(0f)] float gradeDelay = 0.35f;
        [Tooltip("채점 표시를 긋기 시작하고 다음 문제로 내려가기까지의 시간(초). 표시를 긋는 시간(약 0.4초)도 들어간다.")]
        [SerializeField, Min(0f)] float nextQuestionDelay = 0.7f;

        [Header("표시")]
        [SerializeField] ExamPage page;
        [SerializeField] ExamCamera view;

        readonly List<QuestionData> activeQuestions = new();
        readonly List<int> studentIndices = new();
        Step step;
        float waitTimer;

        /// <summary>시험이 시작됨. 아직 전체 시험지가 보이는 상태.</summary>
        public event Action ExamStarted;
        /// <summary>카메라가 문제로 움직이기 시작함 (문제 인덱스, 도착할 때까지 걸리는 시간(초))</summary>
        public event Action<int, float> QuestionMoveStarted;
        /// <summary>카메라가 문제에 도착해 풀 준비가 됨 (문제 인덱스, 0부터)</summary>
        public event Action<int> QuestionShown;
        /// <summary>답이 확정됨. 맞았는지는 바로 뒤에 오는 QuestionGraded 때 보여준다.</summary>
        public event Action<AnswerResult> AnswerConfirmed;
        public event Action TransitionReady;
        public bool TransitionPaused { get; private set; }
        public ExamPage Page => page;

        public void PauseTransition()
        {
            if (step is Step.Answered or Step.Graded) TransitionPaused = true;
        }

        public void ResumeTransition()
        {
            if (!TransitionPaused) return;
            TransitionPaused = false;
            // 아직 채점 전이면 채점한 뒤에 알린다.
            if (step == Step.Graded) TransitionReady?.Invoke();
        }
        /// <summary>방금 푼 문제를 채점함. 채점 표시는 이때 긋는다.</summary>
        public event Action<AnswerResult> QuestionGraded;
        /// <summary>마지막 문제의 채점까지 다 보여줌 (총점)</summary>
        public event Action<int> ExamFinished;

        /// <summary>시작 컷신이 전체 시험지를 보여주는 단계를 붙들고 있는지</summary>
        public bool IntroHeld { get; private set; }

        /// <summary>EndIntro를 부를 때까지 1번 문제로 가지 않는다. 그동안 카메라는 부른 쪽이 움직인다. ExamStarted 때 부른다.</summary>
        public void HoldIntro() => IntroHeld = step == Step.Intro;

        /// <param name="atQuestion">카메라가 벌써 1번 문제에 가 있으면 기다리지 않고 바로 시작한다.</param>
        public void EndIntro(bool atQuestion)
        {
            if (!IntroHeld) return;
            IntroHeld = false;
            GoToQuestion(0);
            if (atQuestion) view.Tick(view.MoveDuration);
        }

        public Transform PencilTip { get => pencilTip; set => pencilTip = value; }
        public bool IsRunning => step != Step.Idle;
        public bool IsAnswerPhase { get; private set; }
        /// <summary>카메라가 멈춰 있고 문제를 풀 수 있는 상태인지</summary>
        public bool IsQuestionReady => step == Step.Question;
        /// <summary>연필 끝이 올라가 있는 원이 찬 정도 (0~1). 원 밖에 있으면 0.</summary>
        public Func<bool, float, float> AdjustHoldDuration { get; set; }
        public float HoldProgress { get; private set; }
        public int QuestionIndex { get; private set; }
        public int QuestionCount => activeQuestions.Count;
        public ExamScore Score { get; private set; }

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
        public Vector2 StudentTargetPosition => CurrentBlock.Choices[studentIndices[QuestionIndex]].Center;
        /// <summary>실제 정답 원의 중심. QuestionShown 이후 답이 확정될 때까지 고정된다.</summary>
        public Vector2 CorrectPosition => CurrentBlock.Choices[CurrentQuestion.CorrectIndex].Center;

        void Update() => Tick(Time.deltaTime);

        /// <summary>문제 목록에서 무작위로 뽑아 시작한다. 부를 때마다 문제와 순서가 달라진다.</summary>
        public void StartExam() => StartExam(Draw().Take(questionsPerExam));

        // 한 시험에서 모든 무기를 만날 수 있게, 무기 글자가 서로 다른 문제를 하나씩 먼저 낸다.
        IEnumerable<QuestionData> Draw()
        {
            List<QuestionData> shuffled = questions.OrderBy(_ => Random.value).ToList();
            List<QuestionData> first = shuffled.Where(q => q != null && !string.IsNullOrEmpty(q.weaponLetter))
                .GroupBy(q => q.weaponLetter).Select(group => group.First()).ToList();
            List<QuestionData> drawn = first.Concat(shuffled.Where(q => !first.Contains(q))).ToList();

            // 피해야 하는 배치의 자리에 걸린 문제는 뒤에 남은 다른 문제와 바꾼다.
            int count = Mathf.Min(questionsPerExam, drawn.Count);
            for (int i = 0; i < count; i++)
            {
                ChoiceLayout layout = page.LayoutOf(i, count);
                if (drawn[i] == null || (drawn[i].avoidLayouts & layout) == 0) continue;
                int other = drawn.FindIndex(i + 1, q => q != null && (q.avoidLayouts & layout) == 0);
                if (other >= 0) (drawn[i], drawn[other]) = (drawn[other], drawn[i]);
            }
            return drawn;
        }

        /// <summary>정해진 문제를 순서대로 낸다.</summary>
        public void StartExam(IEnumerable<QuestionData> examQuestions)
        {
            TransitionPaused = false;
            IntroHeld = false;
            step = Step.Idle;
            IsAnswerPhase = false;

            // 잘못된 문제 하나 때문에 시험이 멈추지 않도록 건너뛴다.
            activeQuestions.Clear();
            studentIndices.Clear();
            foreach (QuestionData question in examQuestions)
            {
                if (question == null)
                    Debug.LogError("[시험지] 비어 있는 문제 칸을 건너뜁니다.", this);
                else if (!question.IsValid(out string error))
                    Debug.LogError($"[시험지] {question.name}을(를) 건너뜁니다: {error}", question);
                else
                {
                    activeQuestions.Add(question);
                    studentIndices.Add(question.PickStudentIndex());
                }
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
                    if (IntroHeld) break;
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
                    if (waitTimer <= 0f) Grade();
                    break;

                case Step.Graded:
                    if (TransitionPaused) break;
                    waitTimer -= deltaTime;
                    if (waitTimer > 0f) break;
                    if (QuestionIndex + 1 < activeQuestions.Count)
                    {
                        GoToQuestion(QuestionIndex + 1);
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
            QuestionMoveStarted?.Invoke(index, view.MoveDuration);
        }

        void Grade()
        {
            waitTimer = nextQuestionDelay;
            step = Step.Graded;
            QuestionGraded?.Invoke(Score.Results[QuestionIndex]);
            if (!TransitionPaused) TransitionReady?.Invoke();
        }

        void Judge(float deltaTime)
        {
            Vector2 tip = pencilTip.position;
            IReadOnlyList<AnswerChoice> choices = CurrentBlock.Choices;
            for (int i = 0; i < CurrentQuestion.choices.Length; i++)
            {
                bool inside = choices[i].Contains(tip);
                float duration = AdjustHoldDuration?.Invoke(i == CurrentQuestion.CorrectIndex, holdDuration) ?? holdDuration;
                if (choices[i].TickHold(inside, deltaTime, duration, drainRate))
                {
                    Confirm(i);
                    return;
                }

                if (inside) HoldProgress = choices[i].HeldTime / duration;
            }
        }

        void Confirm(int chosenIndex)
        {
            // 이벤트를 받은 쪽이 곧바로 BeginAnswerPhase를 불러도 되도록 상태를 먼저 바꾼다.
            IsAnswerPhase = false;
            waitTimer = gradeDelay;
            step = Step.Answered;
            CurrentBlock.Mark(chosenIndex);

            var result = new AnswerResult(QuestionIndex, chosenIndex, CurrentQuestion.CorrectIndex);
            Score.Add(result);
            AnswerConfirmed?.Invoke(result);
        }
    }
}
