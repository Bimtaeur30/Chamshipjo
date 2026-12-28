using System;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 평소 패턴을 N번 하면 화난 패턴 1번. 그 전이라도 짜증 게이지가 차면 화낸다.
    /// </summary>
    [Serializable]
    public class BossMoodSystem
    {
        [SerializeField, Min(0)] int calmBeforeAnnoyed = 2;
        [SerializeField, Min(1f)] float threshold = 100f;

        int calmStreak;
        float gauge;

        public float Normalized => Mathf.Clamp01(gauge / threshold);

        public BossMood Current =>
            gauge >= threshold || calmStreak >= calmBeforeAnnoyed ? BossMood.Annoyed : BossMood.Calm;

        public void Add(float amount) => gauge = Mathf.Clamp(gauge + amount, 0f, threshold);

        public void OnPatternFinished(BossMood mood)
        {
            if (mood == BossMood.Calm)
            {
                calmStreak++;
                return;
            }
            calmStreak = 0;
            gauge = 0f;
        }

        public void Reset()
        {
            calmStreak = 0;
            gauge = 0f;
        }
    }
}
