using Chamshipjo.Boss;
using UnityEngine;

namespace KTJ
{
    [RequireComponent(typeof(Player))]
    public sealed class BossHitReceiver : MonoBehaviour, IBossHittable
    {
        public void OnBossHit(in BossHit hit) => GetComponent<Player>().TakeDamage(Mathf.CeilToInt(hit.Damage));
    }
}
