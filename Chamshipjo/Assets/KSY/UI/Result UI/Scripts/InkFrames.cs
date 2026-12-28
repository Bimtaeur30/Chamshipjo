using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 그림 한 장에 모아 둔 장면을 차례로 보여 준다. 체크가 그어지는 모습과 종이에 금이 가는 모습에 쓴다.
/// 장면은 왼쪽 위에서 오른쪽으로, 줄이 바뀌면 아래로 이어진다.
/// </summary>
public class InkFrames : MonoBehaviour
{
    [SerializeField] RawImage picture;
    [SerializeField, Min(1)] int columns = 1;
    [SerializeField, Min(1)] int rows = 1;

    public void Hide()
    {
        picture.enabled = false;
    }

    /// <summary>0이면 첫 장면, 1이면 다 그려진 마지막 장면.</summary>
    public void Show(float progress)
    {
        int last = columns * rows - 1;
        // 0.001은 딱 떨어지는 값이 계산 오차로 한 장면 앞에 머물지 않게 한다.
        int frame = Mathf.Min(last, Mathf.FloorToInt(progress * last + 0.001f));
        float width = 1f / columns;
        float height = 1f / rows;
        picture.uvRect = new Rect(frame % columns * width, 1f - (frame / columns + 1) * height, width, height);
        picture.enabled = true;
    }
}
