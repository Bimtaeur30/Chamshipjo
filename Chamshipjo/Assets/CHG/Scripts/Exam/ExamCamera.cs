using Unity.Cinemachine;
using UnityEngine;

namespace Exam
{
    /// <summary>
    /// 시험지를 비추는 카메라. 시험지는 제자리에 있고 카메라가 전체를 보여주거나 한 문제로 다가간다.
    /// 직접 옮기는 것은 시네머신 카메라(rig)이고, 메인 카메라는 CinemachineBrain이 rig를 따라가게 한다.
    /// StartExam을 부르기 전에는 rig가 꺼져 있어 메인 카메라를 건드리지 않는다.
    /// </summary>
    [DefaultExecutionOrder(1150)] // DeskPerspective(1000)와 PlayfieldCameraFit(1100) 이후
    public class ExamCamera : MonoBehaviour
    {
        [Tooltip("비워 두면 메인 카메라를 쓴다.")]
        [SerializeField] Camera target;
        [Tooltip("시험지를 비추는 시네머신 카메라. 시험을 시작할 때 켜진다.")]
        [SerializeField] CinemachineCamera rig;
        [Tooltip("화면에 늘 꽉 차게 따라다니는 책상 그림. 아래의 책상과 바닥을 넣으면 쓰지 않는다.")]
        [SerializeField] Sprite deskSprite;
        SpriteRenderer desk;
        [Tooltip("문제를 풀 때의 카메라 크기 (Orthographic Size)")]
        [SerializeField, Min(0.1f)] float questionSize = 5f;
        [Tooltip("전체를 보여줄 때 시험지가 화면에서 차지하는 비율")]
        [SerializeField, Range(0.1f, 1f)] float overviewFill = 0.94f;

        [Header("제자리에 있는 책상과 바닥")]
        [Tooltip("시험지 밑에 놓는 책상. 가운데를 세로로 반복해 시험지보다 길게 늘린다. 바닥과 함께 넣어야 쓴다.")]
        [SerializeField] Sprite tableSprite;
        [Tooltip("책상 밑에 반복해서 까는 바닥 무늬")]
        [SerializeField] Sprite floorSprite;
        [Tooltip("책상의 폭. 시험지의 폭은 18이다.")]
        [SerializeField, Min(1f)] float tableWidth = 60f;
        [Tooltip("시험지 위로 보이는 책상의 길이")]
        [SerializeField, Min(0f)] float tableTop = 2f;
        SpriteRenderer floor;
        Rect tablePaper;

