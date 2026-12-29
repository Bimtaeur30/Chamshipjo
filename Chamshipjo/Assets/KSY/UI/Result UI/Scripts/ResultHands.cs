using UnityEngine;

/// <summary>
/// 성적표를 잡은 두 손. 종이 뒤의 손과 종이 앞의 엄지는 그림이 따로지만 늘 한 손처럼 함께 움직인다.
/// 팔 아래쪽을 축으로 손끝이 종이 쪽으로 오므라들거나 바깥으로 벌어진다.
/// </summary>
public class ResultHands : MonoBehaviour
{
    [Tooltip("왼손을 이루는 그림. 종이 뒤의 손과 종이 앞의 엄지.")]
    [SerializeField] JellyPart[] left;
    [Tooltip("오른손을 이루는 그림. 종이 뒤의 손과 종이 앞의 엄지.")]
    [SerializeField] JellyPart[] right;

    /// <summary>손을 이 모양으로 붙잡아 둔다. Kick을 부르면 여기서부터 출렁이며 제자리로 돌아온다.</summary>
    /// <param name="open">손끝이 벌어진 각도. 음수면 종이를 꽉 쥔다.</param>
    /// <param name="hop">종이를 따라 밀려 올라간 거리(도트).</param>
    public void Pose(float open = 0f, float hop = 0f)
    {
        foreach (JellyPart part in left) part.Pose(hop: hop, tilt: open);
        foreach (JellyPart part in right) part.Pose(hop: hop, tilt: -open);
    }

    /// <summary>툭 쳐서 출렁이게 한다. 값의 뜻은 Pose와 같다.</summary>
    public void Kick(float open = 0f, float hop = 0f)
    {
        foreach (JellyPart part in left) part.Kick(hop: hop, tilt: open);
        foreach (JellyPart part in right) part.Kick(hop: hop, tilt: -open);
    }
}
