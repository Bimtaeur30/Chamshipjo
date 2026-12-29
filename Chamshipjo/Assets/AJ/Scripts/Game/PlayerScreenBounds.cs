using Chamshipjo.Boss;
using Unity.Cinemachine;
using UnityEngine;

namespace Chamshipjo.Game
{
    /// <summary>
    /// 문제를 푸는 동안 요정이 화면 위아래 끝까지 다닐 수 있게 한다. 좌우는 책상 영역 그대로이다.
    /// 오른쪽 판의 너비에 따라 화면에 보이는 높이가 달라지므로 매 프레임 카메라를 보고 맞춘다.
    /// 요정을 노리는 공격도 같은 범위(BossController.PlayerArea)를 쓴다.
    /// </summary>
    [DefaultExecutionOrder(1120)] // DeskPerspective(1000)와 PlayfieldCameraFit(1100)이 카메라를 정한 뒤
    public class PlayerScreenBounds : MonoBehaviour
    {
        const float BodyOverhang = 0.32f;    // 요정 그림이 판정보다 위아래로 더 나와 있는 길이

        Exam.ExamSheet sheet;
        BossController boss;
        KTJ.PlayerMovement movement;
        DeskPerspective desk;
        Camera view;
        CinemachineBrain brain;

        public void Setup(Exam.ExamSheet examSheet, BossController bossController, KTJ.Player player)
        {
            sheet = examSheet;
            boss = bossController;
            movement = player.GetComponent<KTJ.PlayerMovement>();
            desk = GetComponent<DeskPerspective>();
        }

        void LateUpdate()
        {
            // 시간이 멈춘 연출은 화면을 크게 당기므로 그동안은 그대로 둔다.
            if (!sheet || !sheet.IsQuestionReady || Time.timeScale == 0f) return;
            if (!view) view = Camera.main;
            if (!view) return;
            if (!brain) view.TryGetComponent(out brain);

            // 흔들림은 뺀다. 넣으면 화면 끝에 선 요정이 같이 떨린다.
            float shake = desk.Shake.y + (brain ? brain.State.PositionCorrection.y : 0f);
            var area = boss.Arena;
            area.yMin = Edge(0f) - shake + BodyOverhang;
            area.yMax = Edge(1f) - shake - BodyOverhang;
            boss.PlayerArea = area;
            movement.SetBounds(area);
        }

        /// <summary>화면 맨 아래(0)나 맨 위(1)가 시험지의 어느 높이인지.</summary>
        float Edge(float viewportY)
        {
            var ray = view.ViewportPointToRay(new Vector3(0.5f, viewportY));
            return ray.GetPoint(-ray.origin.z / ray.direction.z).y;
        }
    }
}
