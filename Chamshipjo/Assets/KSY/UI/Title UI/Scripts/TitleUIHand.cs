using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 연필 쥔 손을 그린다. 쥔 곳, 연필의 각도, 든 높이만 정해 주면 팔과 그림자는 알아서 따라온다.
/// 거리는 도트, 각도는 도 단위다. 연필 각도는 연필심에서 지우개로 향하는 방향이다.
/// </summary>
public class TitleUIHand : MonoBehaviour
{
    [Header("그림 (오브젝트의 위치가 연필을 쥔 곳)")]
    [SerializeField] RawImage arm;
    [SerializeField] RawImage armShadow;
    [SerializeField] RawImage pencil;
    [SerializeField] RawImage pencilShadow;

    [Tooltip("그림자의 진하기.")]
    [SerializeField, Range(0f, 1f)] float shadowStrength = 0.28f;

    public const float WriteAngle = 50f;
    public const float EraseAngle = 230f;

    // 연필 그림은 5도씩 72방향, 팔 그림은 수직에서 기운 각도 14도부터 3도씩 10단계다.
    const int PencilColumns = 9;
    const int PencilRows = 8;
    const float PencilStep = 5f;
    const int ArmColumns = 5;
    const int ArmRows = 2;
    const float ArmFirst = 14f;
    const float ArmStep = 3f;

    const float TipLength = 66f;
    const float EraserLength = 49f;

    // 팔꿈치는 화면 밖 한 점에 있다. 손이 움직이면 팔이 그 점을 향해 기운다.
    static readonly Vector2 WristFromGrip = new Vector2(20f, -35f);
    static readonly Vector2 Elbow = new Vector2(194f, -271f);

    /// <summary>연필을 쥔 곳.</summary>
    public Vector2 Grip { get; set; }
    public float Angle { get; set; }
    /// <summary>종이에서 떨어진 높이. 0이면 닿아 있다.</summary>
    public float Lift { get; set; }

    TitleUISpring armLean;
    TitleUISpring squeeze;
    bool leaning;

    void Awake()
    {
        // 리니어 색 공간에서는 같은 투명도가 더 옅게 보여서 그만큼 진하게 한다.
        float alpha = QualitySettings.activeColorSpace == ColorSpace.Linear
            ? 1f - Mathf.Pow(1f - shadowStrength, 2.2f)
            : shadowStrength;
        armShadow.color = pencilShadow.color = new Color(1f, 1f, 1f, alpha);
    }

    /// <summary>씬에 놓아둔 연필의 자리. 손이 쉬는 곳이 된다.</summary>
    public Vector2 PlacedAt(float pixelSize) => pencil.rectTransform.anchoredPosition / pixelSize;

    /// <summary>쥔 곳에서 연필심 끝까지.</summary>
    public static Vector2 ToTip(float angle) => Direction(angle) * -TipLength;

    /// <summary>쥔 곳에서 지우개가 닿는 곳까지.</summary>
    public static Vector2 ToEraser(float angle) => Direction(angle) * EraserLength;

    /// <summary>연필이 부딪힌 충격으로 주먹이 연필을 따라 미끄러졌다가 돌아온다.</summary>
    public void Bump(float strength) => squeeze.Kick(strength * 60f);

    public void Tick(float deltaTime)
    {
        Vector2 toElbow = Elbow - (Grip + WristFromGrip);
        float lean = Mathf.Atan2(toElbow.x, -toElbow.y) * Mathf.Rad2Deg;
        if (!leaning) armLean.Reset(lean);
        leaning = true;
        armLean.Step(lean, 7f, 1f, deltaTime);
        squeeze.Step(0f, 7f, 0.85f, deltaTime);
    }

    public void Show(float pixelSize)
    {
        // 들어 올릴수록 손은 위로, 그림자는 오른쪽 아래로 벌어진다.
        Vector2 held = Snap(Grip + new Vector2(-0.2f, 0.8f) * Lift) * pixelSize;
        Vector2 cast = Snap(Grip + new Vector2(0.7f, -0.6f) * Lift) * pixelSize;

        // 닿아 있는 쪽으로 주먹이 밀린다. 연필은 제자리에 있다.
        float down = Mathf.Sin(Angle * Mathf.Deg2Rad) >= 0f ? -1f : 1f;
        Vector2 slide = Snap(Direction(Angle) * (down * Mathf.Clamp(squeeze.Value, -2f, 4f))) * pixelSize;

        pencil.rectTransform.anchoredPosition = held;
        pencilShadow.rectTransform.anchoredPosition = cast;
        arm.rectTransform.anchoredPosition = held + slide;
        armShadow.rectTransform.anchoredPosition = cast + slide;

        int turn = Mathf.RoundToInt(Mathf.Repeat(Angle, 360f) / PencilStep) % (PencilColumns * PencilRows);
        pencil.uvRect = pencilShadow.uvRect = Cell(turn, PencilColumns, PencilRows);

        int lean = Mathf.Clamp(Mathf.RoundToInt((armLean.Value - ArmFirst) / ArmStep), 0, ArmColumns * ArmRows - 1);
        arm.uvRect = armShadow.uvRect = Cell(lean, ArmColumns, ArmRows);
    }

    // 그림이 5도씩 있으므로 끝점도 같은 각도로 계산해야 그림과 어긋나지 않는다.
    static Vector2 Direction(float angle)
    {
        float drawn = Mathf.Round(angle / PencilStep) * PencilStep * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(drawn), Mathf.Sin(drawn));
    }

    static Rect Cell(int index, int columns, int rows) =>
        new Rect((float)(index % columns) / columns, 1f - (index / columns + 1f) / rows, 1f / columns, 1f / rows);

    static Vector2 Snap(Vector2 dots) => new Vector2(Mathf.Round(dots.x), Mathf.Round(dots.y));
}
