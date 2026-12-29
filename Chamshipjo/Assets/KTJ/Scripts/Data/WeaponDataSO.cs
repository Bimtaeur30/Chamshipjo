using UnityEngine;

namespace KTJ
{
    [CreateAssetMenu(menuName = "KTJ/Weapon")]
    public sealed class WeaponDataSO : ScriptableObject
    {
        public string label;
        [Tooltip("공격 가능한 횟수. 맨손은 설정에 관계없이 무제한입니다.")]
        [Min(1)] public int maxDurability = 10;
        [Min(0)] public float impulse = 5;
        [Min(.1f)] public float reach = 1.6f;
        [Min(.01f)] public float attackSpeed = 10;
        [Min(0)] public float holdTime = .06f;
        [Min(.01f)] public float recovery = .14f;
        [Min(0)] public float cooldown = .5f;
        [Range(1, 180)] public float arc = 120;
    }
}
