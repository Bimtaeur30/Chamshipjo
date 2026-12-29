using UnityEngine;
using UnityEngine.UI;

namespace KIJ.PencilTitle
{
    // Composite each pose on one pixel grid before outlining the whole silhouette.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FairyPuppet : MaskableGraphic
    {
        public Texture2D parts;
        const int Size = 144;
        const int Center = Size / 2;
        static readonly RectInt Cry = new(25, 25, 600, 556);
        static readonly RectInt Gasp = new(634, 25, 600, 556);
        static readonly RectInt Tunic = new(60, 610, 365, 332);
        static readonly RectInt Arm = new(454, 635, 300, 232);
        static readonly RectInt Wing = new(790, 637, 444, 234);
        static readonly RectInt HindWing = new(868, 1030, 260, 158);
        static readonly RectInt Sole = new(125, 960, 244, 293);
        static readonly RectInt Boot = new(515, 972, 242, 265);

        Texture2D frame;
        Color32[] source;
        readonly Color32[] pixels = new Color32[Size * Size];
        readonly byte[] rings = new byte[Size * Size];

        public override Texture mainTexture => frame ? frame : Texture2D.whiteTexture;

        protected override void OnEnable()
        {
            base.OnEnable();
            if (parts) Animate(2, 2 * Mathf.PI * 2 / PencilTitle.Period, 1);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (frame)
            {
                if (Application.isPlaying) Destroy(frame);
                else DestroyImmediate(frame);
            }
            frame = null;
            source = null;
        }

        // Atlas and joint coordinates use a top-left origin. Reflect at the joint for left limbs.
        void Draw(RectInt region, float x, float y, float width, float height, float angle,
            float pivotX = .5f, float pivotY = .5f, int side = 1)
        {
            float c = Mathf.Cos(angle * Mathf.Deg2Rad);
            float s = Mathf.Sin(angle * Mathf.Deg2Rad);
            float cx = x + side * (c * width * (.5f-pivotX) - s * height * (.5f-pivotY));
            float cy = y + s * width * (.5f-pivotX) + c * height * (.5f-pivotY);
            float rx = (Mathf.Abs(c)*width + Mathf.Abs(s)*height)*.5f;
            float ry = (Mathf.Abs(s)*width + Mathf.Abs(c)*height)*.5f;
            int x0 = Mathf.Max(2, Mathf.FloorToInt(cx-rx)), x1 = Mathf.Min(Size-2, Mathf.CeilToInt(cx+rx));
            int y0 = Mathf.Max(2, Mathf.FloorToInt(cy-ry)), y1 = Mathf.Min(Size-2, Mathf.CeilToInt(cy+ry));
            int stride = parts.width, top = parts.height - 1 - region.y;
            float dx = region.width / width, dy = region.height / height;
            for (int row = y0; row < y1; row++)
            {
                float v = row + .5f - cy;
                for (int col = x0; col < x1; col++)
                {
                    float u = (col + .5f - cx) * side;
                    int i = Mathf.FloorToInt((u*c + v*s)*dx + region.width*.5f);
                    int j = Mathf.FloorToInt((v*c - u*s)*dy + region.height*.5f);
                    if ((uint)i >= region.width || (uint)j >= region.height) continue;
                    Color32 ink = source[(top-j)*stride + region.x+i];
                    if (ink.a < 128) continue;
                    ink.a = 255;
                    int offset = (Size-1-row)*Size+col;
                    pixels[offset] = ink;
                    rings[offset] = 1;
                }
            }
        }

        void Outline(byte from, bool corners)
        {
            for (int y = 1; y < Size-1; y++)
            for (int x = 1; x < Size-1; x++)
            {
                int i = y*Size+x;
                if (rings[i] != from) continue;
                Fill(i-1); Fill(i+1); Fill(i-Size); Fill(i+Size);
                if (!corners) continue;
                Fill(i-Size-1); Fill(i-Size+1); Fill(i+Size-1); Fill(i+Size+1);
            }
            void Fill(int index)
            {
                if (rings[index] != 0) return;
                rings[index] = (byte)(from+1);
                pixels[index] = new Color32(41,41,41,255);
            }
        }

        public void Animate(float t, float beat, float flight)
        {
            if (!parts) return;
            if (!frame)
            {
                source = parts.GetPixels32();
                frame = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                    name = "Fairy pose", hideFlags = HideFlags.HideAndDontSave
                };
                SetMaterialDirty();
            }
            System.Array.Clear(pixels, 0, pixels.Length);
            System.Array.Clear(rings, 0, rings.Length);

            // Keep the contact pose still for the same interval as the pencil.
            bool struck = t >= TearPath.Hit;
            if (struck && t < TearPath.Release) beat = TearPath.Hit * 2 * Mathf.PI / PencilTitle.Period;
            float flap = beat*25 + .8f*Mathf.Sin(beat*3);
            float scramble = beat*13 + .6f*Mathf.Sin(beat*4);
            float kick = beat*10 + .45f*Mathf.Cos(beat*3);
            float jolt = struck ? Mathf.Exp(-Mathf.Max(0, t-TearPath.Release)*6) : 0;
            float lean = 3*Mathf.Sin(beat*5) + 7*jolt;
            float shoulderY = 77 + 1.5f*Mathf.Sin(kick-.7f);
            for (int side = -1; side <= 1; side += 2)
            {
                float reach = .5f + .5f*Mathf.Cos(flap + side*.13f);
                float rootX = Center + side * 10;
                Draw(Wing, rootX, shoulderY, 52+10*reach, 15+11*reach,
                    -10 + 19*Mathf.Sin(flap), .06f,.68f,side);
                Draw(HindWing, rootX, shoulderY+5, 48+11*reach, 16+7*reach,
                    33+14*Mathf.Sin(flap-.9f), .04f,.57f,side);

                float swing = Mathf.Sin(scramble + side*1.45f);
                float armAngle = -5 + (12+17*flight)*swing - jolt*20;
                Draw(Arm, Center+side*12, shoulderY, 47+2*swing, 29,
                    armAngle, .08f,.55f,side);
                Draw(Boot, Center+side*9, 94, 25-12*flight, 29-13*flight, -23 + 15*Mathf.Sin(kick+side*1.57f),
                    .34f,.08f,side);
            }

            Draw(Tunic, Center, 87, 42, 36, lean);
            Draw(struck ? Cry : Gasp, Center, shoulderY+1, 79, 68,
                -3 + 4*Mathf.Sin(beat*5-.9f) - 12*jolt, .5f,.96f);

            if (flight > 0)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float thrust = Mathf.Sin(kick + side*1.57f);
                    float scale = (.67f + .33f*flight) * (1+.18f*thrust);
                    Draw(Sole, Center + side*(22+5*thrust), 109-8*thrust,
                        35*scale, 43*scale, 10+18*Mathf.Sin(kick+side*1.57f-.9f), .5f,.5f,side);
                }
            }

            Outline(1, true);
            Outline(2, false);
            frame.SetPixels32(pixels);
            frame.Apply(false, false);
        }
    }
}
