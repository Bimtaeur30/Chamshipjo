using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 성적표의 시간 한 줄. 1분이 넘으면 "1분 23초", 넘지 않으면 "38초"로 보여 준다.
/// </summary>
public class ResultTime : MonoBehaviour
{
    const int SecondsPerMinute = 60;

    [Tooltip("분. 1분이 넘지 않으면 단위와 함께 숨는다.")]
    [SerializeField] RollingNumber minutes;
    [Tooltip("초. 분이 보이면 그만큼 오른쪽으로 물러난다.")]
    [SerializeField] RollingNumber seconds;

    [Header("조절")]
    [Tooltip("분이 한 자리일 때 초가 물러나는 거리.")]
    [SerializeField, Min(0f)] float secondsShift = 88f;
    [Tooltip("분이 한 자리 늘 때마다 더 물러나는 거리.")]
    [SerializeField, Min(0f)] float digitWidth = 32f;

    /// <summary>time(초)을 보여 줄 자리를 잡고 숫자는 0으로 둔다.</summary>
    public void Ready(int time)
    {
        int minute = time / SecondsPerMinute;
        bool hasMinute = minute > 0;
        float shift = hasMinute ? secondsShift + (minute.ToString().Length - 1) * digitWidth : 0f;

        minutes.gameObject.SetActive(hasMinute);
        ((RectTransform)seconds.transform).anchoredPosition = Vector2.right * shift;
        minutes.SetValue(0);
        seconds.SetValue(0);
    }

    /// <summary>분과 초가 함께 굴러가다가 time(초)에서 한꺼번에 멈춘다. 먼저 Ready로 자리를 잡아야 한다.</summary>
    public IEnumerator Roll(int time, float length, float impact, PixelUITimeline timeline, Action onPass)
    {
        int minute = time / SecondsPerMinute;
        IEnumerator minuteRoll = minute > 0 ? minutes.Roll(minute, length, impact, timeline, () => { }) : null;
        IEnumerator secondRoll = seconds.Roll(time % SecondsPerMinute, length, impact, timeline, onPass);

        // 같은 프레임에 함께 한 걸음씩 나아가야 같은 순간에 멈춘다.
        while (true)
        {
            minuteRoll?.MoveNext();
            if (!secondRoll.MoveNext()) yield break;
            yield return null;
        }
    }
}
