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
        [SerializeField] Sprite deskSprite;
        SpriteRenderer desk;
        [Tooltip("문제를 풀 때의 카메라 크기 (Orthographic Size)")]
        [SerializeField, Min(0.1f)] float questionSize = 5f;
        [Tooltip("전체를 보여줄 때 시험지가 화면에서 차지하는 비율")]
        [SerializeField, Range(0.1f, 1f)] float overviewFill = 0.94f;

        [Header("이동")]
        [Tooltip("다가가거나 다음 문제로 내려가는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] float moveDuration = 1f;
        [Tooltip("채점할 때 다음 문제로 옮겨 가는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] float gradeMoveDuration = 0.6f;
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

        /// <summary>확대해서 볼 때 이 문제를 보고 있는 정도. 보는 중이면 1이고 다른 곳으로 옮겨 가면 0이 된다.</summary>
        public float Focus(Vector2 center) =>
            Mathf.Clamp01(2f - 2f * Vector2.Distance(center, rig.transform.position) / questionSize);

        /// <summary>이 문제를 풀 때 화면에 보이는 영역 (월드 좌표)</summary>
        public Rect QuestionArea(Vector2 center)
        {
            var size = new Vector2(questionSize * Target.aspect, questionSize) * 2f;
            return new Rect(center - size / 2f, size);
        }

        public void MoveToQuestion(Vector2 center) => MoveTo(center, questionSize, moveDuration);

        /// <summary>채점할 문제를 풀 때와 같은 크기로 비춘다.</summary>
        public void MoveToGrade(Vector2 center) => MoveTo(center, questionSize, gradeMoveDuration);

        public void SnapToWhole(Rect area)
        {
            TakeOver();
            MoveTo(area.center, Mathf.Max(area.height, area.width / Target.aspect) / 2f / overviewFill, moveDuration);
            Tick(duration);
        }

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
            if (!desk && deskSprite)
            {
                desk = new GameObject("Desk").AddComponent<SpriteRenderer>();
                desk.transform.SetParent(transform, false);
                desk.sprite = deskSprite;
                desk.sortingOrder = -10;
            }
            if (rig.gameObject.activeSelf) return;

            if (!Target.TryGetComponent(out CinemachineBrain _))
            {
                var brain = Target.gameObject.AddComponent<CinemachineBrain>();
                brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);
            }
            rig.Lens = LensSettings.FromCamera(Target);
            rig.gameObject.SetActive(true);
        }

        void LateUpdate()
        {
            if (!desk || !rig.gameObject.activeInHierarchy || !Target) return;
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

        void MoveTo(Vector2 center, float size, float seconds)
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
