using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 자식 오브젝트의 패턴들을 묶어서 실행. 예: 연필 들고 → 왼손으로 치기.
    /// 동시에 실행할 때는 서로 다른 손을 쓰는 패턴끼리 묶을 것.
    /// </summary>
    public class ComboPattern : BossPattern
    {
        [SerializeField] bool simultaneous;

        readonly List<BossPattern> parts = new();

        void Awake()
        {
            foreach (Transform child in transform)
                if (child.TryGetComponent(out BossPattern pattern))
                    parts.Add(pattern);
        }

        public override bool CanRun(BossContext ctx) => parts.Count > 0;

        protected override IEnumerator Telegraph(BossContext ctx) { yield break; }

        protected override IEnumerator Strike(BossContext ctx)
        {
            if (!simultaneous)
            {
                foreach (var part in parts) yield return part.Run(ctx);
                yield break;
            }

            var running = new List<Coroutine>();
            foreach (var part in parts) running.Add(ctx.Run(part.Run(ctx)));
            foreach (var routine in running) yield return routine;
        }
    }
}
