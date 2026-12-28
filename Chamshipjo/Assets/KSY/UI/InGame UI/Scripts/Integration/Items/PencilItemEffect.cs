using System;
using UnityEngine;

namespace KSY.InGame
{
    /// <summary>쓴 자리를 받아 연필에 효과를 거는 아이템. 포스트잇, 풀, 웹슈터가 쓴다.</summary>
    public sealed class PencilItemEffect : IItemEffect
    {
        readonly Action<Vector2> effect;
        readonly string words;

        /// <param name="effect">아이템을 쓴 자리를 받아 하는 일</param>
        /// <param name="words">쓰고 나서 요정이 할 말</param>
        public PencilItemEffect(Action<Vector2> effect, string words)
        {
            this.effect = effect;
            this.words = words;
        }

        public string Apply(Transform user)
        {
            effect(user.position);
            return words;
        }
    }
}
