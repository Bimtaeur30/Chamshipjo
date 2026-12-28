using Unity.Cinemachine;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 보스의 타격을 Cinemachine Impulse 로 바꾼다.
    /// 흔들리려면 씬의 CinemachineCamera 에 CinemachineImpulseListener 가 있어야 한다.
    /// </summary>
    [RequireComponent(typeof(BossController), typeof(CinemachineImpulseSource))]
    public class BossCameraShake : MonoBehaviour
    {
        [SerializeField, Min(0f), Tooltip("전체 흔들림 세기")] float strength = 0.25f;

        BossController boss;
        CinemachineImpulseSource source;

        void Awake()
        {
            boss = GetComponent<BossController>();
            source = GetComponent<CinemachineImpulseSource>();
        }

        void OnEnable() => boss.Impact += Shake;
        void OnDisable() => boss.Impact -= Shake;

        void Shake(float force)
        {
            // 탑다운이라 화면 평면 안에서 아무 방향으로나 흔든다.
            var direction = Random.insideUnitCircle.normalized;
            source.GenerateImpulseWithVelocity(direction * (force * strength));
        }
    }
}
