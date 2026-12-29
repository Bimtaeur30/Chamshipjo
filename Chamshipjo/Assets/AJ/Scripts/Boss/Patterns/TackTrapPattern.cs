using System.Collections;
using Chamshipjo.Game;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 압정 덫: 손바닥이 예고한 자리를 내려친다. 그 전에 압정을 예고 원 안으로 끌어다 놓으면 손이 찔린다.
    /// </summary>
    public class TackTrapPattern : BossPattern
    {
        [SerializeField, Min(1)] int count = 2;
        [SerializeField] float radius = 1.8f;
        [SerializeField, Tooltip("예고부터 내려치기까지. 압정을 옮길 시간")] float warnTime = 4f;
        [SerializeField, Tooltip("압정이 처음 놓이는 거리")] float tackDistance = 4.5f;
        [SerializeField] float studentDamage = 15f;
        [SerializeField] float stunTime = 1.2f;

        Sprite tackSprite;

        public override bool CanCounter => true;

        protected override IEnumerator Telegraph(BossContext ctx)
        {
            ctx.LeftHand.SetPose(HandPose.Back);
            yield break;
        }

        protected override IEnumerator Strike(BossContext ctx)
        {
            var hand = ctx.LeftHand;
            for (int i = 0; i < count; i++)
            {
                var target = ctx.ClampToArena(ctx.PlayerPosition + Random.insideUnitCircle);
                // 압정은 넓은 쪽에, 무기 기호는 그 반대쪽에 둔다. 요정이 원 너머에서 끌어오게 된다.
                float side = target.x > ctx.Arena.center.x ? -1f : 1f;
                var start = ctx.ClampToArena(target + new Vector2(side * tackDistance, Random.Range(-1.5f, 1.5f)));

                if (!tackSprite) tackSprite = MakeTack();
                var tack = Pushable(ctx, "Tack", start, 0.6f);
                var view = tack.gameObject.AddComponent<SpriteRenderer>();
                view.sprite = tackSprite;
                view.sortingOrder = 24;
                var drop = WeaponDrop.Create('⊥', ctx.ClampToArena(target + new Vector2(-side * 2.8f, -0.5f)));
                ctx.Track(drop.gameObject);

                var warning = ctx.ShowCircle(target, radius, warnTime);
                var from = hand.Position;
                var above = target;
                bool stuck = false;
                // 처음이면: 먼저 뚫어뻥을 줍게 하고, 주우면 압정을 끌어올 길을 그린다.
                var hint = DrawnHint.Show(ctx, "tack",
                    () => drop ? "뚫어뻥부터 주워!" : "압정을 손바닥 자리로 끌어와!",
                    () => drop ? ctx.PlayerPosition : (Vector2)tack.transform.position,
                    () => drop ? (Vector2)drop.transform.position : target);
                for (float t = 0f, duration = ctx.Scaled(warnTime); t < duration; t += Time.deltaTime)
                {
                    var next = ctx.ClampToArena((Vector2)tack.transform.position + tack.Step(Time.deltaTime));
                    tack.transform.position = next;
                    // 원 안쪽까지 오면 거기서 멈춰 준다.
                    if (!stuck && Vector2.Distance(next, target) < radius * 0.55f)
                    {
                        stuck = true;
                        tack.Brake();
                        if (hint) hint.Success();
                    }

                    float k = Mathf.SmoothStep(0f, 1f, t / (duration * 0.7f));
                    hand.Jitter = t > duration * 0.8f ? Random.insideUnitCircle * 0.1f : Vector2.zero;
                    hand.Place(Vector2.Lerp(from, above, k), 1.3f * k);
                    yield return null;
                }

                hand.Jitter = Vector2.zero;
                if (hint) hint.Dismiss();
                if (warning) Destroy(warning.gameObject);
                yield return hand.MoveTo(target, 0f, ctx.Scaled(0.1f));

                bool trapped = Vector2.Distance(tack.transform.position, target) <= radius;
                Destroy(tack.gameObject);
                if (drop) Destroy(drop.gameObject);
                if (trapped) yield return Hurt(ctx, hand, target, new Vector2(side * 0.6f, 1.2f), studentDamage, stunTime);
                else
                {
                    ctx.HitCircle(target, radius, damage, this);
                    ctx.Shake(shake);
                    ctx.SlapEffect(target, 1f, true);
                    yield return ctx.Wait(0.4f);
                }
                yield return hand.ReturnHome(ctx.Scaled(0.35f));
            }
        }

        // 위에서 내려다본 압정 (도트). 글자 하나가 픽셀 하나, '.' 은 투명.
        static readonly string[] TackPixels =
        {
            "...........a............",
            "..........aba...........",
            "..........aba...........",
            "..........aba...........",
            "..........aba...........",
            "..........abca..........",
            "..........abca..........",
            "..........abca..........",
            "..........abca..........",
            "..........abca..........",
            "........aabbccaa........",
            ".....aaadeffgghiaaa.....",
            "....addddjkklmniiooa....",
            "...adddppqrrstuiiooia...",
            "..adddppvwwwxyyzipiiia..",
            "..adddppABBBCDDEipiiia..",
            "..adddppppppiiiiiiiiia..",
            "...adoopppppiiiiiiiia...",
            "....aooooippppiiiiia....",
            ".....aaaiiiiiiiiaaa.....",
            "........aaaaaaaa........",
            "........................",
            "........................",
            "........................",
            "........................",
            "........................"
        };

        // 글자 a, b, c ... 순서의 색
        const string TackKeys = "abcdefghijklmnopqrstuvwxyzABCDE";
        static readonly int[] TackColors =
        {
            0x191416, 0xffffff, 0x969eaf, 0xecf0f8, 0x595866, 0xfcfdfe, 0xa2a9b9, 0x2b2a3a,
            0x70788c, 0x6c6c79, 0xeef0f5, 0xa3abbb, 0x8b93a5, 0x343445, 0xacb4c4, 0xc4cbda,
            0x6d6f7e, 0xe4e8ee, 0xabb2c2, 0x858d9f, 0x3d3e4f, 0x7c7f8e, 0xd9dde7, 0xb4bbcb,
            0x7d8598, 0x46485a, 0x8b8f9e, 0xcdd3e0, 0xbdc4d4, 0x767e91, 0x4f5264
        };

        static Sprite MakeTack()
        {
            int width = TackPixels[0].Length, height = TackPixels.Length;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    int index = TackKeys.IndexOf(TackPixels[height - 1 - y][x]);
                    Color32 color = default;
                    if (index >= 0)
                    {
                        int rgb = TackColors[index];
                        color = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
                    }
                    texture.SetPixel(x, y, color);
                }
            texture.Apply(false);
            // 피벗은 머리 가운데
            return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 10.5f / height), 20f);
        }

        void OnDestroy()
        {
            if (!tackSprite) return;
            Destroy(tackSprite.texture);
            Destroy(tackSprite);
        }
    }
}
