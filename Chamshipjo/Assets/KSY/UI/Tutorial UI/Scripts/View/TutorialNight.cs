using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace KSY.Tutorial
{
    /// <summary>방의 밝기. 불 꺼진 밤, 스탠드를 켠 밤, 불을 끄고 잠든 밤, 해 뜰 무렵, 낮.</summary>
    public enum TutorialLight { Dark, Lamp, Dim, Dawn, Day }

    /// <summary>게임 화면 위에 밤빛을 덮는다. 밝기는 부드럽게 섞지 않고 몇 단계로 끊어 바꿔 도트 그림과 어울리게 한다.</summary>
    public sealed class TutorialNight : MonoBehaviour
    {
        [Serializable]
        struct Look
        {
            public TutorialLight light;
            [Tooltip("화면 전체를 덮는 색.")]
            public Color fill;
            [Tooltip("스탠드 불빛 바깥의 어두운 색.")]
            public Color shade;
        }

        [SerializeField] Graphic fill;
        [Tooltip("가운데가 뚫린 어둠.")]
        [SerializeField] Graphic shade;
        [SerializeField] Look[] looks = Array.Empty<Look>();
        [Tooltip("밝기가 바뀔 때 몇 번에 나누어 바뀌는지.")]
        [SerializeField, Min(1)] int steps = 6;
        [Tooltip("스탠드를 켤 때 깜빡이는 시간.")]
        [SerializeField, Min(0.01f)] float flickerTime = 0.07f;

        public void Set(TutorialLight light)
        {
            Look look = Find(light);
            Paint(look, look, 1f);
        }

        /// <summary>깜빡, 하고 켜진다.</summary>
        public IEnumerator SwitchOn(TutorialLight light)
        {
            Look before = Current();
            Set(light);
            yield return new WaitForSecondsRealtime(flickerTime);
            Paint(before, before, 1f);
            yield return new WaitForSecondsRealtime(flickerTime);
            Set(light);
        }

        public IEnumerator Change(TutorialLight light, float seconds)
        {
            Look from = Current();
            Look to = Find(light);
            for (int step = 1; step <= steps; step++)
            {
                yield return new WaitForSecondsRealtime(seconds / steps);
                Paint(from, to, (float)step / steps);
            }
        }

        Look Current() => new Look { fill = fill.color, shade = shade.color };

        Look Find(TutorialLight light) => Array.Find(looks, look => look.light == light);

        void Paint(Look from, Look to, float progress)
        {
            fill.color = Color.Lerp(from.fill, to.fill, progress);
            shade.color = Color.Lerp(from.shade, to.shade, progress);
        }
    }
}
