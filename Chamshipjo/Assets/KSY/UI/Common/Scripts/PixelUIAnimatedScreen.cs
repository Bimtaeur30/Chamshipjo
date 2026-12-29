using UnityEngine;

/// <summary>코루틴으로 연출하는 화면의 바탕. 배속과 연출용 시계를 갖고 있다.</summary>
public abstract class PixelUIAnimatedScreen : MonoBehaviour
{
    [Tooltip("클수록 연출이 빨라진다.")]
    [SerializeField, Range(0.5f, 2f)] float speed = 1f;

    PixelUITimeline timeline;

    protected virtual float Speed => speed;

    protected PixelUITimeline Timeline
    {
        get
        {
            if (timeline == null) timeline = new PixelUITimeline(() => Speed);
            return timeline;
        }
    }
}
