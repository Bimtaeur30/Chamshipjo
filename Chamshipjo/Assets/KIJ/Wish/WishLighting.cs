using UnityEngine;
using static UnityEngine.Mathf;

namespace KIJ.Wish
{
    public partial class WishStage
    {
        [Tooltip("거실과 태준이 방. 384×216 읽기 가능한 도트 배경 한 쌍입니다.")]
        public Texture2D apartmentLiving, apartmentBedroom;
        static bool IsBackdrop(Texture2D t) => t && t.isReadable && t.width==W && t.height==H;
        bool HasApartment => IsBackdrop(apartmentLiving) && IsBackdrop(apartmentBedroom);
        [System.NonSerialized] bool apartment;

        [Tooltip("Home.png와 같은 크기의 사물 구분 데이터입니다. 벽과 바닥은 0입니다.")]
        public TextAsset homeShapes;
        [System.NonSerialized] Color32[] moonlit;
        // Desk, chair, shelves, books, plant, noticeboard, door, bed, lamp, window, rug, print, monitor.
        static readonly int[] Order = { 0, 5, 9, 4, 7, 7, 2, 1, 5, 7, 3, 1, 2, 7 };

        // At 384 x 216: the inner pass uses all eight neighbours, including
        // diagonals. The next pass extends its four edges but skips its four tips.
        static int Outline(byte[] shapes, int room, int x, int y)
        {
            if (shapes == null) return 0;
            int start = room * (W / 2) * (H / 2);
            int here = Order[shapes[start + y / 2 * (W / 2) + x / 2]];
            bool outer = false;
            for (int j = Max(0,y-2); j <= Min(H-1,y+2); j++)
                for (int i = Max(0,x-2); i <= Min(W-1,x+2); i++)
                {
                    int dx = Abs(i-x), dy = Abs(j-y);
                    if (dx == 2 && dy == 2) continue;
                    if (Order[shapes[start + j / 2 * (W / 2) + i / 2]] <= here) continue;
                    if (dx <= 1 && dy <= 1) return 1;
                    outer = true;
                }
            return outer ? 2 : 0;
        }

        static float Glow(float x, float y, float rx, float ry)
        {
            float a = x / rx, b = y / ry;
            float v = Max(0, 1 - a * a - b * b);
            return v * v;
        }

        static Color32 Pigment(float r, float g, float b) => new Color32(
            (byte)Clamp(RoundToInt(r),0,255), (byte)Clamp(RoundToInt(g),0,255), (byte)Clamp(RoundToInt(b),0,255), 255);

        // Bake the two rooms once. Ambient light follows the palette of the
        // original illustration. The window casts its mullion across the floor.
        void PrepareRooms()
        {
            apartment=HasApartment;
            if (apartment)
            {
                // Both sets already include the lighting and outlines. Keep the
                // living room identical to the one used in the two endings.
                bg = new Color32[W*H*2];
                apartmentLiving.GetPixels32().CopyTo(bg,0);
                apartmentBedroom.GetPixels32().CopyTo(bg,W*H);
                moonlit = new Color32[W*H];
                PrepareWishLight(null);
                return;
            }
            var shapes = homeShapes ? homeShapes.bytes : null;
            if (shapes != null && shapes.Length != W * H / 2) shapes = null;
            var original = home.GetPixels32();
            bg = new Color32[W * H * 2];
            moonlit = new Color32[W * H];
            for (int room = 0; room < 2; room++)
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        int index = (H - 1 - y) * W + x;
                        int src = (room * H + y) / 2 * (W / 2) + x / 2;
                        int item = shapes == null ? 0 : shapes[src];
                        Color32 c = original[(home.height - 1 - (room * H + y) / 2) * home.width + x / 2];
                        int outline = Outline(shapes, room, x, y);
                        float edge = 1 - Glow(x - 187, y - 98, 248, 152);
                        float floor = y > 137 && (item == 0 || item == 11) ? 1 : 0;
                        float r = c.r, g = c.g, b = c.b;
                        Color32 paint;
                        if (room == 0)
                        {
                            float sun = Glow(x - 185, y - 55, 125, 116);
                            float v = 1 - edge * .26f;
                            float ray = x + y * .58f;
                            bool inLight = ray > 194 && ray < 274;
                            float pane = Abs(ray - 234) < 2.4f || (y > 174 && y < 178) ? .12f : 1;
                            float gold = (inLight ? floor * pane * .64f : 0) + sun * .68f;
                            if (item == 10 && c.g > 147) gold += .50f;
                            if (y > 94 && y < 137 && item == 0 && inLight) gold += .16f;
                            if (item == 0 && y >= 138 && y < 145) v *= .87f;
                            paint = Pigment(r*v*1.06f + gold*47, g*v*.96f + gold*43, b*v*.97f + edge*9 + gold*19);
                            if (outline == 1) paint = Pigment(64 + sun*31, 34 + sun*13, 41 + sun*4);
                            if (outline == 2) paint = Color32.Lerp(paint,new Color32(78,33,45,255),.65f);
                        }
                        else
                        {
                            float warm = Glow(x - 202, y - 76, 76, 83);
                            float glow = Glow(x - 258, y - 43, 86, 75);
                            float v = 1 - .28f * edge;
                            float moon = MoonBeam(x,y,item,floor);
                            if (item == 10 && x > 231 && x < 299 && y >= 28 && y < 84)
                            {
                                bool bright = c.r > 210 && c.g > 177;
                                paint = bright ? Pigment(255,235,174) : Pigment(r*.71f, g*.95f + 7, b*1.32f + 19);
                            }
                            else
                            {
                                float lamp = warm * warm;
                                paint = Pigment(r*.65f*v + 6 + lamp*113 + glow*13 + moon*25,
                                                g*.76f*v + 2 + lamp*58 + glow*24 + moon*42,
                                                b*1.07f*v + 19 - lamp*19 + glow*59 + moon*77);
                            }
                            if (outline == 1) paint = Pigment(30 + warm*45, 21 + warm*10, 46);
                            if (outline == 2) paint = Color32.Lerp(paint,new Color32(29,19,54,255),.69f);
                        }
                        bg[room*W*H + index] = paint;
                    }

