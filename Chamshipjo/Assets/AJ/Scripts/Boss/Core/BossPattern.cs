using System.Collections;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 모든 보스 패턴의 부모.
    /// 새 패턴 추가: 1) 이 클래스를 상속  2) Telegraph / Strike / Recover 구현
    /// 3) Boss 오브젝트의 자식에 컴포넌트로 붙이기 (컨트롤러가 자동으로 찾는다).
    /// 같은 스크립트를 값만 바꿔 여러 개 두면 변형 패턴이 된다.
    /// 주의: 코루틴은 여기서 StartCoroutine 하지 말고 yield return 또는 ctx.Run 을 쓸 것.
    /// (그래야 페이즈가 중간에 끝나도 같이 멈춘다)
    /// </summary>
    public abstract class BossPattern : MonoBehaviour
    {
        [SerializeField, Tooltip("콘솔에 찍히는 이름. 비우면 오브젝트 이름")] string displayName;

        [Header("선택 조건")]
        [SerializeField] BossMood moods = BossMood.Calm;
        [SerializeField, Min(0f)] float weight = 1f;
        [SerializeField, Min(1)] int minRound = 1;

        [Header("판정")]
        [SerializeField, Min(0f)] protected float damage = 1f;
        [SerializeField, Min(0f), Tooltip("타격 때 카메라 흔들림. 0이면 안 흔들림")] protected float shake = 0.5f;

        public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
        public BossMood Moods => moods;
        public float Weight => weight;
        public int MinRound => minRound;

        public virtual bool CanRun(BossContext ctx) => true;

        public IEnumerator Run(BossContext ctx)
        {
            yield return Telegraph(ctx);
            yield return Strike(ctx);
            yield return Recover(ctx);
        }

        /// <summary>예고: 플레이어가 피할 시간을 준다.</summary>
        protected abstract IEnumerator Telegraph(BossContext ctx);

        /// <summary>판정: 실제 공격.</summary>
        protected abstract IEnumerator Strike(BossContext ctx);

        /// <summary>복귀: 빈틈.</summary>
        protected virtual IEnumerator Recover(BossContext ctx) { yield break; }
    }
}
