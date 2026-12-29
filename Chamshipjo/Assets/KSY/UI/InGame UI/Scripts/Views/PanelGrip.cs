using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace KSY.InGame
{
    [DefaultExecutionOrder(-100)]
    public sealed class PanelGrip : MaskableGraphic
    {
        [SerializeField] RectTransform content;
        [SerializeField] float minWidth = 440, maxWidth = 760;
        internal KTJ.PlayerInputReader InputReader { get; set; }
        RectTransform panel;
        bool dragging;
        float offset, expansion, velocity;
        float HalfWidth => 17 + Mathf.Round(25 * expansion);

        protected override void Awake()
        {
            base.Awake();
            panel = (RectTransform)transform.parent;
        }

        void Update()
        {
            if (!Application.IsPlaying(gameObject)) return;
            var mouse = Mouse.current;
            if (mouse == null)
            {
                dragging = false;
                Animate(0);
                return;
            }
            var point = mouse.position.ReadValue();
            // 손잡이가 펼쳐진 뒤에는 화살표 끝까지 잡을 수 있게 한다.
            Vector2 local = (point - (Vector2)rectTransform.position) / canvas.scaleFactor;
            var hit = rectTransform.rect;
            hit.width = Mathf.Max(hit.width, 2 * (HalfWidth + 4));
            hit.center = Vector2.zero;
            bool over = hit.Contains(local);
            if (over && mouse.leftButton.wasPressedThisFrame)
            {
                dragging = true;
                offset = point.x - rectTransform.position.x;
                if (InputReader) InputReader.ConsumePointerAttack();
            }
            if (dragging)
            {
                float width = (panel.position.x - point.x + offset) / canvas.scaleFactor;
                width = Mathf.Clamp(width, minWidth, maxWidth);
                panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
                content.localScale = Vector3.one * Mathf.Min(1, width / content.rect.width);
                if (!mouse.leftButton.isPressed) dragging = false;
            }
            Animate(dragging ? .82f : over ? 1f : 0f);
        }

        // 감쇠 진동을 시간으로 계산해 빠르게 드나들 때도 현재 속도에서 이어진다.
        void Animate(float target)
        {
            if (expansion == target && velocity == 0) return;
            const float damping = 19f, frequency = 30f;
            float dt = Time.unscaledDeltaTime;
            float decay = Mathf.Exp(-damping * dt);
            float cos = Mathf.Cos(frequency * dt), sin = Mathf.Sin(frequency * dt);
            float a = expansion - target;
            float b = (velocity + damping * a) / frequency;
            float displacement = decay * (a * cos + b * sin);
            velocity = frequency * decay * (b * cos - a * sin) - damping * displacement;
            expansion = target + displacement;
            if (Mathf.Abs(displacement) < .005f && Mathf.Abs(velocity) < .2f)
            {
                expansion = target;
                velocity = 0;
            }
            SetVerticesDirty();
        }

        protected override void OnDisable()
        {
            dragging = false;
            expansion = velocity = 0;
            base.OnDisable();
        }

        // 도트 스타일의 둥근 손잡이. 투명한 여백까지 클릭 영역으로 사용한다.
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float w = HalfWidth;
            float h = 54 - Mathf.Round(14 * expansion);
            void Box(float x, float y, float w, float h, Color32 c)
            {
                int n = mesh.currentVertCount;
                mesh.AddVert(new Vector3(x, y), c, Vector2.zero);
                mesh.AddVert(new Vector3(x, y+h), c, Vector2.zero);
                mesh.AddVert(new Vector3(x+w, y+h), c, Vector2.zero);
                mesh.AddVert(new Vector3(x+w, y), c, Vector2.zero);
                mesh.AddTriangle(n, n+1, n+2);
                mesh.AddTriangle(n, n+2, n+3);
            }
            void Capsule(float x, float y, Color32 tint)
            {
                Box(x-w, y-h, 2*w, 2*h, tint);
                Box(x-w+4, y+h, 2*w-8, 6, tint);
                Box(x-w+4, y-h-6, 2*w-8, 6, tint);
                Box(x-w+9, y+h+6, 2*w-18, 4, tint);
                Box(x-w+9, y-h-10, 2*w-18, 4, tint);
            }

            Capsule(4, -5, new Color32(0, 0, 0, 85));
            Capsule(0, 0, Color.white);
            var light = new Color32(231, 233, 237, 255);
            var shade = new Color32(184, 189, 198, 255);
            Box(w-10, -h, 6, 2*h, light);
            Box(w-9, h, 5, 6, light);
            Box(w-4, -h, 4, 2*h, shade);
            Box(4-w, -h-6, 2*w-13, 6, light);
            Box(w-9, -h-6, 5, 6, shade);
            Box(9-w, -h-10, 2*w-18, 4, shade);

            float reveal = Mathf.InverseLerp(.12f, .74f, expansion);
            if (reveal <= 0) return;
            var ink = new Color32(53, 24, 30, (byte)(255 * reveal));
            float tip = w - 11;
            float step = Mathf.Min(4, tip / 5);
            Box(-tip, -step, tip*2, step*2, ink);
            for (int i = 1; i <= 3; i++)
            {
                float x = tip - (i+1)*step;
                Box(x, step, step, i*step, ink);
                Box(x, -(i+1)*step, step, i*step, ink);
                Box(-x-step, step, step, i*step, ink);
                Box(-x-step, -(i+1)*step, step, i*step, ink);
            }
        }
    }
}
