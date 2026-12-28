using Chamshipjo.Boss;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Chamshipjo.BossTest
{
    /// <summary>보스 패턴 확인용 임시 요정. 진짜 플레이어가 나오면 지운다. WASD / 방향키, Space 밀기, 왼쪽 Shift 끌기.</summary>
    public class TestFairy : MonoBehaviour, IBossHittable
    {
        [SerializeField] float speed = 7f;
        [SerializeField] BossController boss;
        [SerializeField] SpriteRenderer body;

        [SerializeField] float reach = 1.2f;
        [SerializeField] float power = 6f;

        float flash, cooldown;
        Vector2 knockback;
        public int HitCount { get; private set; }

        void Update()
        {
            var keys = Keyboard.current;
            var move = Vector2.zero;
            if (keys != null)
            {
                if (keys.aKey.isPressed || keys.leftArrowKey.isPressed) move.x -= 1f;
                if (keys.dKey.isPressed || keys.rightArrowKey.isPressed) move.x += 1f;
                if (keys.sKey.isPressed || keys.downArrowKey.isPressed) move.y -= 1f;
                if (keys.wKey.isPressed || keys.upArrowKey.isPressed) move.y += 1f;
            }

            Vector2 p = (Vector2)transform.position + (move.normalized * speed + knockback) * Time.deltaTime;
            knockback *= Mathf.Exp(-6f * Time.deltaTime);
            var arena = boss.Arena;
            transform.position = new Vector2(
                Mathf.Clamp(p.x, arena.xMin, arena.xMax),
                Mathf.Clamp(p.y, arena.yMin, arena.yMax));

            cooldown -= Time.deltaTime;
            if (keys != null && cooldown <= 0f)
            {
                if (keys.spaceKey.wasPressedThisFrame) MovePencil(1f);
                else if (keys.leftShiftKey.wasPressedThisFrame) MovePencil(-1f);
            }

            flash -= Time.deltaTime;
            body.color = flash > 0f ? Color.red : new Color(0.3f, 0.9f, 1f);
        }

        /// <summary>sign 1: 밀기(요정 반대쪽), -1: 끌기(요정 쪽).</summary>
        void MovePencil(float sign)
        {
            foreach (var col in Physics2D.OverlapCircleAll(transform.position, reach))
            {
                var pencil = col.GetComponentInParent<IPencilMovable>();
                if (pencil == null) continue;
                var away = (pencil.TipPosition - (Vector2)transform.position).normalized;
                pencil.Push(away * (sign * power));
                cooldown = 0.25f;
                return;
            }
        }

        public void OnBossHit(in BossHit hit)
        {
            HitCount++;
            flash = 0.3f;
            knockback = hit.Knockback;
            Debug.Log($"요정 피격: {hit.Source.name} ({HitCount}회)");
        }
    }
}
