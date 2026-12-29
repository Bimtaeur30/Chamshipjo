using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>
    /// 튜토리얼 화면을 실제로 보이는 게임 화면에 맞춘다. 화면 비율이 다르거나 오른쪽 판의 폭을 바꿔도 잘리거나 치우치지 않는다.
    /// 씬에는 1920x1080에 오른쪽 판이 640일 때의 모습으로 놓여 있다.
    /// </summary>
    [DefaultExecutionOrder(1150)] // PlayfieldCameraFit(1100)이 게임 화면의 폭을 정한 뒤, TutorialSpotlight(1200)가 자리를 재기 전
    public sealed class TutorialScreenFit : MonoBehaviour
    {
        static readonly Vector2 Designed = new Vector2(1280f, 1080f);

        [SerializeField] RectTransform canvasArea;
        [Tooltip("게임 화면을 꽉 채우는 것. 왼쪽 아래가 화면의 왼쪽 아래와 맞아야 한다.")]
        [SerializeField] RectTransform lamp;
        [Tooltip("게임 화면의 가로 가운데에 있는 것.")]
        [SerializeField] RectTransform[] centered = new RectTransform[0];
        [Tooltip("게임 화면의 오른쪽 위에 붙은 것.")]
        [SerializeField] RectTransform quest;
        [Tooltip("대화 상자를 담은 것. 게임 화면이 좁으면 작아진다.")]
        [SerializeField] RectTransform dialogue;
        [Tooltip("화면 전체의 가운데에 뜨는 글.")]
        [SerializeField] RectTransform caption;
        [SerializeField, Min(0.01f)] float pixelSize = 4f;

        float[] centeredX;
        float questX, captionY;
        Vector2 fitted = Designed;
        Camera view;

        void Awake()
        {
            centeredX = new float[centered.Length];
            for (int i = 0; i < centered.Length; i++) centeredX[i] = centered[i].anchoredPosition.x;
            questX = quest.anchoredPosition.x;
            captionY = caption.anchoredPosition.y;
        }

        void LateUpdate()
        {
            if (view == null) view = Camera.main;
            if (view == null) return;
            Vector2 area = canvasArea.rect.size;
            var playfield = new Vector2(area.x * view.rect.width, area.y);
            if (playfield == fitted) return;
            fitted = playfield;

            lamp.sizeDelta = playfield;
            float wider = playfield.x - Designed.x;
            for (int i = 0; i < centered.Length; i++) SetX(centered[i], centeredX[i] + Snap(wider * 0.5f));
            SetX(quest, questX + Snap(wider));
            float scale = Mathf.Min(1f, playfield.x / Designed.x);
            dialogue.localScale = new Vector3(scale, scale, 1f);
            SetX(dialogue, Snap((playfield.x - Designed.x * scale) * 0.5f));
            caption.anchoredPosition = new Vector2(caption.anchoredPosition.x, captionY - Snap((playfield.y - Designed.y) * 0.5f));
        }

        // 도트 칸에서 벗어나지 않게 옮긴다.
        float Snap(float distance) => Mathf.Round(distance / pixelSize) * pixelSize;

        static void SetX(RectTransform body, float x) => body.anchoredPosition = new Vector2(x, body.anchoredPosition.y);
    }
}
