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

        [Header("2페이즈(보스 러시)")]
        [SerializeField, Tooltip("시험지를 찢은 뒤 나오는 패턴")] bool inRush;
        [SerializeField, Min(0), Tooltip("러시 처음에 한 번씩 보여주는 순서. 0이면 처음에는 안 나온다")] int rushIntro;

        [Header("판정")]
        [SerializeField, Min(0f)] protected float damage = 1f;
        [SerializeField, Min(0f), Tooltip("타격 때 카메라 흔들림. 0이면 안 흔들림")] protected float shake = 0.5f;

        [Header("대사")]
        [SerializeField, Tooltip("패턴을 시작하며 이 중 하나를 말한다. 비우면 안 한다")] string[] openLines;

        public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
        public BossMood Moods => moods;
        public float Weight => weight;
        public int MinRound => minRound;
        public bool InRush => inRush;
        public int RushIntro => rushIntro;

        /// <summary>요정이 반격해서 학생을 다치게 할 수 있는 패턴인지. 2페이즈 연속 공격은 이런 패턴으로 끝난다.</summary>
        public virtual bool CanCounter => false;

        /// <summary>왼손만 쓰는지. 킬러문항에서 오른손 공격과 동시에 나올 수 있다.</summary>
        public virtual bool LeftHandOnly => false;

        public virtual bool CanRun(BossContext ctx) => true;

        public IEnumerator Run(BossContext ctx)
        {
            OpenTalk(ctx);
            yield return Telegraph(ctx);
            yield return Strike(ctx);
            yield return Recover(ctx);
        }

        protected bool HasOpenLines => openLines != null && openLines.Length > 0;

        /// <summary>시작하며 하는 말.</summary>
        protected virtual void OpenTalk(BossContext ctx) => ctx.Chat(openLines);

        /// <summary>요정의 무기로 밀고 당길 수 있는 물건. 움직이는 것은 패턴이 매 프레임 Step 으로 해야 한다.</summary>
        protected internal static PencilTip Pushable(BossContext ctx, string name, Vector2 position, float radius)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            var pencil = ctx.RightHand.GetComponentInChildren<Collider2D>();
            if (pencil) go.layer = pencil.gameObject.layer;   // 무기가 찾는 레이어
            go.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            var area = go.AddComponent<CircleCollider2D>();
            area.isTrigger = true;
            area.radius = radius;
            var tip = go.AddComponent<PencilTip>();
            tip.SetMovable(true);
            ctx.Track(go);
            return tip;
        }

        /// <summary>학생이 다친다: 손이 밀려나며 빨갛게 번쩍이고 부르르 떤다.</summary>
        protected static IEnumerator Hurt(BossContext ctx, HandActor hand, Vector2 from, Vector2 knock, float studentDamage, float stunTime)
        {
            ctx.Shake(2.2f);
            if (studentDamage > 0f) ctx.Counter(hand);
            ctx.DamageStudent(studentDamage);
            if (ctx.Vfx)
            {
                ctx.Vfx.Thud(from, 1.3f);
                ctx.Vfx.Freeze(0.12f);
            }

            for (float t = 0f; t < stunTime; t += Time.deltaTime)
            {
                float k = t / stunTime;
                hand.Jitter = Random.insideUnitCircle * (0.28f * (1f - k));
                hand.Place(from + knock * (1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.12f), 3f)), 0f);
                hand.Tint(k < 0.6f && Mathf.Repeat(t * 9f, 1f) < 0.5f ? new Color(1f, 0.35f, 0.3f) : Color.white);
                yield return null;
            }
            hand.Jitter = Vector2.zero;
            hand.ClearTint();
        }

        /// <summary>예고: 플레이어가 피할 시간을 준다.</summary>
        protected abstract IEnumerator Telegraph(BossContext ctx);

        /// <summary>판정: 실제 공격.</summary>
        protected abstract IEnumerator Strike(BossContext ctx);

        /// <summary>복귀: 빈틈.</summary>
        protected virtual IEnumerator Recover(BossContext ctx) { yield break; }
    }
}
