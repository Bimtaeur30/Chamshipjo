using System.Collections;
using Chamshipjo.Boss;
using Chamshipjo.Game;
using Exam;
using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>
    /// 튜토리얼의 무대. 시험지(CHG), 보스(AJ), 요정(KTJ)을 이어 주고, 단계는 이 창구로만 게임을 움직인다.
    /// 실제 게임에서 BossExamFlow가 하는 연결을 튜토리얼에 맞게 대신한다. 두 개를 한 씬에 같이 두지 않는다.
    /// </summary>
    [RequireComponent(typeof(TutorialChoices), typeof(TutorialAttacks), typeof(TutorialControls))]
    [RequireComponent(typeof(TutorialWeapons), typeof(FreePencil))]
    public sealed class TutorialStage : MonoBehaviour
    {
        [Header("씬에 있는 것")]
        [SerializeField] ExamSheet sheet;
        [SerializeField] BossController boss;
        [SerializeField] KTJ.Player player;
        [SerializeField] TutorialMarker marker;
        [SerializeField] TutorialDoze doze;
        [Tooltip("다음 문제로 넘어갈 때 손이 종이를 밀어 올리는 연출. 게임 씬과 같은 것을 쓴다.")]
        [SerializeField] QuestionTransition transition;
        [SerializeField] TutorialPaperTurn paperTurn;

        [Header("화면")]
        [Tooltip("카메라를 눕히는 각도. 실제 게임의 BossExamFlow와 같게 둔다.")]
        [SerializeField, Range(0f, 25f)] float tiltAngle = 15f;
        [Tooltip("답이 확정될 때 화면이 흔들리는 세기.")]
        [SerializeField, Min(0f)] float confirmShake = 0.5f;

        Vector2 playerStart;
        bool finished, scored, paused;

        public TutorialChoices Choices { get; private set; }
        public TutorialAttacks Attacks { get; private set; }
        public TutorialControls Controls { get; private set; }
        public TutorialWeapons Weapons { get; private set; }
        public FreePencil Pencil { get; private set; }
        public TutorialMarker Marker => marker;
        public TutorialDoze Doze => doze;
        /// <summary>오른쪽 인게임 화면에서 짚어 줄 부분.</summary>
        public TutorialPanels Panels { get; } = new TutorialPanels();

        public Transform PlayerBody => player.transform;
        public Vector2 PlayerPosition => player.transform.position;
        /// <summary>설명할 때 짚는 요정의 자리.</summary>
        public TutorialSpot PlayerSpot => TutorialSpot.At(PlayerPosition, 1.2f);
        /// <summary>설명할 때 짚는 정답 원의 자리. 원 밑의 글자까지 들어온다.</summary>
        public TutorialSpot CorrectSpot => TutorialSpot.At(Choices.Correct.Position + new Vector2(0f, -0.45f), 1.7f);
        /// <summary>지금 문제의 답이 정해졌는지. 튜토리얼에서는 언제나 정답이다.</summary>
        public bool Confirmed { get; private set; }

        void Awake()
        {
            Choices = GetComponent<TutorialChoices>();
            Attacks = GetComponent<TutorialAttacks>();
            Controls = GetComponent<TutorialControls>();
            Weapons = GetComponent<TutorialWeapons>();
            Pencil = GetComponent<FreePencil>();

            boss.Player = player.transform;
            boss.ExternalJudge = true;
            playerStart = player.transform.position;
            gameObject.AddComponent<DeskPerspective>().Angle = tiltAngle;
        }

        void OnEnable()
        {
            sheet.QuestionShown += OnQuestionShown;
            sheet.AnswerConfirmed += OnAnswerConfirmed;
            sheet.QuestionGraded += OnQuestionGraded;
            sheet.ExamFinished += OnExamFinished;
            boss.AnsweringChanged += OnAnsweringChanged;
            transition.PlayerHeld += Controls.Hold;
        }

        void OnDisable()
        {
            sheet.QuestionShown -= OnQuestionShown;
            sheet.AnswerConfirmed -= OnAnswerConfirmed;
            sheet.QuestionGraded -= OnQuestionGraded;
            sheet.ExamFinished -= OnExamFinished;
            boss.AnsweringChanged -= OnAnsweringChanged;
            transition.PlayerHeld -= Controls.Hold;
        }

        // 보스 연출이 잠깐 늦춘 시간을 되돌리면서 멈춘 게임을 다시 움직이게 할 수 있다.
        void Update()
        {
            if (paused) Time.timeScale = 0f;
        }

        /// <summary>설명을 읽느라 게임을 멈춰 두었는지.</summary>
        public bool Paused => paused;

        /// <summary>설명을 읽는 동안 게임을 멈춘다. 때린 순간의 멈칫함이나 무기를 얻는 연출이 끝난 뒤에 멈춘다.</summary>
        public IEnumerator Pause()
        {
            while (Time.timeScale != 1f) yield return null;
            paused = true;
            Time.timeScale = 0f;
            Controls.Freeze(true);
        }

        /// <summary>멈춘 게임을 다시 움직인다.</summary>
        public void Resume()
        {
            paused = false;
            Time.timeScale = 1f;
            Controls.Freeze(false);
        }

        /// <summary>요정을 화면 밖에도 놓을 수 있게 활동 범위를 넓히고 옮긴다. FlyIn이 끝나면 원래대로 돌아온다.</summary>
        public void PutPlayer(Vector2 local)
        {
            var movement = player.GetComponent<KTJ.PlayerMovement>();
            movement.SetBounds(new Rect(boss.Arena.center - Vector2.one * 50f, Vector2.one * 100f));
            MovePlayer(At(local));
        }

        /// <summary>요정이 곡선을 그리며 날아 들어와 처음 자리에 내려앉는다.</summary>
        public IEnumerator FlyIn(Vector2 fromLocal, float seconds)
        {
            PutPlayer(fromLocal);
            Vector2 from = At(fromLocal), to = At(playerStart), bend = At(new Vector2(4f, 3.2f));
            for (float time = 0f; time < seconds; time += Time.deltaTime)
            {
                float t = PixelUIEase.InOut(time / seconds), left = 1f - t;
                MovePlayer(left * left * from + 2f * left * t * bend + t * t * to);
                yield return null;
            }
            MovePlayer(to);
            player.GetComponent<KTJ.PlayerMovement>().SetBounds(boss.Arena);
        }

        /// <summary>문제 칸의 가운데를 (0, 0)으로 보고 정한 자리.</summary>
        public Vector2 At(Vector2 local) => sheet.QuestionArea.center + local;

        /// <summary>시험지를 새로 펴고 첫 문제가 화면에 올 때까지 기다린다.</summary>
        /// <param name="letters">지문의 글자를 뽑아 무기를 얻을 수 있는지</param>
        /// <param name="score">다 풀면 점수까지 낼지. 끄면 마지막 문제를 채점한 자리에서 멈춘다.</param>
        public IEnumerator StartExam(QuestionData[] questions, bool letters, bool score)
        {
            OpenExam(questions, score);
            yield return WaitQuestion(0);
            Panels.HideStartMarker();
            if (!letters) Weapons.HideLetter();
        }

        /// <summary>펴 둔 시험지를 뒤집어 새 시험지로 바꾸고, 비켜 있던 요정이 첫 문제에 돌아올 때까지 기다린다.</summary>
        public IEnumerator TurnToExam(QuestionData[] questions, bool letters, bool score)
        {
            yield return paperTurn.Play(playerStart, () => OpenExam(questions, score));
            Panels.HideStartMarker();
            if (!letters) Weapons.HideLetter();
        }

        void OpenExam(QuestionData[] questions, bool score)
        {
            Attacks.Stop();
            Choices.Hide();
            finished = false;
            scored = score;
            sheet.enabled = true;
            sheet.PencilTip = boss.RightHand.transform;
            sheet.StartExam(questions);
        }

        public IEnumerator WaitQuestion(int index)
        {
            while (!sheet.IsQuestionReady || sheet.QuestionIndex != index) yield return null;
        }

        /// <summary>채점이 끝날 때까지 기다린다. 점수를 내는 시험이면 점수가 나올 때까지 기다린다.</summary>
        public IEnumerator WaitFinished()
        {
            while (!finished) yield return null;
        }

        /// <summary>보스의 공격 없이 답을 정할 수 있게 한다.</summary>
        public void BeginAnswer() => sheet.BeginAnswerPhase();

        /// <summary>책상을 쿵 친 것처럼 게임 화면을 흔든다.</summary>
        public void Shake(float force) => boss.NotifyImpact(force);

        /// <summary>한 단계에서 쓴 표시와 자국을 치운다.</summary>
        public void CleanUp()
        {
            marker.Hide();
            doze.Hide();
            Pencil.Stop();
            Attacks.ClearMarks();
            Controls.Protected = true;
        }

        /// <summary>하던 것을 모두 멈춘다. 멈칫하거나 멈춘 시간도 되돌린다.</summary>
        public void Halt()
        {
            paperTurn.Stop();
            CleanUp();
            Attacks.Stop();
            Choices.Hide();
            Weapons.HideLetter();
            Controls.Allow(TutorialAbility.None);
            Resume();
        }

        /// <summary>요정을 처음 자리에 처음 모습으로 돌려놓는다.</summary>
        public void ResetPlayer()
        {
            player.ResetPlayer();
            boss.MoveArea(Vector2.zero);
            player.GetComponent<KTJ.PlayerMovement>().SetBounds(boss.Arena);
            MovePlayer(playerStart);
        }

        void OnQuestionShown(int index)
        {
            Confirmed = false;
            Vector2 center = sheet.QuestionArea.center;
            Vector2 moved = center - boss.Offset;
            boss.MoveArea(center);
            player.GetComponent<KTJ.PlayerMovement>().SetBounds(boss.Arena);
            MovePlayer(PlayerPosition + moved);
            Choices.Place();
        }

        void MovePlayer(Vector2 position)
        {
            player.GetComponent<Rigidbody2D>().position = position;
            player.transform.position = position;
        }

        void OnAnsweringChanged(bool answering)
        {
            if (answering) sheet.BeginAnswerPhase();
            else sheet.EndAnswerPhase();
        }

        void OnAnswerConfirmed(AnswerResult result)
        {
            boss.NotifyImpact(confirmShake);
            Pencil.Stop();
            Attacks.Stop();
            Choices.Hide();
            Confirmed = true;
        }

        // 점수를 내지 않는 시험지는 채점 동그라미까지만 보여 주고 그 자리에서 멈춘다.
        void OnQuestionGraded(AnswerResult result)
        {
            if (scored || result.QuestionIndex < sheet.QuestionCount - 1) return;
            sheet.enabled = false;
            finished = true;
        }

        void OnExamFinished(int score) => finished = true;
    }
}
