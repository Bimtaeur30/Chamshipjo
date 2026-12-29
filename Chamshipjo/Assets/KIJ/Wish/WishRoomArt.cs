using UnityEngine;
using static UnityEngine.Mathf;

namespace KIJ.Wish
{
    // Pixel details in the same top-left coordinates as the shot editor.
    // Painted once into the room cache, before camera movement or actors.
    internal sealed partial class WishRoomArt
    {
        const int W=WishStage.W, H=WishStage.H;
        readonly Color32[] target;
        readonly byte[] shapes;
        readonly int offset;
        readonly bool night;

        internal WishRoomArt(Color32[] target, byte[] shapes, bool night)
        {
            this.target=target;
            this.shapes=shapes;
            this.night=night;
            offset=night ? W*H : 0;
        }

        int Item(int x,int y) => shapes==null ? 0 : shapes[offset/4+(y/2)*(W/2)+x/2];

        static Color32 Ink(int rgb) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);

        void P(int x,int y,int rgb,int alpha=255)
        {
            if ((uint)x>=W || (uint)y>=H || alpha<=0) return;
            int i=offset+(H-1-y)*W+x;
            var color=Ink(rgb);
            target[i]=alpha>=255 ? color : Color32.Lerp(target[i],color,alpha/255f);
        }

        void R(int x,int y,int width,int height,int rgb,int alpha=255)
        {
            int right=Min(x+width,W), bottom=Min(y+height,H);
            for (int v=Max(0,y);v<bottom;v++)
                for (int u=Max(0,x);u<right;u++)
                    P(u,v,rgb,alpha);
        }

        void L(int x1,int y1,int x2,int y2,int rgb,int alpha=255)
        {
            int dx=Abs(x2-x1), dy=-Abs(y2-y1);
            int sx=x1<x2 ? 1 : -1, sy=y1<y2 ? 1 : -1, error=dx+dy;
            while (true)
            {
                P(x1,y1,rgb,alpha);
                if (x1==x2 && y1==y2) break;
                int e=2*error;
                if (e>=dy) { error+=dy; x1+=sx; }
                if (e<=dx) { error+=dx; y1+=sy; }
            }
        }

        void Stamp(int x,int y,string[] rows,params int[] colors)
        {
            for (int v=0;v<rows.Length;v++)
                for (int u=0;u<rows[v].Length;u++)
                {
                    char c=rows[v][u];
                    if (c==' ' || c=='.') continue;
                    int i=c>='A' ? c-'A'+10 : c-'0';
                    if ((uint)i<colors.Length) P(x+u,y+v,colors[i]);
                }
        }

        internal void Paint()
        {
            RoomBase();
            Window();
            Furniture(night);
            if (night) Study();
            Finish();
        }

        void RoomBase()
        {
            Wall();
            Boards();
            Runner();
            CastShadows();
        }

        void Wall()
        {
            int light=night?0x989bc7:0xffc288, dark=night?0x140f31:0x512432;
            for (int y=0;y<138;y++)
            for (int x=0;x<W;x++)
            {
                if (Item(x,y)!=0) continue;
                int q=x%32;
                if(y<12)
                {
                    if(y==3||y==8) P(x,y,light,night?34:68);
                    if(y==7||y==11) P(x,y,dark,night?78:120);
                    if(y==4)P(x,y,dark,55);
                }
                else if(y<112)
                {
                    // Narrow woven seams and a small four-petal motif on the wallpaper.
                    if((q&15)==0) P(x,y,dark,night?13:15);
                    if((q&15)==1) P(x,y,light,night?9:19);
                    int u=Abs(q-((y/16)%2==0?8:24)), v=Abs(y%16-8);
                    if(u+v==1)P(x,y,light,night?13:32);
                    if(u==0 && v==3)P(x,y,light,night?9:21);
                    if(u==0 && v==0) P(x,y,dark,night?12:25);
                    if(y<21)P(x,y,dark,(21-y)*5);
                }
                else
                {
                    // Recessed timber panels, dado rail and baseboard.
                    if(y<126) P(x,y,dark,night?38:45);
                    if(y==113||y==125||y==128||y>=136)P(x,y,dark,70);
                    if(y==114||y==126)P(x,y,light,night?54:96);
                    if(y==115||y==127)P(x,y,light,33);
                    if(y>116 && y<125 && (q==7||q==25))P(x,y,dark,53);
                    if(y>116 && y<125 && (q==8||q==26))P(x,y,light,34);
                    if(y>128 && y<136 && q==24)P(x,y,dark,39);
                }
                if (x<12||x>371) {
                    if (x==2||x==10||x==373||x==380)P(x,y,dark,120);
                    if (x==3||x==9||x==374||x==381)P(x,y,light,53);
                }
            }
        }

