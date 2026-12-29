using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>마우스가 올라와 있는지 아는 부분의 바탕.</summary>
public abstract class PixelUIHoverable : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public bool Hovered { get; private set; }

    public void OnPointerEnter(PointerEventData eventData) => SetHovered(true);

    public void OnPointerExit(PointerEventData eventData) => SetHovered(false);

    // 꺼진 오브젝트에는 마우스가 나갔다는 신호가 오지 않는다.
    protected virtual void OnDisable() => SetHovered(false);

    /// <summary>마우스가 올라오거나 나갔을 때.</summary>
    protected virtual void OnHoverChanged() { }

    void SetHovered(bool hovered)
    {
        Hovered = hovered;
        OnHoverChanged();
    }
}
