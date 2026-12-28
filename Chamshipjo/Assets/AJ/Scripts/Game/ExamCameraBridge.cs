using Chamshipjo.Boss;
using Unity.Cinemachine;
using UnityEngine;

namespace Chamshipjo.Game
{
    /// <summary>
    /// 시험지 카메라(CHG)와 Cinemachine 을 잇는다.
    /// ExamCamera 는 보이지 않는 대리 카메라를 움직이고, 그 위치를 CinemachineCamera 로 옮긴다.
    /// 이렇게 하지 않으면 CinemachineBrain 이 시험지의 카메라 이동을 매 프레임 덮어쓴다.
    /// </summary>
    [DefaultExecutionOrder(-200)] // CinemachineBrain 의 LateUpdate 보다 먼저
    public class ExamCameraBridge : MonoBehaviour
    {
        Camera proxy;
        CinemachineCamera view;
        Exam.ExamCameraShake examShake;

        public void Setup(Exam.ExamCamera examCamera)
        {
            view = FindAnyObjectByType<CinemachineCamera>();
            var main = Camera.main;
            if (!view || !main || !examCamera) return;

            proxy = new GameObject("ExamCameraProxy").AddComponent<Camera>();
            proxy.transform.SetParent(transform, false);
            proxy.transform.position = main.transform.position;
            proxy.orthographic = true;
            proxy.orthographicSize = main.orthographicSize;
            proxy.enabled = false;
            examCamera.Target = proxy;
            examShake = examCamera.GetComponent<Exam.ExamCameraShake>();
        }

        void LateUpdate()
        {
            if (!proxy) return;
            var position = proxy.transform.position;
            // 답이 차오를 때의 흔들림(CHG)은 대리 카메라에는 안 보이므로 여기서 더한다.
            if (examShake) position += (Vector3)examShake.Offset;
            view.transform.position = position;

            var lens = view.Lens;
            lens.OrthographicSize = proxy.orthographicSize * DoodleFx.CameraZoom;
            view.Lens = lens;
        }
    }
}
