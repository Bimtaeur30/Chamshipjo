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

        [Header("선택지")]
        [Tooltip("시험지 선택지 원의 반지름 (월드 단위)")]
        [SerializeField, Min(0.1f)] float choiceRadius = 0.85f;
        [SerializeField] Sprite highlightSprite;
        [SerializeField] Material highlightMaterial;

        [Header("요정 무기")]
        [Tooltip("무기가 연필에 닿았을 때 주는 속도")]
        [SerializeField, Min(0f)] float pushPower = 10f;
        [SerializeField, Min(0f), Tooltip("연필을 친 순간 멈칫하는 시간(초)")] float hitStopTime = 0.06f;

        readonly List<AnswerChoice> proxies = new();
        KTJ.PlayerWeaponController weapons;
        KTJ.PlayerAim aim;
        bool gameOver, hitStopping;
        Vector3 playerStart;

        void Awake()
        {
            weapons = player.GetComponent<KTJ.PlayerWeaponController>();
            aim = player.GetComponent<KTJ.PlayerAim>();
            boss.Player = player.transform;
            boss.ExternalJudge = true;
        }

        void OnEnable()
        {
            sheet.QuestionShown += OnQuestionShown;
            sheet.AnswerConfirmed += OnAnswerConfirmed;
            boss.PhaseFinished += OnBossPhaseFinished;
            boss.AnsweringChanged += OnAnsweringChanged;
            weapons.Contact += OnWeaponContact;
        }

        void OnDisable()
        {
            sheet.QuestionShown -= OnQuestionShown;
            sheet.AnswerConfirmed -= OnAnswerConfirmed;
            boss.PhaseFinished -= OnBossPhaseFinished;
            boss.AnsweringChanged -= OnAnsweringChanged;
            weapons.Contact -= OnWeaponContact;
        }

        void Start()
        {
            player.GetComponent<KTJ.PlayerMovement>().SetBounds(boss.Arena);
            sheet.PencilTip = boss.RightHand.transform;
            sheet.StartExam();

            playerStart = player.transform.position;
        }

        void Retry()
        {
            if (!gameOver) return;
            boss.StopPhase();
            boss.Mood.Reset();
            player.ResetPlayer();
            var body = player.GetComponent<Rigidbody2D>();
            body.position = playerStart;
            player.transform.position = playerStart;
            foreach (var proxy in proxies) proxy.gameObject.SetActive(false);
            gameOver = false;
            sheet.StartExam();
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
            boss.StopPhase();
            Debug.Log("게임 오버: 요정이 쓰러졌습니다. R 키로 다시 시작");
        }

        void OnQuestionShown(int index)
        {
            if (gameOver) return;
            PlaceProxies();
            boss.StartPhase(index + 1);
        }

        void OnBossPhaseFinished() => boss.StartAnswerPhase(sheet.QuestionIndex + 1);

        void OnAnsweringChanged(bool answering)
        {
            if (answering) sheet.BeginAnswerPhase();
            else sheet.EndAnswerPhase();
        }

        void OnAnswerConfirmed(Exam.AnswerResult result)
        {
            boss.NotifyImpact(0.5f);
            boss.StopPhase();
            foreach (var proxy in proxies) proxy.gameObject.SetActive(false);
        }

        void OnWeaponContact(Collider2D hit)
        {
            var pencil = hit.GetComponentInParent<IPencilMovable>();
            if (pencil == null) return;
            // 연필 어디를 치든 휘두른(조준한) 방향으로 밀린다.
            pencil.Push(aim.Direction * pushPower);
            // 고르는 중이 아니라 안 밀릴 때는 흔들지 않는다.
            if (!boss.RightHand.TryGetComponent(out PencilTip tip) || !tip.Movable) return;
            boss.NotifyImpact(0.25f);
            if (!hitStopping) StartCoroutine(HitStop());
        }

        /// <summary>연필을 친 순간 아주 잠깐 멈춰서 손맛을 낸다.</summary>
        System.Collections.IEnumerator HitStop()
        {
            hitStopping = true;
            float previous = Time.timeScale;
            Time.timeScale = 0.05f;
            yield return new WaitForSecondsRealtime(hitStopTime);
            Time.timeScale = previous;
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
                proxies[i].Configure(i + 1, choiceRadius, i == question.CorrectIndex, i == question.StudentIndex);
            }
        }

        AnswerChoice CreateProxy()
        {
            var go = new GameObject("BossChoice");
            go.transform.SetParent(transform, false);

            var ring = new GameObject("Highlight").AddComponent<SpriteRenderer>();
            ring.transform.SetParent(go.transform, false);
            ring.transform.localScale = Vector3.one * (choiceRadius * 2f / highlightSprite.bounds.size.x);
            ring.sprite = highlightSprite;
            ring.sharedMaterial = highlightMaterial;
            ring.sortingOrder = 2;

            var proxy = go.AddComponent<AnswerChoice>();
            proxy.UseHighlightOnly(ring);
            return proxy;
        }
    }
}
