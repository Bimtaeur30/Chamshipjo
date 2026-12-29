using UnityEngine;
using UnityEngine.UI;

namespace KIJ.Wish
{
    [System.Serializable]
    public struct WishShot
    {
        [Tooltip("화면 중앙에 놓을 배경 좌표입니다. 왼쪽 위가 (0, 0), 오른쪽 아래가 (384, 216)입니다.")]
        public Vector2 center;
        [Tooltip("이 컷이 진행되는 동안 이동할 거리입니다. 단위는 픽셀입니다.")]
        public Vector2 drift;
        [Range(1, 3)] public float zoom;
        [Range(0, 2f)] public float speechDelay;
    }

    // Project the room and the two actor quads together. The text stays at
    // native resolution. No animated values are written to a RectTransform.
    [ExecuteAlways, RequireComponent(typeof(RawImage))]
    public sealed class WishLens : BaseMeshEffect
    {
        internal float Zoom { get; private set; } = 1;
        Vector2 pan;
        internal Vector3 Projection => new Vector3(pan.x, pan.y, Zoom);
        static readonly Vector2 half = new Vector2(WishStage.W / 2, WishStage.H / 2);

        // Store a view as (horizontal displacement, vertical displacement, zoom).
        // Blending this projection gives every point in the room the same easing.
        static Vector3 View(Vector2 center, float z)
        {
            z = Mathf.Max(1, z);
            var move = (half - center) * z;
            var limit = half * (z - 1);
            return new Vector3(Mathf.Clamp(move.x, -limit.x, limit.x),
                               Mathf.Clamp(move.y, -limit.y, limit.y), z);
        }

        static Vector3 Sample(WishShot shot, float u)
        {
            return View(shot.center + shot.drift * Mathf.SmoothStep(0, 1, u), shot.zoom);
        }

        static float Ease(float from, float to, float time)
        {
            float t = Mathf.InverseLerp(from, to, time);
            return t * t * (3 - 2 * t);
        }

        internal void Frame(WishShot shot, Beat pose, float time, float duration, WishClip before, WishClip after,
                            Vector3 fromView, float seekTime)
        {
            // Evaluate both sides of the edit at the same Timeline time. Do not
            // depend on the preceding rendered frame (pause, scrubbing, replay).
            const float lead = .18f, settle = .42f;
            var view = Sample(shot, time / duration);
            if (pose == Beat.Paper && shot.speechDelay > 0)
            {
                float pullBack = Ease(shot.speechDelay - .42f, shot.speechDelay + .16f, time);
                view = Vector3.Lerp(View(new Vector2(181, 121), 2.5f), view, pullBack);
            }
            else if (before && time < settle)
                view = Vector3.Lerp(Sample(before.shot, 1), view, Ease(-lead, settle, time));

            if (after && duration - time < lead)
                view = Vector3.Lerp(view, Sample(after.shot, 0), Ease(-lead, settle, time - duration));

            // An early confirmation skips the reading interval. Ease out of the actual
            // view so fast taps never jump directly to the last camera position.
            if (fromView.z > 0)
                view = Vector3.Lerp(fromView, view, Ease(seekTime, duration, time));

            Vector2 move = new Vector2(view.x, view.y);
            if (move == pan && view.z == Zoom) return;
            pan = move;
            Zoom = view.z;
            graphic.SetVerticesDirty();
        }

        internal Vector2 Translation(RectTransform actor, float walk)
        {
            var screen = graphic.rectTransform;
            Vector2 pivot = screen.InverseTransformPoint(actor.position);
            Vector2 scale = screen.rect.size / (half * 2);
            var projected = screen.rect.center + (pivot - screen.rect.center) * Zoom;
            projected += Vector2.Scale(new Vector2(pan.x + walk * Zoom, -pan.y), scale);
            return actor.InverseTransformPoint(screen.TransformPoint(projected));
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive()) return;
            var v = new UIVertex();
            Vector2 delta = new Vector2(pan.x / WishStage.W, -pan.y / WishStage.H);
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                Vector2 uv = v.uv0;
                v.uv0 = Vector2.one * .5f + (uv - Vector2.one * .5f - delta) / Zoom;
                vh.SetUIVertex(v, i);
            }
        }
    }
}
