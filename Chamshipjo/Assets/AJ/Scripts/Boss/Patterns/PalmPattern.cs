using System.Collections;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>킬러문항 손바닥: 요정이 있던 자리를 바로 내려찍는다. count 로 연타.</summary>
    public class PalmPattern : BossPattern
    {
        [SerializeField, Min(1)] int count = 1;
        [SerializeField, Tooltip("첫 번째 예고 시간")] float warnTime = 1f;
        [SerializeField, Tooltip("이어지는 연타의 예고 시간")] float comboWarnTime = 0.8f;

        public override bool LeftHandOnly => true;

        protected override IEnumerator Telegraph(BossContext ctx)
        {
            ctx.LeftHand.SetPose(HandPose.Back);
            yield break;
        }

        protected override IEnumerator Strike(BossContext ctx)
        {
            for (int i = 0; i < count; i++)
            {
                yield return Palm.Slam(ctx, this, ctx.ClampToArena(ctx.PlayerPosition), i == 0 ? warnTime : comboWarnTime, damage, shake);
                yield return ctx.Wait(0.12f);
            }
        }

        protected override IEnumerator Recover(BossContext ctx) => Palm.Hide(ctx, this, damage);
    }
}
