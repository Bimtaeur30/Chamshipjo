using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 성적표 답안지의 한 칸. 마우스를 올리고 있는 동안에만 칸이 칠해지고, 고르면 번호 자리에 체크가 슥삭 그어진다.
/// </summary>
public class ResultAnswer : PixelUIMenuItem<ResultSound>
{
    [Tooltip("마우스를 올리고 있는 동안 칸에 깔리는 색.")]
    [SerializeField] GameObject hoverFill;
    [Tooltip("골랐을 때 나타나는 부분. 이 안에 체크가 그어진다.")]
    [SerializeField] GameObject checkMark;
    [Tooltip("그어지는 체크.")]
    [SerializeField] InkFrames checkStroke;
    [Tooltip("획 전체에서 꼭짓점이 있는 곳. 체크 그림에 맞춘다.")]
    [SerializeField, Range(0f, 1f)] float corner = 10f / 24f;
    [SerializeField] JellyPart checkJelly;
    [Tooltip("체크를 다 그었을 때 함께 출렁이는 답안지.")]
    [SerializeField] JellyPart sheet;

    // 왼쪽 위에서 꼭짓점까지 슥 내려오고, 잠깐 멈췄다가, 오른쪽 위로 삭 올라간다.
    const float DownTime = 0.12f;
    const float HoldTime = 0.05f;
    const float UpTime = 0.14f;

    /// <summary>긋기 시작해서 위로 꺾어 올라가는 때.</summary>
    public const float UpStart = DownTime + HoldTime;
    public const float CheckTime = UpStart + UpTime;

    bool chosen;

    public void SetInteractable(bool interactable)
    {
        Button.interactable = interactable;
        UpdateHover();
    }

    /// <summary>더는 고를 수 없게 한다. 고른 칸은 칠해진 채로 남는다.</summary>
    public void Lock(bool isChosen)
    {
        chosen = isChosen;
        SetInteractable(false);
    }

    /// <summary>체크를 지우고 번호를 다시 보여 준다.</summary>
    public void ClearCheck()
    {
        chosen = false;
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

    float StrokeLength(float time)
    {
        if (time < DownTime) return corner * PixelUIEase.InOut(time / DownTime);
        if (time < UpStart) return corner;
        return Mathf.Lerp(corner, 1f, PixelUIEase.Out((time - UpStart) / UpTime));
    }

    // 아직 고를 수 없을 때 누르면 맨 땅을 누른 소리가 난다.
    public override void OnPointerDown(PointerEventData eventData)
    {
        if (Button.interactable) Sound.ClickAnswer();
        else Sound.ClickGround();
    }

    protected override void OnHoverChanged()
    {
        UpdateHover();
        if (Hovered && Button.interactable) Sound.Hover();
    }

    // 연출이 끝나기 전에 미리 올려 둔 마우스도 누를 수 있게 되는 순간 칠해진다.
    void UpdateHover()
    {
        hoverFill.SetActive(chosen || Hovered && Button.interactable);
    }
}
