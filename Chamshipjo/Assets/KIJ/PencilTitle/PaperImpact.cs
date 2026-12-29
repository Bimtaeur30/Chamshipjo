using UnityEngine;
using UnityEngine.UI;

namespace KIJ.PencilTitle
{
    // The pencil, the cut and its chips all sample the same path in canvas pixels.
    internal static class TearPath
    {
        public const float Hit = 1.16f, Release = Hit + .10f, Finish = 1.56f;
        public const int Taps = 3;
        public static readonly float[] Beats = { .36f, .60f, .84f, Hit };
        public static readonly Vector2[] Points =
        {
            new(1510, 696), new(1390, 932), new(1220, 707),
            new(1125, 923), new(1008, 805), new(780, 890)
        };
        public const int Legs = Taps + 2;

        // One unit per leg. Plant the tip between cuts, then hold the final hit.
        public static float Distance(float t)
        {
            for (int i = 0; i < Beats.Length; i++)
            {
                if (t >= Beats[i]) continue;
                float duration = i == Taps ? .12f : .15f;
                float u = Mathf.InverseLerp(Beats[i]-duration, Beats[i], t);
                return i + u*u*(2-u);
            }
            return Legs - Mathf.Pow(1-Mathf.InverseLerp(Release, Finish, t), 3);
        }

