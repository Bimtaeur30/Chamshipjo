using UnityEngine;

namespace KSY.InGame
{
    /// <summary>
    /// 게임 화면을 오른쪽 판에 가려지지 않는 왼쪽에 맞춘다. 좁아진 만큼 넓게 비춰서 양옆이 잘리지 않는다.
    /// 끄면 게임 화면이 원래대로 전체를 쓰고, 오른쪽은 판에 가려진다.
    /// </summary>
    [DefaultExecutionOrder(1100)] // 시네머신과 AJ의 DeskPerspective(1000)가 카메라를 정한 뒤
    public sealed class PlayfieldCameraFit : MonoBehaviour
    {
        InGameHud hud;
        Camera view;
        float lastSize, lastFieldOfView, lastVisible = 1;

        public void Bind(InGameHud inGameHud) => hud = inGameHud;

        void LateUpdate()
        {
            if (hud == null) return;
            if (view == null) view = Camera.main;
            if (view == null) return;

            float visible = 1f - Mathf.Clamp(hud.CoveredWidth, 0f, 0.9f);
            float previous = lastVisible;
            lastVisible = visible;
            view.rect = new Rect(0f, 0f, visible, 1f);

            // 다른 코드가 이번 프레임에 새로 정한 값만 넓힌다. 우리가 넓힌 값을 또 넓히면 끝없이 멀어진다.
            if (view.orthographic)
            {
                float size = view.orthographicSize;
                if (Mathf.Approximately(size, lastSize))
                {
                    if (previous == visible) return;
                    size *= previous;
                }
                lastSize = view.orthographicSize = size / visible;
            }
            else
            {
                float half = Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad);
                if (Mathf.Approximately(view.fieldOfView, lastFieldOfView))
                {
                    if (previous == visible) return;
                    half *= previous;
                }
                half /= visible;
                lastFieldOfView = view.fieldOfView = Mathf.Atan(half) * 2f * Mathf.Rad2Deg;
            }
        }

        void OnDisable()
        {
            if (view != null) view.rect = new Rect(0f, 0f, 1f, 1f);
        }
    }
}