        void Boards()
        {
            int light=night?0x998dda:0xffce85, dark=night?0x100e2c:0x51212a;
            // Different grain lengths in each plank. The pattern is fixed when seeking.
            for (int y=138;y<H;y++)
            for (int x=0;x<W;x++)
            {
                if (Item(x,y)!=0) continue;
                int row=(y-138)/10, v=(y-138)%10, u=(x+row*6+42)%68;
                if(v==0 || u<2) P(x,y,dark,night?28:49);
                if(v==2)P(x,y,light,night?10:17);
                if(v==8)P(x,y,dark,42);
                if(v==9)P(x,y,dark,58);
                if(u==2 && v>1 && v<8)P(x,y,light,night?15:32);
                int board=(x+row*6+42)/68, seed=board*17+row*23;
                int tone=(seed+board*row*2)%7;
                P(x,y,tone<3?light:dark,Abs(tone-3)*(night?3:5));
                if(v==3 || v==5 || v==7) {
                    int k=(u+seed*(v+2))%43;
                    if(k<6+(v*seed)%12 && u>3 && u<65)
                        P(x,y,k%16==0 ? dark : v==5?dark:light,night?15:29);
                }
                if (y>192)P(x,y,dark,(y-192)*3);
            }
            for(int i=0;i<11;i++)
            {
                int x=14+(i*109)%352, y=153+(i*3%6+i%5)*10;
                if(y>212 || Item(x,y)!=0 || Item(x-8,y)!=0 || Item(x+8,y)!=0)continue;
                R(x-8,y,7,1,dark,48);
                R(x-1,y-1,4,1,dark,54);
                R(x,y,2,1,dark,74);
                R(x+3,y,6,1,dark,43);
                R(x-1,y+1,5,1,light,25);
            }
        }

        void Runner()
        {
            int left=night?94:98, right=night?297:269;
            int hem=night?0x161436:0x52202d, thread=night?0xc998c8:0xffdc89;
            int center=(left+right)/2;
            for(int x=left;x<=right;x++)
            {
                if(Item(x,157)!=11)continue;
                if(!night && x>=258 && x<262) {
                    R(x,156,1,6,hem,106);
                    P(x,162,thread,117);
                    continue;
                }
                if(Item(x,144)==11) {
                    P(x,144,hem,115);
                    P(x,145,thread,134);
                }
                P(x,146,hem,71);
                P(x,147,thread,night?54:126);
                P(x,148,hem,47);
                P(x,159,hem,68);
                P(x,160,thread,night?54:112);
                P(x,161,hem,93);
                P(x,162,thread,night?83:127);
                P(x,163,hem,119);
                int k=Abs(x-center)%14;
                if(k<3 || k>11) {if(Item(x,145)==11)P(x,145,hem,76); P(x,162,hem,85);}
                if(Min(x-left,right-x)<6)
                    R(x,148,1,12,k%3==1?thread:hem,78);
                if(Min(x-left,right-x)<9)continue;
                int u=Min(k,14-k);
                for(int y=149;y<=158;y++)
                {
                    int v=Min(Abs(y-153),Abs(y-154));
                    if(u+v==4 || (u<2 && v==0))P(x,y,thread,night?59:85);
                    if(u+v==3) P(x,y,hem,55);
                    if(u==7 && v==0)P(x,y,thread,105);
                }
            }
            // Hand-knotted fringe and a shallow cast shadow.
            R(left-2,166,right-left+6,1,hem,98);
            for(int i=0;i<2;i++)
            {
                int edge=i==0 ? left-3 : right+3, dir=2*i-1;
                for(int j=0;j<7;j++)
                {
                    int y=145+3*j, len=3+(j*3)%2;
                    int start=dir==-1 ? edge-len+1 : edge;
                    R(start,y+1,len,1,hem,115);
                    R(start,y,len,1,thread,night?90:146);
                }
            }
        }

