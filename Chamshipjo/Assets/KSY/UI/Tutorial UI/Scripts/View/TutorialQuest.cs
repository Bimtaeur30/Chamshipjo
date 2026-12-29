using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace KSY.Tutorial
{
    /// <summary>
    /// 오른쪽 위의 할 일. 검은 반투명 판 위에 체크박스와 단계 이름, 할 일, 지금 쓸 키가 있다.
    /// 할 일을 해내면 체크박스에 체크가 그어진다.
    /// </summary>
    public sealed class TutorialQuest : MonoBehaviour
    {
        [SerializeField] GameObject root;

        [Header("판")]
        [SerializeField] TutorialPop pop;
        [Tooltip("판과 그 위의 것 전부. 위로 사라질 때 이것을 움직인다.")]
        [SerializeField] JellyPart body;
        [Tooltip("글 뒤에 까는 판. 키가 있고 없고에 따라 높이가 바뀐다.")]
        [SerializeField] RectTransform plate;
        [Tooltip("키가 있을 때와 없을 때의 높이. 도트 단위다.")]
        [SerializeField] float tall = 65f;
        [SerializeField] float small = 40f;
        [Tooltip("높이가 바뀌는 빠르기. 1초에 움직이는 도트 수.")]
        [SerializeField, Min(1f)] float growSpeed = 220f;

        [Header("할 일")]
        [SerializeField] TutorialPop box;
        [SerializeField] JellyPart boxBody;
        [SerializeField] InkFrames check;
        [SerializeField] Text title;
        [SerializeField] TutorialPop titlePop;
        [SerializeField] Text task;
        [SerializeField] TutorialPop taskPop;
        [Tooltip("여러 번 해야 하는 일이면 뒤에 붙는 수. {0}은 해낸 수, {1}은 해야 할 수.")]
        [SerializeField] string countFormat = " {0}/{1}";
        [SerializeField] TutorialKeys keys;

        [Header("연출")]
        [SerializeField] PixelUISpecks ink;
        [SerializeField] Color32 inkColor = new Color32(220, 51, 69, 255);
        [Tooltip("다음 할 일로 바뀌기 전에 체크를 보여 주는 시간.")]
        [SerializeField, Min(0f)] float checkedTime = 0.7f;
        [Tooltip("다 끝나고 위로 사라질 때, 살짝 내려앉는 거리와 시간. 거리는 도트 단위다.")]
        [SerializeField, Min(0f)] float leaveDip = 4f;
        [SerializeField, Min(0.01f)] float leaveDipTime = 0.14f;
        [Tooltip("화면 위로 올라가는 시간.")]
        [SerializeField, Min(0.01f)] float leaveTime = 0.4f;
        [SerializeField, Min(0.01f)] float pixelSize = 4f;
        [SerializeField] TutorialSound sound;

        readonly PixelUITimeline timeline = new PixelUITimeline(() => TutorialClock.Speed);

        string[] tasks = new string[0];
        int goal, done;
        float height, wantedHeight;

        void Awake() => ink.Setup(pixelSize);

        /// <summary>새 단계의 할 일을 띄운다.</summary>
        /// <param name="list">하나면 goalCount만큼 되풀이하는 일이고, 여러 개면 하나를 해낼 때마다 다음 것으로 바뀐다.</param>
        public void Open(string stepTitle, string[] list, int goalCount)
        {
            StopAllCoroutines();
            bool first = !root.activeSelf;
            root.SetActive(true);
            tasks = list;
            goal = goalCount;
            done = 0;
            title.text = stepTitle;
            Write();
            check.Hide();
            ShowKeys(TutorialKey.None);
            sound.Note();

            if (first)
            {
                Resize(wantedHeight);
                pop.Play();
            }
            box.Play(0.06f);
            titlePop.Play(0.1f);
            taskPop.Play(0.16f);
        }

        public void Hide()
        {
            StopAllCoroutines();
            ink.Clear();
            root.SetActive(false);
        }

        /// <summary>살짝 내려앉았다가 화면 위로 올라가 사라진다.</summary>
        public void Leave()
        {
            if (root.activeSelf) StartCoroutine(Rise());
        }

        public void ShowKeys(TutorialKey key)
        {
            keys.Show(key);
            wantedHeight = key == TutorialKey.None ? small : tall;
        }

        /// <summary>하나 해냈다. 되풀이하는 일은 다 했을 때, 차례로 하는 일은 하나마다 체크한다.</summary>
        public void Raise(int current)
        {
            StopAllCoroutines();
            bool counting = Counting;
            if (counting) done = current;
            Write();
            sound.Goal(current);
            taskPop.Kick(5f);
            if (!counting || current >= goal) StartCoroutine(Complete(current));
        }

        public void Tick(float deltaTime)
        {
            ink.Tick(deltaTime);
            if (height != wantedHeight) Resize(Mathf.MoveTowards(height, wantedHeight, growSpeed * deltaTime));
        }

        bool Counting => tasks.Length < 2 && goal > 1;

        void Write()
        {
            string text = tasks.Length == 0 ? "" : tasks[Mathf.Min(done, tasks.Length - 1)];
            task.text = Counting ? text + string.Format(countFormat, done, goal) : text;
        }

        IEnumerator Rise()
        {
            sound.Rise();
            float topMargin = -((RectTransform)transform).anchoredPosition.y / pixelSize;
            float away = topMargin + height + pixelSize;
            yield return timeline.Animate(leaveDipTime, t => body.Pose(hop: -leaveDip * PixelUIEase.Out(t)));
            yield return timeline.Animate(leaveTime, t => body.Pose(hop: Mathf.LerpUnclamped(-leaveDip, away, PixelUIEase.In(t))));
            Hide();
        }

        void Resize(float dots)
        {
            height = dots;
            plate.sizeDelta = new Vector2(plate.sizeDelta.x, Mathf.Round(dots) * pixelSize);
        }

        IEnumerator Complete(int current)
        {
            yield return TutorialCheckStroke.Draw(check, timeline, sound);
            boxBody.Kick(hop: 3f, squash: 0.1f);
            ink.Burst(Vector2.zero, 12, 90f, 80f, 100f, 0.45f, 3, inkColor, 260f);
            if (current >= goal) yield break;

            yield return timeline.Wait(checkedTime);
            done = current;
            Write();
            check.Hide();
            box.Play();
            taskPop.Play(0.05f);
        }
    }
}
