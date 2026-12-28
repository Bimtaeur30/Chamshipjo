using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace KIJ.Wish
{
    public partial class WishStage
    {
        const int Paper = 0xfff5db, Border = 0x422f34, Letter = 0x302630;
        const int PaddingX = 12, PaddingY = 9, Leading = 17;
        const int MaxTextWidth = 172;
        [System.NonSerialized] string currentLine;
        readonly List<string> lines = new List<string>();
        int textWidth;

        int Measure(string text)
        {
            int width = 0;
            foreach (char c in text) width += WishFont.Instance[c].advance;
            return width;
        }

        void Layout(string line)
        {
            if (line == currentLine && lines.Count > 0) return;
            currentLine = line;
            lines.Clear();
            textWidth = 0;
            foreach (string paragraph in line.Replace("\r", "").Split('\n'))
            {
                string rest = paragraph.Trim();
                while (Measure(rest) > MaxTextWidth)
                {
                    // Balance the final pair of lines on a word boundary.
                    int total = Measure(rest), limit = 0, split = 0, width = 0, best = int.MaxValue;
                    for (int i = 0; i < rest.Length; i++)
                    {
                        if (rest[i] == ' ' && i > 0)
                        {
                            int score = Abs(total - 2 * width - WishFont.Instance[' '].advance);
                            if (score < best) { split = i; best = score; }
                        }
                        width += WishFont.Instance[rest[i]].advance;
                        if (width > MaxTextWidth) break;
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

        void Panel(int x, int y, int width, int height, int color)
        {
            // Hand-stepped corners at the native resolution of the scene.
            Fill(x + 4, y, width - 8, height, color);
            Fill(x + 2, y + 1, width - 4, height - 2, color);
            Fill(x + 1, y + 2, width - 2, height - 4, color);
            Fill(x, y + 4, width, height - 8, color);
        }

        void Bubble(string text, int headX, int headY, int direction, float time, float duration, bool last, bool bedroom)
        {
            Layout(text);
            int width = Max(52, textWidth + 2 * PaddingX);
            int height = 11 + (lines.Count - 1) * Leading + 2 * PaddingY;
            int left = Clamp(headX - width / 2 + direction * width / 6, 6, W - 6 - width);
            // Leave the moon visible during the wish. Keep the tail anchored to the actor.
            if (bedroom && direction > 0) left = Min(left, 241 - width);
            int bottom = headY - 17 + RoundToInt(3 * Pow(1 - Clamp01(time / .12f), 2));
            int top = Max(4, bottom - height);
            bottom = top + height;
            int tip = Clamp(headX, left + 16, left + width - 16);

            Panel(left, top + 2, width, height, Border);
            Panel(left, top, width, height, Border);
            Panel(left + 1, top + 1, width - 2, height - 3, Paper);
            Fill(left + 4, bottom - 2, width - 8, 1, 0xe6caa5);
            // The short, slanted tail points toward the speaker even while the sprite bobs.
            for (int i = 0; i < 12; i++)
            {
                int span = 12 - i;
                int x = direction > 0 ? tip - 2 : tip + 2 - span;
                Fill(x, bottom - 2 + i, span, 1, Border);
                if (span > 2) Fill(x + 1, bottom - 2 + i, span - 2, 1, Paper);
            }

            int visible = Min(text.Length, 1 + FloorToInt(time * Max(19f, text.Length / (duration * .72f))));
            int cursorY = top + PaddingY;
            foreach (string part in lines)
            {
                int cursorX = left + PaddingX;
                foreach (char c in part)
                {
                    if (visible-- <= 0) return;
                    var glyph = WishFont.Instance[c];
                    foreach (var dot in glyph.dots) Fill(cursorX + dot.x, cursorY + dot.y, 1, 1, Letter);
                    cursorX += glyph.advance;
                }
                visible--;
                cursorY += Leading;
            }
            if (!last && time > duration * .72f)
            {
                int cy = bottom - 8 + (int)(time * 4) % 2;
                for (int i = 0; i < 3; i++) Fill(left + width - 12 + i, cy + i, 5 - 2 * i, 1, 0x875644);
            }
        }
    }
}