        void CastShadows()
        {
            int ink=night?0x100d28:0x442034;
            // Keep silhouettes and the diagonal-free outer outline underneath these shadows.
            for(int y=14;y<164;y++)
            for(int x=2;x<W-2;x++)
            {
                int here=Item(x,y);
                if(here!=0 && here!=11) continue;
                int dir=x<(night?225:190) ? 1:-1;
                int distance=y<137 ? 5:8;
                int sample=x+dir*distance;
                if((uint)sample>=W)continue;
                int behind=Item(sample,y-4);
                if(behind>0 && behind!=11 && behind!=7)P(x,y,ink,night?63:53);
                if(y<137 && Item(x+dir*2,y-3)>0)P(x,y,ink,48);
                if(y>=138 && y<143 && here==0) P(x,y,ink,17*(143-y));
                if (night && x>=246 && x<368 && y>=140 && y<146)P(x,y,ink,110-(y-140)*11);
            }
            FootShadow(night?18:258,156,6);
            FootShadow(night?82:322,156,7);
            FootShadow(night?126:44,146,7);
            FootShadow(night?150:68,146,7);
            FootShadow(night?108:26,138,5);
            FootShadow(night?204:122,138,5);
        }

        void FootShadow(int x,int y,int w)
        {
            int ink=night?0x110f2f:0x542638;
            int dir=x<(night?225:190)?-1:1;
            for(int j=0;j<5;j++)
            for(int i=-2;i<w+2;i++)
            {
                int u=x+i+dir*j*2;
                if(Item(u,y+j)==0 || Item(u,y+j)==11) P(u,y+j,ink,133-21*j);
            }
        }

        // Keep the glass, scenery and fabric in separate depth planes.
        void Window()
        {
            int mid=night?266:192, half=night?42:50, top=night?22:24;
            int x0=mid-half, x1=mid+half-1;
            int wood=night?0x261f4d:0x984432, shade=night?0x191537:0x632c2b;
            int rim=night?0x7468aa:0xffbc66, shine=night?0xb5aaec:0xfff4b3;
            R(x0,top,2*half,86-top,wood);
            for(int y=top+2;y<86;y++)
            {
                int sky=night ? Mix(0x202158,0x5656ac,(y-23)/37f) : Mix(0x66bbc9,0xffefbc,(y-24)/39f);
                if(y>60) sky=night ? Mix(0x5656ac,0xf595a3,(y-60)/27f) : Mix(0xffedb4,0xffb16f,(y-60)/25f);
                R(x0+3,y,2*half-6,1,sky);
            }

            if (night) MoonView();
            else SunView();
            Skyline(mid,half-3);

            // Sun reflected in the glass, faded at the ends.
            for(int y=top+4;y<84;y++)
            {
                int dx=(84-y)*2/3;
                int x=mid-24+dx, a=night?9:27;
                R(x,y,5,1,0xfffae3,a);
                R(x+7,y,1,1,0xfffae3,a);
                if(y>42) R(x+26,y,3,1,0xfffae3,a);
            }

            int bar=night?56:58;
            R(x0+3,bar-1,2*half-6,4,night?0x363465:0xd67f45);
            R(x0+3,bar-1,2*half-6,1,shine);
            R(x0+3,bar,2*half-6,2,rim);
            R(mid-2,top+2,4,84-top,wood);
            R(mid-1,top+2,2,84-top,rim);
            R(mid-2,top+3,1,83-top,shine,night?118:255);
            R(mid-4,bar+5,6,3,shade);
            R(mid-4,bar+4,5,2,rim);
            L(mid-4,bar+4,mid-1,bar+4,shine);
            R(x0,top,half*2,4,shade);
            R(x0+2,top+2,half*2-4,2,rim);
            R(x0+2,top+4,half*2-4,2,shade,65);
            R(x0+2,84,half*2-4,2,wood);
            R(x0+2,84,half*2-4,1,shine,160);

            Curtain(x0,1,top);
            Curtain(x1,-1,top);
            R(x0-6,top-4,2*half+12,4,shade);
            R(x0-6,top-4,2*half+12,1,wood);
            L(x0-5,top-3,x1+5,top-3,rim,120);
            for(int i=0;i<2;i++)
            {
                int tip=i==0?x0-6:x1+6;
                R(tip-1,top-4,3,3,rim);
                L(tip-1,top-4,tip,top-4,shine);
            }
            int sx=x0-4, sw=half*2+8;
            R(sx,86,sw,6,wood);
            R(sx,86,sw,2,night?0x8579ad:0xffca79);
            R(sx+1,86,sw-2,1,shine);
            R(sx+2,88,sw-4,2,night?0x575180:0xd77d46);
            L(sx+3,90,sx+sw-4,90,shade,121);
            R(sx+5,86,13,2,wood,100);
            R(sx+sw-21,86,16,2,wood,84);
            if(!night) SillPlant();
        }

