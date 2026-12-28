using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>맨 땅을 누른 소리를 낼 수 있는 효과음.</summary>
public interface IGroundSound
{
    void ClickGround();
}

/// <summary>배경에 붙인다. 버튼이 아닌 맨 땅을 눌렀을 때 소리를 낸다.</summary>
public abstract class PixelUIGround : MonoBehaviour, IPointerDownHandler
{
    protected abstract IGroundSound Sound { get; }

    public void OnPointerDown(PointerEventData eventData) => Sound.ClickGround();
}
