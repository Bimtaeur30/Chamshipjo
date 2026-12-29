using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace KIJ.Wish
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class WishDialoguePanel : WishPixelLayer
    {
        public TMP_FontAsset font;
        public Texture2D motherSheet, sonSheet;
        [Tooltip("프리팹 미리보기용입니다. 실제 화자와 대사는 타임라인에서 편집하세요.")]
        public string previewSpeaker = "엄마";
        [TextArea] public string previewText = "학원비가 얼만데 세 개나 틀려?";
        [Tooltip("대사 본문 크기(pt)입니다. 화자 이름에는 적용되지 않습니다.")]
        [Range(6, 12)] public int bodyPointSize = 9;
        [Tooltip("초당 글자 수입니다. 0이면 대사 전체를 바로 표시합니다.")]
        [Range(0, 50)] public int charactersPerSecond = 19;
        [Range(0, .25f)] public float fadeSeconds = .12f;
        [Tooltip("다 나온 대사를 눌러서 넘길 때 나는 소리입니다. 비워 두면 나지 않습니다.")]
        public AudioClip nextSound;
        [Tooltip("말소리의 크기입니다. 1이면 튜토리얼의 말소리와 같습니다.")]
        [Range(0, 2)] public float voiceLoudness = 1;
        public Color32 paper = new Color32(255, 255, 255, 255);
        public Color32 ink = new Color32(58, 32, 41, 255);

        public const int Height = 96;
        // A 384-wide scene dot spans three pixels on the 1152-wide reference canvas.
        // Lay out small text at canvas resolution to keep the thin Korean strokes.
        const int Scale = 3;
        const int Left = 70, ArrowX = 334, Width = ArrowX - 6 - Left, Leading = 15;
        const int Edge = 0x321d30;
        const int PanelTop = Height - 51, TextY = Height - 26;
        int HeaderY => PanelTop - (rows.Count > 1 ? Leading : 0);
        struct BodyDot
        {
            public int x, y;
            public float start;
        }

        int lastPointSize, bodyStroke;
        readonly List<BodyDot> bodyDots = new List<BodyDot>();
        readonly List<string> rows = new List<string>();
        // Visible letters and when each appears, for the talking voice.
        readonly List<float> letterStarts = new List<float>();
        string letters = "";
        int spoken;
        [System.NonSerialized] WishFont face;
        [System.NonSerialized] string lastLine, lastSpeaker;
        // Keep both atlases available so changing speakers doesn't copy entire textures.
        sealed class Portrait
        {
            Texture2D sheet;
            Color32[] pixels;
            public Color32[] Get(Texture2D source)
            {
                if (source != sheet || pixels == null)
                {
                    sheet = source;
                    pixels = source.GetPixels32();
                }
                return pixels;
            }
        }
        readonly Portrait momFace = new Portrait(), sonFace = new Portrait();
        AudioSource nextSource;
        float weight, alpha;
        internal bool LineComplete { get; private set; }

        protected override void Preview() => Show(previewSpeaker, previewText, Beat.Paper, 3, 4, 0, false, false);

        protected override void OnDisable()
        {
            TalkVoice.Stop(this);
            base.OnDisable();
        }

        public new void Hide()
        {
            TalkVoice.Stop(this);
            base.Hide();
        }

        internal void PlayNext()
        {
            if (!nextSound) return;
            if (!nextSource)
            {
                nextSource=gameObject.AddComponent<AudioSource>();
                nextSource.playOnAwake=false;
            }
            // Matches the tutorial's volume for the same sound.
            const float volume=.55f;
            nextSource.PlayOneShot(nextSound,volume*SettingsUIData.EffectsVolume);
        }

        void Speak(string speaker,float read,bool revealAll)
        {
            if (!Application.IsPlaying(gameObject)) return;
            int shown=0;
            while (shown<letterStarts.Count && letterStarts[shown]<=read) shown++;
            // A preview or a Timeline seek shows many letters at once. Only typing talks.
            const int mostPerFrame=4;
            if (revealAll) TalkVoice.Stop(this);
            else if (shown-spoken<=mostPerFrame)
                for (int i=spoken;i<shown;i++) TalkVoice.Say(this,TalkVoice.Find(speaker),letters,i,voiceLoudness);
            spoken=shown;
        }

        // Time is always relative to the current Timeline clip, even after seeking backwards.
        internal void Show(string speaker, string line, Beat pose, float t, float end,
                           float delay, bool continuing, bool leadsIntoNext,
                           bool revealAll=false, float heldSeconds=0, Color32[] fairyFace=null)
        {
            LineComplete=false;
            float textTime=t+heldSeconds;
            if (!font || string.IsNullOrWhiteSpace(line) || t >= end ||
                (!continuing && !revealAll && textTime < delay)) { Hide(); return; }
            float edge = Min(continuing || revealAll ? fadeSeconds : textTime-delay, leadsIntoNext ? fadeSeconds : end-t);
            alpha = fadeSeconds > 0 ? SmoothStep(0, 1, edge/fadeSeconds) : 1;
            if (alpha <= 0) { Hide(); return; }

            speaker = speaker ?? "";
            // Keep the original speaker key for voice and portrait selection.
            string displayName = speaker == "태준" ? KTJ.ExamStudent.GivenName : speaker;
            Layout(displayName,line);
            // Long lines speed up so the complete thought stays on screen for a reading pause.
            float available = Max(.01f, end-delay);
            float speed = Max(charactersPerSecond, weight / (.58f * available));
            float read = revealAll ? weight : textTime < delay ? -1 :
                charactersPerSecond == 0 ? weight : (textTime-delay)*speed;
            LineComplete=read>=weight;
            Speak(speaker,read,revealAll || charactersPerSecond==0);
            bool mom = speaker == "엄마";
            Begin(AtlasWidth,PanelHeight);
            int background = (paper.r<<16) | (paper.g<<8) | paper.b;
            // Finish the line, then use the last few frames for the press. The next
            // clip starts at the same compression, even after a direct Timeline seek.
            float completed = textTime-delay-(charactersPerSecond==0 || weight==0 ? 0 : weight/speed);
            if (revealAll) completed=Max(.22f,completed);
            float until = end-t;
            float press = SmoothStep(0,1,InverseLerp(.135f,.014f,until)) * SmoothStep(0,1,completed/.065f);
            float strength = WishClip.InBedroom(pose) ? .42f : 1;
            float push = strength*press*(leadsIntoNext ? 1 : .55f);
            float panel = push + (continuing ? strength*Release(t) : 0);
            float portrait = push + (continuing ? strength*Release(t-.018f) : 0);

            DrawFrame(background,panel);
            DrawPortrait(mom,pose,background,RoundToInt(18*portrait),fairyFace);
            DrawName(displayName,RoundToInt(11*panel));

            // Slide the outgoing line into the paper. Newly typed glyphs stay fixed.
            float clear = leadsIntoNext ? SmoothStep(0,1,InverseLerp(.105f,.006f,until))*Clamp01(completed/.05f) : 0;
            int rise = RoundToInt(10*strength*clear);
            var textColor=Color32.Lerp(ink,paper,clear);
            textColor.a=(byte)RoundToInt(alpha*ink.a);
            foreach (var dot in bodyDots)
            {
                if (dot.start > read) break;
                Fill(dot.x,dot.y-rise,bodyStroke,bodyStroke,textColor);
            }
            if (LineComplete) DrawArrow(mom,completed,press,strength);
            Present(0,Vector2.zero);
        }

        // A quick lift, a smaller return and a soft stop. Always sample clip time.
        static float Release(float time)
        {
            if (time<=0) return 1;
            if (time<.08f) return SmoothStep(1,-.8f,time/.08f);
            if (time<.15f) return SmoothStep(-.8f,.18f,(time-.08f)/.07f);
            return SmoothStep(.18f,0,(time-.15f)/.07f);
        }

        void DrawArrow(bool mom,float elapsed,float press,float strength)
        {
            // Anchor at the middle of the five stepped rows as they expand.
            float pop = Release(elapsed);
            float size = (1-.65f*pop)*(1-press);
            if (size<=.07f) return;
            int cx=ArrowX*Scale+13;
            int cy=(TextY+6)*Scale+7+RoundToInt(strength*(10*pop+2*Sin(elapsed*9)+9*press));
            int color=mom ? 0x983f36 : 0x39497c;
            for (int i=0;i<5;i++)
            {
                int half=RoundToInt((13-i*Scale)*size);
                int top=RoundToInt((i*Scale-7)*size);
                int bottom=RoundToInt(((i+1)*Scale-7)*size);
                if (bottom>top) Box(cx-half,cy+top,2*half+1,bottom-top,color);
            }
        }

        void Layout(string speaker,string line)
        {
            if (face == null || face.asset != font) face = new WishFont(font);
            else if (speaker == lastSpeaker && line == lastLine && lastPointSize == bodyPointSize) return;
            lastPointSize=bodyPointSize;
            float size=Scale*bodyPointSize/Max(1f,font.faceInfo.pointSize);
            // Give every dot the thicker rounded width (3 px at 9 pt) without changing glyph advances.
            bodyStroke=CeilToInt(size);
            lastLine=line;
            lastSpeaker=speaker;
            line=KTJ.ExamStudent.Dialogue(line);
            face.Prepare(speaker+" "+line);
            rows.Clear();
            bodyDots.Clear();
            letterStarts.Clear();
            var visible=new System.Text.StringBuilder();
            spoken=0;
            // Wrap the final string once. Revealing a new character must never reflow a word.
            foreach (string paragraph in line.Replace("\r","").Split('\n'))
            {
                string rest = paragraph.Trim();
                while (rest.Length > 0)
                {
                    int width=0, space=-1, end=0;
                    while (end<rest.Length)
                    {
                        if (rest[end]==' ') space=end;
                        width+=face[rest[end]].advance;
                        if (width*size>Width*Scale) break;
                        end++;
                    }
                    if (end<rest.Length && space>0) end=space;
                    end=Max(1,end);
                    rows.Add(rest.Substring(0,end).TrimEnd());
                    rest=rest.Substring(end).TrimStart();
                }
            }

            float clock=0;
            int y=(HeaderY+TextY-PanelTop)*Scale + RoundToInt(face.CapHeight*(Scale-size)*.5f);
            weight=0;
            foreach (string row in rows)
            {
                int advance=0;
                foreach (char c in row)
                {
                    var glyph=face[c];
                    if (c!=' ')
                    {
                        int x=Left*Scale+RoundToInt(advance*size);
                        foreach (var p in glyph.dots)
                        {
                            bodyDots.Add(new BodyDot
                            {
                                x=x+RoundToInt(p.x*size), y=y+RoundToInt(p.y*size), start=clock
                            });
                        }
                        weight=clock;
                        visible.Append(c);
                        letterStarts.Add(clock);
                    }
                    advance+=glyph.advance;
                    clock+=c==' '? .35f : c=='…'? 3.4f : c==','? 2 : c=='.'||c=='!'||c=='?'? 2.7f : 1;
                }
                y+=Leading*Scale;
            }
            letters=visible.ToString();
        }

        // Coordinates below are reference canvas pixels so the motion can move
        // in one-pixel increments while all borders keep the same dot thickness.
        void Box(int x,int y,int w,int h,int color,int opacity=255) =>
            Fill(x,y,w,h,new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,(byte)RoundToInt(opacity*alpha)));

        void Bevel(int x,int y,int w,int h,int color,int opacity=255)
        {
            const int corner=3*Scale;
            Box(x+corner,y,w-2*corner,h,color,opacity);
            Box(x+Scale,y+Scale,w-2*Scale,h-2*Scale,color,opacity);
            Box(x,y+corner,w,h-2*corner,color,opacity);
        }

        void DrawFrame(int background,float compression)
        {
            int spread=RoundToInt(8*compression);
            int x=32*Scale-spread, w=320*Scale+2*spread;
            int top=HeaderY*Scale+RoundToInt(14*compression);
            int h=(Height-7)*Scale+RoundToInt(4*compression)-top;
            const int lip=2*Scale;
            Bevel(x+lip,top+3*Scale,w,h,0x1c1227,135);
            Bevel(x,top,w,h,Edge);
            Bevel(x+lip,top+lip,w-2*lip,h-2*lip,background);
        }

        void DrawName(string speaker,int offsetY)
        {
            int pen = Left;
            var color = new Color32(0,0,0,(byte)RoundToInt(alpha*255));
            foreach (char c in speaker)
            {
                var glyph = face[c];
                // WishFont stores dots in row order. Keep a one-dot gap between strokes
                // when applying bold, so the consonant and vowel in 태 stay separate.
                var dots = glyph.dots;
                for (int i=0; i<dots.Length; i++)
                {
                    var p = dots[i];
                    bool narrowGap = i+1<dots.Length && dots[i+1].y==p.y && dots[i+1].x==p.x+2;
                    Fill((pen+p.x)*Scale,(HeaderY+8+p.y)*Scale+offsetY,
                         narrowGap ? Scale : 2*Scale,Scale,color);
                }
                pen += glyph.advance+2;
            }
        }

        // Keep the photo on an upright pixel grid in a separate tile. Its four
        // corners rotate as a unit; the sprite's individual dots never move.
        const int Side = 54, Border = 4, Padding = 2;
        const int FrameSide = 48, FrameInset = (Side-FrameSide)/2;
        const int FaceInset = FrameInset+Border;
        const int PanelWidth = WishStage.W*Scale, PanelHeight = Height*Scale;
        const int PhotoX = PanelWidth+Padding, AtlasWidth = PhotoX+Side+Padding;
        const float PortraitTiltDegrees = 4f;
        const float PhotoAngle = PortraitTiltDegrees*Deg2Rad;
        const int PhotoHalf = Side*Scale/2, PhotoCenterX = 12*Scale+PhotoHalf;
        int photoTop;

        // Mirror a six-dot radius across all four corners, including the fade mask.
        static readonly byte[] CornerTrim = { 4, 2, 1, 1 };
        static int FrameStart(int y)
        {
            int row=Min(y,Side-1-y)-FrameInset;
            if (row<0) return Side/2;
            return FrameInset+(row<CornerTrim.Length ? CornerTrim[row] : 0);
        }

        void DrawPortrait(bool mom,Beat pose,int background,int offsetY,Color32[] fairyFace)
        {
            int top=(HeaderY-32)*Scale+offsetY;
            if (photoTop!=top)
            {
                photoTop=top;
                SetVerticesDirty();
            }
            Texture2D sheet=mom?motherSheet:sonSheet;
            bool fairy = fairyFace != null;
            if (!fairy && (!sheet || !sheet.isReadable)) return;
            if (alpha<1) ClearPaperUnderPhoto();
            var source=fairyFace ?? (mom ? momFace : sonFace).Get(sheet);
            int width=fairy?32:sheet.width, height=fairy?32:sheet.height;
            int frame=mom||fairy?0:pose==Beat.Sorry?7:pose==Beat.Pray?5:pose==Beat.Explain?6:0;
            int x0=frame%8*32+(mom?3:6);
            int y0=frame/8*32+(mom?1:fairy?4:5);
            for (int y=FrameInset;y<Side-FrameInset;y++)
            {
                int inset=FrameStart(y);
                Box(PhotoX+inset,Padding+y,Side-2*inset,1,Edge);
            }
            for (int y=FaceInset;y<Side-FaceInset;y++)
            for (int x=FaceInset;x<Side-FaceInset;x++)
            {
                // The inner radius is two dots, leaving just the corner dot as border.
                if (Min(y,Side-1-y)==FaceInset && Min(x,Side-1-x)==FaceInset) continue;
                int px=PhotoX+x, py=Padding+y;

                // Exactly two tile texels per original sprite pixel on each axis.
                int sx=x0+((x-8)>>1), sy=y0+((y-7)>>1);
                if ((uint)sx<width && (uint)sy<height)
                {
                    var pixel=source[(height-sy-1)*width+sx];
                    if (pixel.a!=0)
                    {
                        pixel.a=(byte)RoundToInt(pixel.a*alpha);
                        Fill(px,py,1,1,pixel);
                        continue;
                    }
                }
                Box(px,py,1,1,background);
            }
        }

        // During a fade, suppress the piece of paper behind the photo so that
        // the two translucent quads never double up. Only the panel is masked.
        void ClearPaperUnderPhoto()
        {
            float c=Cos(PhotoAngle), s=Sin(PhotoAngle);
            int radius=CeilToInt(PhotoHalf*(Abs(c)+Abs(s)));
            for (int y=-radius;y<radius;y++)
            for (int x=-radius;x<radius;x++)
            {
                float dx=x+.5f, dy=y+.5f;
                int u=FloorToInt((PhotoHalf+c*dx-s*dy)/Scale);
                int v=FloorToInt((PhotoHalf+s*dx+c*dy)/Scale);
                if (Min(u,Side-1-u)>=FrameStart(v))
                    Fill(PhotoCenterX+x,photoTop+PhotoHalf+y,1,1,default(Color32));
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            base.OnPopulateMesh(vh);
            if (vh.currentVertCount!=4) return;

            // Keep text and panel axis-aligned. The second quad uses the same
            // material, but samples only the photo tile beyond the panel's UVs.
            var vertex=UIVertex.simpleVert;
            for (int i=2;i<4;i++)
            {
                vh.PopulateUIVertex(ref vertex,i);
                vertex.uv0.x=PanelWidth/(float)AtlasWidth;
                vh.SetUIVertex(vertex,i);
            }

            Rect r=rectTransform.rect;
            var unit=new Vector2(r.width/PanelWidth,r.height/PanelHeight);
            var pivot=new Vector2(r.xMin+PhotoCenterX*unit.x,r.yMax-(photoTop+PhotoHalf)*unit.y);
            float c=Cos(PhotoAngle), s=Sin(PhotoAngle);
            var right=Vector2.Scale(unit,new Vector2(c,s))*PhotoHalf;
            var up=Vector2.Scale(unit,new Vector2(-s,c))*PhotoHalf;
            const float u0=PhotoX/(float)AtlasWidth, u1=(PhotoX+Side)/(float)AtlasWidth;
            const float v0=1-(Padding+Side)/(float)PanelHeight, v1=1-Padding/(float)PanelHeight;
            vh.AddVert(pivot-right-up,color,new Vector2(u0,v0));
            vh.AddVert(pivot-right+up,color,new Vector2(u0,v1));
            vh.AddVert(pivot+right+up,color,new Vector2(u1,v1));
            vh.AddVert(pivot+right-up,color,new Vector2(u1,v0));
            vh.AddTriangle(4,5,6);
            vh.AddTriangle(6,7,4);
        }
    }
}
