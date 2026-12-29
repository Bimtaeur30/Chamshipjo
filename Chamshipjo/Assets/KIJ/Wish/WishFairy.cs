using UnityEngine;
using static UnityEngine.Mathf;

namespace KIJ.Wish
{
    public partial class WishStage
    {
        // Fairy_Outer4_Turn.gif: eight directions, eight frames per direction.
        // Each frame begins with its delay in hundredths, then a bottom-up RGBA tile.
        const int Tile = 32, Cycle = 8, Stride = 1 + 4 * Tile * Tile;
        [System.NonSerialized] Color32[] nightSky, fairyPortrait;
        [System.NonSerialized] byte[] wings;

        void ResetFairy()
        {
            nightSky = fairyPortrait = null;
            wings = null;
        }

        static float EaseSky(float start, float end, float t) =>
            SmoothStep(0, 1, InverseLerp(start, end, t));

        static Color32 SkyColor(int color) =>
            new Color32((byte)(color >> 16), (byte)(color >> 8), (byte)color, 255);

        void SkyDot(int x, int y, int width, int height, Color32 color)
        {
            for (int j=Max(0,y); j<Min(H,y+height); j++)
                for (int i=Max(0,x); i<Min(W,x+width); i++)
                    pixels[(H-1-j)*W+i] = color;
        }

        // Bake the banks in three planes. Each lobe has its own rim and
        // underside, so the clouds overlap even along a nearly flat horizon.
        void Clouds(int rim, int light, int body, int shade, params Vector4[] lobes)
        {
            var topColor=SkyColor(rim);
            var sun=SkyColor(light);
            var mid=SkyColor(body);
            var low=SkyColor(shade);
            for (int x=0;x<W;x+=2)
            {
                float top=H, ledge=H;
                foreach (var l in lobes)
                {
                    float u=(x-l.x)/l.z;
                    if (Abs(u)>=1) continue;
                    float k=Sqrt(1-u*u);
                    top=Min(top,l.y-k*l.w);
                    ledge=Min(ledge,l.y+6-k*l.w*.70f+3*u);
                }
                if (top>=H) continue;
                int y=2*RoundToInt(top/2);
                int shelf=2*RoundToInt(ledge/2+Sin(.14f*x));
                int lightEnd=y+4+2*RoundToInt(1.6f*Sin(.17f*x+y*.08f));
                SkyDot(x,y,2,H-y,low);
                SkyDot(x,y,2,shelf-y,mid);
                SkyDot(x,y,2,Max(2,lightEnd-y),sun);
                if (Sin(x*.098f+y*.14f) > -.42f) SkyDot(x,y,2,2,topColor);
                if (Sin(x*.20f+ledge*.14f)>.32f)
                    SkyDot(x,shelf+4,2,2,mid);
            }
        }

        // Keep the open strip between the moon and the cloud tops quiet.
        static readonly Vector2[] DistantStars={
            new Vector2(13,47),new Vector2(24,31),new Vector2(48,56),
            new Vector2(62,12),new Vector2(73,77),new Vector2(95,53),
            new Vector2(109,49),new Vector2(136,19),new Vector2(147,106),
            new Vector2(162,48),new Vector2(209,12),new Vector2(249,101),
            new Vector2(245,64),new Vector2(254,69),new Vector2(266,27),
            new Vector2(284,83),new Vector2(339,51),new Vector2(362,21),
            new Vector2(376,32)
        };

