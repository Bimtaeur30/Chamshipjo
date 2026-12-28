using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>누르면 연출이 끝난 뒤 정해진 동작을 실행하는 메뉴 한 칸의 바탕.</summary>
public abstract class PixelUIMenuItem<TSound> : PixelUIHoverable, IPointerDownHandler where TSound : PixelUISound
{
    [SerializeField] Button button;
    [Tooltip("고른 연출이 끝난 뒤 실행된다. 씬 이동, 설정 창, 종료를 여기에 연결한다.")]
    [SerializeField] UnityEvent onChosen;

    public Button Button => button;
    protected TSound Sound { get; private set; }

    /// <summary>화면이 시작할 때 효과음을 넘겨준다.</summary>
    public void Setup(TSound sound) => Sound = sound;

    public void InvokeChosen() => onChosen.Invoke();

    public abstract void OnPointerDown(PointerEventData eventData);
}