        [Header("이동")]
        [Tooltip("다가가거나 다음 문제로 내려가는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] float moveDuration = 1f;
        [Tooltip("클수록 처음에 더 빨리 가고 끝에서 더 천천히 멈춘다. 1이면 일정한 속도.")]
        [SerializeField, Range(1f, 8f)] float slowdown = 4f;

        Vector2 fromCenter, toCenter;
        float fromSize, toSize;
        float moveTime, duration;

        public Camera Target
        {
            get
            {
                if (target == null) target = Camera.main;
                return target;
            }
            set => target = value;
        }

        /// <summary>문제로 다가가거나 다음 문제로 내려가는 데 걸리는 시간(초)</summary>
        public float MoveDuration => moveDuration;

        /// <summary>문제를 풀 때보다 몇 배 넓게 보고 있는지</summary>
        public float Widening => rig.Lens.OrthographicSize / questionSize;

        /// <summary>이 문제를 풀 때 화면에 보이는 영역 (월드 좌표)</summary>
        public Rect QuestionArea(Vector2 center)
        {
            var size = new Vector2(questionSize * Target.aspect, questionSize) * 2f;
            return new Rect(center - size / 2f, size);
        }

        public void MoveToQuestion(Vector2 center) => MoveTo(center, questionSize, moveDuration);

        public void SnapToWhole(Rect area)
        {
            TakeOver();
            if (HasTable) SetTable(area, 1f);
            MoveToWhole(area, moveDuration);
            Tick(duration);
        }

        /// <summary>시험지 전체가 보일 때까지 물러난다.</summary>
        public void MoveToWhole(Rect area, float seconds) => MoveTo(area.center, WholeSize(area), seconds);

        /// <summary>시험지 전체를 보여줄 때의 카메라 크기</summary>
        public float WholeSize(Rect area) => Mathf.Max(area.height, area.width / Target.aspect) / 2f / overviewFill;

        /// <returns>도착했으면 true</returns>
        public bool Tick(float deltaTime)
        {
            moveTime = Mathf.Min(moveTime + deltaTime, duration);
            float t = 1f - Mathf.Pow(1f - moveTime / duration, slowdown);

            // 카메라 크기가 아니라 화면에 보이는 배율을 고르게 바꿔야 다가갈 때 급하게 확대되지 않는다.
            float fromZoom = 1f / fromSize, toZoom = 1f / toSize;
            float zoom = Mathf.Lerp(fromZoom, toZoom, t);
            Vector2 center = Vector2.Lerp(fromCenter * fromZoom, toCenter * toZoom, t) / zoom;

            rig.Lens.OrthographicSize = 1f / zoom;
            rig.transform.position = new Vector3(center.x, center.y, Target.transform.position.z);
            return moveTime >= duration;
        }

        // 메인 카메라가 시네머신 카메라를 따라가게 한다.
        void TakeOver()
        {
            // 그림을 나중에 갈아 끼우면 반복해 그리는 크기가 어긋나므로 처음부터 쓸 그림으로 만든다.
            Sprite backdrop = HasTable ? tableSprite : deskSprite;
            if (!desk && backdrop) desk = NewBackdrop("Desk", transform, backdrop, -10);
            if (rig.gameObject.activeSelf) return;

            if (!Target.TryGetComponent(out CinemachineBrain _))
            {
                var brain = Target.gameObject.AddComponent<CinemachineBrain>();
                brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);
            }
            rig.Lens = LensSettings.FromCamera(Target);
            rig.gameObject.SetActive(true);
        }

        bool HasTable => tableSprite && floorSprite;

        static SpriteRenderer NewBackdrop(string name, Transform parent, Sprite sprite, int order)
        {
            var backdrop = new GameObject(name).AddComponent<SpriteRenderer>();
            backdrop.transform.SetParent(parent, false);
            backdrop.sprite = sprite;
            backdrop.sortingOrder = order;
            return backdrop;
        }

        /// <summary>
        /// 책상과 바닥을 원래의 몇 배로 보일지. 길이가 다른 시험지로 바꾸면서 화면도 그만큼 더 물러날 때 쓴다.
        /// 물러난 배율을 넣으면 바꾸기 전과 똑같아 보인다.
        /// </summary>
        public void ScaleTable(float ratio)
        {
            if (HasTable && desk) SetTable(tablePaper, ratio);
        }

        // 책상과 바닥을 시험지와 같은 공간에 놓는다. 카메라가 물러나면 시험지와 똑같이 작아진다.
        // 시험지의 길이나 배율이 달라져도 무늬가 밀리지 않게 크기를 무늬 한 장 단위로 맞춘다.
        void SetTable(Rect paper, float ratio)
        {
            tablePaper = paper;
            // 바닥은 책상의 자식이라 도트 크기가 책상과 같다.
            if (!floor) floor = NewBackdrop("Floor", desk.transform, floorSprite, -11);
            Vector2 table = tableSprite.bounds.size, tile = floorSprite.bounds.size;
            float scale = tableWidth / table.x, whole = WholeSize(paper);
            desk.transform.localScale = Vector3.one * (scale * ratio);

            // 책상의 아래쪽 끝은 전체를 볼 때도 화면 밖에 있다. 위쪽 테두리는 반복하지 않는다.
            float edge = tableSprite.border.w / tableSprite.pixelsPerUnit, plank = table.y - edge;
            float length = (paper.height / 2f + tableTop + whole * 2.2f) / scale;
            length = edge + Mathf.Ceil((length - edge) / plank) * plank;
            float top = paper.yMax + tableTop * ratio;
            Spread(desk, new Vector2(table.x, length), new Vector2(paper.center.x, top - length * scale * ratio / 2f));

            // 짝수 장을 깔면 시험지의 가운데가 언제나 무늬의 경계에 온다.
            float half = whole * 4f / scale;
            Spread(floor, new Vector2(Mathf.Ceil(half / tile.x) * tile.x, Mathf.Ceil(half / tile.y) * tile.y) * 2f, paper.center);
        }

        void Spread(SpriteRenderer backdrop, Vector2 size, Vector2 center)
        {
            backdrop.drawMode = SpriteDrawMode.Tiled;
            backdrop.size = size;
            backdrop.transform.position = new Vector3(center.x, center.y, transform.position.z);
        }

        void LateUpdate()
        {
            if (HasTable || !desk || !rig.gameObject.activeInHierarchy || !Target) return;
            var plane = new Plane(Vector3.forward, transform.position);
            Vector3 Corner(float x, float y)
            {
                Ray ray = target.ViewportPointToRay(new Vector3(x,y));
                plane.Raycast(ray, out float distance);
                return ray.GetPoint(distance);
            }
            var view = new Bounds(Corner(0,0), Vector3.zero);
            view.Encapsulate(Corner(1,0));
            view.Encapsulate(Corner(0,1));
            view.Encapsulate(Corner(1,1));

            // 원본 440×270에서 테두리와 바닥을 제외한 상판 중앙 316×210 픽셀.
            float scale = Mathf.Max(view.size.x / 316f, view.size.y / 210f) * deskSprite.pixelsPerUnit;
            desk.transform.position = view.center + Vector3.up * (25f * scale / deskSprite.pixelsPerUnit);
            desk.transform.localScale = Vector3.one * scale;
        }

        /// <summary>정한 자리를 정한 크기로 비추러 간다. 도착할 때까지 Tick을 불러야 한다.</summary>
        public void MoveTo(Vector2 center, float size, float seconds)
        {
            fromCenter = rig.transform.position;
            fromSize = rig.Lens.OrthographicSize;
            toCenter = center;
            toSize = size;
            duration = seconds;
            moveTime = 0f;
        }
    }
}
