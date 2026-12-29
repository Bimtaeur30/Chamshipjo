using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using KIJ.Classroom;
using KIJ.Wish;
using static UnityEngine.Mathf;

namespace KIJ.Homecoming
{
    // An independent Timeline. All positions are in a 320 x 180 frame.
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(PlayableDirector))]
    public sealed class HomecomingStage : MonoBehaviour
    {
        public RectTransform screen;
        public ClassroomLayer room, motherShade, sonShade, mother, son, paper, pair, heart, spark, glint, veil;
        public Texture2D walkingSheet;
        public WishDialoguePanel panel;
        public AudioSource sound;
        [Tooltip("보상 화면에서 아무 키나 누르면 여는 씬. Build Profiles의 씬 목록에 있어야 한다.")]
        public string titleScene="Start_OHY";
        [Tooltip("보상 글자 아래에 작게 나오는 안내")]
        public string titleHint="아무키나 눌러 타이틀로";

        const float Tail=.22f, HintTime=.8f;
        PlayableDirector director;
        HomecomingClip shot;
        float elapsed, duration, held, offset;
        bool full, advance, sounded, finished, leaving;

        static float Ease(float a,float b,float t) => SmoothStep(0,1,InverseLerp(a,b,t));
        static float Arc(float a,float b,float t) => Sin(PI*InverseLerp(a,b,t));
        static Rect Tile(int i,int count) => new Rect(i/(float)count,0,1f/count,1);

        void OnEnable()
        {
            director=GetComponent<PlayableDirector>();
            if (!screen || !(director.playableAsset is TimelineAsset story)) return;
            if (Application.IsPlaying(gameObject)) { Replay(); return; }
            foreach (var track in story.GetOutputTracks())
                if (track is HomecomingTrack)
                    foreach (var c in track.GetClips())
                        if (c.asset is HomecomingClip first && c.start==0)
                        { Pose(first,1.36f,(float)c.duration); return; }
        }

        void Replay()
        {
            sound.Stop();
            director.timeUpdateMode=DirectorUpdateMode.Manual;
            shot=null;
            finished=false;
            offset=0;
            director.time=0;
            director.Play();
            director.Evaluate();
        }

        void Update()
        {
            if (!Application.IsPlaying(gameObject) || !director || !shot) return;
            // 씬 전환이 화면을 가리거나 일시정지 화면이 열린 동안에는 시간이 멈춰 있다.
            if (leaving || Time.timeScale==0f) return;
            var k=Keyboard.current;
            // 안내가 나온 뒤에는 아무 키나 눌러 타이틀로 간다.
            if (shot.beat==HomecomingBeat.Reward && elapsed>=HintTime && AnyPress())
            {
                leaving=true;
                SceneLoader.Load(titleScene);
                return;
            }
            bool press=k?.spaceKey.wasPressedThisFrame==true || k?.enterKey.wasPressedThisFrame==true ||
                       k?.numpadEnterKey.wasPressedThisFrame==true || Mouse.current?.leftButton.wasPressedThisFrame==true;
            if (k?.rKey.wasPressedThisFrame==true) { Replay(); return; }
            if (finished) return;

            float dt=Min(Time.unscaledDeltaTime,1f/15f);
            double next=director.time+dt;
            if (shot.beat!=HomecomingBeat.Reward && !string.IsNullOrEmpty(shot.dialogue))
            {
                float stop=Max(.1f,duration-Tail);
                if (press && !advance)
                {
                    if (!full && !panel.LineComplete) { full=true; Render(); return; }
                    full=advance=true;
                    panel.PlayNext();
                }
                if (!advance && elapsed+dt>=stop)
                {
                    // Continue the idle motion without advancing the dialogue.
                    held+=dt;
                    offset+=dt;
                    Render();
                    return;
                }
                // A quick double press can finish the text before a gesture has landed.
                float minimum=shot.beat switch {
                    HomecomingBeat.Pat => 2.14f,
                    HomecomingBeat.Praise => 1.18f,
                    HomecomingBeat.Score => .64f,
                    _ => .42f
                };
                if (advance && elapsed>=Min(stop,minimum) && elapsed<stop)
                {
                    next+=stop-elapsed;
                    offset-=stop-elapsed;
                }
            }
            double end=director.duration-.001;
            director.time=System.Math.Min(end,next);
            director.Evaluate();
            finished=next>=end;
        }

        // ESC는 일시정지 화면을 여는 키라서 뺀다.
        static bool AnyPress()
        {
            var mouse=Mouse.current;
            if (Keyboard.current?.escapeKey.wasPressedThisFrame==true) return false;
            return Keyboard.current?.anyKey.wasPressedThisFrame==true || mouse?.leftButton.wasPressedThisFrame==true ||
                   mouse?.rightButton.wasPressedThisFrame==true || mouse?.middleButton.wasPressedThisFrame==true;
        }

        public void Pose(HomecomingClip clip,float time,float length)
        {
            if (!screen || !panel || !room) return;
            if (!director) director=GetComponent<PlayableDirector>();
            if (clip!=shot)
            {
                shot=clip;
                full=advance=sounded=false;
                held=0;
            }
            duration=Max(.01f,length);
            elapsed=Clamp(time,0,duration);
            if (Application.IsPlaying(gameObject) && !sounded && clip.cue && elapsed>=clip.delay)
            {
                sound.PlayOneShot(clip.cue,clip.gain);
                sounded=true;
            }
            Render();
        }

        const float MomX=152, MomY=150, Foot=2.2f, SonX=232;
        const float SonY=MomY+3*Foot, Near=MomX+17*Foot;
        // The two contact poses line up with the soft taps on the cap.
        static readonly float[] PatStart={0,.08f,.16f,.22f,.28f,.34f,.41f,.53f,.60f,.67f,
                                           .80f,.91f,1.13f,1.22f,1.37f,1.46f,1.55f,1.66f};
        static int PatPose(float age)
        {
            for(int i=PatStart.Length-1;i>=0;i--)
                if(age>=PatStart[i]) return i+1;
            return 0;
        }

        float zoom, dx, dy;
        float X(float x)=>dx+x*zoom;
        float Y(float y)=>dy+y*zoom;

        void Star(ClassroomLayer layer,float x,float y,float span,float u)
        {
            if(u<0 || u>=1) return;
            float w=span*zoom;
            layer.Draw(null,X(x)-w*.5f,Y(y)-w*.5f,w,w,1,Tile(FloorToInt(u*8),8));
        }

        void View(HomecomingBeat beat,float t)
        {
            // Follow him from the front door, frame the score, then settle on both faces.
            float entry=beat==HomecomingBeat.Arrive?1-Ease(0,1.32f,t):0;
            float close=beat<HomecomingBeat.Score ? 0 : beat==HomecomingBeat.Score ? Ease(.02f,.59f,t) : 1;
            float meet=beat<HomecomingBeat.Pat ? 0 : beat==HomecomingBeat.Pat ? Ease(0,.76f,t) : 1;
            float wide=beat==HomecomingBeat.End ? Ease(.06f,1.26f,t) : 0;
            float center=192+64*entry-2*close-19*meet;
            zoom=1.19f+.11f*entry+.24f*close+.13f*meet-.27f*wide;
            float floor=129+6*entry+6*wide;
            dx=160-center*zoom;
            dy=floor-SonY*zoom;
            room.Draw(null,dx,dy,384*zoom,216*zoom);
        }

        Texture2D rewardText, hintText;
        string cachedLine;
        int prizeLeft, prizeRight;

        void OnDisable()
        {
            Discard(ref rewardText);
            Discard(ref hintText);
        }

        static void Discard(ref Texture2D texture)
        {
            if (!texture) return;
            if (Application.isPlaying) Destroy(texture);
            else DestroyImmediate(texture);
            texture=null;
        }

        // 보상 글자의 절반보다 작은 도트로 화면 아래쪽 가운데에 쓴다.
        void Hint()
        {
            if (string.IsNullOrEmpty(titleHint)) return;
            if (!hintText)
            {
                var font=new WishFont(panel.font);
                font.Prepare(titleHint);
                const int height=20;
                int width=0, x=0;
                foreach(char c in titleHint) width+=font[c].advance;
                var pixels=new Color32[width*height];
                int y=(height-font.CapHeight)/2;
                foreach(char c in titleHint)
                {
                    var glyph=font[c];
                    foreach(var dot in glyph.dots)
                    {
                        int px=x+dot.x, py=y+dot.y;
                        if((uint)px<width && (uint)py<height)
                            pixels[(height-1-py)*width+px]=new Color32(150,150,150,255);
                    }
                    x+=glyph.advance;
                }
                hintText=new Texture2D(width,height,TextureFormat.RGBA32,false)
                {
                    name="타이틀 안내",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,
                    hideFlags=HideFlags.HideAndDontSave
                };
                hintText.SetPixels32(pixels);
                hintText.Apply(false);
            }
            const float size=.5f;
            float w=hintText.width*size, h=hintText.height*size;
            glint.Draw(hintText,160-w/2,122-h/2,w,h,Ease(HintTime,HintTime+.3f,elapsed));
        }

        void Reward(string line)
        {
            panel.Hide();
            mother.Hide(); son.Hide(); motherShade.Hide(); sonShade.Hide();
            paper.Hide(); pair.Hide(); heart.Hide(); spark.Hide(); glint.Hide();
            room.Draw(veil.still,0,0,320,180);
            if (string.IsNullOrEmpty(line) || !panel.font) { veil.Hide(); return; }
            Hint();

            // Use the dialogue atlas, with two texels per dot for the prize.
            const int width=240, height=36;
            if (!rewardText || cachedLine!=line)
            {
                var font=new WishFont(panel.font);
                font.Prepare(line);
                const string amount="35만원";
                int count=line.StartsWith(amount,System.StringComparison.Ordinal) ? amount.Length : 0;
                int Size(int i)=>i<count ? 2 : 1;
                int length=0;
                for(int i=0;i<line.Length;i++) length+=font[line[i]].advance*Size(i);
                int x=(width-length)/2;
                prizeLeft=prizeRight=x;
                var pixels=new Color32[width*height];
                for(int i=0;i<line.Length;i++)
                {
                    int scale=Size(i);
                    var glyph=font[line[i]];
                    int y=(height-font.CapHeight*scale)/2;
                    foreach(var dot in glyph.dots)
                    for(int v=0;v<scale;v++)
                    for(int u=0;u<scale;u++)
                    {
                        int px=x+dot.x*scale+u, py=y+dot.y*scale+v;
                        if((uint)px<width && (uint)py<height)
                            pixels[(height-1-py)*width+px]=new Color32(255,255,255,255);
                    }
                    x+=glyph.advance*scale;
                    if(i+1==count) prizeRight=x;
                }
                if (!rewardText) rewardText=new Texture2D(width,height,TextureFormat.RGBA32,false)
                {
                    name="보상 자막",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,
                    hideFlags=HideFlags.HideAndDontSave
                };
                rewardText.SetPixels32(pixels);
                rewardText.Apply(false);
                cachedLine=line;
            }
            if (prizeLeft==prizeRight || elapsed>=.64f)
            {
                veil.Draw(rewardText,0,66,320,48,Ease(.18f,.40f,elapsed));
                return;
            }

            // Pop the amount first. Keep the rest of the sentence fixed on its pixel grid.
            float split=prizeRight/(float)width;
            spark.Draw(rewardText,320*split,66,320*(1-split),48,Ease(.29f,.43f,elapsed),
                       new Rect(split,0,1-split,1));
            if (elapsed<.17f) { veil.Hide(); return; }

            var size=Vector2.Lerp(new Vector2(.22f,.16f),new Vector2(1.22f,1.34f),Ease(.17f,.29f,elapsed));
            size=Vector2.Lerp(size,new Vector2(.95f,.90f),Ease(.29f,.39f,elapsed));
            size=Vector2.Lerp(size,new Vector2(1.04f,1.06f),Ease(.39f,.49f,elapsed));
            size=Vector2.Lerp(size,Vector2.one,Ease(.49f,.64f,elapsed));
            float left=prizeLeft/(float)width, span=320*(split-left);
            // Anchor the overshoot at the right edge so the prize never covers the suffix.
            float x0=320*left+span*(1-size.x)*(size.x>1 ? 1 : .5f);
            veil.Draw(rewardText,x0,90-24*size.y,span*size.x,48*size.y,1,new Rect(left,0,split-left,1));
        }

        void Render()
        {
            var beat=shot.beat;
            if (beat==HomecomingBeat.Reward) { Reward(shot.dialogue); return; }
            float t=elapsed+held;
            float now=(float)director.time+offset;
            bool arrival=beat==HomecomingBeat.Arrive, pat=beat==HomecomingBeat.Pat;
            bool ending=beat==HomecomingBeat.End, thanks=beat==HomecomingBeat.Thanks;
            bool momSpeaking=beat==HomecomingBeat.Surprise || beat==HomecomingBeat.Praise || pat;
            float delay=beat==HomecomingBeat.Score?.27f:pat?.38f:.10f;
            if (string.IsNullOrEmpty(shot.dialogue)) panel.Hide();
            else panel.Show(momSpeaking?"엄마":"태준",shot.dialogue,thanks?Beat.Explain:Beat.Paper,
                elapsed,duration,delay,beat!=HomecomingBeat.Hello,!thanks,full,held);
            bool talk=!full && !panel.LineComplete && t>=delay && Repeat(t-delay,.225f)<.145f;

            View(beat,t);
            heart.Hide(); spark.Hide(); glint.Hide(); paper.Hide();
            float incoming=Clamp01((t-.10f)/1.13f);
            float approach=Ease(.01f,.44f,t);
            float sx=arrival ? Lerp(367,SonX,incoming) : pat ? Lerp(SonX,Near,approach) :
                     thanks || ending ? Near : SonX;
            float u=Foot*zoom;
            motherShade.Draw(null,X(MomX)-8.5f*u,Y(MomY)-u,20*u,3.1f*u);
            sonShade.Draw(null,X(sx)-10*u,Y(SonY)-u,16*u,3.1f*u);

            if(pat && t>=.44f)
            {
                mother.Hide(); son.Hide();
                int cel=PatPose(t-.49f);
                var face=new Rect(cel/20f,talk?0:.5f,1f/20,.5f);
                pair.Draw(null,X(MomX)-23*u,Y(MomY)-32*u,64*u,40*u,1,face);
            }
            else
            {
                pair.Hide();
                int mom=0, child=0;
                float hop=0;
                bool walking=false;
                switch(beat)
                {
                    case HomecomingBeat.Arrive:
                        walking=t<1.34f;
                        child=t<1.23f?8+FloorToInt(Max(0,t-.05f)*16)%8:30;
                        if(t>=1.34f)child=2;
                        break;
                    case HomecomingBeat.Hello:
                        child=t<.57f ? (talk?3:2) : (talk?1:0);
                        hop=2.1f*Arc(.06f,.32f,t);
                        break;
                    case HomecomingBeat.Score:
                        child=t<.17f?2:talk?1:0;
                        hop=4.2f*Arc(.11f,.40f,t);
                        if(t>.39f) mom=2;
                        break;
                    case HomecomingBeat.Surprise:
                        mom=t<.69f ? (talk?3:2) : (talk?5:4);
                        child=4;
                        break;
                    case HomecomingBeat.Praise:
                        mom=t<.12f?4:talk?5:t<1.38f?7:4;
                        child=t>.63f && t<1.15f?6:4;
                        break;
                    case HomecomingBeat.Pat:
                        mom=4;
                        walking=t<.4f;
                        if(walking)child=8+FloorToInt(t*18)%8;
                        break;
                    case HomecomingBeat.Thanks:
                        mom=4;
                        child=t<.41f ? (talk?7:6) : (talk?5:4);
                        hop=1.8f*Arc(.32f,.57f,t);
                        break;
                    case HomecomingBeat.End:
                        mom=t>.21f && t<.39f?6:4;
                        child=4;
                        break;
                }
                if(mom==4 && Repeat(now,3.2f)>3.09f)mom=6;
                mother.Draw(null,X(MomX)-12*u,Y(MomY)-31*u,32*u,32*u,1,Tile(mom,8));
                var uv=walking ? new Rect((child%8)/8f,1-(child/8+1)/6f,1f/8,1f/6) : Tile(child,8);
                son.Draw(walking?walkingSheet:null,X(sx)-16*u,Y(SonY-hop)-30*u,32*u,32*u,1,uv);
                if(beat==HomecomingBeat.Score || beat==HomecomingBeat.Surprise || beat==HomecomingBeat.Praise)
                {
                    float lift=beat==HomecomingBeat.Score ? Ease(.12f,.36f,t) :
                               beat==HomecomingBeat.Praise ? 1-Ease(.77f,1.11f,t) : 1;
                    if(lift>.005f)
                    {
                        float pop=beat==HomecomingBeat.Score ? Arc(.22f,.46f,t) : 0;
                        float w=u*(9+9*lift), h=u*(5+12.33f*lift+.85f*pop);
                        float right=X(sx)-5.1f*u;
                        float grip=Y(SonY-hop)-(4.8f+2.48f*lift)*u;
                        paper.Draw(null,right-w,grip-h*.715f,w,h);
                    }
                    if(beat==HomecomingBeat.Score)
                    {
                        Star(spark,183,112,15,(t-.32f)/.60f);
                        Star(glint,208,109,10,(t-.52f)/.57f);
                    }
                }
            }

            if(pat || thanks)
            {
                float age=pat?t-1.67f:1.7f+t;
                float growth=Ease(0,.17f,age)+.17f*Arc(.09f,.27f,age);
                float scale=growth*(thanks?1-Ease(.19f,.49f,t):1);
                if(scale>.001f)
                {
                    float hx=X(181), hy=Y(94-4*Ease(0,.45f,age)-.70f*Sin(now*3.8f));
                    float width=13*zoom*scale;
                    heart.Draw(null,hx-width*.5f,hy-width*.46f,width,width*12/13);
                }
            }

            float dark=arrival?1-Ease(0,.28f,t):ending?Ease(.30f,.98f,elapsed/duration):0;
            veil.Draw(null,0,0,320,180,dark);
        }
    }
}
