using System.Collections.Generic;
using Chamshipjo.Boss;
using UnityEngine;
using ExamChoice = Exam.AnswerChoice;

namespace Chamshipjo.Game
{
    /// <summary>
    /// 시험지(CHG) · 보스(AJ) · 요정(KTJ)을 잇는다.
    /// 문제 도착 → 보스 패턴 페이즈 → 답안 선택 페이즈(찍기 패턴 반복) → 확정되면 다음 문제.
    /// 답 판정과 채점은 ExamSheet 가 하고, 보스는 연필을 움직이기만 한다.
    /// </summary>
    public class BossExamFlow : MonoBehaviour
    {
        [SerializeField] Exam.ExamSheet sheet;
        [SerializeField] BossController boss;
        [SerializeField] KTJ.Player player;
        [SerializeField] Sprite[] relicIcons;
        [SerializeField] Sprite heartIcon;

        [Header("선택지")]
        [Tooltip("시험지 선택지 원의 반지름 (월드 단위)")]
        [SerializeField, Min(0.1f)] float choiceRadius = 0.85f;
        [SerializeField] Sprite highlightSprite;
        [SerializeField] Material highlightMaterial;

        [Header("화면")]
        [SerializeField, Range(0f, 25f), Tooltip("카메라를 눕히는 각도. 클수록 원근이 강하다. 0이면 정면")] float tiltAngle = 10f;

        [Header("타격감")]
        [SerializeField, Min(0f), Tooltip("연필을 친 순간 멈칫하는 시간(초)")] float hitStopTime = 0.06f;

        readonly List<AnswerChoice> proxies = new();
        KTJ.PlayerWeaponController weapons;
        KTJ.RelicPickup relicPickup;
        PencilTip pencil;
        bool gameOver, hitStopping;
        Vector3 playerStart;

        void Awake()
        {
            weapons = player.GetComponent<KTJ.PlayerWeaponController>();
            boss.Player = player.transform;
            boss.ExternalJudge = true;
            gameObject.AddComponent<DeskPerspective>().Angle = tiltAngle;
        }

        void OnEnable()
        {
            sheet.AdjustHoldDuration = (correct, seconds) => player.Relics.Duration(correct, seconds);
            if (pencil) pencil.Bind(player);
            sheet.QuestionShown += OnQuestionShown;
            sheet.ExamStarted += ClearReward;
            sheet.AnswerConfirmed += OnAnswerConfirmed;
            boss.PhaseFinished += OnBossPhaseFinished;
            boss.AnsweringChanged += OnAnsweringChanged;
            weapons.Contact += OnWeaponContact;
        }

        void OnDisable()
        {
            sheet.AdjustHoldDuration = null;
            if (pencil) pencil.Bind(null);
            if (relicPickup) relicPickup.Hide();
            sheet.QuestionShown -= OnQuestionShown;
            sheet.ExamStarted -= ClearReward;
            sheet.AnswerConfirmed -= OnAnswerConfirmed;
            boss.PhaseFinished -= OnBossPhaseFinished;
            boss.AnsweringChanged -= OnAnsweringChanged;
            weapons.Contact -= OnWeaponContact;
        }

        void Start()
        {
            player.GetComponent<KTJ.PlayerMovement>().SetBounds(boss.Arena);
            pencil = boss.RightHand.GetComponent<PencilTip>();
            pencil.Bind(player);
            relicPickup = gameObject.AddComponent<KTJ.RelicPickup>();
            sheet.PencilTip = boss.RightHand.transform;
            sheet.StartExam();

            playerStart = player.transform.position;
        }

        void Retry()
        {
            if (!gameOver) return;
            boss.StopPhase();
            boss.Mood.Reset();
            if (boss.Vfx) boss.Vfx.ClearMarks();
            boss.MoveArea(Vector2.zero);
            player.GetComponent<KTJ.PlayerMovement>().SetBounds(boss.Arena);
            player.ResetPlayer();
            var body = player.GetComponent<Rigidbody2D>();
            body.position = playerStart;
            player.transform.position = playerStart;
            foreach (var proxy in proxies) proxy.gameObject.SetActive(false);
            gameOver = false;
            sheet.StartExam();
        }

        /// <summary>X 친 선택지는 시험지에서도 차오르지 않게 한다. ExamSheet 는 건드리지 않고 진행도만 되돌린다.</summary>
        void LateUpdate()
        {
            if (!sheet.IsRunning) return;
            var choices = sheet.CurrentBlock.Choices;
            for (int i = 0; i < proxies.Count && i < choices.Count; i++)
                if (proxies[i].gameObject.activeSelf && proxies[i].Crossed) choices[i].ResetHold();
        }

