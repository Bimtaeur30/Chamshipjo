using UnityEngine;

namespace Exam
{
    /// <summary>안에 있으면 차오르고, 벗어나면 서서히 줄어드는 타이머.</summary>
    public class HoldTimer
    {
        public float Elapsed { get; private set; }

        /// <param name="drainRate">벗어났을 때 1초당 줄어드는 시간(초)</param>
        /// <returns>duration을 다 채웠으면 true</returns>
        public bool Tick(bool inside, float deltaTime, float duration, float drainRate)
        {
            float change = inside ? deltaTime : -drainRate * deltaTime;
            Elapsed = Mathf.Clamp(Elapsed + change, 0f, duration);
            return inside && Elapsed >= duration;
        }

        public void Reset() => Elapsed = 0f;
    }
}
