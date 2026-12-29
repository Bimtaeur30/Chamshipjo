using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>요정의 무기/아이템이 연필을 움직일 때 쓰는 창구.</summary>
    public interface IPencilMovable
    {
        Vector2 TipPosition { get; }

        /// <summary>밀기는 요정 반대쪽, 끌기는 요정 쪽 속도를 넘긴다.</summary>
        void Push(Vector2 velocity);
    }

    /// <summary>오른손(연필) 오브젝트에 붙인다. 받은 힘은 서서히 줄어든다.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class PencilTip : MonoBehaviour, IPencilMovable
    {
        [SerializeField, Min(0f)] float drag = 3.8f;
        [SerializeField, Min(0f)] float maxSpeed = 10f;

        Vector2 velocity;
        Vector2 pushed;
        float steeredUntil;
        PencilHint hint;

        public Vector2 TipPosition => transform.position;
        KTJ.Player fairy;
        KTJ.WeaponFeedback feedback;
        float nextArc;
        public float StudentControl => fairy && fairy.Relics.Has(KTJ.Relic.Oil) ? .5f : 1f;

        public void Bind(KTJ.Player owner)
        {
            fairy = owner;
            feedback = null;
            nextArc = 0;
        }

        /// <summary>고르기 패턴이 도는 동안에만 밀린다.</summary>
        public bool Movable { get; private set; }

        public void SetMovable(bool value)
        {
            Movable = value;
            Release();
            pushed = Vector2.zero;
            ShowHint(value);
        }

        // 연필심을 감싸는 링. 실제로 맞는 원(콜라이더)과 같은 자리, 같은 크기로.
        void ShowHint(bool show)
        {
            if (show && !hint && TryGetComponent(out CircleCollider2D hit))
                hint = PencilHint.Create(transform, hit.offset, hit.radius);
            if (hint) hint.Show(show);
        }

        public void Push(Vector2 push) => Push(push, 1f);

        public void Push(Vector2 push, float power)
        {
            // 안 밀릴 때는 반응하지 않는다. 반응이 있으면 밀린 줄 알게 된다.
            if (!Movable) return;
            if (fairy && push.sqrMagnitude > 0) fairy.Relics.Signal(KTJ.Relic.Oil);
            if (TryGetComponent(out SpriteFlash flash)) flash.Flash();
            if (hint) hint.Bump();
            // A boosted hit can exceed the base cap. Small follow-up hits must not brake it.
            velocity = Vector2.ClampMagnitude(velocity + push,
                Mathf.Max(velocity.magnitude, maxSpeed * Mathf.Max(1, power)));
            pushed += push;
            LastPushedAt = Time.time;
        }

        /// <summary>요정이 마지막으로 밀거나 끈 시각 (Time.time).</summary>
        public float LastPushedAt { get; private set; } = -99f;

        /// <summary>무기가 연필을 직접 끌고 다니는 중인지. 그동안에는 지나가는 원에 걸리지 않는다.</summary>
        public bool Steered => Time.time < steeredUntil;

        /// <summary>
        /// 관성 없이 이 속도로 끌고 간다. 쌓이지 않으므로 끄는 동안 물리 프레임마다 부른다.
        /// 다 끌었으면 Release 로 놓는다. 부르지 않게 되면 잠시 뒤 저절로 놓는다.
        /// </summary>
        public void Steer(Vector2 steerVelocity)
        {
            if (!Movable) return;
            velocity = steerVelocity;
            pushed += steerVelocity * Time.fixedDeltaTime;
            steeredUntil = Time.time + 0.1f;
            LastPushedAt = Time.time;
        }

        /// <summary>끌던 연필을 놓는다. 미끄러지지 않고 그 자리에 선다.</summary>
        public void Release()
        {
            steeredUntil = 0f;
            velocity = Vector2.zero;
        }

        /// <summary>선택지에 걸렸을 때 남은 힘을 없앤다.</summary>
        public void Brake() => velocity = Vector2.zero;

        /// <summary>이번 프레임에 요정 때문에 움직일 거리.</summary>
        public Vector2 Step(float deltaTime)
        {
            if (steeredUntil > 0f && !Steered) Release();
            var move = velocity * deltaTime;
            if (!Steered) velocity *= Mathf.Exp(-drag * StudentControl * deltaTime);
            if (fairy && fairy.State != KTJ.PlayerState.Dead && fairy.Relics.Has(KTJ.Relic.Static))
            {
                Vector2 away = TipPosition - (Vector2)fairy.transform.position;
                float distance = away.magnitude;
                if (distance < 2.5f)
                {
                    move += (distance > .001f ? away / distance : Vector2.up)
                        * ((1 - distance / 2.5f) * 4f * deltaTime);
                    if (deltaTime > 0 && Time.time >= nextArc)
                    {
                        nextArc = Time.time + .19f;
                        fairy.Relics.Signal(KTJ.Relic.Static);
                        if (!feedback) feedback = fairy.GetComponent<KTJ.WeaponFeedback>();
                        if (feedback) feedback.StaticArc(fairy.transform.position, TipPosition);
                    }
                }
            }
            return move;
        }

        /// <summary>마지막 확인 뒤로 맞은 적이 있는지. 팀원 코드도 쓰므로 모양을 바꾸지 말 것.</summary>
        public bool ConsumePushed() => ConsumePushed(out _);

        /// <summary>마지막 확인 뒤로 맞은 적이 있는지. push 는 그동안 받은 힘의 합.</summary>
        public bool ConsumePushed(out Vector2 push)
        {
            push = pushed;
            pushed = Vector2.zero;
            return push != Vector2.zero;
        }
    }
}
