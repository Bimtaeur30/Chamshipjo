using System;
using System.Collections;
using Chamshipjo.Boss;
using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>보스의 공격을 이름으로 골라 하나씩 실행한다. 이름은 Boss 프리팹 아래 패턴 오브젝트의 이름이다.</summary>
    public sealed class TutorialAttacks : MonoBehaviour
    {
        // 네모의 모서리까지 노란 선 안쪽에 들어오게 두는 여유.
        const float WarningMargin = 0.5f;

        [SerializeField] BossController boss;

        BossContext context;
        BossPattern[] patterns;

        public bool Playing { get; private set; }

        /// <summary>지금 바닥에 차오르는 공격 표시. 손바닥 원과 팔 네모처럼 여러 개면 모두 담는다. 없으면 비어 있다.</summary>
        public TutorialSpot Warning
        {
            get
            {
                Telegraph[] telegraphs = FindObjectsByType<Telegraph>();
                if (telegraphs.Length == 0) return TutorialSpot.None;
                Bounds area = telegraphs[0].GetComponent<SpriteRenderer>().bounds;
                foreach (Telegraph telegraph in telegraphs) area.Encapsulate(telegraph.GetComponent<SpriteRenderer>().bounds);
                return TutorialSpot.At(area.center, Mathf.Max(area.extents.x, area.extents.y) + WarningMargin);
            }
        }

        void Awake()
        {
            context = new BossContext(boss);
            patterns = boss.GetComponentsInChildren<BossPattern>(true);
        }

        /// <param name="speed">1이면 첫 번째 문제에서의 속도</param>
        public void Begin(string attack, float speed = 1f)
        {
            BossPattern pattern = Array.Find(patterns, p => p.name == attack);
            if (pattern == null)
            {
                Debug.LogError($"[튜토리얼] Boss에 '{attack}' 공격이 없습니다. 이름이 바뀌었는지 확인하세요.", this);
                return;
            }
            // 보스의 속도는 문제 번호로 정해지므로, 원하는 속도가 나오는 번호를 거꾸로 구한다.
            context.Round = boss.SpeedUpPerRound > 0f ? 1 + Mathf.RoundToInt((speed - 1f) / boss.SpeedUpPerRound) : 1;
            Playing = true;
            boss.StartCoroutine(Run(pattern));
        }

        IEnumerator Run(BossPattern pattern)
        {
            yield return pattern.Run(context);
            boss.Mood.Reset();
            Playing = false;
        }

        /// <summary>실제 게임처럼 답이 확정될 때까지 고르기를 되풀이한다.</summary>
        public void BeginAnswering() => boss.StartAnswerPhase(1);

        public void Stop()
        {
            boss.StopPhase();
            context.ClearTelegraphs();
            boss.Mood.Reset();
            Playing = false;
        }

        /// <summary>손자국, X표처럼 시험지에 남은 자국을 지운다.</summary>
        public void ClearMarks()
        {
            if (boss.Vfx) boss.Vfx.ClearMarks();
        }
    }
}
