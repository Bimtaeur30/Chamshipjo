using Chamshipjo.Boss;
using UnityEngine;

namespace Chamshipjo.Game
{
    /// <summary>보스의 타격을 KTJ 플레이어의 피해와 넉백으로 바꾼다. Player 오브젝트에 붙인다.</summary>
    [DefaultExecutionOrder(-50)] // PlayerMovement 가 위치를 읽기 전에 넉백을 적용한다.
    [RequireComponent(typeof(KTJ.Player), typeof(Rigidbody2D))]
    public class FairyHitReceiver : MonoBehaviour, IBossHittable
    {
        [SerializeField, Min(0f)] float knockbackDrag = 6f;

        KTJ.Player player;
        Rigidbody2D body;
        Vector2 knockback;
        HitDirectionGlow glow;

        void Awake()
        {
            player = GetComponent<KTJ.Player>();
            body = GetComponent<Rigidbody2D>();
            // 플레이어 프리팹의 기본 수신기는 넉백을 무시하므로, 이 씬에서는 실행 중에 빼고 이쪽이 받는다.
            if (TryGetComponent(out KTJ.BossHitReceiver basic)) DestroyImmediate(basic);
        }

        /// <summary>지금까지 실제로 맞은 횟수. 대시나 무적으로 피한 것은 세지 않는다.</summary>
        public int HitCount { get; private set; }

        public void OnBossHit(in BossHit hit)
        {
            // 대시 중이거나 무적이면 TakeDamage 가 false 라서 밀리지도 않는다.
            if (!player.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(hit.Damage)))) return;
            HitCount++;
            // 왜 맞았는지 알 수 있게 남긴다.
            Debug.Log($"[피격] {(hit.Source ? hit.Source.DisplayName : "알 수 없음")} | 요정 {(Vector2)transform.position}, 공격 {hit.Origin}", hit.Source);
            // 정답에 X를 친 것은 패턴이 따로 말한다.
            if (hit.Source && hit.Source is not ColorChangePattern && hit.Source.GetComponentInParent<BossController>() is { } student)
                student.ChatCaught();
            knockback = hit.Knockback;
            if (TryGetComponent(out SpriteFlash flash)) flash.Flash();
            if (!glow) glow = HitDirectionGlow.Create();
            if (glow) glow.Play(From(hit.Origin));
        }

        // 바로 위에서 내려친 공격은 방향이 없으니, 학생이 앉은 화면 아래쪽으로 본다.
        Vector2 From(Vector2 origin)
        {
            var from = origin - (Vector2)transform.position;
            return from.magnitude < 0.25f ? Vector2.down : from;
        }

        /// <summary>다치지 않고 밀려나기만 한다 (보스가 책상을 쾅 칠 때).</summary>
        public void Shove(Vector2 velocity) => knockback = velocity;

        void OnDestroy()
        {
            if (glow) Destroy(glow.gameObject);
        }

        void FixedUpdate()
        {
            if (knockback.sqrMagnitude < 0.01f) return;
            body.position += knockback * Time.fixedDeltaTime;
            knockback *= Mathf.Exp(-knockbackDrag * Time.fixedDeltaTime);
        }
    }
}
