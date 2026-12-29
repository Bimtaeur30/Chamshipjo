using System.Collections;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 껌에 붙은 왼손. 빼내려고 당길 때마다 껌이 실처럼 늘어났다가 도로 끌려온다.
    /// 실은 도트를 직접 찍어 그린다. 붙어 있는 동안에는 이쪽이 왼손을 움직인다.
    /// </summary>
    public class GumTrap : MonoBehaviour
    {
        /// <summary>종이에 남은 껌. 손자국(5) 위, 손 그림자(8) 아래.</summary>
        public const int PaperOrder = 6;
        const float PixelsPerUnit = 18f;
        const int Width = 64, Height = 80;
        const float PullTime = 0.75f, SnapTime = 0.1f, RestTime = 0.3f;
        static readonly Color32 Pink = new(255, 132, 176, 255), Dark = new(214, 78, 132, 255), Ink = new(25, 20, 22, 255);
        static readonly float[] Strands = { -19f, -6f, 8f };

        BossContext ctx;
        HandActor hand;
        SpriteRenderer splat;
        Vector2 stuckAt;
        Texture2D texture;
        Sprite sprite;
        readonly Color32[] pixels = new Color32[Width * Height];
        float time;
        int pulls;
        bool snapped, releasing;

        public static GumTrap Attach(BossContext ctx, Sprite sprite, Vector2 gum)
        {
            var go = new GameObject("GumTrap");
            go.transform.position = gum;
            ctx.Track(go);
            // 껌은 손이 빠지거나 문제가 끝나도 종이에 남아야 해서 따로 둔다.
            var splat = new GameObject("GumSplat").AddComponent<SpriteRenderer>();
            splat.transform.position = gum;
            splat.sprite = sprite;
            splat.sortingOrder = 17;      // 손(19, 20) 아래
            ctx.Keep(splat.gameObject);

            var trap = go.AddComponent<GumTrap>();
            trap.splat = splat;
            trap.ctx = ctx;
            trap.hand = ctx.LeftHand;
            trap.stuckAt = ctx.LeftHand.Position;
            trap.Build();
            return trap;
        }

        void Build()
        {
            texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            sprite = Sprite.Create(texture, new Rect(0, 0, Width, Height), new Vector2(0.5f, 1f), PixelsPerUnit, 0, SpriteMeshType.FullRect);
            var strands = new GameObject("Strands").AddComponent<SpriteRenderer>();
            strands.transform.SetParent(transform, false);
            strands.sprite = sprite;
            strands.sortingOrder = 18;
            Draw(0f);
        }

        void Update()
        {
            if (releasing) return;
            time += Time.deltaTime;
            float far = Mathf.Min(2f + pulls * 0.3f, 2.9f);
            float pull;
            if (time < PullTime)
            {
                float k = time / PullTime;
                pull = far * (1f - (1f - k) * (1f - k));
                hand.Jitter = Random.insideUnitCircle * (0.1f * k);
                snapped = false;
            }
            else
            {
                float k = Mathf.Clamp01((time - PullTime) / SnapTime);
                pull = far * (1f - k * k);
                hand.Jitter = Vector2.zero;
                if (k >= 1f && !snapped)
                {
                    snapped = true;
                    ctx.Shake(0.35f);
                }
                if (time > PullTime + SnapTime + RestTime)
                {
                    time = 0f;
                    pulls++;
                }
            }
            hand.Place(stuckAt + Vector2.down * pull, 0f);
            Draw(pull);
        }

        /// <summary>쭉 늘어나다 툭 끊어지며 손이 빠진다.</summary>
        public IEnumerator Release()
        {
            releasing = true;
            hand.Jitter = Vector2.zero;
            var from = hand.Position;
            var to = stuckAt + Vector2.down * 4f;
            for (float t = 0f; t < 0.2f; t += Time.deltaTime)
            {
                hand.Place(Vector2.Lerp(from, to, t / 0.2f), 0f);
                Draw(stuckAt.y - hand.Position.y);
                yield return null;
            }
            ctx.Shake(0.6f);
            if (ctx.Vfx) ctx.Vfx.Thud(transform.position, 0.6f);
            Destroy(gameObject);
            yield return Palm.Hide(ctx);
        }

        void Draw(float pull)
        {
            System.Array.Clear(pixels, 0, pixels.Length);
            int length = Mathf.Min(Height, Mathf.RoundToInt(pull * PixelsPerUnit));
            if (length > 3)
            {
                float thick = Mathf.Max(2f, 12f - length / 9f);
                for (int pass = 0; pass < 2; pass++)      // 검은 테두리를 먼저, 그 위에 분홍
                    foreach (float offset in Strands)
                        for (int row = 0; row < length; row++)
                        {
                            float k = row / (float)length;
                            float half = thick * (0.45f + 1.5f * (2f * k - 1f) * (2f * k - 1f)) * 0.5f;   // 가운데가 가늘다
                            float x = Width * 0.5f + Mathf.Lerp(offset * 0.6f, offset, k);
                            int left = Mathf.RoundToInt(x - half), right = Mathf.RoundToInt(x + half);
                            if (pass == 0) { left--; right++; }
                            for (int px = Mathf.Max(0, left); px <= Mathf.Min(Width - 1, right); px++)
                                pixels[(Height - 1 - row) * Width + px] = pass == 0 ? Ink : px >= right - 1 && right > left + 1 ? Dark : Pink;
                        }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false);
        }

        void OnDestroy()
        {
            if (hand) hand.Jitter = Vector2.zero;
            if (splat) splat.sortingOrder = PaperOrder;
            Destroy(sprite);
            Destroy(texture);
        }
    }
}