        static int Mix(int a,int b,float f)
        {
            var c=Color32.Lerp(Ink(a),Ink(b),f);
            return c.r<<16 | c.g<<8 | c.b;
        }

        void MoonView()
        {
            for(int y=26;y<70;y++)
            for(int x=230;x<278;x++)
            {
                int r=(x-256)*(x-256)+(y-43)*(y-43);
                if(r<484) P(x,y,0x8197f8,(484-r)/5);
                if(r<=82 && (x-260)*(x-260)+(y-40)*(y-40)>64)
                    P(x,y,r<66?0xfff6c4:0xffda95);
            }
            for (int k=0;k<23;k++)
            {
                int x=238+k*29%55, y=30+(k*13+k*k*7)%23;
                if(Abs(x-255)<11 && y>32) continue;
                P(x,y,0xfff9d0,115+k%4*32);
            }
            R(273,48,16,1,0xb29ade,70);
            R(281,46,12,2,0xbd99dc,50);
            R(234,61,17,1,0xbfb6ff,81);
            R(246,62,11,1,0xd1acfc,64);
        }

        void SunView()
        {
            // Flat cloud bases echo the horizontal lines of the apartment roofs.
            Stamp(150,34,new[]{
                "...........0000................",
                ".........00000000..............",
                "........0000000000.000.........",
                "......000000000000000000.......",
                "...0000000000000000000000......",
                "..00000000000000000000000000...",
                "0000000000011100000000011111100",
                "1111111111111111111111111111111",
                "........22222222..222222......."
            },0xfffee2,0xffedc9,0xf3e2c4);
            Stamp(199,41,new[]{
                "..............0000.......",
                "...........000000000.....",
                "..........00000000000..00",
                ".....00000000000000000000",
                "....000000000000000000000",
                "0000000000001110000000000",
                "1111111111111111111111111"
            },0xffffe0,0xffedc2);
            R(176,47,9,1,0xfffee4,207);
            R(181,48,8,1,0xfffee4,160);
            R(211,35,11,1,0xfff7cd,158);
            R(217,34,9,1,0xfff7cd,136);
            R(177,53,27,1,0xfffdd2,195);
            for (int x=148;x<236;x++)
            {
                int hill=Min(59+Abs(175-x)/3,54+Abs(216-x)/3);
                R(x,hill,1,85-hill,0x9dbcb6,171);
                int near=Min(60+Abs(155-x)/3,64+Abs(202-x)/3);
                R(x,near,1,85-near,0x84a9a1,164);
            }
        }

        void Skyline(int mid,int half)
        {
            for (int i=0,x=mid-half;x<mid+half;i++)
            {
                int w=Min(5+(i*17+3)%9,mid+half-x);
                int y=68+(i*23+5)%11-(i==6?6:0);
                int wall=night ? (i%2==0?0x404689:0x4b5089) : (i%2==0?0xe2c29a:0xf6d4a6);
                int side=night?0x363771:0xb69e89;
                R(x,y,w,86-y,wall);
                R(x+w*2/3,y,w-w*2/3,86-y,side);
                R(x,y,w,1,night?0x806da5:0xffe4af);
                if(w>=7) R(x+2,y-2,3,2,side);
                for (int u=1;u<w-1;u+=3)
                for (int v=y+3;v<84;v+=4)
                {
                    bool lit=(u+v+i*2)%5<2;
                    R(x+u,v,2,2,night?(lit?0xffcc8d:0x262e63):(lit?0xffefb1:0x96a6a2),lit?230:160);
                }
                x+=w;
            }
            for (int j=0;j<2;j++)
            for (int x=mid-half;x<mid+half;x++)
            {
                int y=79+j*3+RoundToInt(1.6f*Sin(x*.39f)+1.3f*Cos(x*.85f));
                R(x,y,1,86-y,night?(j==0?0x33366d:0x242550):(j==0?0x869b73:0x547f70));
                if(!night)P(x,y,j==0?0xd0c776:0x99ab58);
            }
        }

