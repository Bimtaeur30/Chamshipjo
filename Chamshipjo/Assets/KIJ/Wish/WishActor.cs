using UnityEngine;

namespace KIJ.Wish
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class WishActor : WishPixelLayer
    {
        public enum Role { Mom, Son }

        public Role role;
        [Tooltip("왼쪽 위부터 32×32칸으로 나눠 그린 시트입니다. 텍스처의 Read/Write를 켜 주세요.")]
        public Texture2D sheet;
        [Tooltip("프리팹 단독 미리보기용 프레임입니다. 씬에서는 타임라인에 맞춰 동작이 바뀝니다.")]
        [Min(0)] public int previewFrame;
        [Tooltip("아래쪽 중심에서 말풍선이 따라갈 머리까지의 거리입니다. 단위는 픽셀입니다.")]
        public Vector2Int headOffset = new Vector2Int(0, 56);

        const int Cell = 32;
        bool IsMom => role == Role.Mom;
        // Both actors use the same world pixel size. Keep the original prefab bounds.
        const int Scale = 2;
        // Half-pixel precision for the outline only. All poses and pivots
        // stay on the original stage grid and the texture remains point sampled.
        const int Detail = 2;
        const int Block = Scale * Detail;
        int Size => IsMom ? 96 : 64;
        int FloorY => Size - 4;

        void StageFill(int x, int y, int w, int h, int rgb) =>
            Fill(x * Detail, y * Detail, w * Detail, h * Detail, rgb);

        [System.NonSerialized] Texture2D cachedSheet;
        [System.NonSerialized] Color32[] source;

        protected override void Preview() => ShowFrame(previewFrame);

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            cachedSheet = null;
            base.OnValidate();
        }
#endif

        public void ShowFrame(int index, float travel = 0, bool bedroom = false,
                              bool paper = false, int rise = 0, float fade = 0)
        {
            if (IsMom && paper) index = (int)MomPose.Show;
            Draw(index, new Vector2(travel, 0), 1, bedroom, fade, rise, 0, false);
        }

        internal void Act(WishLens lens, int index, float walk, bool bedroom, float fade, int breath,
                          int lean = 0, bool startle = false)
        {
            var shift = lens ? lens.Translation(rectTransform, walk) : new Vector2(walk * 3, 0);
            Draw(index, shift, lens ? lens.Zoom : 1, bedroom, fade, breath, lean, startle);
        }

        void Draw(int index, Vector2 shift, float zoom, bool bedroom, float fade, int breath,
                  int lean, bool startle)
        {
            if (!sheet || !sheet.isReadable || sheet.width < Cell || sheet.height < Cell)
            {
                Hide();
                return;
            }

            if (cachedSheet != sheet || source == null)
            {
                source = sheet.GetPixels32();
                cachedSheet = sheet;
            }
            int columns = sheet.width / Cell;
            index = Mathf.Clamp(index, 0, columns * (sheet.height / Cell) - 1);
            int center = Size / 2;
            Begin(Size * Detail, Size * Detail);
            if (IsMom)
            {
                StageFill(center - 20, FloorY, 40, 3, 0x813e3a);
                StageFill(center - 16, FloorY - 1, 32, 5, 0x713539);
                StageFill(center - 11, FloorY - 1, 22, 3, 0x582c34);
            }
            else
            {
                int edge = bedroom ? 0x352547 : 0x884441;
                int core = bedroom ? 0x291e38 : 0x65323a;
                StageFill(center - 16, FloorY, 32, 3, edge);
                StageFill(center - 12, FloorY - 1, 24, 5, edge);
                StageFill(center - 10, FloorY - 1, 20, 3, core);
            }

            // Rows in the source texture run bottom-up. Align each pose to the soles.
            // The mother's pivot is offset to leave room on the right for the
            // exam sheet and her outstretched hand, both drawn into each cel.
            int left = IsMom ? center - 12 * Scale : 1;
            int top = FloorY - (IsMom ? 31 : 30) * Scale;
            const int shoulder = 19;
            bool raisedPage = IsMom && index >= (int)MomPose.Read && index <= (int)MomPose.Gather;
            int sx = index % columns * Cell;
            int sy = sheet.height - 1 - index / columns * Cell;
            int stride = sheet.width;
            for (int y = 0; y < Cell; y++)
                for (int x = 0; x < Cell; x++)
                {
                    int src = (sy - y) * stride + sx + x;
                    Color32 pixel = source[src];
                    if (pixel.a == 0) continue;
                    // One-pixel bounce, with the feet planted. Let the shoulders overlap the collar.
                    // Keep the raised paper rigid as her shoulders rise.
                    int up = y <= shoulder && (!raisedPage || x < 17) ? breath : 0;
                    int dx = y < shoulder ? lean : y < shoulder + 2 ? lean / 2 : 0;
                    int join = y == shoulder && up > 0 ? up * Detail : 0;
                    pixel.a = 255;
                    bool west = x == 0 || source[src - 1].a == 0;
                    bool east = x == Cell - 1 || source[src + 1].a == 0;
                    bool north = y == 0 || source[src + stride].a == 0;
                    bool south = y == Cell - 1 || source[src - stride].a == 0;
                    bool outline = west || east || north || south;
                    if (bedroom && !outline)
                        pixel = Color32.Lerp(pixel, new Color32(37, 28, 82, 255), .22f);
                    int px = (left + dx) * Detail + x * Block;
                    int py = (top - up) * Detail + y * Block;
                    // Leave three of four texels on an exposed edge (1.5 stage pixels).
                    // Preserve isolated marks and carry the ink around diagonal steps.
                    bool trimX = west != east, trimY = north != south;
                    int insetX = trimX && west ? 1 : 0, insetY = trimY && north ? 1 : 0;
                    Fill(px + insetX, py + insetY, Block - (trimX ? 1 : 0),
                         Block + join - (trimY ? 1 : 0), pixel);
                    if (trimX && trimY)
                    {
                        int stepX = west ? 1 : -1, stepY = north ? stride : -stride;
                        if (y > 0 && y < Cell - 1 && source[src + stepX + stepY].a != 0)
                            Fill(px + insetX, py + (north ? 0 : Block + join - 1), Block - 1, 1, pixel);
                        if (x > 0 && x < Cell - 1 && source[src - stepX - stepY].a != 0)
                            Fill(px + (west ? 0 : Block - 1), py + insetY, 1, Block - 1 + join, pixel);
                    }
                }
            if (startle)
            {
                for (int i = 0; i < 4; i++)
                {
                    StageFill(7 - i, 18 - i, 3, 2, 0xffefb6);
                    StageFill(14 - i, 12 - i * 2, 2, 2, 0xffefb6);
                }
            }
            Present(fade, shift, zoom: zoom);
        }

        // The balloon follows the actor when its prefab is moved or scaled.
        internal Vector2 Head(RectTransform screen)
        {
            Rect r = rectTransform.rect;
            Vector2 p = new Vector2(r.center.x + headOffset.x * r.width / Size,
                                    r.yMin + headOffset.y * r.height / Size);
            Vector2 local = screen.InverseTransformPoint(rectTransform.TransformPoint(p * magnification + offset));
            return new Vector2(
                (local.x - screen.rect.xMin) * WishStage.W / screen.rect.width,
                (screen.rect.yMax - local.y) * WishStage.H / screen.rect.height);
        }
    }
}