        void PaintSky()
        {
            for (int y=0;y<H;y+=2)
            for (int x=0;x<W;x+=2)
            {
                float moon=Glow(x-304,y-40,58,58);
                float d=Round(18*Clamp01(y/153f))/18f;
                var c=Pigment(21+94*d*d+33*moon,24+68*d+27*moon,58+113*d+19*moon);
                SkyDot(x,y,2,2,c);
            }
            for (int i=0;i<DistantStars.Length;i++)
            {
                var p=DistantStars[i];
                int size=i%4==0 ? 1 : 2;
                SkyDot((int)p.x,(int)p.y,size,size,SkyColor(i%3==0 ? 0x9b96c4 : 0x646896));
            }
            var skyInk=SkyColor(0xbab6dc);
            SkyDot(76,29,2,6,skyInk);
            SkyDot(74,31,6,2,skyInk);
            SkyDot(253,42,2,6,skyInk);
            SkyDot(251,44,6,2,skyInk);
            for (int x=-21;x<=21;x+=2)
            for (int y=-21;y<=21;y+=2)
            {
                int r=x*x+y*y;
                if (r>377 || (x-8)*(x-8)+(y+6)*(y+6)<354) continue;
                SkyDot(304+x,40+y,2,2,SkyColor(r>305 ? 0xffc686 : y>8 ? 0xffe5a6 : 0xfff7d7));
            }
            Clouds(0xffcfbe,0xd1a8da,0x9a87c9,0x7069ac,
                new Vector4(-8,104,32,34), new Vector4(23,100,20,18),
                new Vector4(47,112,23,17), new Vector4(69,110,16,10),
                new Vector4(92,122,24,16), new Vector4(110,127,17,14),
                new Vector4(135,136,22,12), new Vector4(158,143,25,15),
                new Vector4(192,153,27,14), new Vector4(224,149,30,18),
                new Vector4(257,137,19,16), new Vector4(283,130,23,21),
                new Vector4(303,116,12,13), new Vector4(327,115,28,27),
                new Vector4(354,94,17,14), new Vector4(384,94,30,36));
            Clouds(0xe6b6e6,0x9684d0,0x6458a3,0x413e80,
                new Vector4(-4,120,44,31), new Vector4(40,134,30,26),
                new Vector4(68,142,25,21), new Vector4(91,141,15,12),
                new Vector4(119,155,23,18), new Vector4(140,157,22,14),
                new Vector4(182,173,47,21), new Vector4(222,169,24,14),
                new Vector4(256,157,28,19), new Vector4(278,154,18,16),
                new Vector4(306,146,22,27), new Vector4(336,136,24,33),
                new Vector4(358,115,16,10), new Vector4(392,125,38,42));
            Clouds(0x9a87d4,0x6862b0,0x443e85,0x242458,
                new Vector4(-4,147,32,33), new Vector4(31,152,23,25),
                new Vector4(55,154,20,16), new Vector4(81,171,26,24),
                new Vector4(120,188,38,24), new Vector4(157,194,25,18),
                new Vector4(192,201,30,14), new Vector4(227,197,31,18),
                new Vector4(263,195,33,37), new Vector4(300,177,27,24),
                new Vector4(331,164,22,30), new Vector4(355,154,16,18),
                new Vector4(386,148,26,46));
            for (int i=0;i<42;i++)
            {
                int x=(i*89+36)%W, y=145+(i*41+15)%62;
                int w=6+(i*11%24);
                if (x<74 || x>275) y-=24;
                var c=pixels[(H-1-y)*W+x];
                SkyDot(x,y,w,2,Color32.Lerp(c,SkyColor(0xb99bdf),.22f));
            }
            nightSky = (Color32[])pixels.Clone();
            if (!fairy) return;
            wings=fairy.bytes;
            if (wings.Length!=64*Stride) { wings=null; return; }
            fairyPortrait=new Color32[Tile*Tile];
            for (int i=0;i<fairyPortrait.Length;i++) fairyPortrait[i]=WingPixel(0,i);
        }

        Color32 WingPixel(int frameIndex, int cell)
        {
            int i=frameIndex*Stride+1+cell*4;
            return new Color32(wings[i],wings[i+1],wings[i+2],wings[i+3]);
        }

        // Each row is two pixels high. Half-widths give crisp tips at all
        // three sizes, including the eight-pixel gap between the hands.
        static readonly int[] WishOpen  = { 1,1,2,3,5,9,5,3,2,1,1 };
        static readonly int[] WishSmall = { 1,1,2,3,7,3,2,1,1 };
        static readonly int[] WishHeld  = { 1,2,4,2,1 };

