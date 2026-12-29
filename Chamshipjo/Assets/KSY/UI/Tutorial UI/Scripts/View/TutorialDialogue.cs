using System;
using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>
    /// 요정이 말하는 대화 상자. 컷 씬의 것과 같은 모양으로, 왼쪽에 기울어진 사진이 있고 그 옆에 이름과 말이 있다.
    /// 눌러서 넘기는 말이면 다 나온 뒤에 오른쪽 아래에 Any Key와 화살표가 뜬다. 그 뒤에는 화살표와 강조한 말만 움직인다.
    /// 짚어 줄 곳이나 요정이 아래쪽에 있으면 위쪽에 뜬다.
    /// </summary>
    public sealed class TutorialDialogue : MonoBehaviour
    {
        [SerializeField] GameObject root;
        [Tooltip("아래쪽 가운데를 기준으로 출렁이는 상자.")]
        [SerializeField] JellyPart box;
        [SerializeField] RectTransform plate;
        [SerializeField] Canvas canvas;

        [Header("내용")]
        [SerializeField] JellyPart photo;
        [SerializeField] TutorialMessage message;
        [SerializeField] TutorialNextArrow arrow;

        [Header("크기와 자리. 도트 단위다")]
        [Tooltip("말이 두 줄일 때 상자의 높이. 그림자는 빼고 잰다.")]
        [SerializeField] float height = 52f;
        [Tooltip("말이 한 줄이면 이만큼 낮아진다.")]
        [SerializeField] float lineHeight = 14f;
        [Tooltip("상자 위로 튀어나온 사진의 높이.")]
        [SerializeField] float photoRise = 19f;
        [Tooltip("상자의 왼쪽 끝에서 사진의 오른쪽 끝까지.")]
        [SerializeField] float photoReach = 31f;
        [Tooltip("짚어 줄 곳을 가리지 않게 올라갈 때, 화면 아래에서 상자까지의 거리.")]
        [SerializeField] float highBottom = 136f;

        [Header("연출")]
        [Tooltip("쏙 들어가는 시간.")]
        [SerializeField, Min(0.01f)] float closeTime = 0.1f;
        [SerializeField, Min(0.01f)] float pixelSize = 4f;

        RectTransform body;
        Vector2 home;
        Transform player;
        float closed;
        bool closing, asking;

        /// <summary>떠 있거나 사라지는 중인지.</summary>
        public bool Busy => root.activeSelf;
        /// <summary>말이 다 나왔는지.</summary>
        public bool Finished => message.Finished;

        /// <summary>상자가 튀어나온 순간. 떠 있는 채로 말만 바뀔 때는 부르지 않는다.</summary>
        public event Action Opened;
        /// <summary>강조한 글자가 찍힌 순간.</summary>
        public event Action Stamped
        {
            add => message.Stamped += value;
            remove => message.Stamped -= value;
        }

        void Awake()
        {
            body = (RectTransform)root.transform;
            home = body.anchoredPosition;
            Hide();
        }

        /// <summary>게임 중에 가리지 말아야 할 요정을 알려 준다.</summary>
        public void Setup(Transform fairy) => player = fairy;

        /// <summary>눌러서 넘기는 말. Close를 부를 때까지 사라지지 않는다.</summary>
        /// <param name="spot">같이 짚어 주는 곳. 이곳을 덜 가리는 높이에 뜬다.</param>
        public void Ask(string text, TutorialSpot spot) => Show(text, Free(spot, TutorialSpot.None), true);

        /// <summary>게임을 하는 동안 지나가듯 띄우는 말. 요정도 가리지 않는 높이에 뜬다.</summary>
        public void Pass(string text, TutorialSpot spot) => Show(text, Free(spot, Fairy), false);

        /// <summary>옆에 고를 것을 함께 보여 주는 말. 눌러도 넘어가지 않으므로 화살표가 없다.</summary>
        public void Offer(string text) => Show(text, home, false);

        /// <summary>고개를 젓듯 흔들린다.</summary>
        public void Shake() => box.Kick(tilt: 1.6f);

        void Show(string text, Vector2 place, bool ask)
        {
            asking = ask;
            bool opening = !Busy || closing || body.anchoredPosition != place;
            root.SetActive(true);
            closing = false;
            if (opening)
            {
                body.anchoredPosition = place;
                box.Pose(squash: -0.12f, zoom: -0.4f);
            }
            // 넘길 때마다 종이를 꾹 눌렀다 뗀 듯 출렁인다.
            box.Kick(squash: opening ? 0f : 0.022f);

            text = KTJ.ExamStudent.Dialogue(text);
            Resize(text);
            if (opening) photo.Pose(hop: 5f, squash: -0.12f);
            photo.Kick(hop: opening ? 0f : -0.9f);
            message.Play(text);
            arrow.Hide();
            if (opening) Opened?.Invoke();
        }

        /// <summary>남은 글자를 한꺼번에 보여 준다.</summary>
        public void Finish() => message.Finish();

        /// <summary>쏙 들어간다.</summary>
        public void Close()
        {
            if (closing) return;
            closing = true;
            closed = 0f;
        }

        /// <summary>연출 없이 바로 치운다.</summary>
        public void Hide()
        {
            closing = false;
            root.SetActive(false);
        }

        void Resize(string text)
        {
            float dots = text.IndexOf('\n') < 0 ? height - lineHeight : height;
            Vector2 size = plate.sizeDelta;
            size.y = dots * pixelSize;
            plate.sizeDelta = size;
        }

        TutorialSpot Fairy => player == null ? TutorialSpot.None : TutorialSpot.At(player.position, 0.8f);

        // 아래쪽이 더 많이 가리면 위쪽으로 올라간다.
        Vector2 Free(TutorialSpot spot, TutorialSpot fairy)
        {
            var high = new Vector2(home.x, highBottom * pixelSize);
            return Covered(home.y, spot) + Covered(home.y, fairy) > Covered(high.y, spot) + Covered(high.y, fairy) ? high : home;
        }

        // 상자가 bottom에 있을 때 세로로 얼마나 가리는지.
        float Covered(float bottom, TutorialSpot spot)
        {
            if (spot.Empty) return 0f;
            spot.Locate(Camera.main, out Vector2 middle, out Vector2 radii);
            // 화면 비율에 맞춰 옮기거나 줄인 상자의 자리로 바꾼다.
            var holder = (RectTransform)body.parent;
            float scale = holder.localScale.x;
            middle = (middle / canvas.scaleFactor - holder.anchoredPosition) / scale;
            radii /= canvas.scaleFactor * scale;
            float left = home.x - plate.sizeDelta.x * 0.5f;
            if (middle.x - radii.x > left + plate.sizeDelta.x) return 0f;
            bool underPhoto = middle.x - radii.x < left + photoReach * pixelSize;
            float top = bottom + (height + (underPhoto ? photoRise : 0f)) * pixelSize;
            return Mathf.Max(0f, Mathf.Min(top, middle.y + radii.y) - Mathf.Max(bottom, middle.y - radii.y));
        }

        void Update()
        {
            if (!Busy) return;
            float deltaTime = TutorialClock.Delta;
            if (closing)
            {
                closed += deltaTime / closeTime;
                if (closed < 1f) box.Pose(zoom: -PixelUIEase.In(closed));
                else Hide();
                return;
            }
            message.Tick(deltaTime);
            if (asking && Finished) arrow.Beckon(deltaTime);
        }
    }
}
