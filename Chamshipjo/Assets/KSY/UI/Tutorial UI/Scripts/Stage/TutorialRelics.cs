using Chamshipjo.Boss;
using Exam;
using TMPro;
using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>
    /// 시험지에 유물이 숨은 낙서를 놓고, 얻은 유물이 실제 게임과 같은 힘을 내게 한다.
    /// 어떤 유물이 나올지는 실제 게임처럼 그때그때 다르다.
    /// </summary>
    public sealed class TutorialRelics : MonoBehaviour
    {
        [SerializeField] ExamSheet sheet;
        [SerializeField] BossController boss;
        [SerializeField] KTJ.Player player;
        [Tooltip("화면 아래의 진행 칸과 건너뛰기에 가리지 않게 낙서를 올리는 거리.")]
        [SerializeField, Min(0f)] float raise = 0.3f;

        KTJ.TutorialDoodle pickup;

        public int Count => player.Relics.Count;
        /// <summary>가까이 있기만 해도 연필을 밀어내는 유물을 얻었는지.</summary>
        public bool PushesPencil => player.Relics.Has(KTJ.Relic.Static);
        /// <summary>낙서가 있는 자리.</summary>
        public Vector2 Position => pickup.GetComponentInChildren<LineRenderer>().transform.position;
        /// <summary>설명할 때 짚는 자리. 낙서와 옆의 글자가 함께 들어온다.</summary>
        public TutorialSpot Spot =>
            TutorialSpot.At((Position + (Vector2)pickup.GetComponentInChildren<TextMeshPro>().transform.position) * 0.5f, 1.5f);

        void Awake()
        {
            // 낙서가 그리는 선만 찾을 수 있게 따로 둔다.
            pickup = new GameObject("Relic Pickup").AddComponent<KTJ.TutorialDoodle>();
            pickup.transform.SetParent(transform, false);
        }

        /// <summary>지금 문제의 구석에 낙서를 놓는다. 이때부터 유물이 힘을 낸다.</summary>
        public void Place()
        {
            Rect area = boss.Arena;
            area.yMin += raise;
            pickup.Place(player, area, sheet.CurrentBlock.Passage.font, sheet.QuestionIndex);
            boss.RightHand.GetComponent<PencilTip>().Bind(player);
            sheet.AdjustHoldDuration = (correct, seconds) => player.Relics.Duration(correct, seconds);
        }

        /// <summary>남은 낙서를 지운다. 얻은 유물은 그대로다.</summary>
        public void Hide() => pickup.Hide();

        /// <summary>유물의 힘까지 끈다.</summary>
        public void TurnOff()
        {
            Hide();
            boss.RightHand.GetComponent<PencilTip>().Bind(null);
            sheet.AdjustHoldDuration = null;
        }
    }
}
