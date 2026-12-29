using UnityEngine;

/// <summary>
/// 지우개가 지나간 자리. 칠판을 항목마다 한 줄씩 다섯 줄로 나누어 줄마다 어디부터 어디까지 지웠는지 기억한다.
/// 거리는 칠판의 왼쪽 위에서 잰 도트 단위다.
/// </summary>
public class SettingsUIErasedArea
{
    public const int BandCount = 5;
    public const float BandHeight = 17f;
    public const float Top = 41f;
    public const float Bottom = 126f;

    readonly float[] left = new float[BandCount];
    readonly float[] right = new float[BandCount];

    /// <summary>참이면 글씨뿐 아니라 막대와 자까지 지운다.</summary>
    public bool Everything { get; private set; }

    public void Begin(bool everything)
    {
        Everything = everything;
        for (int i = 0; i < BandCount; i++) left[i] = right[i] = 0f;
    }

    public void Wipe(int band, float from, float to)
    {
        bool fresh = left[band] == right[band];
        left[band] = Mathf.Round(fresh ? from : Mathf.Min(left[band], from));
        right[band] = Mathf.Round(fresh ? to : Mathf.Max(right[band], to));
    }

    public Vector2 Range(int band) => new Vector2(left[band], right[band]);

    public static float BandTop(int band) => Top + BandHeight * band;

    public static float BandBottom(int band) => band == BandCount - 1 ? Bottom : BandTop(band + 1);
}