            // Finish the two sets once, before putting the actors or dialogue on screen.
            if (shapes != null)
            {
                new WishRoomArt(bg,shapes,false).Paint();
                new WishRoomArt(bg,shapes,true).Paint();
            }
            PrepareWishLight(shapes);
        }

        static float MoonBeam(int x,int y,int item,float floor)
        {
            float shaft = x + (y - 72) * .91f;
            float width = 32 + Max(0,y-80)*.10f;
            float beam = Abs(shaft - 256) < width && Abs(shaft - 256) > 3 ? 1 : .12f;
            float moon = beam * floor * (y > 182 && y < 187 ? .12f : .73f);
            if (y >= 92 && y < 138 && item == 0) moon += beam * .28f;
            // A second softer pool fades beyond the leading edge of the rug.
            moon += .35f * Glow(x-184,y-151,63,29) * floor;
            return moon;
        }

        // The wish fades between two grades of the same drawing. Keep every prop
        // visible when the moon brightens and the lamp recedes.
        void PrepareWishLight(byte[] shapes)
        {
            for (int y=0; y<H; y++)
            for (int x=0; x<W; x++)
            {
                int i=(H-1-y)*W+x;
                int item=shapes == null ? 0 : shapes[W*H/4 + (y/2)*(W/2) + x/2];
                float floor=y>137 && (item==0 || item==11) ? 1 : 0;
                float pool=MoonBeam(x,y,item,floor)*.75f + Glow(x-258,y-43,86,75)*.56f
                    + Glow(x-182,y-146,105,91)*.38f;
                // Preserve amber highlights as the cool key takes over.
                float dim=Glow(x-202,y-76,76,83)*.22f;
                var c=bg[W*H+i];
                if (apartment)
                {
                    // Limit the cool shift to the existing window light. The
                    // frame, furniture edges and fine lettering stay dark.
                    float lift=InverseLerp(52,145,c.g);
                    pool=lift*(Glow(x-253,y-50,91,80)*.48f + Glow(x-195,y-156,92,59)*.28f);
                    dim*=.62f*lift;
                }
                moonlit[i]=Pigment(c.r*(.89f-dim*.18f)+pool*24, c.g*(.93f-dim*1.15f)+pool*34,
                    c.b*(.98f-dim*.76f)+pool*43);
            }
        }

        void Glint(int x, int y, int span, int rgb, float alpha)
        {
            var color = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
            for (int n = -span; n <= span; n++)
            {
                int at = (H - 1 - y) * W + x;
                float a = alpha * (1 - Abs(n) / (span + 1f));
                pixels[at+n] = Color32.Lerp(pixels[at+n], color, a);
                if (n != 0) pixels[at+W*n] = Color32.Lerp(pixels[at+W*n], color, a);
            }
        }

        void RoomLight(bool room, float clock, float wish)
        {
            float ambient=clock+idleSeconds;
            System.Array.Copy(bg, room ? W*H : 0, pixels, 0, pixels.Length);
            if (wish > 0)
                for (int i=0; i<pixels.Length; i++) pixels[i] = Color32.Lerp(pixels[i],moonlit[i],wish);
            // The window and apartment lights are painted directly into the backdrops.
            if (apartment) return;
            if (room)
            {
                // Small, asynchronous changes in the stars and distant windows.
                for (int i = 0; i < 16; i++)
                {
                    int x = 238 + i*29%55, y = 30 + (i*13+i*i*7)%23;
                    if (x < 242 || x > 289 || Abs(x-266)<5 || (Abs(x-255)<11 && y>32)) continue;
                    float wave = Pow(.5f + .5f*Sin(ambient*2.4f + i*5.7f), 5);
                    Glint(x,y,wave>.84f ? 3 : 1,0xffffdc,wave*.85f);
                }
                // A single distant streak remains outdoors, above the window crossbar.
                float q = InverseLerp(8.94f, 9.57f, clock);
                if (q > 0 && q < 1)
                    for (int k=0; k<13; k++)
                    {
                        float p = q - k * .018f;
                        if (p<0) continue;
                        int x = RoundToInt(290 - 22*p), y = RoundToInt(31 + 16*p);
                        Glint(x,y,k==0 ? 1 : 0,0xfff6dc,(1 - k/13f)*Sin(PI*q));
                    }
            }
            // Sparse drifting dust, anchored to the light in the room rather than the camera.
            for (int i=0; i<30; i++)
            {
                float p = ambient * (.35f + .045f*(i%7)) + i*1.31f;
                int y = 52 + FloorToInt(Repeat(i*43 - ambient*(1.6f + i%4),128));
                int x = (room ? 251 : 190) - RoundToInt((y-70)*.64f) + i*67%111 - 55 + RoundToInt(6*Sin(p));
                float glimmer = Pow(.5f+.5f*Cos(p*2.8f),2);
                if (room && y<85) continue;
                float f = Clamp01(Min(y-52,180-y)/13f)*glimmer;
                Glint(x,y,i%7==0 ? 1 : 0,room?0xbcdcff:0xffefa2,f*(room ? .50f : .78f));
            }
        }
    }
}
