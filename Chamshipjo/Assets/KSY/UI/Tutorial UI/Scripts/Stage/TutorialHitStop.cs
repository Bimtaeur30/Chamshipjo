using System.Collections;
using Chamshipjo.Boss;
using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>실제 게임처럼 연필을 친 순간 화면을 흔들고 아주 잠깐 멈춘다.</summary>
    public sealed class TutorialHitStop : MonoBehaviour
    {
        const float SlowScale = 0.05f;

        [SerializeField] BossController boss;
        [SerializeField] KTJ.PlayerWeaponController weapons;
        [SerializeField, Min(0f), Tooltip("멈칫하는 시간(초)")] float stopTime = 0.06f;
        [SerializeField, Min(0f), Tooltip("흔들리는 세기")] float shake = 0.25f;

        bool stopping;

        void OnEnable() => weapons.Contact += OnContact;
        void OnDisable() => weapons.Contact -= OnContact;

        void OnContact(Collider2D hit)
        {
            PencilTip tip = hit.GetComponentInParent<PencilTip>();
            if (tip == null || !tip.Movable) return;
            boss.NotifyImpact(shake);
            if (!stopping) StartCoroutine(Stop());
        }

        IEnumerator Stop()
        {
            stopping = true;
            Time.timeScale = SlowScale;
            yield return new WaitForSecondsRealtime(stopTime);
            Time.timeScale = 1f;
            stopping = false;
        }
    }
}
