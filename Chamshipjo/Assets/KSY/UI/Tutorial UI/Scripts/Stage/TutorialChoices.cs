using System.Collections.Generic;
using Chamshipjo.Boss;
using Exam;
using UnityEngine;
using BossChoice = Chamshipjo.Boss.AnswerChoice;
using SheetChoice = Exam.AnswerChoice;

namespace KSY.Tutorial
{
    /// <summary>
    /// 튜토리얼의 선택지. 보스가 볼 수 있게 시험지의 원 위에 보스용 선택지를 겹쳐 놓고,
    /// 오답이 확정되기 직전에 연필을 튕겨 내서 틀린 채로 넘어가지 않게 한다.
    /// </summary>
    public sealed class TutorialChoices : MonoBehaviour
    {
        /// <summary>연필이 있는 곳.</summary>
        public enum Spot { Outside, Wrong, Correct }

        [SerializeField] ExamSheet sheet;
        [SerializeField] BossController boss;

        [Header("선택지")]
        [Tooltip("시험지 선택지 원의 반지름 (월드 단위)")]
        [SerializeField, Min(0.1f)] float radius = 0.85f;
        [SerializeField] Sprite highlightSprite;
        [SerializeField] Material highlightMaterial;

        [Header("오답 막기")]
        [Tooltip("한 원에 이만큼 머물면 확정되기 전에 비운다. 시험지의 확정 시간(3초)보다 0.34초 넘게 짧아야 프레임이 끊겨도 안전하다.")]
        [SerializeField, Min(0.1f)] float holdLimit = 2.6f;
        [Tooltip("오답 원에서 연필을 튕겨 내는 속도.")]
        [SerializeField] Vector2 kick = new Vector2(0f, 4.5f);

        readonly List<BossChoice> proxies = new();
        bool wrongStopped, correctStopped;

        /// <summary>켜 두면 정답도 확정되지 않는다. 먼저 배워야 할 것이 있을 때 쓴다.</summary>
        public bool CorrectLocked { get; set; }

        /// <summary>정답 원. 보스가 X표를 쳤는지도 여기서 본다.</summary>
        public BossChoice Correct => proxies[sheet.CurrentQuestion.CorrectIndex];

        public bool AnyWrongCrossed => proxies.Exists(p => p.gameObject.activeSelf && !p.Correct && p.Crossed);

        /// <summary>지금 문제의 원 위에 보스용 선택지를 놓는다.</summary>
        public void Place()
        {
            IReadOnlyList<SheetChoice> choices = sheet.CurrentBlock.Choices;
            QuestionData question = sheet.CurrentQuestion;
            while (proxies.Count < choices.Count) proxies.Add(Create());

            for (int i = 0; i < proxies.Count; i++)
            {
                bool used = i < question.choices.Length;
                proxies[i].gameObject.SetActive(used);
                if (!used) continue;
                Vector2 center = choices[i].Center;
                proxies[i].transform.position = center;
                bool studentPick = (center - sheet.StudentTargetPosition).sqrMagnitude < 0.01f;
                proxies[i].Configure(i + 1, radius, i == question.CorrectIndex, studentPick);
            }
            CorrectLocked = wrongStopped = correctStopped = false;
        }

        public void Hide()
        {
            foreach (BossChoice proxy in proxies) proxy.gameObject.SetActive(false);
        }

        public void ClearCrosses()
        {
            foreach (BossChoice proxy in proxies) proxy.Crossed = false;
        }

        public Spot SpotAt(Vector2 point)
        {
            foreach (BossChoice proxy in proxies)
                if (proxy.gameObject.activeSelf && proxy.Contains(point)) return proxy.Correct ? Spot.Correct : Spot.Wrong;
            return Spot.Outside;
        }

        /// <summary>마지막 확인 뒤로 오답을 막은 적이 있는지.</summary>
        public bool TakeWrongStopped() => Take(ref wrongStopped);

        /// <summary>마지막 확인 뒤로 잠가 둔 정답을 비운 적이 있는지.</summary>
        public bool TakeCorrectStopped() => Take(ref correctStopped);

        static bool Take(ref bool flag)
        {
            bool taken = flag;
            flag = false;
            return taken;
        }

        void LateUpdate()
        {
            if (!sheet.IsQuestionReady) return;
            IReadOnlyList<SheetChoice> choices = sheet.CurrentBlock.Choices;
            for (int i = 0; i < proxies.Count && i < choices.Count; i++)
                if (proxies[i].gameObject.activeSelf) Guard(proxies[i], choices[i]);
        }

        void Guard(BossChoice proxy, SheetChoice choice)
        {
            // X표를 친 선택지는 시험지에서도 차오르지 않는다.
            if (proxy.Crossed)
            {
                choice.ResetHold();
                return;
            }
            if (choice.HeldTime < holdLimit || (proxy.Correct && !CorrectLocked)) return;

            choice.ResetHold();
            if (proxy.Correct)
            {
                correctStopped = true;
                return;
            }
            wrongStopped = true;
            boss.RightHand.GetComponent<PencilTip>().Push(kick);
        }

        BossChoice Create()
        {
            var choice = new GameObject("BossChoice");
            choice.transform.SetParent(transform, false);

            Sprite[] frames = boss.Vfx ? boss.Vfx.ConfidenceFrames : null;
            Sprite shape = frames != null && frames.Length > 0 ? frames[0] : highlightSprite;

            var ring = new GameObject("Highlight").AddComponent<SpriteRenderer>();
            ring.transform.SetParent(choice.transform, false);
            ring.transform.localScale = Vector3.one * (radius * 2f / shape.bounds.size.x);
            ring.sprite = shape;
            ring.sharedMaterial = highlightMaterial;
            ring.sortingOrder = 2;

            var proxy = choice.AddComponent<BossChoice>();
            proxy.UseHighlightOnly(ring, frames);
            return proxy;
        }
    }
}
