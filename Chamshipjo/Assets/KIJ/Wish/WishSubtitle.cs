using System.Collections.Generic;
using TMPro;
using UnityEngine;
using static UnityEngine.Mathf;

namespace KIJ.Wish
{
    // A fixed lower-centre caption layer. The room's camera affects the other
    // quads, never the alignment or size of the subtitle.
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class WishSubtitle : WishPixelLayer
    {
        public TMP_FontAsset font;
        [Tooltip("프리팹 미리보기 문구입니다. 실제 대사는 Wish 타임라인에서 수정하세요.")]
        [TextArea] public string previewText = "학원비가 얼만데 세 개나 틀려?";
        public Color32 ink = new Color32(255, 252, 241, 255);
        public Color32 shadow = new Color32(20, 12, 25, 234);
        [Range(8, 24)] public int bottomMargin = 14;
        [Range(200, 360)] public int lineWidth = 336;
        [Range(0, .2f)] public float fadeSeconds = .08f;

        public const int Height = 60;
        const int Leading = 17;
        readonly List<Vector2Int> dots = new List<Vector2Int>();
        readonly List<string> rows = new List<string>();
        [System.NonSerialized] WishFont glyphs;
        [System.NonSerialized] string cachedLine;
        int previousWidth, previousMargin;

        protected override void Preview() => SetText(previewText);

        public void SetText(string line) => Draw(line, 1);

        internal void Show(string line, float elapsed, float duration)
        {
            if (elapsed < 0 || elapsed >= duration || string.IsNullOrWhiteSpace(line))
            {
                Hide();
                return;
            }
            float edge = Min(elapsed, duration - elapsed);
            float opacity = fadeSeconds > 0 ? SmoothStep(0, 1, edge / fadeSeconds) : 1;
            Draw(line, opacity);
        }

        void Layout(string text)
        {
            if (glyphs == null || glyphs.asset != font) glyphs = new WishFont(font);
            else if (text == cachedLine && lineWidth == previousWidth && bottomMargin == previousMargin) return;
            glyphs.Prepare(text);
            previousWidth = lineWidth;
            previousMargin = bottomMargin;
            cachedLine = text;
            rows.Clear();
            dots.Clear();

            foreach (string paragraph in text.Replace("\r", "").Split('\n'))
            {
                string rest = paragraph.Trim();
                while (rest.Length > 0)
                {
                    int width = 0, lastSpace = -1, end = 0;
                    while (end < rest.Length)
                    {
                        if (rest[end] == ' ') lastSpace = end;
                        width += glyphs[rest[end]].advance;
                        if (width > lineWidth) break;
                        end++;
                    }
                    if (end < rest.Length && lastSpace > 0) end = lastSpace;
                    end = Max(1, end);
                    rows.Add(rest.Substring(0, end).TrimEnd());
                    rest = rest.Substring(end).TrimStart();
                }
            }

            // Align the last baseline, even when a longer replacement wraps.
            int y = Height - bottomMargin - glyphs.CapHeight - (rows.Count - 1) * Leading;
            foreach (string row in rows)
            {
                int width = 0;
                foreach (char c in row) width += glyphs[c].advance;
                int x = (WishStage.W - width) / 2;
                foreach (char c in row)
                {
                    var glyph = glyphs[c];
                    foreach (var dot in glyph.dots) dots.Add(new Vector2Int(x + dot.x, y + dot.y));
                    x += glyph.advance;
                }
                y += Leading;
            }
        }

        void Draw(string text, float opacity)
        {
            if (!font || opacity <= 0 || string.IsNullOrWhiteSpace(text)) { Hide(); return; }
            Layout(text);
            Begin(WishStage.W, Height);
            var dark = shadow;
            var soft = shadow;
            var light = ink;
            dark.a = (byte)RoundToInt(shadow.a * opacity);
            soft.a = (byte)RoundToInt(shadow.a * opacity * .75f);
            light.a = (byte)RoundToInt(ink.a * opacity);
            // The narrow penumbra keeps thin strokes readable across the sunlit rug.
            foreach (var d in dots)
            {
                Fill(d.x - 1, d.y, 3, 1, soft);
                Fill(d.x, d.y - 1, 1, 4, soft);
            }
            foreach (var d in dots) Fill(d.x, d.y + 1, 1, 1, dark);
            foreach (var d in dots) Fill(d.x, d.y, 1, 1, light);
            Present(0, Vector2.zero);
        }
    }
}
