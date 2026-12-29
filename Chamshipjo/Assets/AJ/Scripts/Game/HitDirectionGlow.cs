using UnityEngine;
using UnityEngine.UI;

namespace Chamshipjo.Game
{
    /// <summary>
    /// 맞은 순간 공격이 온 쪽의 화면 가장자리가 강하게 빛난다.
    /// 화면 전체가 붉어지는 것은 KTJ 의 DamageVignette 가 하고, 이쪽은 그 위에 방향만 더한다.
    /// </summary>
    public class HitDirectionGlow : MonoBehaviour
    {
        const float Hold = 0.1f, Ease = 0.45f;     // 실제 시간
        const int SortingOrder = 2;                // DamageVignette(1) 바로 위
        static readonly int Grid = Shader.PropertyToID("_Grid");
        static readonly int Direction = Shader.PropertyToID("_Direction");
        static readonly int Strength = Shader.PropertyToID("_Strength");

        Canvas canvas;
        RawImage rim;
        Material material;
        float hitAt;

        /// <summary>셰이더가 없으면 null.</summary>
        public static HitDirectionGlow Create()
        {
            var shader = Resources.Load<Shader>("HitDirectionGlow");
            if (!shader) return null;
            var glow = new GameObject("HitDirectionGlow", typeof(Canvas)).AddComponent<HitDirectionGlow>();
            glow.canvas = glow.GetComponent<Canvas>();
            glow.canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            glow.canvas.sortingOrder = SortingOrder;
            glow.canvas.enabled = false;
            glow.rim = new GameObject("Rim", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
            glow.rim.rectTransform.SetParent(glow.transform, false);
            glow.rim.rectTransform.offsetMin = glow.rim.rectTransform.offsetMax = Vector2.zero;
            glow.rim.raycastTarget = false;
            glow.rim.material = glow.material = new Material(shader);
            return glow;
        }

        /// <param name="direction">요정에서 본 공격이 온 쪽.</param>
        public void Play(Vector2 direction)
        {
            material.SetVector(Direction, direction.normalized);
            material.SetFloat(Strength, 1f);
            hitAt = Time.unscaledTime;
            canvas.enabled = true;
        }

        void Update()
        {
            if (!canvas.enabled) return;
            float strength = Mathf.SmoothStep(1f, 0f, (Time.unscaledTime - hitAt - Hold) / Ease);
            material.SetFloat(Strength, strength);
            if (strength <= 0f) canvas.enabled = false;
        }

        void OnEnable() => Canvas.preWillRenderCanvases += Fit;
        void OnDisable() => Canvas.preWillRenderCanvases -= Fit;

        // 게임 화면 자리에 맞춘다. 카메라 자리는 LateUpdate 늦게 바뀌므로 그리기 직전에 읽는다.
        void Fit()
        {
            if (!canvas || !canvas.enabled) return;
            var view = Camera.main;
            var viewport = view ? view.rect : new Rect(0f, 0f, 1f, 1f);
            rim.rectTransform.anchorMin = viewport.min;
            rim.rectTransform.anchorMax = viewport.max;
            var pixels = Vector2.Scale(canvas.pixelRect.size, viewport.size);
            float cell = Mathf.Max(1f, Mathf.Round(pixels.y / 270f));
            material.SetVector(Grid, new Vector4(Mathf.Max(1f, Mathf.Round(pixels.x / cell)), Mathf.Max(1f, Mathf.Round(pixels.y / cell))));
        }

        void OnDestroy()
        {
            if (material) Destroy(material);
        }
    }
}
