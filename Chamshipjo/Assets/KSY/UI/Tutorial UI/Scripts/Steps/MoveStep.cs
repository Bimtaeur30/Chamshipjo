using System.Collections;
using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>1단계. 책상 위를 날아 노란 표시까지 간다.</summary>
    public sealed class MoveStep : TutorialStep
    {
        [Tooltip("표시가 놓이는 자리. 문제 칸의 가운데가 (0, 0)이다.")]
        [SerializeField] Vector2[] spots = { new Vector2(-5f, -3f), new Vector2(5f, -3f), new Vector2(0f, 3.6f) };
        [SerializeField, Min(0f)] float introTime = 2.5f;
        [SerializeField, TextArea] string intro = "[몸풀기]부터 해 볼까?\n살금살금 날아 보자.";
        [SerializeField, TextArea] string move = "[W A S D]로\n노란 표시까지 날아가자.";
        [SerializeField, TextArea] string last = "하나만 더! 이번엔 [위로]!";

        protected override IEnumerator Run()
        {
            View.ShowKeys(TutorialKey.Move);
            Say(intro);
            yield return Wait(introTime);

            for (int i = 0; i < spots.Length; i++)
            {
                Say(i > 0 && i == spots.Length - 1 ? last : move);
                Stage.Marker.Show(Stage.At(spots[i]));
                while (!Stage.Marker.Contains(Stage.PlayerPosition)) yield return null;
                Stage.Arrow.Hide();
                Advance();
                View.Twinkle(Stage.At(spots[i]));
                yield return Stage.Marker.Complete();
            }
        }

        protected override void PointHelp()
        {
            if (Done < spots.Length) Stage.Arrow.Point(Stage.At(spots[Done]));
        }
    }
}
