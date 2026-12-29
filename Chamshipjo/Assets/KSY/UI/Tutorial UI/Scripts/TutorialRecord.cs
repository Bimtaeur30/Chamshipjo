using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>튜토리얼을 끝냈거나 건너뛴 적이 있는지 기억한다. 게임을 껐다 켜면 처음으로 돌아간다.</summary>
    public static class TutorialRecord
    {
        public static bool Done { get; set; }

        // 에디터에서는 플레이를 멈춰도 값이 남을 수 있어 시작할 때마다 지운다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => Done = false;
    }
}
