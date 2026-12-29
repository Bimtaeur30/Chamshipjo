using System.Collections.Generic;
using TMPro;
using UnityEngine;
using static UnityEngine.Mathf;

namespace KIJ.Wish
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class WishBubble : WishPixelLayer
    {
        [Tooltip("프로젝트 갈무리11 기본체를 12px로 만든 TMP 비트맵 폰트입니다.")]
        public TMP_FontAsset font;
        [System.NonSerialized] WishFont glyphs;
        [Tooltip("프리팹 단독 미리보기용 문구입니다. 씬 대사는 Wish 타임라인의 각 클립에서 수정하세요.")]
        [TextArea] public string previewText = "이 시험지, 왜 가방 맨 밑에 숨겨 놨어?";
        public Color32 paper = new Color32(255, 245, 219, 255);
        [System.NonSerialized] internal bool thickFrame;
        public Color32 border = new Color32(66, 47, 52, 255);
        public Color32 letter = new Color32(48, 38, 48, 255);
        public Color32 emphasis = new Color32(183, 53, 42, 255);
        [Range(8, 48)] public int headGap = 17;
        [Range(1, 60)] public int lettersPerSecond = 19;
        [Range(72, 172)] public int maxTextWidth = 172;
        const int SurfaceWidth = 196, SurfaceHeight = 96;
        const int PaddingX = 12, PaddingY = 9, Leading = 17;
        int previousWidth;
        [System.NonSerialized] string currentLine;
        readonly List<string> lines = new List<string>();
        int textWidth;
        [System.NonSerialized] float[] cues;

        int Measure(string text)
        {
            int width = 0;
            foreach (char c in text) width += glyphs[c].advance;
            return width;
        }

        void Layout(string line)
        {
            if (glyphs == null || glyphs.asset != font) glyphs = new WishFont(font);
            else if (line == currentLine && previousWidth == maxTextWidth && lines.Count > 0) return;
            glyphs.Prepare(line);
            // Leave space for the intake of breath in "그게…" and before "제발요!".
            cues = new float[line.Length];
            float ticks = 0;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                cues[i] = ticks;
                ticks += c == '…' ? 7 : c == '.' || c == '?' ? 4.8f : c == ',' ? 3 : c == ' ' ? .55f : 1;
            }
            previousWidth = maxTextWidth;
            currentLine = line;
            lines.Clear();
            textWidth = 0;
            foreach (string paragraph in line.Replace("\r", "").Split('\n'))
            {
                string rest = paragraph.Trim();
                while (Measure(rest) > maxTextWidth)
                {
                    // Balance the final pair of lines on a word boundary.
                    int total = Measure(rest), limit = 0, split = 0, width = 0, best = int.MaxValue;
                    for (int i = 0; i < rest.Length; i++)
                    {
                        if (rest[i] == ' ' && i > 0)
                        {
                            int score = Abs(total - 2 * width - glyphs[' '].advance);
                            if (score < best) { split = i; best = score; }
                        }
                        width += glyphs[rest[i]].advance;
                        if (width > maxTextWidth) break;
                        limit = i + 1;
                    }
                    if (split == 0) split = Max(1, limit);
                    lines.Add(rest.Substring(0, split).TrimEnd());
                    rest = rest.Substring(split).TrimStart();
                }
                lines.Add(rest);
            }
            foreach (string part in lines) textWidth = Max(textWidth, Measure(part));
        }

        void Panel(int x, int y, int width, int height, Color32 color)
        {
            // Hand-stepped corners at the native resolution of the scene.
            Fill(x + 4, y, width - 8, height, color);
            Fill(x + 2, y + 1, width - 4, height - 2, color);
            Fill(x + 1, y + 2, width - 2, height - 4, color);
            Fill(x, y + 4, width, height - 8, color);
        }

        protected override void Preview() => SetText(previewText);

        // A standalone prefab can also show a complete line without a director.
        public void SetText(string text)
        {
            if (string.IsNullOrWhiteSpace(text) || !font) { Hide(); return; }
            Layout(text);
            int width = Max(52, textWidth + 2 * PaddingX);
            Begin(SurfaceWidth, RasterHeight);
            Paint(text, width, Max(16, width / 3), 1, 1, 1, true);
            Present(0, Vector2.zero, (float)RasterHeight / SurfaceHeight);
        }

        int PanelHeight => glyphs.CapHeight + (lines.Count - 1) * Leading + 2 * PaddingY;
        // Preserve the native pixel size when a translated line wraps past four rows.
        int RasterHeight => Max(SurfaceHeight, Min(WishStage.H, PanelHeight + 10));

        internal void Say(string text, Vector2 head, int direction, float time, float duration,
                          bool last, bool bedroom, float fade, RectTransform screen)
        {
            if (string.IsNullOrWhiteSpace(text) || !font) { Hide(); return; }
            Layout(text);
            int width = Max(52, textWidth + 2 * PaddingX);
            float left = Clamp(head.x - width / 2 + direction * width / 6, 6, WishStage.W - 6 - width);
            // Leave the moon visible during the wish.
            if (bedroom && direction > 0) left = Min(left, 241 - width);
            float bottom = head.y - headGap + 3 * Pow(1 - Clamp01(time / .12f), 2);
            float top = Max(4, bottom - PanelHeight);
            // Only the small tail is rasterized in local texels. Keep the box on the subpixel path.
            int tip = Clamp(RoundToInt(head.x - left), 16, width - 16);

            Begin(SurfaceWidth, RasterHeight);
            Paint(text, width, tip, direction, time, duration, last);
            // Keep the instance's anchored position available as an artist's offset.
            Vector2 anchor = rectTransform.anchorMin;
            Vector2 delta = new Vector2(left / WishStage.W - anchor.x, 1f - top / WishStage.H - anchor.y);
            Present(fade, Vector2.Scale(delta, screen.rect.size), (float)RasterHeight / SurfaceHeight);
        }

        void Paint(string text, int width, int tip, int direction, float time, float duration, bool last)
        {
            int height = PanelHeight;
            Panel(0, 2, width, height, border);
            Panel(0, 0, width, height, border);
            int edge = thickFrame ? 2 : 1;
            Panel(edge, edge, width - 2 * edge, height - 2 * edge - 1, paper);
            if (!thickFrame) Fill(4, height - 2, width - 8, 1, 0xe6caa5);
            // The short, slanted tail points toward the speaker even while the sprite bobs.
            for (int i = 0; i < 12; i++)
            {
                int span = 12 - i;
                int x = direction > 0 ? tip - 2 : tip + 2 - span;
                Fill(x, height - 2 + i, span, 1, border);
                if (span > 2 * edge) Fill(x + edge, height - 1 - edge + i, span - 2 * edge, 1, paper);
            }

            float ticks = time * Max(lettersPerSecond, cues[cues.Length - 1] / Max(.1f, duration * .67f));
            int visible = 0;
            while (visible < cues.Length && cues[visible] <= ticks) visible++;
            int cursorY = PaddingY;
            foreach (string part in lines)
            {
                int cursorX = PaddingX;
                int accent = last ? part.IndexOf("100점", System.StringComparison.Ordinal) : -1;
                for (int n = 0; n < part.Length; n++)
                {
                    if (visible-- <= 0) return;
                    var glyph = glyphs[part[n]];
                    var ink = accent >= 0 && n >= accent && n < accent + 4 ? emphasis : letter;
                    foreach (var dot in glyph.dots) Fill(cursorX + dot.x, cursorY + dot.y, 1, 1, ink);
                    cursorX += glyph.advance;
                }
                visible--;
                cursorY += Leading;
            }
        }

        // Compact, centered variant for the two classroom close-ups.
        readonly List<int> schoolOrigins = new List<int>();
        [System.NonSerialized] float[] schoolCues;
        int schoolWidth, schoolHeight, schoolBaseline;

        void MeasureSchoolInk()
        {
            // Layout replaces cues only when the text, wrapping or font changes.
            // Center the full ink bounds before revealing the first character.
            if (schoolCues == cues) return;
            schoolOrigins.Clear();
            int top = int.MaxValue, bottom = int.MinValue, widest = 0, row = 0;
            foreach (string part in lines)
            {
                int left = int.MaxValue, right = int.MinValue, pen = 0;
                foreach (char ch in part)
                {
                    var glyph = glyphs[ch];
                    foreach (var dot in glyph.dots)
                    {
                        left = Min(left, pen + dot.x);
                        right = Max(right, pen + dot.x);
                        top = Min(top, row + dot.y);
                        bottom = Max(bottom, row + dot.y);
                    }
                    pen += glyph.advance;
                }
                if (left > right) left = right = 0;
                schoolOrigins.Add((left + right) / 2);
                widest = Max(widest, right - left + 1);
                row += Leading;
            }
            if (top > bottom) { top = 0; bottom = glyphs.CapHeight - 1; }
            schoolWidth = Min(SurfaceWidth - 1, Max(41, (widest + 22) | 1));
            schoolHeight = bottom - top + 1 + 14;
            schoolBaseline = 7 - top;
            schoolCues = cues;
        }

        internal void SayClassroom(string text, Vector2 head, float time, float duration, RectTransform screen)
        {
            if (string.IsNullOrWhiteSpace(text) || !font) { Hide(); return; }
            Layout(text);
            MeasureSchoolInk();
            int w = schoolWidth, h = schoolHeight;
            float left = Clamp(head.x - w * .5f, 6, WishStage.W - 6 - w);
            float settle = 2 * Pow(1 - Clamp01(time / .12f), 2);
            float top = Max(4, head.y - headGap - h + settle);
            int tip = Clamp(RoundToInt(head.x - left - .5f), 10, w - 11);

            Begin(SurfaceWidth, RasterHeight);
            const int edge = 0x301f2c, white = 0xffffff;
            for (int y = 0; y < h; y++)
            {
                int d = Min(y, h - 1 - y);
                int x = d == 0 ? 4 : d == 1 ? 2 : d < 4 ? 1 : 0;
                Fill(x, y, w - 2*x, 1, edge);
                if (d == 0) continue;
                int inset = d == 1 ? 4 : x + 1;
                Fill(inset, y, w - 2*inset, 1, white);
            }
            // Open the lower border into a five-pixel centered pointer.
            for (int i = 0; i <= 5; i++)
            {
                int r = 5 - i, y = h - 1 + i;
                Fill(tip - r, y, 2*r + 1, 1, edge);
                if (r > 0) Fill(tip - r + 1, y, 2*r - 1, 1, white);
            }

            float ticks = time * Max(lettersPerSecond, cues[cues.Length - 1] / Max(.1f, duration * .67f));
            int index = 0;
            for (int i = 0; i < lines.Count; i++)
            {
                int x = w / 2 - schoolOrigins[i], y = schoolBaseline + i * Leading;
                foreach (char ch in lines[i])
                {
                    if (index >= cues.Length || cues[index++] > ticks) break;
                    var glyph = glyphs[ch];
                    foreach (var dot in glyph.dots) Fill(x + dot.x, y + dot.y, 1, 1, letter);
                    x += glyph.advance;
                }
                index++;
            }
            Vector2 anchor = rectTransform.anchorMin;
            Vector2 delta = new Vector2(left / WishStage.W - anchor.x, 1f - top / WishStage.H - anchor.y);
            Present(0, Vector2.Scale(delta, screen.rect.size), (float)RasterHeight / SurfaceHeight);
        }
    }
}
