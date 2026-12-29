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
        [Tooltip("한 원에 머물면 답이 확정되는 시간. 시험지의 Hold Duration과 같게 둔다.")]
        [SerializeField, Min(0.1f)] float confirmTime = 3f;
        [Tooltip("확정되기 이만큼 전에 비운다. 0.34초보다 길어야 프레임이 끊겨도 안전하다.")]
        [SerializeField, Min(0.1f)] float stopBefore = 0.4f;
        [Tooltip("오답 원에서 연필을 튕겨 내는 속도.")]
        [SerializeField] Vector2 kick = new Vector2(0f, 4.5f);

        readonly List<BossChoice> proxies = new();
        bool wrongStopped;

        /// <summary>정답 원. 보스가 X표를 쳤는지도 여기서 본다.</summary>
        public BossChoice Correct => proxies[sheet.CurrentQuestion.CorrectIndex];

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
            wrongStopped = false;
        }

        public void Hide()
        {
            foreach (BossChoice proxy in proxies) proxy.gameObject.SetActive(false);
        }

        /// <summary>
        /// 색연필이 갈 오답을 정답에서 가장 먼 두 개로 좁힌다. 둘이면 태준이는 하나에만 X표를 치고 바로 정답으로 가므로,
        /// 오답에서 정답으로 가는 순서가 언제나 같고 정답을 막으면 공격이 끝난다. 태준이가 갈 곳을 정하면 OpenAll로 되돌린다.
        /// </summary>
        public void KeepFarWrongs()
        {
            Vector2 correct = Correct.Position;
            var wrongs = proxies.FindAll(p => p.gameObject.activeSelf && !p.Correct);
            wrongs.Sort((a, b) => Vector2.Distance(b.Position, correct).CompareTo(Vector2.Distance(a.Position, correct)));
            for (int i = 2; i < wrongs.Count; i++) wrongs[i].Crossed = true;
        }

        /// <summary>모든 X표를 없던 것으로 한다.</summary>
        public void OpenAll()
        {
            foreach (BossChoice proxy in proxies) proxy.Crossed = proxy.Marked = false;
        }

        public Spot SpotAt(Vector2 point)
        {
            foreach (BossChoice proxy in proxies)
                if (proxy.gameObject.activeSelf && proxy.Contains(point)) return proxy.Correct ? Spot.Correct : Spot.Wrong;
            return Spot.Outside;
        }

        /// <summary>마지막 확인 뒤로 오답을 막은 적이 있는지.</summary>
        public bool TakeWrongStopped()
        {
            bool taken = wrongStopped;
            wrongStopped = false;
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
            if (proxy.Correct || choice.HeldTime < confirmTime - stopBefore) return;

            choice.ResetHold();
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
