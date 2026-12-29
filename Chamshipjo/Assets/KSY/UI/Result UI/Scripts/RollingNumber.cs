using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 성적표의 기록 한 줄. 숫자를 뒤로 살짝 당겼다가 또로로록 굴리고, 마지막 값에서 탁 멈추며 출렁인다.
/// </summary>
public class RollingNumber : MonoBehaviour
{
    [Tooltip("기록 한 줄 전체.")]
    [SerializeField] JellyPart row;
    [Tooltip("숫자가 보이는 칸. 멈출 때 톡 커진다.")]
    [SerializeField] JellyPart number;
    [Tooltip("구르는 동안 칸 밖의 숫자를 가린다. 멈추면 꺼져서 숫자가 칸 밖으로 톡 튀어나올 수 있다.")]
    [SerializeField] RectMask2D numberMask;
    [Tooltip("숫자 두 개를 담고 위로 흘러가는 부분.")]
    [SerializeField] JellyPart reel;
    [SerializeField] Text currentText;
    [Tooltip("바로 아래에서 따라 올라오는 다음 숫자.")]
    [SerializeField] Text nextText;
    [Tooltip("숫자 바로 뒤에 붙는 단위. 넣으면 자릿수가 바뀔 때 숫자와 단위가 함께 밀린다. 비워 두면 숫자는 오른쪽 끝에 맞춰 선다.")]
    [SerializeField] RectTransform unit;

    [Header("조절")]
    [Tooltip("숫자와 다음 숫자 사이의 거리(도트).")]
    [SerializeField, Min(1f)] float lineHeight = 11f;
    [Tooltip("1초에 지나가는 숫자의 수.")]
    [SerializeField, Min(1f)] float numbersPerSecond = 26f;
    [Tooltip("단위를 넣었을 때 숫자 한 자의 폭.")]
    [SerializeField, Min(0f)] float digitWidth = 32f;

    // 구르기 전에 뒤로 당기는 시간과 거리(도트).
    const float WindUpTime = 0.14f;
    const float WindUp = 4f;

    // 프리팹에 놓아둔 자리와, 그때 적혀 있던 숫자의 자릿수.
    int homeDigits;
    Vector2 currentHome, nextHome, unitHome;

    /// <summary>굴리지 않고 값만 적는다.</summary>
    public void SetValue(int value)
    {
        FitDigits(value);
        currentText.text = value.ToString();
        nextText.text = string.Empty;
        numberMask.enabled = false;
        reel.Rest();
    }

    /// <summary>seconds 동안 굴러가다가 value에서 멈춘다. impact가 클수록 세게 멈춘다. 숫자가 하나 지나갈 때마다 onPass를 부른다.</summary>
    public IEnumerator Roll(int value, float seconds, float impact, PixelUITimeline timeline, Action onPass)
    {
        // 값과 자릿수가 같은 숫자들이 차례로 지나가고, 마지막에 정확히 value가 온다.
        int range = 10;
        while (range <= value) range *= 10;
        int count = Mathf.Max(1, Mathf.RoundToInt(seconds * numbersPerSecond));

        numberMask.enabled = true;
        float time = 0f;
        int lastIndex = 0;
        for (; time < WindUpTime; time += timeline.Delta)
        {
            reel.Pose(hop: -WindUp * EaseWindUp(time / WindUpTime));
            yield return null;
        }
        FitDigits(value);
        for (; time < seconds; time += timeline.Delta)
        {
            float passed = count * EaseRoll((time - WindUpTime) / (seconds - WindUpTime));
            int index = (int)passed;
            if (index != lastIndex)
            {
                lastIndex = index;
                onPass();
            }
            currentText.text = Wrap(value - count + index, range).ToString();
            nextText.text = Wrap(value - count + index + 1, range).ToString();
            reel.Pose(hop: (passed - index) * lineHeight);
            yield return null;
        }

        // 탁. 숫자는 지나쳤다가 돌아오고, 칸은 톡 커지고, 줄은 납작해졌다가 펴진다.
        SetValue(value);
        reel.Kick(hop: 3f);
        number.Kick(zoom: 0.55f * impact);
        row.Kick(squash: 0.13f * impact);
    }

    // 숫자의 오른쪽 끝과 단위를 value의 자릿수에 맞춰 옮긴다.
    void FitDigits(int value)
    {
        if (unit == null) return;
        if (homeDigits == 0)
        {
            homeDigits = Mathf.Max(1, currentText.text.Length);
            currentHome = currentText.rectTransform.anchoredPosition;
            nextHome = nextText.rectTransform.anchoredPosition;
            unitHome = unit.anchoredPosition;
        }
        Vector2 moved = Vector2.right * ((value.ToString().Length - homeDigits) * digitWidth);
        currentText.rectTransform.anchoredPosition = currentHome + moved;
        nextText.rectTransform.anchoredPosition = nextHome + moved;
        unit.anchoredPosition = unitHome + moved;
    }

    static int Wrap(int number, int range) => (number % range + range) % range;

    static float EaseWindUp(float t) => 1f - (1f - t) * (1f - t);

    // 빠르게 흘러가다가 마지막 몇 개는 하나씩 눈에 보이게 느려진다.
    static float EaseRoll(float t) => 1f - Mathf.Pow(1f - t, 1.7f);
}
