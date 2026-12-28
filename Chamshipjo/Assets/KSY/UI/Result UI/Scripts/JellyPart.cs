using UnityEngine;

/// <summary>
/// 젤리처럼 출렁이는 부분. 툭 치면 스프링처럼 흔들리다가 정확히 제자리로 돌아온다.
/// 위치는 도트 간격에 맞춰 움직인다.
/// </summary>
public class JellyPart : MonoBehaviour
{
    [Tooltip("1초에 출렁이는 횟수. 클수록 탱탱하고 작을수록 물렁하다.")]
    [SerializeField, Min(0.5f)] float wobblesPerSecond = 4.5f;
    [Tooltip("출렁임이 잦아드는 정도. 작을수록 오래 출렁인다.")]
    [SerializeField, Range(0.1f, 0.9f)] float damping = 0.35f;
    [Tooltip("도트 한 칸의 크기. 움직임을 이 간격에 맞춰 도트가 어긋나 보이지 않게 한다.")]
    [SerializeField, Min(0.01f)] float pixelSize = 4f;

    const float ShakeFade = 24f;

    RectTransform rect;
    Vector2 home;

    Spring hop;     // 위로 뜬 거리(도트)
    Spring squash;  // 납작해진 정도. 음수면 길쭉하다.
    Spring zoom;    // 커진 정도
    Spring tilt;    // 왼쪽으로 기운 각도
    float shake;    // 떨리는 거리(도트)
    bool held;
    bool moving;

    public float Speed { get; set; } = 1f;

    /// <summary>움직임을 모두 멈추고 제자리에 놓는다.</summary>
    public void Rest()
    {
        shake = 0f;
        Pose();
    }

    /// <summary>스프링을 멈추고 이 모양으로 붙잡아 둔다. Kick을 부르면 여기서부터 출렁인다.</summary>
    public void Pose(float hop = 0f, float squash = 0f, float zoom = 0f, float tilt = 0f)
    {
        held = true;
        this.hop = new Spring(hop);
        this.squash = new Spring(squash);
        this.zoom = new Spring(zoom);
        this.tilt = new Spring(tilt);
        Apply();
    }

    /// <summary>툭 쳐서 출렁이게 한다. 이미 출렁이고 있으면 힘이 더해진다.</summary>
    public void Kick(float hop = 0f, float squash = 0f, float zoom = 0f, float tilt = 0f)
    {
        held = false;
        moving = true;
        this.hop.velocity += hop * Frequency;
        this.squash.velocity += squash * Frequency;
        this.zoom.velocity += zoom * Frequency;
        this.tilt.velocity += tilt * Frequency;
    }

    /// <summary>덜덜 떨리게 한다.</summary>
    public void Shake(float distance)
    {
        shake = distance;
        moving = true;
    }

    float Frequency => wobblesPerSecond * 2f * Mathf.PI;

    void LateUpdate()
    {
        if (!moving) return;

        float time = Time.unscaledDeltaTime * Speed;
        shake = Mathf.MoveTowards(shake, 0f, time * ShakeFade);
        if (!held)
        {
            // 눈에 안 보일 만큼 작아진 출렁임은 끝낸다. 도트가 가늘게 떨려 보이지 않게 한다.
            hop.Step(Frequency, damping, time, 0.4f);
            squash.Step(Frequency, damping, time, 0.012f);
            zoom.Step(Frequency, damping, time, 0.012f);
            tilt.Step(Frequency, damping, time, 0.3f);
        }
        moving = shake > 0f || !held && (hop.Moving || squash.Moving || zoom.Moving || tilt.Moving);
        Apply();
    }

    void Apply()
    {
        // 꺼져 있던 부분은 Awake보다 먼저 불리므로 원래 자리를 여기서 기억한다.
        if (rect == null)
        {
            rect = (RectTransform)transform;
            home = rect.anchoredPosition;
        }

        Vector2 offset = Vector2.up * hop.value + Random.insideUnitCircle * shake;
        rect.anchoredPosition = home + new Vector2(Mathf.Round(offset.x), Mathf.Round(offset.y)) * pixelSize;
        float size = 1f + zoom.value;
        rect.localScale = new Vector3(size * (1f + squash.value), size * (1f - squash.value), 1f);
        rect.localRotation = Quaternion.Euler(0f, 0f, tilt.value);
    }

    struct Spring
    {
        public float value;
        public float velocity;

        public Spring(float value)
        {
            this.value = value;
            velocity = 0f;
        }

        public bool Moving => value != 0f || velocity != 0f;

        // 감쇠 진동을 식으로 바로 풀어서, 프레임이 끊겨도 같은 모양으로 출렁인다.
        public void Step(float frequency, float damping, float time, float smallest)
        {
            float fade = frequency * damping;
            float swing = frequency * Mathf.Sqrt(1f - damping * damping);
            float side = (velocity + fade * value) / swing;
            float cos = Mathf.Cos(swing * time);
            float sin = Mathf.Sin(swing * time);
            float left = Mathf.Exp(-fade * time);

            float next = left * (value * cos + side * sin);
            velocity = left * (velocity * cos - (value * swing + fade * side) * sin);
            value = next;

            if (Mathf.Abs(value) + Mathf.Abs(velocity) / frequency < smallest) value = velocity = 0f;
        }
    }
}