        // A glint starts as a pinprick, opens for a few frames, then cools.
        void WishGlint(float x,float y,float t,bool cross=true)
        {
            if (t<0 || t>=1) return;
            int u=RoundToInt(x)-1, v=RoundToInt(y)-1;
            var gold=SkyColor(0xffce5b);
            if (cross && t>=.14f && t<.6f)
            {
                SkyDot(u-2,v,6,2,gold);
                SkyDot(u,v-2,2,6,gold);
            }
            int size=!cross && t>=.15f && t<.48f ? 4 : 2;
            int color=t<.14f ? 0xffce5b : t<.60f ? 0xfff8c4 : t<.80f ? 0xffd25e : 0xda9365;
            SkyDot(u+1-size/2,v+1-size/2,size,size,SkyColor(color));
        }

        // Sample the path at fixed release times. Older specks fall a little
        // instead of following the change of direction into the fairy's hands.
        void WishTrail(float entry,float reply,float clock,Vector2 hands)
        {
            bool returning=reply>0;
            float time=returning ? reply-.08f : entry-.17f;
            float stop=returning ? .47f : .74f;
            if (time<=0 || time>stop+.44f) return;
            const float interval=.064f;
            int last=FloorToInt(Min(time,stop)/interval);
            for (int i=Max(0,last-6);i<=last;i++)
            {
                float age=time-i*interval;
                float t=age/(.36f+.04f*(i%3));
                if (t>=1) continue;
                var pos=MotePosition(entry-age,Max(0,reply-age),clock-age,hands);
                float offset=(i%2==0 ? 1 : -1)*(3+i%5)*t;
                WishGlint(pos.x+offset,pos.y+10*t*t-offset,t,i%3==0);
            }
        }

        // A stepped amber fringe shares the star's shape and sits behind all ink.
        static readonly int[] WishLightWidths={ 1,2,3,5,7,11,15,11,7,5,3,2,1 };
        void WishLight(Vector2 star,float amount)
        {
            if (amount<=0) return;
            int cx=RoundToInt(star.x), cy=RoundToInt(star.y);
            var amber=SkyColor(0xffaf4a);
            for (int row=0;row<WishLightWidths.Length;row++)
            {
                int half=WishLightWidths[row];
                int y=cy+2*row-WishLightWidths.Length;
                for (int x=cx-half;x<cx+half;x+=2)
                {
                    if ((uint)x>=W || (uint)y>=H) continue;
                    int index=(H-1-y)*W+x;
                    float a=(x==cx-half || x==cx+half-2) ? .45f : 1;
                    SkyDot(x,y,2,2,Color32.Lerp(pixels[index],amber,a*amount));
                }
            }
        }

        // Use the live clock for quiet twinkles, and shot time for the two
        // accents. Waiting for input never repeats the arrival or the catch.
        float WishSparkles(Vector2 star,Vector2 hands,float entry,float reply,float clock)
        {

            float beat=Repeat(clock,2.45f);
            float arrival=Glow(entry-1.03f,0,.20f,1);
            float catchLight=Glow(reply-.68f,0,.16f,1);
            float idle=Glow(beat-.38f,0,.30f,1);
            float pulse=Max(arrival,idle*EaseSky(1.2f,1.52f,entry));
            WishLight(star,(.21f+.055f*Sin(clock*5)+.23f*pulse)*(1-EaseSky(.32f,.58f,reply)));
            WishTrail(entry,reply,clock,hands);
            if (reply<=.08f)
            {
                WishGlint(star.x-15,star.y-7,(entry-1.02f)/.34f);
                WishGlint(star.x+11,star.y+9,(entry-1.17f)/.26f,false);
                if (entry<1.52f) return arrival;
                WishGlint(star.x+12,star.y-7-6*beat,(beat-.26f)/.42f);
                WishGlint(star.x-13,star.y+11-5*beat,(beat-.5f)/.36f,false);
                return idle;
            }

            // Two small, offset sparks just outside the cuffs.
            float age=reply-.61f;
            WishGlint(star.x-17-age*42,star.y+12-age*22,age/.43f);
            WishGlint(star.x+17+age*39,star.y+13-age*19,(age-.09f)/.38f);
            return reply>1.15f ? .62f*idle : catchLight;
        }

