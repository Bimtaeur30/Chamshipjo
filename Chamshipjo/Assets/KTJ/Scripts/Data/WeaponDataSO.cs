using UnityEngine;

namespace KTJ
{
    [CreateAssetMenu(menuName = "KTJ/Weapon")]
    public sealed class WeaponDataSO : ScriptableObject
    {
        public string label;
        [Min(0)] public float impulse = 5;
        [Min(.1f)] public float reach = 1.6f;
        [Min(.01f)] public float attackSpeed = 10;
        [Min(0)] public float holdTime = .06f;
        [Min(.01f)] public float recovery = .14f;
        [Min(0)] public float cooldown = .5f;
        [Range(1, 180)] public float arc = 120;
    }
}
