using UnityEngine;
using UnityEngine.UI;

namespace KSY.Tutorial
{
    /// <summary>글자마다 폭이 달라도 부모의 한가운데에, 도트 칸에 맞춰 놓는다. 기준점은 왼쪽 위여야 한다.</summary>
    [RequireComponent(typeof(Text))]
    public sealed class TutorialCenteredText : MonoBehaviour
    {
        [Tooltip("글꼴이 글자 오른쪽에 붙이는 빈칸. 도트 단위다.")]
        [SerializeField] float trailingDots = 2f;
        [SerializeField] float pixelSize = 4f;

        public void Set(string content)
        {
            Text label = GetComponent<Text>();
            label.text = content;

            float width = label.preferredWidth - trailingDots * pixelSize;
            float space = ((RectTransform)transform.parent).rect.width - width;
            RectTransform body = label.rectTransform;
            body.anchoredPosition = new Vector2(Mathf.Round(space / 2f / pixelSize) * pixelSize, body.anchoredPosition.y);
        }
    }
}
