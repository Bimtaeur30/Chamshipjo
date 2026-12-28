using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 성적표 답안지의 한 칸. 마우스를 올리고 있는 동안에만 칸이 칠해지고, 고르면 번호 자리에 체크가 슥삭 그어진다.
/// </summary>
public class ResultAnswer : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler
{
    [SerializeField] Button button;
    [Tooltip("마우스를 올리고 있는 동안 칸에 깔리는 색.")]
    [SerializeField] GameObject hoverFill;
    [Tooltip("골랐을 때 번호를 덮는 빈 동그라미. 이 안에 체크가 그어진다.")]
    [SerializeField] GameObject checkMark;
    [Tooltip("그어지는 체크.")]
    [SerializeField] InkFrames checkStroke;
    [SerializeField] JellyPart checkJelly;
    [Tooltip("체크를 다 그었을 때 함께 출렁이는 답안지.")]
    [SerializeField] JellyPart sheet;

    [Header("고르면 실행할 동작 (체크가 잠깐 보인 뒤에 실행된다)")]
    [SerializeField] UnityEvent onChosen;

    // 왼쪽 위에서 꼭짓점까지 슥 내려오고, 잠깐 멈췄다가, 오른쪽 위로 삭 올라간다.
    const float DownTime = 0.12f;
    const float HoldTime = 0.05f;
    const float UpTime = 0.14f;
    // 획 전체에서 꼭짓점이 있는 곳.
    const float Corner = 10f / 24f;

    /// <summary>긋기 시작해서 위로 꺾어 올라가는 때.</summary>
    public const float UpStart = DownTime + HoldTime;
    public const float CheckTime = UpStart + UpTime;

    ResultSound sound;
    bool pointerInside;

    public Button Button => button;

    /// <summary>ResultReport가 시작할 때 효과음을 넘겨준다.</summary>
    public void Setup(ResultSound resultSound) => sound = resultSound;

    public void SetInteractable(bool interactable)
    {
        button.interactable = interactable;
        UpdateHover();
    }

    /// <summary>체크를 지우고 번호를 다시 보여 준다.</summary>
    public void ClearCheck()
    {
        checkJelly.Rest();
        checkMark.SetActive(false);
    }

    /// <summary>긋기 시작한 지 time초가 지난 모습을 보여 준다.</summary>
    public void DrawCheck(float time)
    {
        checkMark.SetActive(true);
        checkStroke.Show(StrokeLength(time));
    }

    /// <summary>다 그은 체크를 보여 주고 톡 튀게 한다.</summary>
    public void FinishCheck()
    {
        checkStroke.Show(1f);
        checkJelly.Kick(zoom: 0.3f);
        sheet.Kick(hop: -2f, squash: 0.03f);
    }

    static float StrokeLength(float time)
    {
        if (time < DownTime)
        {
            float down = time / DownTime;
            return Corner * down * down * (3f - 2f * down);
        }
        if (time < DownTime + HoldTime) return Corner;
        float left = 1f - (time - DownTime - HoldTime) / UpTime;
        return 1f - (1f - Corner) * left * left * left;
    }

    public void InvokeChosen()
    {
        onChosen.Invoke();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        pointerInside = true;
        UpdateHover();
        if (button.interactable) sound.Hover();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        pointerInside = false;
        UpdateHover();
    }

    // 아직 고를 수 없을 때 누르면 맨 땅을 누른 소리가 난다.
    public void OnPointerDown(PointerEventData eventData)
    {
        if (button.interactable) sound.ClickAnswer();
        else sound.ClickGround();
    }

    void OnDisable()
    {
        pointerInside = false;
        UpdateHover();
    }

    // 연출이 끝나기 전에 미리 올려 둔 마우스도 누를 수 있게 되는 순간 칠해진다.
    void UpdateHover()
    {
        hoverFill.SetActive(pointerInside && button.interactable);
    }
}
