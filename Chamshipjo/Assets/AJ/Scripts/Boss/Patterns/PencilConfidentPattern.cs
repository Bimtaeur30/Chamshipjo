using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 확신: 오답으로 곧장 가서 버틴다. 요정의 힘도 덜 먹힌다. 내버려 두면 오답이 확정된다.
    /// </summary>
    public class PencilConfidentPattern : PencilChoosePattern
    {
        [Header("확신")]
        [SerializeField] float rushSpeed = 1f;
        [SerializeField, Range(0.1f, 1f)] float resistance = 0.75f;

        protected override float PushScale => resistance;

        protected override void Begin(BossContext ctx) { }

        protected override Vector2 Think(BossContext ctx, Vector2 position, float deltaTime)
        {
            var next = Toward(ctx, position, Favorite.Position, rushSpeed, deltaTime);
            Highlighted = Arrived(next, Favorite) ? Favorite : null;
            return next;
        }
    }
}
