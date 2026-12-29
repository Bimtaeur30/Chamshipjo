using System.Collections;
using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>1단계. 책상 위를 날아 노란 표시까지 간다.</summary>
    public sealed class MoveStep : TutorialStep
    {
        [Tooltip("표시가 놓이는 자리. 문제 칸의 가운데가 (0, 0)이다. 마지막은 다음 단계의 공격 표시가 안내 종이에 가리지 않게 아래쪽에 둔다.")]
        [SerializeField] Vector2[] spots = { new Vector2(-5f, -3f), new Vector2(0f, 3.6f), new Vector2(5f, -3f) };
        [SerializeField, TextArea] string intro = "[나]는 여기 있어!\n살금살금 날아 보자.";
        [SerializeField, TextArea] string move = "[W A S D]로\n노란 표시까지 날아가자.";
        [Tooltip("두 번째 표시부터 차례로 나오는 글.")]
        [SerializeField, TextArea] string[] next = { "잘했어! 이번엔 [위로]!", "하나만 더!\n[오른쪽 아래]로 가자." };

        protected override IEnumerator Run()
        {
            View.ShowKeys(TutorialKey.Move);
            yield return Explain(() => Stage.PlayerSpot, intro);

            for (int i = 0; i < spots.Length; i++)
            {
                Vector2 spot = Stage.At(spots[i]);
                Stage.Marker.Show(spot);
                if (i == 0) yield return Explain(() => TutorialSpot.At(spot, 1.15f), move);
                else if (i <= next.Length) Say(next[i - 1]);
                while (!Stage.Marker.Contains(Stage.PlayerPosition)) yield return null;
                Stage.Arrow.Hide();
                Advance();
                View.Twinkle(spot);
                yield return Stage.Marker.Complete();
            }
        }

        protected override void PointHelp()
        {
            if (Done < spots.Length) Stage.Arrow.Point(Stage.At(spots[Done]));
        }
    }
}
