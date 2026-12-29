using System.Collections;
using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>3단계. 한결이가 조는 사이에 연필을 때려 밀어 본다.</summary>
    public sealed class HitStep : TutorialStep
    {
        [SerializeField] Vector2 pencilSpot = Vector2.zero;
        [SerializeField, Min(0f)] float bringTime = 0.8f;
        [SerializeField, Min(0f)] float introTime = 2.5f;
        [Tooltip("안 맞은 지 이만큼 지나면 연필이 제자리로 돌아온다.")]
        [SerializeField, Min(0f)] float returnDelay = 1.5f;
        [Tooltip("이만큼 헛치면 도움말을 바로 보여 준다.")]
        [SerializeField, Min(1)] int missesForHelp = 2;
        [SerializeField, TextArea] string intro = "깜빡 잠들었네? 지금이야!\n[흰 고리]가 생기면 때리자.";
        [SerializeField, TextArea] string hit = "바짝 붙어서 마우스로 겨누고\n[왼쪽 버튼]!";
        [SerializeField, TextArea] string again = "[때린 방향]으로 밀려나네!\n다른 쪽에서도 쳐 보자.";
        [SerializeField, TextArea] string missed = "내 주먹은 짧으니까\n연필에 [더 붙어서] 치자.";

        [Tooltip("마지막으로 맞고 깼을 때 한결이의 혼잣말.")]
        [SerializeField] string wakeMurmur = "헉! 깜빡 졸았다.";

        int misses;
        bool attacking, counted;

        protected override IEnumerator Run()
        {
            misses = 0;
            attacking = counted = false;
            View.ShowKeys(TutorialKey.Attack);
            Say(intro);
            yield return Stage.Pencil.Bring(Stage.At(pencilSpot), bringTime);
            Stage.Doze.Sleep(() => Stage.Pencil.Position);
            Stage.Pencil.Pushed += OnPushed;
            Stage.Pencil.Free(returnDelay);
            Stage.Arrow.Follow(() => Stage.Pencil.Position);
            yield return Wait(introTime);
            if (Done == 0 && !Reading) Say(hit);

            while (Done < Goal) yield return null;
            // 마지막으로 때린 연필이 밀려나는 모습까지 보여 준다.
            yield return Wait(0.5f);
            yield return Stage.Pencil.TakeAway(0.5f);
        }

        // 맨손은 한 번 누르면 주먹을 다섯 번 날리므로, 공격 한 번에 한 번만 센다.
        void OnPushed()
        {
            if (counted || Done >= Goal) return;
            counted = true;
            misses = 0;
            Stage.Arrow.Hide();
            Advance();
            if (Done < Goal)
            {
                Say(again);
                return;
            }
            Stage.Doze.Wake();
            Murmur(wakeMurmur);
        }

        protected override void Tick()
        {
            if (Stage.Weapons.Attacking)
            {
                attacking = true;
                return;
            }
            if (attacking && !counted && Done < Goal && ++misses == missesForHelp)
            {
                misses = 0;
                SayRetry(missed);
                PointHelp();
            }
            attacking = counted = false;
        }

        protected override void PointHelp() => Stage.Arrow.Follow(() => Stage.Pencil.Position);

        public override void Stop()
        {
            base.Stop();
            Stage.Pencil.Pushed -= OnPushed;
        }
    }
}
