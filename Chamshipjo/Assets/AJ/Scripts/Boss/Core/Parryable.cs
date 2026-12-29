using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>요정이 무기로 쳐서 되돌릴 수 있는 것. 콜라이더와 같이 붙인다. 판정은 BossExamFlow 가 넘겨준다.</summary>
    public class Parryable : MonoBehaviour
    {
        public bool Parried { get; private set; }

        public void Parry() => Parried = true;
    }
}
