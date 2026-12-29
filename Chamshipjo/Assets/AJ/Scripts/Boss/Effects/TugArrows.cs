using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 연필이 끌려갈 쪽으로 흐르는 흰 꺾쇠. 처음 알려 주기(DrawnHint)의 그림을 같이 쓴다.
    /// 다 썼으면 Destroy 한다. 방향 고르기도 여기에 있다.
    /// </summary>
    public class TugArrows : MonoBehaviour
    {
        Sprite arrow;

        public static TugArrows Create()
        {
            var tug = new GameObject("TugArrows").AddComponent<TugArrows>();
            tug.arrow = DrawnHint.MakeArrow();
            for (int i = 0; i < 3; i++)
            {
                var view = new GameObject("Arrow").AddComponent<SpriteRenderer>();
                view.transform.SetParent(tug.transform, false);
                view.transform.localScale = Vector3.one * 1.8f;
                view.sprite = tug.arrow;
                view.sortingOrder = 50;
            }
            return tug;
        }

        public void Show(Vector2 from, Vector2 direction)
        {
            float flow = Mathf.Repeat(Time.time * 2.5f, 0.8f);
            var rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            for (int i = 0; i < transform.childCount; i++)
                transform.GetChild(i).SetPositionAndRotation(from + direction * (0.9f + i * 0.8f + flow), rotation);
        }

        /// <summary>좌우를 번갈아 잡아챈다(side 는 1 또는 -1). 책상 밖이나 다른 답 위로 끌려가는 쪽은 피한다.</summary>
        public static Vector2 PickDirection(Rect arena, Vector2 from, float distance, float side)
        {
            var choices = FindObjectsByType<AnswerChoice>();
            var ways = new[] { Vector2.right * side, Vector2.left * side, Vector2.down, Vector2.up };
            foreach (var way in ways)
            {
                var to = from + way * distance;
                if (!arena.Contains(to)) continue;
                bool onChoice = false;
                foreach (var choice in choices) onChoice |= choice.Contains(to);
                if (!onChoice) return way;
            }
            return ways[0];
        }

        void OnDestroy()
        {
            if (!arrow) return;
            Destroy(arrow.texture);
            Destroy(arrow);
        }
    }
}
