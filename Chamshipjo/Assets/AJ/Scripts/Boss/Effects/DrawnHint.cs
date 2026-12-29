using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 처음 보는 패턴에서 시간을 늦추고, 책상에 화살표와 손글씨를 적어 할 일을 알려 준다.
    /// 한 번 성공하면 다시 나오지 않는다. 상자나 버튼 없이 게임 화면 위에 바로 그린다.
    /// </summary>
    public class DrawnHint : MonoBehaviour
    {
        const float SlowScale = 0.35f;
        const float Spacing = 0.75f;          // 화살표 사이 간격
        const float PraiseTime = 0.8f;
        const float SlowTime = 3f;            // 느려지는 시간(실제 초). 그 뒤로는 글씨만 남는다
        const float PixelsPerUnit = 18f;
        static readonly Color Cream = new(1f, 0.96f, 0.84f);

        static readonly HashSet<string> learned = new();

        // 이 프로젝트는 Play 를 눌러도 도메인을 다시 올리지 않아서, 직접 비워야 새 게임에서 다시 나온다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetAll() => learned.Clear();

        readonly List<SpriteRenderer> arrows = new();
        string key;
        Func<string> message;
        Func<Vector2> from, to;
        Rect arena;
        TextMeshPro label;
        readonly TextMeshPro[] rims = new TextMeshPro[4];   // 손 위에서도 읽히게 까는 검은 글자
        float slowLeft = SlowTime;
        /// <summary>가리키는 것에서 글씨까지의 높이.</summary>
        public float Lift { get; set; } = 1.9f;
        SpriteRenderer shade;
        Sprite arrow, white;
        float praiseLeft = -1f;

        /// <summary>이미 익혔으면 null. 내용은 매 프레임 다시 읽으므로 단계가 바뀌면 알아서 따라간다.</summary>
        public static DrawnHint Show(BossContext ctx, string key, Func<string> message, Func<Vector2> from, Func<Vector2> to)
        {
            if (learned.Contains(key)) return null;
            var hint = new GameObject("DrawnHint").AddComponent<DrawnHint>();
            hint.key = key;
            hint.message = message;
            hint.from = from;
            hint.to = to;
            hint.arena = ctx.Arena;
            hint.Build(ctx.Vfx ? ctx.Vfx.HintFont : null);
            ctx.Track(hint.gameObject);
            return hint;
        }

        /// <summary>해냈다. 시간을 되돌리고 잠깐 칭찬한 뒤 사라진다.</summary>
        public void Success()
        {
            if (praiseLeft >= 0f) return;
            learned.Add(key);
            if (string.IsNullOrEmpty(message()))      // 글씨 없이 화살표만 쓰면 칭찬도 적지 않는다
            {
                Dismiss();
                return;
            }
            praiseLeft = PraiseTime;
            Restore();
            shade.enabled = false;
            foreach (var view in arrows) view.enabled = false;
            SetText("좋아!");
        }

        /// <summary>못 하고 지나갔다. 다음에 다시 알려 준다.</summary>
        public void Dismiss()
        {
            if (praiseLeft >= 0f) return;    // 칭찬 중이면 끝까지 보여 준다
            Restore();
            Destroy(gameObject);
        }

        void Build(TMP_FontAsset font)
        {
            white = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f, 4f);
            shade = View("Shade", white, 12);     // 책상만 어둡게. 손과 물건은 더 위에 있어 밝게 남는다.
            shade.color = new Color(0f, 0f, 0f, 0.3f);
            shade.transform.position = new Vector3(arena.center.x, arena.center.y, -0.5f);
            shade.transform.localScale = new Vector3(arena.width * 3f, arena.height * 3f, 1f);
            arrow = MakeArrow();

            label = Text(font, Cream, 52);
            for (int i = 0; i < rims.Length; i++)
            {
                rims[i] = Text(font, new Color32(25, 20, 22, 255), 51);
                rims[i].transform.SetParent(label.transform, false);
                rims[i].transform.localPosition = new Vector3(i % 2 == 0 ? -0.07f : 0.07f, i < 2 ? -0.07f : 0.07f, 0f);
            }
        }

        TextMeshPro Text(TMP_FontAsset font, Color color, int order)
        {
            var text = new GameObject("Text").AddComponent<TextMeshPro>();
            text.transform.SetParent(transform, false);
            if (font) text.font = font;
            text.fontSize = 6f;
            text.alignment = TextAlignmentOptions.Center;
            text.color = color;
            text.rectTransform.sizeDelta = new Vector2(14f, 2f);
            text.sortingOrder = order;
            return text;
        }

        void SetText(string text)
        {
            if (label.text == text) return;
            label.text = text;
            foreach (var rim in rims) rim.text = text;
        }

        SpriteRenderer View(string name, Sprite sprite, int order)
        {
            var view = new GameObject(name).AddComponent<SpriteRenderer>();
            view.transform.SetParent(transform, false);
            view.sprite = sprite;
            view.sortingOrder = order;
            return view;
        }

        // 다른 코드의 멈칫(HitStop)이 시간을 1로 돌려도 다시 늦춘다. 멈춤(0)은 건드리지 않는다.
        void LateUpdate()
        {
            // 칭찬 중에는 물건이 이미 사라졌을 수 있으니 글자를 있던 자리에 둔다.
            if (praiseLeft >= 0f)
            {
                praiseLeft -= Time.unscaledDeltaTime;
                if (praiseLeft < 0f) Destroy(gameObject);
                return;
            }

            var a = from();
            var b = to();
            // 요정에서 멀어지는 쪽에 적어서 요정을 가리지 않는다.
            var side = b.y < a.y - 1f ? -Lift : Lift;
            if (b.y + side > arena.yMax || b.y + side < arena.yMin) side = -side;
            var at = b + Vector2.up * side;
            at.x = Mathf.Clamp(at.x, arena.xMin + 4f, arena.xMax - 4f);
            label.transform.position = new Vector3(at.x, at.y + Mathf.Sin(Time.unscaledTime * 4f) * 0.06f, -0.6f);
            label.transform.rotation = Quaternion.Euler(0f, 0f, -3f);

            if (slowLeft > 0f)
            {
                slowLeft -= Time.unscaledDeltaTime;
                if (slowLeft <= 0f) Restore();
                else if (Time.timeScale > SlowScale) Time.timeScale = SlowScale;
            }
            SetText(message());

            var line = b - a;
            float length = Mathf.Max(0f, line.magnitude - 1f);     // 양 끝 물건은 가리지 않는다
            var direction = line.normalized;
            var rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            float flow = Mathf.Repeat(Time.unscaledTime * 1.6f, Spacing);
            int count = Mathf.CeilToInt(length / Spacing);
            while (arrows.Count < count) arrows.Add(View("Arrow", arrow, 50));
            for (int i = 0; i < arrows.Count; i++)
            {
                float distance = 0.5f + i * Spacing + flow;
                arrows[i].enabled = distance < 0.5f + length;
                if (arrows[i].enabled) arrows[i].transform.SetPositionAndRotation(a + direction * distance, rotation);
            }
        }

        static void Restore()
        {
            if (Mathf.Approximately(Time.timeScale, SlowScale)) Time.timeScale = 1f;
        }

        // 오른쪽을 보는 도트 꺾쇠. 손 그림처럼 검은 테두리를 두른다.
        internal static Sprite MakeArrow()
        {
            string[] rows =
            {
                "kkkk....",
                "kccck...",
                ".kccck..",
                "..kccck.",
                "...kccck",
                "..kccck.",
                ".kccck..",
                "kccck...",
                "kkkk....",
            };
            int width = rows[0].Length, height = rows.Length;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    char c = rows[y][x];
                    texture.SetPixel(x, y, c == 'k' ? new Color32(25, 20, 22, 255) : c == 'c' ? new Color32(255, 255, 255, 255) : default(Color32));
                }
            texture.Apply(false);
            return Sprite.Create(texture, new Rect(0, 0, width, height), Vector2.one * 0.5f, PixelsPerUnit);
        }

        void OnDestroy()
        {
            Restore();
            if (arrow)
            {
                Destroy(arrow.texture);
                Destroy(arrow);
            }
            if (white) Destroy(white);
        }
    }
}
