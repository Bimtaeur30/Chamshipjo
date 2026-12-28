using System;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>Calm: 문제 푸느라 요정을 신경 안 씀. Annoyed: 거슬려서 직접 노림.</summary>
    [Flags]
    public enum BossMood { Calm = 1, Annoyed = 2 }

    public enum HandPose { Back, Sweep, Pencil, RedPencil, Eraser, Hold }

    public readonly struct BossHit
    {
        public readonly Vector2 Origin;
        public readonly float Damage;
        public readonly BossPattern Source;
        /// <summary>밀려나는 속도. 대부분의 공격은 0.</summary>
        public readonly Vector2 Knockback;

        public BossHit(Vector2 origin, float damage, BossPattern source, Vector2 knockback = default)
        {
            Origin = origin;
            Damage = damage;
            Source = source;
            Knockback = knockback;
        }
    }

    /// <summary>보스 공격을 맞는 쪽(요정)이 구현. 같은 오브젝트나 부모에 Collider2D가 필요하다.</summary>
    public interface IBossHittable
    {
        void OnBossHit(in BossHit hit);
    }
}
