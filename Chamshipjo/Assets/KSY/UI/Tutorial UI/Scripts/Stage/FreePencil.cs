using System;
using System.Collections;
using Chamshipjo.Boss;
using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>
    /// 학생이 힘을 주지 않고 놓아 둔 연필. 맞은 만큼만 밀리고, 가만히 두면 제자리로 돌아온다.
    /// 밀리는 거리와 원에 걸리는 거리는 보스의 고르기 공격과 같다.
    /// </summary>
    public sealed class FreePencil : MonoBehaviour
    {
        [SerializeField] BossController boss;
        [SerializeField, Min(0f), Tooltip("밀리는 거리 배율")] float knockbackScale = 2.2f;
        [SerializeField, Min(0f), Tooltip("제자리로 돌아오는 속도")] float returnSpeed = 3f;
        [SerializeField, Min(0f), Tooltip("원 반지름의 몇 배 안에 들어오면 걸리는지")] float catchScale = 1.25f;
        [SerializeField, Min(0f), Tooltip("원 가운데로 끌려 들어가는 속도")] float catchPull = 2.5f;

        PencilTip tip;
        Vector2 home;
        AnswerChoice ring;
        float returnDelay, idle;
        bool free;

        HandActor Hand => boss.RightHand;
        PencilTip Tip => tip ? tip : tip = Hand.GetComponent<PencilTip>();

        public Vector2 Position => Hand.Position;

        /// <summary>연필심에 흰 고리가 켜져 있어서 때리면 밀리는지. 보스가 움직일 때도 알 수 있다.</summary>
        public bool CanHit => Tip.Movable;

        /// <summary>설명할 때 짚는 연필의 자리. 무슨 색 연필인지도 보이게 심에서 오른쪽으로 조금 넓게 잡는다.</summary>
        public TutorialSpot Spot => TutorialSpot.At(Position + new Vector2(0.55f, 0f), 1.55f);

        /// <summary>요정에게 맞은 프레임마다 한 번.</summary>
        public event Action Pushed;

        /// <summary>손이 연필을 들고 온다. 아직 밀리지 않는다.</summary>
        public IEnumerator Bring(Vector2 where, float seconds)
        {
            home = where;
            Hand.SetPose(HandPose.Pencil);
            yield return Hand.MoveTo(where, 0f, seconds);
        }

        /// <summary>이제부터 때릴 수 있다. 연필심에 흰 고리가 켜진다.</summary>
        /// <param name="secondsToReturn">안 맞은 지 이만큼 지나면 제자리로 돌아온다.</param>
        /// <param name="catchingRing">연필이 걸려 멈출 원. 없으면 비운다.</param>
        public void Free(float secondsToReturn, AnswerChoice catchingRing = null)
        {
            returnDelay = secondsToReturn;
            ring = catchingRing;
            idle = 0f;
            free = true;
            Tip.SetMovable(true);
        }

        /// <summary>손이 연필을 도로 가져간다.</summary>
        public IEnumerator TakeAway(float seconds)
        {
            Stop();
            yield return Hand.ReturnHome(seconds);
        }

        public void Stop()
        {
            if (!free) return;
            free = false;
            Tip.SetMovable(false);
        }

        void Update()
        {
            if (!free) return;
            Vector2 position = Clamp(Hand.Position + Tip.Step(Time.deltaTime) * knockbackScale);

            idle += Time.deltaTime;
            if (Tip.ConsumePushed())
            {
                idle = 0f;
                Pushed?.Invoke();
            }

            if (ring && Vector2.Distance(position, ring.Position) <= ring.Radius * catchScale)
            {
                // 끌어오는 무기는 연필이 원을 지나도 계속 당기므로 걸린 동안에는 매번 힘을 뺀다.
                Tip.Brake();
                position = Vector2.MoveTowards(position, ring.Position, catchPull * Time.deltaTime);
            }
            else if (idle >= returnDelay)
            {
                position = Vector2.MoveTowards(position, home, returnSpeed * Time.deltaTime);
            }
            Hand.Place(position, 0f);
        }

        Vector2 Clamp(Vector2 point)
        {
            Rect area = boss.Arena;
            return new Vector2(Mathf.Clamp(point.x, area.xMin, area.xMax), Mathf.Clamp(point.y, area.yMin, area.yMax));
        }
    }
}
