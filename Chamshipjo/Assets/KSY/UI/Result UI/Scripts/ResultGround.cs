using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>책상에 붙인다. 버튼이 아닌 맨 땅을 눌렀을 때 소리를 낸다.</summary>
public class ResultGround : MonoBehaviour, IPointerDownHandler
{
    ResultSound sound;

    void Awake() => sound = GetComponentInParent<ResultSound>();

    public void OnPointerDown(PointerEventData eventData) => sound.ClickGround();
}
