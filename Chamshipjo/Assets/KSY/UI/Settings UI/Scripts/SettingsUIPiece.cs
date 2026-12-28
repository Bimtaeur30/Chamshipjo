using UnityEngine;
using UnityEngine.UI;

/// <summary>칠판에 붙어 있는 자석이나 둥근 버튼 하나. 지우개에 맞으면 떨어져 나간다.</summary>
public class SettingsUIPiece : MonoBehaviour
{
    [Tooltip("장면이 가로로 이어진 그림.")]
    [SerializeField] RawImage face;
    [SerializeField, Min(1)] int frames = 3;

    const float Gravity = 1400f;
    const float LostBelow = -230f;

    RectTransform rect;
    Transform parent;
    Transform fallingLayer;
    int siblingIndex;
    Vector2 home;
    float pixelSize;

    bool falling;
    Vector2 position;
    Vector2 velocity;

    /// <summary>칠판에 붙어 있으면 참.</summary>
    public bool Attached { get; private set; }

    public void Setup(SettingsUIBoard board)
    {
        rect = (RectTransform)transform;
        parent = rect.parent;
        siblingIndex = rect.GetSiblingIndex();
        home = rect.anchoredPosition;
        fallingLayer = board.FallingLayer;
        pixelSize = board.PixelSize;
        Remove();
    }

    public void Attach()
    {
        BackToParent();
        Attached = true;
        face.enabled = true;
    }

    public void Remove()
    {
        BackToParent();
        Attached = false;
        face.enabled = false;
    }

    /// <summary>원래 자리에서 offset(도트, 위가 +)만큼 옮기고 frame번째 장면을 보여 준다.</summary>
    public void Place(Vector2 offset, int frame)
    {
        rect.anchoredPosition = home + PixelUIDots.Round(offset) * pixelSize;
        face.uvRect = PixelUIFrames.Cell(Mathf.Min(frame, frames - 1), frames);
    }

    /// <summary>direction(-1 왼쪽, 1 오른쪽)으로 튕겨 나가 화면 아래로 떨어진다.</summary>
    public void Knock(float direction)
    {
        Attached = false;
        falling = true;
        // 다른 줄에 가려지지 않도록 맨 위 층으로 옮긴다.
        rect.SetParent(fallingLayer, true);
        position = rect.anchoredPosition / pixelSize;
        velocity = new Vector2(direction * Random.Range(40f, 95f), Random.Range(70f, 130f));
    }

    public void Tick(float deltaTime)
    {
        if (!falling) return;
        velocity.y -= Gravity * deltaTime;
        position += velocity * deltaTime;
        rect.anchoredPosition = PixelUIDots.Round(position) * pixelSize;
        if (position.y < LostBelow) Remove();
    }

    void BackToParent()
    {
        if (falling)
        {
            rect.SetParent(parent, false);
            rect.SetSiblingIndex(siblingIndex);
        }
        falling = false;
        rect.anchoredPosition = home;
    }
}