        void DrawWish(Vector2 p, float gather, float flash)
        {
            var rows=gather<.52f ? WishOpen : gather<.76f ? WishSmall : WishHeld;
            int cx=RoundToInt(p.x), cy=RoundToInt(p.y);
            var gold=SkyColor(flash>.74f ? 0xffe487 : flash>.26f ? 0xffd65c : 0xffc747);
            var light=SkyColor(flash>.26f ? 0xffffe4 : 0xffef9b);
            // Only the free star can stretch its points. Keep the small
            // silhouette inside the hands even at the bottom of the nod.
            int reach=rows==WishOpen ? 2*RoundToInt(2*flash) : 0;
            if (reach>0) SkyDot(cx-1,cy-rows.Length-reach,2,2*(rows.Length+reach),gold);
            for (int i=0;i<rows.Length;i++)
            {
                int half=rows[i]+(i==rows.Length/2 ? reach : 0);
                int y=cy-rows.Length+i*2;
                SkyDot(cx-half,y,half*2,2,gold);
                if (half>=3)
                {
                    int core=half>=7 ? 3+reach : 1;
                    SkyDot(cx-core,y,core*2,2,light);
                }
            }
        }

        // Three flecks peel away at different moments of the upward stroke.
        // Hold the last one a little longer, then let it drop out of sight.
        void FallingGold(float age,int x,int y,int drift,float life)
        {
            if (age<0 || age>=life) return;
            float p=age/life;
            int u=x+RoundToInt(drift*(1-(1-p)*(1-p)));
            int v=y+RoundToInt(28*p*p-9*p);
            var gold=SkyColor(p<.7f ? 0xffcc58 : 0xda9365);
            if (p<.38f)
            {
                SkyDot(u-2,v,6,2,gold);
                SkyDot(u,v-2,2,6,gold);
                SkyDot(u,v,2,2,SkyColor(0xfff7be));
            }
            else SkyDot(u,v,2,2,gold);
        }

        void FairyTrail(float t)
        {
            FallingGold(t-.49f,187,113,-15,.50f);
            FallingGold(t-.62f,204,92,10,.43f);
            FallingGold(t-.79f,193,58,-6,.66f);
        }

        static Vector2 WishPath(float t)
        {
            float p=Clamp01(t);
            return new Vector2(15+119*(1-(1-p)*(1-p)),165-85*p-40*Sin(PI*p));
        }

        // The wish waits above the clouds until the player advances.
        Vector2 MotePosition(float entry, float reply, float clock, Vector2 hands)
        {
            float a=(entry-.17f)/.85f;
            var p=WishPath(a);
            float drift=EaseSky(.85f,1.12f,entry);
            p.y+=2*Cos(2.4f*clock)*drift;
            float gather=EaseSky(.08f,.66f,reply);
            p=Vector2.Lerp(p,hands,gather);
            p.y+=17*Sin(PI*gather);
            return p;
        }

        const float HoverX=196, HoverY=78;
        static Vector2 Departure(float t)
        {
            // Fold, settle briefly at the bottom, then take a single upstroke.
            float lift=Clamp01((t-.32f)/.81f);
            return new Vector2(HoverX,HoverY+10*EaseSky(0,.26f,t)-149*lift*lift);
        }

