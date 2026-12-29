using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>
    /// 오른쪽 위의 작은 목표 카드. 몇 번 해내야 하는지와 지금 쓸 키만 보여 준다.
    /// 키가 없을 때는 목표만 남게 짧아진다.
    /// </summary>
    public sealed class TutorialCard : MonoBehaviour
    {
        [SerializeField] GameObject root;
        [Tooltip("위쪽 가운데를 기준으로 출렁이는 카드.")]
        [SerializeField] JellyPart sheet;
        [Tooltip("키가 있고 없고에 따라 길이가 바뀌는 종이.")]
        [SerializeField] RectTransform paper;
        [SerializeField] TutorialGoal goal;
        [SerializeField] TutorialKeys keys;
        [SerializeField] TutorialSound sound;

        [Tooltip("키가 있을 때와 없을 때의 높이. 그림자까지 잰 도트 수다.")]
        [SerializeField] float tall = 49f;
        [SerializeField] float small = 25f;
        [Tooltip("카드가 나타난 뒤 목표 수가 나타나기까지의 시간.")]
        [SerializeField, Min(0f)] float goalDelay = 0.12f;
        [SerializeField, Min(0.01f)] float pixelSize = 4f;

        /// <summary>새 단계의 목표를 건다. 목표가 없으면 카드를 치운다.</summary>
        public void Open(int goalCount)
        {
            root.SetActive(goalCount > 0);
            ShowKeys(TutorialKey.None);
            goal.Show(goalCount, goalDelay);
            if (goalCount > 0) Drop();
        }

        public void Show(bool show)
        {
            if (show == root.activeSelf) return;
            root.SetActive(show);
            if (show) Drop();
        }

        public void Hide() => root.SetActive(false);

        public void ShowKeys(TutorialKey key)
        {
            keys.Show(key);
            Vector2 size = paper.sizeDelta;
            size.y = (key == TutorialKey.None ? small : tall) * pixelSize;
            if (size == paper.sizeDelta) return;
            paper.sizeDelta = size;
            sheet.Kick(squash: -0.03f);
        }

        public void RaiseGoal(int current, int goalCount)
        {
            if (!root.activeSelf) return;
            goal.Raise(current, current >= goalCount, sound.RollTick, () =>
            {
                sound.Goal(current);
                sheet.Kick(hop: 2f, squash: 0.03f);
            });
        }

        /// <summary>무거운 것이 옆에 떨어진 듯 튄다.</summary>
        public void Jolt() => sheet.Kick(hop: 3f, tilt: 2f);

        public void Tick(float deltaTime) => goal.Tick(deltaTime);

        void Drop()
        {
            sound.Note();
            sheet.Pose(hop: 12f, squash: -0.1f);
            sheet.Kick();
        }
    }
}