        void Curtain(int edge,int dir,int top)
        {
            int deep=night?0x2a204e:0x8e3636, mid=night?0x443372:0xcc5740;
            int face=night?0x564785:0xe8754c, light=night?0x7871bf:0xffad68;
            int belt=night?64:66;
            for(int y=top;y<86;y++)
            {
                int w=9+(y<=belt ? (belt-y)/5 : (y-belt)/3);
                int dx=dir>0?edge:edge-w+1;
                R(dx,y,w,1,mid);
                for(int u=0;u<w;u++)
                {
                    int t=u*16/w;
                    int cloth=t<2||t==8||t==12?deep:t<5||t>12?face:mid;
                    if(u==w-1) cloth=light;
                    P(edge+dir*u,y,cloth);
                }
                if(y==84) R(dx,y,w,1,light,130);
                if(y==85) R(dx,y,w,1,deep,195);
            }
            for(int j=0;j<4;j++) R(edge+dir*(1+4*j),top-2,1,4,night?0x605188:0xe48352);
            int left=dir==1?edge-2:edge-10;
            R(left,belt,13,4,deep);
            R(left,belt,13,3,night?0x9984ac:0xffc467);
            R(left+1,belt,11,1,night?0xd7c5e3:0xffec98);
            int end=edge+dir*10;
            L(end,belt+2,end+dir,belt+7,night?0xa691b8:0xffdb79);
            R(end+dir-1,belt+7,3,3,night?0x8b80af:0xffb24d);
        }

        void SillPlant()
        {
            R(202,86,17,1,0xaf6343,94);
            Stamp(205,71,new[]{
                "........10....",
                "...01...21.01.",
                "...121.121212.",
                ".10.21121310..",
                ".121131011.021",
                "...0110011211.",
                "....3100310...",
                ".....0000.....",
                "...44444444...",
                "..4555555554..",
                "..4665555774..",
                "...46555574...",
                "...46655774...",
                "....477774....",
                "....444444...."
            },0x40615b,0x769147,0xc9d459,0x5b7944,0x954539,0xef8546,0xffbd63,0xc95939);
        }

        static float Pool(int x,int y,float rx,float ry)
        {
            float f=Max(0,1-x*x/(rx*rx)-y*y/(ry*ry));
            return f*f;
        }

        void Finish()
        {
            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++)
            {
                int index=offset+(H-1-y)*W+x;
                Color32 c=target[index];
                float r=c.r, g=c.g, b=c.b;
                float edge=1-Pool(x-190,y-94,248,177);
                if(!night)
                {
                    float sun=Pool(x-185,y-75,90,74);
                    float haze=Pool(x-170,y-64,45,35);
                    float ray=x+.58f*y;
                    float fade=Clamp01((y-71)/27f)*Clamp01((218-y)/120f);
                    float beam=Clamp01((42-Abs(ray-234))*.18f)*Clamp01((Abs(ray-234)-1)*.45f);
                    float soft=Clamp01((50-Abs(ray-231))*.06f);
                    float light=fade*(.50f*soft+.47f*beam);
                    // Late afternoon light hits the window side of the furniture.
                    float honey=sun*.51f+haze*.27f+light*.62f;
                    float shade=edge*edge*.24f;
                    r=r*(1-shade)+honey*43+shade*43;
                    g=g*(1-shade)+honey*37+shade*8;
                    b=b*(1-shade*.55f)+honey*13+shade*58;
                }
                else
                {
                    float lamp=Pool(x-202,y-74,49,46);
                    float glow=Pool(x-202,y-74,22,19);
                    float sky=Pool(x-260,y-56,87,80);
                    float ray=x+(y-72)*.91f;
                    float shaft=Clamp01((41-Abs(ray-256))*.08f)*Clamp01((Abs(ray-256)-1)*.48f);
                    float light=Clamp01((y-70)/32f)*Clamp01((177-y)/41f)*shaft;
                    float blue=sky*.67f+light*.38f;
                    float shade=edge*.20f;
                    r=r*(1-shade)+blue*13+lamp*40+glow*41+shade*17;
                    g=g*(1-shade)+blue*24+lamp*21+glow*29+shade*11;
                    b=b*(1-shade*.67f)+blue*46+glow*7-lamp*5+shade*44;
                }
                target[index]=new Color32((byte)Clamp(RoundToInt(r),0,255),
                    (byte)Clamp(RoundToInt(g),0,255),(byte)Clamp(RoundToInt(b),0,255),255);
            }
        }
    }
}
