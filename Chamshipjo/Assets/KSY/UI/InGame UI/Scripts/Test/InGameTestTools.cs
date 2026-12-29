using Chamshipjo.Boss;
using Exam;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KSY.InGame
{
    /// <summary>
    /// 시험 씬에서 원하는 상황을 바로 만드는 도구. 실제 게임에는 넣지 않는다.
    /// F2 대미지, F3 체력 회복, F4 유물 빈칸 채우기, F5 보스 공격 건너뛰기, F6 정답으로 넘기기.
    /// </summary>
    public sealed class InGameTestTools : MonoBehaviour
    {
        // 시험지가 답을 확정하는 데 필요한 시간보다 넉넉히 길면 된다.
        const float LongEnoughToConfirm = 60f;

        [SerializeField] KTJ.Player player;
        [SerializeField] ExamSheet sheet;
        [SerializeField] BossController boss;

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || player.State == KTJ.PlayerState.Dead) return;
            if (keyboard.f2Key.wasPressedThisFrame) player.TakeDamage(1);
            if (keyboard.f3Key.wasPressedThisFrame) player.Health.Reset();
            if (keyboard.f4Key.wasPressedThisFrame)
                foreach (KTJ.Relic relic in System.Enum.GetValues(typeof(KTJ.Relic)))
                {
                    if (player.Relics.Full) break;
                    player.Relics.Acquire(relic);
                }
            if (!sheet.IsQuestionReady) return;
            if (keyboard.f5Key.wasPressedThisFrame) boss.StartAnswerPhase(sheet.QuestionIndex + 1);
            if (keyboard.f6Key.wasPressedThisFrame) AnswerCorrectly();
        }

        void AnswerCorrectly()
        {
            boss.RightHand.Place(sheet.CorrectPosition, 0f);
            sheet.BeginAnswerPhase();
            sheet.Tick(LongEnoughToConfirm);
        }
    }
}
