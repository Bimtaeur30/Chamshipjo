using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>패턴이 쓰는 공용 기능 모음. 패턴끼리 공유할 것은 여기에 추가한다.</summary>
    public class BossContext
    {
        readonly BossController controller;
        readonly List<Telegraph> telegraphs = new();
        readonly List<GameObject> spawned = new();
        readonly HashSet<IBossHittable> scratch = new();

        public BossContext(BossController controller) => this.controller = controller;

        public HandActor LeftHand => controller.LeftHand;
        public HandActor RightHand => controller.RightHand;
        public Rect Arena => controller.Arena;
        public Rect PlayerArea => controller.PlayerArea;
        public Vector2 Offset => controller.Offset;
        public int Round { get; set; } = 1;

        /// <summary>라운드가 오를수록 빨라지는 배율.</summary>
        public float Speed => (1f + (Round - 1) * controller.SpeedUpPerRound) * SpeedScale;

        /// <summary>2페이즈 단계별 배율.</summary>
        public float SpeedScale { get; set; } = 1f;

        /// <summary>손바닥과 연필이 공중에서 겨누지 않고 바로 내려온다 (킬러문항).</summary>
        public bool DirectPalm { get; set; }

        public Vector2 PlayerPosition =>
            controller.Player ? (Vector2)controller.Player.position : Arena.center;

        public bool ExternalJudge => controller.ExternalJudge;
        public Transform PlayerTransform => controller.Player;

        public void SetAnswering(bool value) => controller.SetAnswering(value);
        public void SetBrowsing(bool value) => controller.Browsing = value;
        public void DamageStudent(float amount) => controller.TakeDamage(amount);

        /// <summary>반격 성공. 2페이즈에서는 이것이 쌓이면 맞은 손이 쓰러진다.</summary>
        public void Counter(HandActor hand) => controller.NotifyCounter(hand);

        /// <summary>짜증 게이지 0~1.</summary>
        public float Annoyance => controller.Mood.Normalized;

        public BossVfx Vfx => controller.Vfx;

        /// <summary>학생이 말풍선으로 말한다. 말풍선이 없는 씬이면 false.</summary>
        public bool Say(string line) => controller.Say(line);
        /// <summary>혼잣말. 방금 말했으면 하지 않는다.</summary>
        public bool Chat(string[] lines) => controller.Chat(lines);
        public bool ChatDirty() => controller.ChatDirty();

        public void Play(BossSound sound)
        {
            if (controller.Sounds) controller.Sounds.Play(sound);
        }

        /// <summary>seconds 뒤에 끝나도록 소리를 낸다. 그 전에 페이즈가 끝나면 나지 않는다.</summary>
        public void PlayBefore(BossSound sound, float seconds)
        {
            if (controller.Sounds) Run(controller.Sounds.PlayBefore(sound, seconds));
        }

        /// <summary>StopSustained 를 부르거나 페이즈가 끝날 때까지 이어지는 소리.</summary>
        public void Sustain(BossSound sound)
        {
            if (controller.Sounds) controller.Sounds.Sustain(sound);
        }

        public void StopSustained()
        {
            if (controller.Sounds) controller.Sounds.StopSustained();
        }

        /// <summary>손바닥이 닿은 자리의 자국과 터지는 연출.</summary>
        public void SlapEffect(Vector2 position, float power, bool hitStop)
        {
            if (Vfx) Vfx.Slap(LeftHand.Sprite, position, power, hitStop);
        }

        public void Shake(float force) => controller.NotifyImpact(force);

        public void AddAnnoyance(float amount) => controller.AddAnnoyance(amount);

        public void Confirm(AnswerChoice choice) => controller.NotifyAnswerConfirmed(choice);

        public float Scaled(float seconds) => seconds / Speed;

        /// <summary>답 위에 머물러야 하는 시간. 유물 효과가 들어간다.</summary>
        public float HoldTime(bool correct, float seconds) => controller.AdjustHold?.Invoke(correct, seconds) ?? seconds;

        public WaitForSeconds Wait(float seconds) => new(Scaled(seconds));

        /// <summary>동시에 돌릴 코루틴용.</summary>
        public Coroutine Run(IEnumerator routine) => controller.StartCoroutine(routine);

        public Vector2 ClampToArena(Vector2 p) => new(
            Mathf.Clamp(p.x, Arena.xMin, Arena.xMax),
            Mathf.Clamp(p.y, Arena.yMin, Arena.yMax));

        /// <summary>요정이 갈 수 있는 곳 안으로 맞춘다. 요정을 노리는 공격은 이것을 써야 화면 끝까지 닿는다.</summary>
        public Vector2 ClampToPlayerArea(Vector2 p) => Vector2.Max(PlayerArea.min, Vector2.Min(PlayerArea.max, p));

        /// <summary>요정이 갈 수 있는 곳 중 아무 데나.</summary>
        public Vector2 RandomPoint() => new(
            Random.Range(PlayerArea.xMin, PlayerArea.xMax),
            Random.Range(PlayerArea.yMin, PlayerArea.yMax));

        public Telegraph ShowCircle(Vector2 center, float radius, float duration) =>
            Track(Telegraph.Circle(center, radius, Scaled(duration)));

        public Telegraph ShowBox(Vector2 center, Vector2 size, float duration, bool fromRight = false) =>
            Track(Telegraph.Box(center, size, Scaled(duration), fromRight));

        Telegraph Track(Telegraph t)
        {
            telegraphs.RemoveAll(x => !x);
            telegraphs.Add(t);
            return t;
        }

        /// <summary>패턴이 만든 오브젝트. 페이즈가 중간에 끝나면 같이 지운다.</summary>
        public void Track(GameObject go)
        {
            spawned.RemoveAll(x => !x);
            spawned.Add(go);
        }

        /// <summary>Track 한 것 중 페이즈가 끝나도 남길 것.</summary>
        public void Keep(GameObject go)
        {
            spawned.Remove(go);
            if (Vfx) Vfx.Keep(go);
        }

        public void ClearTelegraphs()
        {
            foreach (var go in spawned)
                if (go) Object.Destroy(go);
            spawned.Clear();

            foreach (var t in telegraphs)
                if (t) Object.Destroy(t.gameObject);
            telegraphs.Clear();
        }

        // 요정의 몸(반지름 0.32)이 예고에 살짝 걸친 정도로는 맞지 않게, 판정을 보이는 것보다 이만큼 안쪽으로 줄인다.
        const float HitGrace = 0.2f;

        /// <param name="alreadyHit">지속 판정에서 같은 대상을 두 번 때리지 않게 넘긴다.</param>
        public void HitCircle(Vector2 center, float radius, float damage, BossPattern source,
            HashSet<IBossHittable> alreadyHit = null, Vector2 knockback = default) =>
            Apply(Physics2D.OverlapCircleAll(center, Mathf.Max(0.05f, radius - HitGrace)), center, damage, source, alreadyHit, knockback);

        public void HitBox(Vector2 center, Vector2 size, float damage, BossPattern source,
            HashSet<IBossHittable> alreadyHit = null, Vector2 knockback = default) =>
            Apply(Physics2D.OverlapBoxAll(center, Vector2.Max(size - Vector2.one * (HitGrace * 2f), Vector2.one * 0.1f), 0f), Spine(center, size), damage, source, alreadyHit, knockback);

        // 팔처럼 긴 범위는 한가운데가 아니라 요정 바로 옆에서 때린 것으로 본다.
        Vector2 Spine(Vector2 center, Vector2 size)
        {
            var reach = Vector2.Max(size - Vector2.one * Mathf.Min(size.x, size.y), Vector2.zero) * 0.5f;
            return Vector2.Max(center - reach, Vector2.Min(center + reach, PlayerPosition));
        }

        /// <summary>범위와 상관없이 요정에게 바로 벌을 준다. from 은 공격이 온 자리.</summary>
        public void HitPlayer(float damage, BossPattern source, Vector2 from)
        {
            if (!controller.Player) return;
            var target = controller.Player.GetComponentInParent<IBossHittable>();
            target?.OnBossHit(new BossHit(from, damage, source));
        }

        void Apply(Collider2D[] colliders, Vector2 origin, float damage, BossPattern source,
            HashSet<IBossHittable> alreadyHit, Vector2 knockback = default)
        {
            if (alreadyHit == null)
            {
                scratch.Clear();
                alreadyHit = scratch;
            }

            foreach (var col in colliders)
            {
                var target = col.GetComponentInParent<IBossHittable>();
                if (target != null && alreadyHit.Add(target))
                    target.OnBossHit(new BossHit(origin, damage, source, knockback));
            }
        }
    }
}
