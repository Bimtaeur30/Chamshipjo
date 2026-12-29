using UnityEngine;
using UnityEngine.UI;

namespace KTJ
{
    internal sealed class DamageVignette
    {
        readonly PlayerHealth health;
        const float BeatPeriod = .8f;
        int previous;
        float hitTime = float.NegativeInfinity;
        Canvas canvas;
        RawImage rim;
        Material dither;

        public DamageVignette(PlayerHealth health)
        {
            this.health = health;
            previous = health.Current;
            health.Changed += OnHealthChanged;
        }

        void OnHealthChanged(int current)
        {
            if (current < previous) hitTime = Time.unscaledTime;
            else if (current == health.Max) Hide();
            previous = current;
        }

        public void Tick(float now)
        {
            if (health.Current == health.Max) return;
            float age = now - hitTime;
            // Hold the impact briefly before easing back to the regular pulse.
            float flash = Mathf.SmoothStep(1, 0, (age - .08f) / .48f);
            if (health.Current == 0 && flash <= 0)
            {
                Hide();
                return;
            }
            if (!canvas) CreateOverlay();
            canvas.enabled = true;

            // A hit changes intensity without restarting the heartbeat clock.
            float danger = health.Current == 0 ? 0 :
                (health.Max - health.Current) / (float)Mathf.Max(1, health.Max - 1);
            float phase = Mathf.Repeat(now, BeatPeriod);
            float beat = phase < .12f ? Mathf.SmoothStep(0, 1, phase / .12f)
                : Mathf.SmoothStep(1, 0, (phase - .12f) / .48f);
            float strength = danger * danger;
            float opacity = Mathf.Lerp(strength * (.24f + .4f * beat), 1f, flash);
            float innerRadius = Mathf.Lerp(.81f - strength * (.09f + .14f * beat), .38f, flash);
            rim.color = new Color(.91f, .015f, .055f, opacity);
            dither.SetFloat("_InnerRadius", innerRadius);
        }

        void CreateOverlay()
        {
            canvas = new GameObject("Damage Vignette", typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1;
            rim = new GameObject("Heartbeat", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            var rect = rim.rectTransform;
            rect.SetParent(canvas.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            rim.raycastTarget = false;

            dither = new Material(Resources.Load<Shader>("KTJDamageVignette"));
            rim.material = dither;
            Canvas.preWillRenderCanvases += FitPlayfield;
        }

        // PlayfieldCameraFit changes the viewport late in LateUpdate, after the player.
        void FitPlayfield()
        {
            if (!canvas || !canvas.enabled) return;
            var view = Camera.main;
            var viewport = view ? view.rect : new Rect(0, 0, 1, 1);
            var rect = rim.rectTransform;
            rect.anchorMin = viewport.min;
            rect.anchorMax = viewport.max;
            var pixels = Vector2.Scale(canvas.pixelRect.size, viewport.size);
            float cell = Mathf.Max(1, Mathf.Round(pixels.y / 270f));
            dither.SetVector("_Grid", new Vector4(Mathf.Max(1, Mathf.Round(pixels.x / cell)),
                Mathf.Max(1, Mathf.Round(pixels.y / cell)), 0, 0));
        }

        public void Hide()
        {
            hitTime = float.NegativeInfinity;
            if (canvas) canvas.enabled = false;
        }

        public void Dispose()
        {
            health.Changed -= OnHealthChanged;
            Canvas.preWillRenderCanvases -= FitPlayfield;
            if (dither) Object.Destroy(dither);
            if (canvas) Object.Destroy(canvas.gameObject);
        }
    }
}
