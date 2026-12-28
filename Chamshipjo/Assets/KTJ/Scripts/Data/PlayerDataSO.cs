using UnityEngine;

namespace KTJ
{
    [CreateAssetMenu(menuName = "KTJ/Player")]
    public sealed class PlayerDataSO : ScriptableObject
    {
        [Min(0)] public float speed = 5;
        [Min(1)] public int maxHealth = 3;
        [Min(0)] public float dashDistance = 2.5f;
        [Min(.01f)] public float dashDuration = .15f;
        [Min(0)] public float dashCooldown = .8f;
        [Min(0)] public float hitDuration = .15f;
        [Min(0)] public float invulnerability = 1;
        [Header("연필 붙잡기")]
        [Min(.1f)] public float grabRadius = 1.6f;
        [Min(.05f)] public float grabDoubleTap = .3f;
        [Min(.05f)] public float grabGrace = .45f;
    }
}
