using KIJ.Wish;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace KTJ
{
    internal sealed class ExamNameEntry
    {
        const int Limit = 3;
        const string Overflow = "3글자보다 많이 하려고?";
        readonly TextMeshPro label, value;
        readonly SpriteRenderer line;
        readonly Camera camera;
        readonly Vector3 labelHome, lineHome, valueHome;
        readonly Color ink, lineInk;
        readonly Vector3 lineScale;
        readonly Rect area;
        readonly WishBubble bubble;
        readonly RectTransform panel;
        Keyboard keyboard;
        readonly System.Collections.Generic.Stack<string> strokes = new();
        bool korean = true;
        string committed = "", composing = "";
        float speechEnd, impactEnd;
        int imeFrame = -1;

        public bool Focused => keyboard != null;
        public bool Speaking => Time.unscaledTime < speechEnd;
        public Vector3 Stand => label.transform.parent.TransformPoint(
            new Vector3(area.xMin - .5f, labelHome.y, labelHome.z));

        public ExamNameEntry(TextMeshPro label, SpriteRenderer line, WishBubble prefab,
                             Transform stage, Camera camera)
        {
            this.label = label;
            this.line = line;
            this.camera = camera;
            labelHome = label.transform.localPosition;
            lineHome = line.transform.localPosition;
            ink = label.color;
            lineInk = line.color;
            lineScale = line.transform.localScale;
            label.ForceMeshUpdate();
            float right = line.transform.parent.InverseTransformPoint(line.bounds.max).x;
            area = Rect.MinMaxRect(labelHome.x + label.textBounds.min.x - .3f,
                lineHome.y - .22f, right + .3f, labelHome.y + .58f);

            value = Object.Instantiate(label, label.transform.parent);
            value.name = "ExamName";
            valueHome = new Vector3(lineHome.x, labelHome.y, labelHome.z);
            value.transform.localPosition = valueHome;
            value.richText = false;
            value.text = "";

            var canvas = new GameObject("Name feedback", typeof(Canvas)).GetComponent<Canvas>();
            canvas.transform.SetParent(stage, false);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            panel = new GameObject("Speaker", typeof(RectTransform)).GetComponent<RectTransform>();
            panel.SetParent(canvas.transform, false);
            // Wish uses a 384 x 216 stage with three UI units per pixel.
            panel.sizeDelta = new Vector2(WishStage.W, WishStage.H) * 3;
            bubble = Object.Instantiate(prefab, panel, false);
            bubble.paper = Color.white;
            bubble.thickFrame = true;
            bubble.raycastTarget = false;
            bubble.Hide();
        }

        public bool Contains(Ray ray) =>
            new Plane(label.transform.forward, label.transform.position).Raycast(ray, out float distance)
            && area.Contains(label.transform.parent.InverseTransformPoint(ray.GetPoint(distance)));

        public void Focus()
        {
            if (Focused || Keyboard.current == null) return;
            keyboard = Keyboard.current;
            keyboard.onTextInput += OnText;
            keyboard.onIMECompositionChange += Compose;
            keyboard.SetIMEEnabled(korean);
            keyboard.SetIMECursorPosition(camera.WorldToScreenPoint(value.transform.position));
        }

        public void Blur()
        {
            if (!Focused) return;
            keyboard.onTextInput -= OnText;
            keyboard.onIMECompositionChange -= Compose;
            keyboard.SetIMEEnabled(false);
            keyboard = null;
            // Clicking Start can precede the IME's final commit event.
            foreach (char c in composing) Type(c);
            composing = "";
            strokes.Clear();
            value.text = committed;
        }

        static bool Accept(char c) => !char.IsControl(c) && !char.IsWhiteSpace(c)
            && !char.IsSurrogate(c) && char.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.Format;

        void OnText(char c)
        {
            if (keyboard.ctrlKey.isPressed || !Accept(c)) return;
            // Some Game views deliver Latin keystrokes even after enabling the OS IME.
            if (korean && HangulName.TryAppend(committed, c, out string next))
            {
                if (next.Length > Limit) { Say(Overflow); return; }
                strokes.Push(committed);
                committed = next;
                return;
            }
            Type(c);
        }

        void Type(char c)
        {
            if (!Accept(c)) return;
            composing = "";
            if (committed.Length == Limit) Say(Overflow);
            else { strokes.Clear(); committed += c; }
        }

        void Compose(IMECompositionString composition)
        {
            imeFrame = Time.frameCount;
            composing = "";
            foreach (char c in composition.ToString())
            {
                if (!Accept(c)) continue;
                if (committed.Length + composing.Length == Limit) { Say(Overflow); break; }
                composing += c;
            }
        }

        public bool HandleKeys(Keyboard keys)
        {
            if (keys == null) return false;
            if (keys.tabKey.wasPressedThisFrame)
            {
                Blur();
                korean = !korean;
                Focus();
            }
            else if (keys.escapeKey.wasPressedThisFrame) { composing = ""; Blur(); }
            else if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame)
            {
                Blur();
                return true;
            }
            else if (keys.backspaceKey.wasPressedThisFrame && composing.Length == 0
                     && imeFrame != Time.frameCount && committed.Length > 0)
                committed = strokes.Count > 0 ? strokes.Pop() : committed.Substring(0, committed.Length - 1);
            else if (keys.ctrlKey.isPressed && keys.vKey.wasPressedThisFrame)
            {
                foreach (char c in GUIUtility.systemCopyBuffer)
                {
                    if (!Accept(c)) continue;
                    bool full = committed.Length == Limit;
                    Type(c);
                    if (full) break;
                }
            }
            return false;
        }

        public bool ValidateStart()
        {
            if (committed.Length == Limit)
            {
                ExamStudent.SetName(committed);
                return true;
            }
            impactEnd = Time.unscaledTime + .48f;
            Say(committed.Length == 0 ? "아무리 급해도 이름은 적어야지" : "이름은 꼭 3글자로 적어줘");
            Focus();
            return false;
        }

        void Say(string text)
        {
            speechEnd = Time.unscaledTime + 2.4f;
            bubble.Say(text, new Vector2(WishStage.W / 2f, WishStage.H / 2f),
                1, 2, 2, true, false, 0, panel);
        }

        public void ClearFeedback()
        {
            speechEnd = impactEnd = 0;
            bubble.Hide();
            Paint(0, false);
        }

        public void Tick(Vector3 speaker, bool hovered)
        {
            if (Focused)
            {
                bool cursor = committed.Length + composing.Length < Limit && Time.unscaledTime % 1 < .55f;
                value.text = committed + composing + (cursor ? "|" : "");
            }
            Paint(Mathf.Clamp01((impactEnd - Time.unscaledTime) / .48f), hovered);
            if (!Speaking) { bubble.Hide(); return; }
            panel.position = camera.WorldToScreenPoint(speaker + Vector3.up * .55f);
            panel.localScale = Vector3.one * Mathf.Min(Screen.width / 1920f, Screen.height / 1080f);
        }

        void Paint(float impact, bool hovered)
        {
            var offset = Vector3.right * (.21f * impact * Mathf.Sin(impact * Mathf.PI * 10));
            label.transform.localPosition = labelHome + offset;
            value.transform.localPosition = valueHome + offset;
            line.transform.localPosition = lineHome + offset;
            var red = new Color(.93f, .07f, .06f);
            label.color = value.color = Color.Lerp(ink, red, impact * 3);
            line.color = Color.Lerp(lineInk, red, impact * 3);
            var scale = lineScale;
            if (Focused || hovered) scale.y *= 1.5f;
            line.transform.localScale = scale;
        }
    }
}
