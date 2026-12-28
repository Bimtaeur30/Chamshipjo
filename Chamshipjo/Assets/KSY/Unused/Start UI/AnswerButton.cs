using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>답안지의 보기 한 칸. 연필이 찍을 위치와 찍힌 모습을 갖고 있다.</summary>
[RequireComponent(typeof(Button))]
public class AnswerButton : MonoBehaviour
{
    [Tooltip("연필심이 닿는 위치. 번호 칸을 옮기면 연필도 따라간다.")]
    [SerializeField] RectTransform markPoint;
    [Tooltip("연필로 칠한 자국. Image Type이 Filled여야 칠해지는 모습이 나온다.")]
    [SerializeField] Image mark;
    [Tooltip("골랐을 때 칸에 깔리는 색.")]
    [SerializeField] Image selectedBackground;

    [Header("연출이 끝나면 실행할 동작")]
    [SerializeField] UnityEvent onChosen;

    public Button Button { get; private set; }
    public RectTransform MarkPoint => markPoint;

    void Awake()
    {
        Button = GetComponent<Button>();
        Clear();
    }

    public void Clear()
    {
        mark.fillAmount = 0f;
        mark.gameObject.SetActive(false);
        selectedBackground.gameObject.SetActive(false);
    }

    public void ShowSelected()
    {
        selectedBackground.gameObject.SetActive(true);
        mark.gameObject.SetActive(true);
    }

    public void SetMarkAmount(float amount)
    {
        mark.fillAmount = amount;
    }

    public void InvokeChosen()
    {
        onChosen.Invoke();
    }
}
