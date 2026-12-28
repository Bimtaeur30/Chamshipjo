using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>배경에 붙인다. 메뉴가 아닌 맨 땅을 눌렀을 때 소리를 낸다.</summary>
public class TitleUIGround : MonoBehaviour, IPointerDownHandler
{
    [SerializeField] TitleUISound sound;

    public void OnPointerDown(PointerEventData eventData) => sound.ClickGround();
}