        void Update()
        {
            if (gameOver)
            {
                var keys = UnityEngine.InputSystem.Keyboard.current;
                if (keys != null && keys.rKey.wasPressedThisFrame) Retry();
                return;
            }
            if (player.State != KTJ.PlayerState.Dead) return;
            gameOver = true;
            relicPickup.Hide();
            boss.StopPhase();
            Debug.Log("게임 오버: 요정이 쓰러졌습니다. R 키로 다시 시작");
        }

        void OnQuestionShown(int index)
        {
            if (gameOver) return;
            MoveToQuestion();
            PlaceProxies();
            boss.StartPhase(index + 1);
        }

        /// <summary>보스와 요정의 활동 범위를 지금 문제가 보이는 곳으로 옮긴다.</summary>
        void MoveToQuestion()
        {
            var offset = sheet.QuestionArea.center;
            var delta = offset - boss.Offset;
            boss.MoveArea(offset);
            player.GetComponent<KTJ.PlayerMovement>().SetBounds(boss.Arena);
            var body = player.GetComponent<Rigidbody2D>();
            body.position += delta;
            player.transform.position = body.position;
        }

        void OnBossPhaseFinished() => boss.StartAnswerPhase(sheet.QuestionIndex + 1);

        void OnAnsweringChanged(bool answering)
        {
            if (answering) sheet.BeginAnswerPhase();
            else sheet.EndAnswerPhase();
        }

        void ClearReward() => relicPickup.Hide();

        void OnAnswerConfirmed(Exam.AnswerResult result)
        {
            player.Relics.Answer(result.IsCorrect);
            relicPickup.Hide();
            boss.NotifyImpact(0.5f);
            boss.StopPhase();
            foreach (var proxy in proxies) proxy.gameObject.SetActive(false);
            if (!gameOver && (sheet.QuestionIndex + 1) % 2 == 0)
                relicPickup.Begin(sheet, boss, player, relicIcons, heartIcon);
        }

        void OnWeaponContact(Collider2D hit)
        {
            // 연필을 미는 것은 무기(KTJ)가 직접 한다. 여기서는 타격감만 더한다.
            if (hit.GetComponentInParent<IPencilMovable>() == null) return;
            if (!boss.RightHand.TryGetComponent(out PencilTip tip) || !tip.Movable) return;
            boss.NotifyImpact(0.25f);
            if (!hitStopping) StartCoroutine(HitStop());
        }

        /// <summary>연필을 친 순간 아주 잠깐 멈춰서 손맛을 낸다.</summary>
        System.Collections.IEnumerator HitStop()
        {
            hitStopping = true;
            Time.timeScale = 0.05f;
            yield return new WaitForSecondsRealtime(hitStopTime);
            // 다른 멈칫과 겹쳐도 느린 채로 남지 않게 항상 1로 돌린다.
            Time.timeScale = 1f;
            hitStopping = false;
        }

        /// <summary>찍기 패턴이 볼 수 있게 시험지 선택지 자리에 보스용 선택지를 겹쳐 놓는다.</summary>
        void PlaceProxies()
        {
            IReadOnlyList<ExamChoice> choices = sheet.CurrentBlock.Choices;
            var question = sheet.CurrentQuestion;
            while (proxies.Count < choices.Count) proxies.Add(CreateProxy());

            for (int i = 0; i < proxies.Count; i++)
            {
                bool used = i < question.choices.Length;
                proxies[i].gameObject.SetActive(used);
                if (!used) continue;
                proxies[i].transform.position = choices[i].Center;
                proxies[i].Configure(i + 1, choiceRadius, i == question.CorrectIndex, IsStudentPick(choices[i]));
            }
        }

        /// <summary>학생이 이번 시험에서 고르려는 오답인지. 시험지가 문제마다 정해 둔다.</summary>
        bool IsStudentPick(ExamChoice choice) => (choice.Center - sheet.StudentTargetPosition).sqrMagnitude < 0.01f;

        AnswerChoice CreateProxy()
        {
            var go = new GameObject("BossChoice");
            go.transform.SetParent(transform, false);

            var frames = boss.Vfx ? boss.Vfx.ConfidenceFrames : null;
            var shape = frames != null && frames.Length > 0 ? frames[0] : highlightSprite;

            var ring = new GameObject("Highlight").AddComponent<SpriteRenderer>();
            ring.transform.SetParent(go.transform, false);
            ring.transform.localScale = Vector3.one * (choiceRadius * 2f / shape.bounds.size.x);
            ring.sprite = shape;
            ring.sharedMaterial = highlightMaterial;
            ring.sortingOrder = 2;

            var proxy = go.AddComponent<AnswerChoice>();
            proxy.UseHighlightOnly(ring, frames);
            return proxy;
        }
    }
}
