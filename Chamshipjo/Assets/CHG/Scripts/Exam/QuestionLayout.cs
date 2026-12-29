using System;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Exam
{
    /// <summary>문제 칸의 배치. 여러 개를 같이 켤 수 있고, 아무것도 켜지 않으면 1번부터 한 줄로 놓인다.</summary>
    [Flags]
    public enum ChoiceLayout
    {
        Row = 0,
        [InspectorName("번호 거꾸로")] Reversed = 1,
        [InspectorName("흩뿌리기")] Scattered = 2,
        [InspectorName("문제 뒤집기")] UpsideDown = 4,
        [InspectorName("답만 뒤집기")] ChoicesUpsideDown = 8,
    }

    /// <summary>문제 한 칸 안에서 선택지를 옮긴다. 한 줄 배치는 프리팹에 놓인 위치를 그대로 쓴다.</summary>
    public class QuestionLayout : MonoBehaviour
    {
        [SerializeField] Transform[] choices;
        [Tooltip("흩뿌릴 자리를 내주려고 위로 올리는 것들 (지문, 채점 표시)")]
        [SerializeField] Transform[] heading;

        [Header("흩뿌리기")]
        [SerializeField, Min(0f)] float headingRaise = 1f;
        [Tooltip("선택지가 흩어지는 영역의 가운데 높이")]
        [SerializeField] float scatterCenterY = -0.35f;
        [Tooltip("선택지가 흩어지는 영역의 크기 (원의 중심 기준)")]
        [SerializeField] Vector2 scatterSize = new(11f, 2f);
        [Tooltip("자리마다 무작위로 더 어긋나는 거리. 크게 하면 선택지끼리 겹칠 수 있다.")]
        [SerializeField] Vector2 scatterJitter = new(0.05f, 0.35f);
        [Tooltip("선택지가 기울어지는 최대 각도")]
        [SerializeField, Range(0f, 180f)] float maxTilt = 10f;

        [Header("답만 뒤집기")]
        [Tooltip("뒤집힌 답은 글자가 원 위로 올라오므로, 지문에 닿지 않게 선택지를 아래로 내리는 거리")]
        [SerializeField, Min(0f)] float flippedDrop = 0.6f;
        [Tooltip("같은 이유로 지문을 더 올리는 거리")]
        [SerializeField, Min(0f)] float flippedHeadingRaise = 0.4f;

        Vector3[] choiceHomes, headingHomes;

        /// <param name="count">보이는 선택지 수</param>
        public void Apply(ChoiceLayout layout, int count)
        {
            if (choiceHomes == null)
            {
                choiceHomes = choices.Select(t => t.localPosition).ToArray();
                headingHomes = heading.Select(t => t.localPosition).ToArray();
            }

            bool scattered = layout.HasFlag(ChoiceLayout.Scattered);
            bool upsideDown = layout.HasFlag(ChoiceLayout.UpsideDown);
            bool choicesFlipped = layout.HasFlag(ChoiceLayout.ChoicesUpsideDown);
            float choiceTurn = choicesFlipped ? 180f : 0f;
            Vector3 choiceDrop = Vector3.down * (choicesFlipped ? flippedDrop : 0f);
            Vector3 raise = Vector3.up * ((scattered ? headingRaise : 0f) + (choicesFlipped ? flippedHeadingRaise : 0f));

            transform.localRotation = Quaternion.Euler(0f, 0f, upsideDown ? 180f : 0f);
            for (int i = 0; i < heading.Length; i++)
                heading[i].localPosition = headingHomes[i] + raise;

            if (scattered)
            {
                Scatter(count, choiceDrop, choiceTurn);
                return;
            }

            for (int i = 0; i < count; i++)
            {
                choices[i].localPosition = choiceHomes[layout.HasFlag(ChoiceLayout.Reversed) ? count - 1 - i : i] + choiceDrop;
                choices[i].localRotation = Quaternion.Euler(0f, 0f, choiceTurn);
            }
        }

        // 완전히 무작위로 놓으면 겹치므로, 아래·위로 엇갈린 자리에 섞어 넣고 조금씩 어긋나게 한다.
        void Scatter(int count, Vector3 drop, float turn)
        {
            int[] order = Enumerable.Range(0, count).OrderBy(_ => Random.value).ToArray();
            for (int slot = 0; slot < count; slot++)
            {
                float x = count > 1 ? (slot / (count - 1f) - 0.5f) * scatterSize.x : 0f;
                float y = scatterCenterY + (slot % 2 == 0 ? -0.5f : 0.5f) * scatterSize.y;
                Transform choice = choices[order[slot]];
                choice.localPosition = drop + new Vector3(
                    x + Random.Range(-scatterJitter.x, scatterJitter.x),
                    y + Random.Range(-scatterJitter.y, scatterJitter.y));
                choice.localRotation = Quaternion.Euler(0f, 0f, turn + Random.Range(-maxTilt, maxTilt));
            }
        }
    }
}
