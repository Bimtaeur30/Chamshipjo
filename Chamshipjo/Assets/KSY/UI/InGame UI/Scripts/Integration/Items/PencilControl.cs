using Chamshipjo.Boss;
using UnityEngine;

namespace KSY.InGame
{
    /// <summary>
    /// 아이템이 학생의 연필에 거는 효과. 보스 패턴이 이번 프레임에 옮긴 연필을 되돌리거나 덜 움직이게 한다.
    /// 시간과 크기의 처음 값은 KTJ의 PencilEffects와 같다.
    /// </summary>
    [DefaultExecutionOrder(-10)] // 연필에 매달린 무기 그림이 자리를 맞추기 전에
    public sealed class PencilControl : MonoBehaviour
    {
        [SerializeField, Min(0.1f), Tooltip("효과가 이어지는 시간(초)")] float effectTime = 4f;
        [SerializeField, Range(0f, 1f), Tooltip("풀: 학생이 연필을 끄는 힘")] float slowFactor = 0.2f;
        [SerializeField, Min(0f), Tooltip("요정이 친 뒤 이 시간(초)은 풀이 느리게 하지 않는다")] float pushTime = 0.45f;

        [Header("포스트잇")]
        [SerializeField] SpriteRenderer blockZone;
        [SerializeField, Min(0.1f)] float blockRadius = 1.3f;

        HandActor hand;
        PencilTip tip;
        KTJ.PlayerWeaponController weapons;
        Vector2 lastPosition;
        bool tracking;
        float frozenUntil, slowUntil, blockUntil, pushedUntil;

        /// <summary>학생이 답을 고르고 있어서 연필에 손댈 수 있는지.</summary>
        public bool CanUse => tip != null && tip.Movable;

        bool Pushed => Time.time < pushedUntil || weapons.Current is KTJ.TransportWeapon { Connected: true };

        public void Bind(HandActor pencilHand, KTJ.PlayerWeaponController playerWeapons)
        {
            hand = pencilHand;
            tip = hand.GetComponent<PencilTip>();
            weapons = playerWeapons;
            weapons.Contact += OnWeaponContact;
        }

        public void Freeze() => frozenUntil = Time.time + effectTime;
        public void Slow() => slowUntil = Time.time + effectTime;

        public void Block(Vector2 center)
        {
            blockUntil = Time.time + effectTime;
            blockZone.transform.position = center;
            blockZone.transform.localScale = Vector3.one * (2f * blockRadius / blockZone.sprite.bounds.size.x);
            blockZone.enabled = true;
        }

        public void Clear()
        {
            frozenUntil = slowUntil = blockUntil = 0f;
            blockZone.enabled = false;
        }

        void LateUpdate()
        {
            if (Time.time >= blockUntil) blockZone.enabled = false;
            if (!CanUse)
            {
                tracking = false;
                return;
            }

            Vector2 moved = hand.Position;
            if (tracking)
            {
                Vector2 allowed = Limit(lastPosition, moved);
                if (allowed != moved) hand.Place(allowed, 0f);
            }
            lastPosition = hand.Position;
            tracking = true;
        }

        Vector2 Limit(Vector2 from, Vector2 to)
        {
            bool blocked = Time.time < blockUntil &&
                Vector2.Distance(from, blockZone.transform.position) <= blockRadius;
            if (Time.time < frozenUntil || blocked) return from;
            if (Time.time < slowUntil && !Pushed) return Vector2.Lerp(from, to, slowFactor);
            return to;
        }

        void OnWeaponContact(Collider2D hit)
        {
            if (hit.GetComponentInParent<PencilTip>() == tip) pushedUntil = Time.time + pushTime;
        }

        void OnDestroy()
        {
            if (weapons != null) weapons.Contact -= OnWeaponContact;
        }
    }
}