        // A return through the half-open poses keeps the broad downstroke
        // from snapping back to fully open. Each half-cycle still lasts 370 ms.
        static readonly int[] WingBeat={0,1,2,3,2,1,4,5,6,7,6,5};
        void DrawWings(int direction, float clock, Vector2 center, int dip, float launch)
        {
            if (wings==null) return;
            int first=direction*Cycle;
            int phaseIndex=FloorToInt(Repeat(clock/.74f,1)*WingBeat.Length)%WingBeat.Length;
            int pose=WingBeat[phaseIndex];
            if (launch>=0 && launch<.56f)
                pose=launch<.16f ? 1 : launch<.30f ? 2 : launch<.44f ? 0 : 3;
            int tile=first+pose;

            // The turn GIF includes a walking cycle. Keep the crown and feet
            // from the neutral pose and register the wing rows to the collar.
            // The back-left in-between lasts only as long as one turn pose.
            if (direction==5) tile=first;
            int phase=tile-first;
            int step=phase%4;
            int drop=step==1 ? 1 : step==2 ? 2 : 0;
            int shift=direction==0 || direction==4
                ? (phase==2 || phase==3 ? 1 : phase>=6 ? -1 : 0)
                : (step==2 ? 1 : 0);

            const int scale=4;
            int pivot=direction==4 ? -4 : direction==5 ? 8 : direction==0 ? 0 : 2;
            int x=RoundToInt(center.x)-62+pivot, y=RoundToInt(center.y)-62;
            // Build one continuous rim from the registered wing, body and foot
            // positions. The source GIF has a double rim. Leave portrait data intact.
            Color32 ink=SkyColor(0x292929);
            const int rim=scale+1;
            for (int pass=0;pass<2;pass++)
            for (int row=Tile-1; row>=0; row--)
            {
                bool flap=row>=10 && row<=(direction==4 ? 20 : 21);
                int sourceY=row+(flap ? drop : 0);
                int left=x+(flap && row<=17 ? shift*scale : 0);
                int top=y+row*scale+(row<=17 ? dip : 0);
                for (int col=0;col<Tile;col++)
                {
                    var c=WingPixel(flap ? tile : first,(Tile-1-sourceY)*Tile+col);
                    if (c.a==0 || (c.r==ink.r && c.g==ink.g && c.b==ink.b)) continue;
                    int px=left+col*scale;
                    if (pass==0)
                    {
                        SkyDot(px-rim,top-1,scale+2*rim,scale+2,ink);
                        SkyDot(px-1,top-rim,scale+2,scale+2*rim,ink);
                    }
                    else SkyDot(px,top,scale,scale,c);
                }
            }
        }

        // The cuffs close around the wish while the head dips to meet it.
        // Coordinates are native four-dot sprite cells, mirrored at the collar.
        void CatchWish(Vector2 at,float gather)
        {
            if (gather<=0) return;
            int gap=RoundToInt(12-5*gather);
            int top=RoundToInt(at.y)+19-RoundToInt(gather*2);
            int size=RoundToInt(6*Min(1,gather*4));
            if (size<2) return;
            for (int side=-1;side<=1;side+=2)
            {
                int x=RoundToInt(at.x)+side*gap-size/2;
                SkyDot(x-3,top-2,size+6,size+6,SkyColor(0x292929));
                SkyDot(x-1+side*2,top+2,size+2,size+1,SkyColor(0xa31b16));
                SkyDot(x,top,size,size,SkyColor(0xffb36a));
                SkyDot(x,top,size,Max(1,size-2),SkyColor(0xffe4a8));
            }
        }

        float DrawFairyScene(Beat pose, float t, float duration, float clock)
        {
            if (nightSky==null) PaintSky();
            bool listening=pose==Beat.Magic, leaving=pose==Beat.Promise;
            float entry=listening ? t : 3;
            float reply=listening ? 0 : leaving ? 3 : t;
            float turn=EaseSky(.64f,1.46f,entry);
            float nod=EaseSky(.25f,.54f,reply)-EaseSky(.63f,.96f,reply);
            float gather=EaseSky(.22f,.66f,reply);
            float launch=leaving ? t : -1;
            int direction=entry<.61f ? 4 : entry<.76f ? 5 : entry<1.14f ? 6 : entry<1.38f ? 7 : 0;

            // Keep the axis locked while the fairy holds the wish.
            Vector2 at=leaving ? Departure(t) : new Vector2(HoverX,HoverY+5*nod-6*Sin(PI*turn));
            float bob=1-EaseSky(0,.27f,launch);
            at.y+=bob*(2.8f*Sin(clock*2.6f)-1.15f*Cos(2*PI*clock/.37f));
            var hands=new Vector2(at.x,at.y+19);
            var star=MotePosition(entry,reply,clock,hands);

            System.Array.Copy(nightSky,pixels,pixels.Length);
            float flash=entry>.15f ? WishSparkles(star,hands,entry,reply,clock) : 0;
            if (leaving) FairyTrail(t);
            int dip=RoundToInt(4*nod+3*Glow(launch-.24f,0,.22f,1));
            DrawWings(direction,clock,at,dip,launch);
            CatchWish(at,gather);
            if (entry>.15f) DrawWish(star,gather,flash);
            if (leaving) return EaseSky(duration*.68f,duration*.97f,t);
            return 1-EaseSky(.13f,.74f,entry);
        }
    }
}