        public static Vector2 At(float distance)
        {
            int leg = Mathf.Min((int)distance, Legs-1);
            return Vector2.Lerp(Points[leg], Points[leg+1], distance-leg);
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PaperImpact : MaskableGraphic
    {
        // Match the saved title pose before Play mode starts.
        float time = 2, loopTime = 2, distance = TearPath.Legs;
        Vector2 tip = TearPath.Points[TearPath.Legs];
        float fairyX = 422, flight = 1;
        public void Animate(float t, float loop, float pathDistance, Vector2 point, float x, float fly)
        {
            time = t;
            loopTime = loop;
            distance = pathDistance;
            tip = point;
            fairyX = x;
            flight = fly;
            SetVerticesDirty();
        }

        static void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 tint)
        {
            int n = mesh.currentVertCount;
            mesh.AddVert(new Vector2(a.x,-a.y),tint,Vector2.zero);
            mesh.AddVert(new Vector2(b.x,-b.y),tint,Vector2.zero);
            mesh.AddVert(new Vector2(c.x,-c.y),tint,Vector2.zero);
            mesh.AddVert(new Vector2(d.x,-d.y),tint,Vector2.zero);
            mesh.AddTriangle(n,n+1,n+2);
            mesh.AddTriangle(n,n+2,n+3);
        }

        static void Shadow(VertexHelper mesh, Vector2 center, float radius)
        {
            for(int i=0;i<32;i++)
            {
                float a=i*Mathf.PI/16, b=(i+1)*Mathf.PI/16;
                Vector2 Edge(float r) => center + new Vector2(radius*Mathf.Cos(r),radius*.16f*Mathf.Sin(r));
                Quad(mesh,center,Edge(a),Edge(b),center,new Color32(54,26,69,65));
            }
        }

        void DrawPaperChips(VertexHelper mesh)
        {
            // Stagger births across the loop so pieces in flight survive the seam.
            const int count = 72;
            const float interval = PencilTitle.Period / count;
            float sinceContact = time - TearPath.Finish;
            if (sinceContact <= 0) return;

            for (int i = 0; i < count; i++)
            {
                float age = Mathf.Repeat(loopTime - i * interval, PencilTitle.Period);
                if (age > sinceContact || age > 1.25f) continue;
                float seed = .5f + .5f * Mathf.Sin(i * 13.7f);
                float u = age / (.78f + .47f * seed);
                if (u >= 1) continue;

                // Some scraps slide under the hand, others fly through the gap by the fairy.
                bool slide = i % 3 == 0;
                float direction = i % 2 == 0 ? 1 : -1;
                float range = slide ? 260 + 320 * seed : 160 * seed - 65;
                float height = 190 + 175 * (.5f + .5f * Mathf.Cos(i * 2.4f));
                Vector2 center = tip + new Vector2(
                    range * u + 20 * Mathf.Sin(12 * age),
                    slide ? 30 + 105 * u + 18 * Mathf.Sin(15 * age) : 125 * u - 4 * height * u * (1 - u));
                float size = (15 + 14 * seed) * Mathf.Clamp01((1 - u) * 4) * Mathf.Clamp01(u * 12);
                float angle = i + direction * age * 6;
                Vector2 axis = new(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 w = axis * (size * Mathf.Cos(14 * age + i));
                Vector2 h = new Vector2(-axis.y, axis.x) * (.65f * size);
                Quad(mesh, center-w, center+h, center+w, center, Color.white);
                Quad(mesh, center+w, center-h, center-w, center, new Color32(180, 163, 185, 255));
            }
        }

        // Miter the two edges together at each corner so the tear stays connected.
        static Vector2 Normal(int leg)
        {
            Vector2 d = (TearPath.Points[leg+1] - TearPath.Points[leg]).normalized;
            return new Vector2(d.y, -d.x);
        }

        static Vector2 Joint(int point)
        {
            Vector2 a = Normal(Mathf.Max(0, point-1));
            Vector2 b = Normal(Mathf.Min(point, TearPath.Legs-1));
            return (a+b) / Mathf.Max(.42f, 1+Vector2.Dot(a,b));
        }

        void DrawRip(VertexHelper mesh)
        {
            const int steps = 12;
            Vector2 prev = TearPath.Points[0], edge = Vector2.zero, rim = Vector2.zero;
            for (int leg = 0; leg < distance; leg++)
            {
                Vector2 n = Normal(leg), start = Joint(leg), end = Joint(leg+1);
                for (int i=1; i<=steps; i++)
                {
                    float u = Mathf.Min(distance-leg, i/(float)steps);
                    float s = leg + u;
                    int k = leg*steps + i;
                    Vector2 axis = n + (start-n)*Mathf.Max(0,1-3*u) + (end-n)*Mathf.Max(0,3*u-2);
                    float noise = Mathf.Sin(k*14.91f) * Mathf.Sin(u*Mathf.PI);
                    float width = Mathf.Min(1,s*6) * (9 + 3.2f*s + 5*noise);
                    Vector2 next = TearPath.At(s) + n * (5*noise*Mathf.Clamp01((distance-s)*steps));
                    Vector2 offset = axis * width;
                    Vector2 lip = axis * (width+8+4*noise);
                    Quad(mesh,prev+edge,next+offset,next-offset,prev-edge,new Color32(66,32,55,255));
                    Quad(mesh,prev+edge,next+offset,next+lip,prev+rim,Color.white);
                    Quad(mesh,prev-edge,next-offset,next-lip,prev-rim,new Color32(196,183,203,255));
                    if (i%4 == 2)
                    {
                        Vector2 flap = next + axis*(width+21+8*noise);
                        Quad(mesh,prev+edge,next+offset,flap,flap,new Color32(222,214,232,255));
                        Quad(mesh,prev+edge,next+offset,flap-Vector2.up*7,flap-Vector2.up*7,Color.white);
                    }
                    prev = next;
                    edge = offset;
                    rim = lip;
                    if (s >= distance) return;
                }
            }
        }

        static void Burst(VertexHelper mesh, Vector2 point, float age, float radius)
        {
            float u = age/.15f;
            if (u >= 1) return;
            for (int i=0;i<9;i++)
            {
                float a = i * (2*Mathf.PI/9) + .27f;
                Vector2 dir = new(Mathf.Cos(a), Mathf.Sin(a));
                Vector2 start = point + dir * (radius * (.16f + u*.92f));
                Vector2 end = start + dir * (radius * (1-u) * (i%2 == 0 ? 1 : .6f));
                Vector2 w = new Vector2(-dir.y,dir.x) * (.095f*radius*(1-u));
                Quad(mesh,start-w,end,end,start+w,new Color32(255,171,39,255));
                Quad(mesh,start-w*.55f,end,end,start+w*.55f,Color.white);
            }
        }

        void DrawTapChips(VertexHelper mesh, int tap)
        {
            float age = time - TearPath.Beats[tap];
            if (age < 0 || age >= .34f) return;
            Vector2 corner = TearPath.Points[tap+1];
            Burst(mesh,corner,age,68+tap*8);
            for (int i=0; i<10; i++)
            {
                float a = i*2.4f + tap;
                Vector2 dir = new(Mathf.Cos(a), Mathf.Sin(a));
                Vector2 pos = corner + dir*(age*370) + Vector2.up*(age*(age*1250-425));
                Vector2 w = dir*(13+tap*2)*(1-age/.34f);
                Vector2 h = new Vector2(-w.y,w.x) * (.7f*Mathf.Cos(age*22+a));
                Quad(mesh,pos-w,pos+h,pos+w,pos-h,i%3==0?new Color32(255,185,38,255):Color.white);
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Shadow(mesh, new Vector2(tip.x+442,tip.y+5),474);
            Shadow(mesh, new Vector2(fairyX,905+83*flight),112+120*flight);
            if (distance<=0) return;
            DrawRip(mesh);
            for (int i=0; i<TearPath.Taps; i++) DrawTapChips(mesh,i);

            float hit=time-TearPath.Hit;
            if(hit<0) return;
            Burst(mesh,TearPath.Points[TearPath.Taps+1],hit,194);
            float force=Mathf.Exp(-hit*3);
            for(int i=0;i<60;i++)
            {
                float a=i*2.4f;
                Vector2 dir=new(Mathf.Cos(a),Mathf.Sin(a));
                Vector2 side=new(-dir.y,dir.x);
                float k=.5f+.5f*Mathf.Sin(i*31);
                Vector2 edge=new Vector2(960,540)+Vector2.Scale(dir,new Vector2(1200,745));
                Vector2 ray=edge-dir*((160+260*k)*(1+force));
                Quad(mesh,ray,edge+side*13,edge-side*13,ray,new Color(1,1,.9f,.12f+.83f*force));
                float age=hit-k*.41f;
                if(age<0 || age>1.35f) continue;
                Vector2 p=TearPath.At(TearPath.Distance(TearPath.Hit + k*.41f))+
                    new Vector2((dir.x*810-90)*age,age*(1140*age-470-640*k));
                Vector2 w=dir*(8+26*k)*Mathf.Cos(age*16+i), h=side*(5+16*k);
                Quad(mesh,p-w,p+h,p+w,p-h,i%3==0?new Color32(255,186,35,255):Color.white);
            }
            DrawPaperChips(mesh);
        }
    }
}
