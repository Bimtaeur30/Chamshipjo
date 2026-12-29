using Unity.Cinemachine;
using UnityEngine;

namespace Chamshipjo.Game
{
    /// <summary>
    /// 책상에 앉아 비스듬히 내려다보는 원근. 진짜 Perspective 카메라를 살짝 눕힌다.
    /// 시험지 카메라(Cinemachine)가 정한 "어디를 얼마나 크게"를 읽어서 그대로 비춘다.
    /// 월드 좌표와 판정은 그대로이고, 마우스 조준(ScreenPointToRay)도 그대로 맞는다.
    /// Angle 0 이면 원래의 평면 화면.
    /// </summary>
    [DefaultExecutionOrder(1000)] // CinemachineBrain 이 카메라를 정한 뒤
    public class DeskPerspective : MonoBehaviour
    {
        const float FieldOfView = 40f;

        public float Angle { get; set; } = 10f;
        /// <summary>연출용: 1보다 작으면 당겨 본다.</summary>
        public float Zoom { get; set; } = 1f;
        /// <summary>연출용 흔들림. 시간이 멈춰 있어도 적용된다.</summary>
        public Vector2 Shake { get; set; }
        /// <summary>연출용 화면 기울임(도).</summary>
        public float Roll { get; set; }
        /// <summary>연출용 순간 확대 (0.05 = 5% 당겨짐).</summary>
        public float Punch { get; set; }

        Camera view;
        CinemachineBrain brain;

        void LateUpdate()
        {
            if (!view) view = Camera.main;
            if (!view) return;
            if (!brain) view.TryGetComponent(out brain);
            if (Angle <= 0f)
            {
                Restore();
                return;
            }

            // 흔들림까지 들어간 시험지 카메라의 결과. 브레인이 아직 없으면 카메라 값을 그대로 쓴다.
            Vector3 focus = brain ? brain.State.GetFinalPosition() : view.transform.position;
            float size = brain ? brain.State.Lens.OrthographicSize : view.orthographicSize;
            focus.z = 0f;

            float tilt = Angle * Mathf.Deg2Rad, half = FieldOfView * 0.5f * Mathf.Deg2Rad;
            float distance = size / Mathf.Tan(half);
            // 아래쪽(가까운 쪽)의 양옆이 잘리지 않게 그만큼 뒤로 물러난다.
            distance += size * Mathf.Sin(tilt);
            distance *= Zoom * (1f - Punch);

            // 기울이면 보이는 범위가 위로 치우치므로 가운데를 맞춘다.
            float top = distance * (Mathf.Cos(tilt) * Mathf.Tan(tilt + half) - Mathf.Sin(tilt));
            float bottom = distance * (Mathf.Cos(tilt) * Mathf.Tan(tilt - half) - Mathf.Sin(tilt));
            focus.y -= (top + bottom) * 0.5f;
            focus += (Vector3)Shake;

            view.orthographic = false;
            view.fieldOfView = FieldOfView;
            var rotation = Quaternion.Euler(-Angle, 0f, Roll);
            view.transform.SetPositionAndRotation(focus - rotation * Vector3.forward * distance, rotation);
        }

        void Restore()
        {
            if (!view || view.orthographic) return;
            view.orthographic = true;
            view.transform.rotation = Quaternion.identity;
        }

        void OnDisable() => Restore();
    }
}
