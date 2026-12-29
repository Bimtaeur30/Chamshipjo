using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using KIJ.Classroom;
using KIJ.Wish;
using static UnityEngine.Mathf;

namespace KIJ.ZeroScore
{
    // An independent Timeline. All positions are in a 320 x 180 frame.
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(PlayableDirector))]
    public sealed class ZeroScoreStage : MonoBehaviour
    {
        public RectTransform screen;
        public ClassroomLayer room, motherShade, sonShade, mother, son, paper, veil;
        public ClassroomLayer classroom, pupil, quiz, closeup;
        public Texture2D walkingSheet, faceLook, faceTalk, faceBlink, grade;
        public WishDialoguePanel panel;
        public AudioSource sound;

        const float Tail=.22f;
        PlayableDirector director;
        ZeroScoreClip shot;
        float elapsed, duration, held;
        bool full, advance, sounded, finished;

        static float Ease(float a,float b,float t) => SmoothStep(0,1,InverseLerp(a,b,t));
        static float Arc(float a,float b,float t) => Sin(PI*InverseLerp(a,b,t));
        static Rect Tile(int i,int count) => new Rect(i/(float)count,0,1f/count,1);

        void OnEnable()
        {
            director=GetComponent<PlayableDirector>();
            if (!screen || !(director.playableAsset is TimelineAsset story)) return;
            if (Application.IsPlaying(gameObject)) { Replay(); return; }
            foreach (var track in story.GetOutputTracks())
                if (track is ZeroScoreTrack)
                    foreach (var c in track.GetClips())
                        if (c.asset is ZeroScoreClip first && c.start==0)
                        { Pose(first,.96f,(float)c.duration); return; }
        }

        void Replay()
        {
            sound.Stop();
            director.timeUpdateMode=DirectorUpdateMode.Manual;
            shot=null;
            finished=false;
            held=0;
            director.time=0;
            director.Play();
            director.Evaluate();
        }

        void Update()
        {
            if (!Application.IsPlaying(gameObject) || !director || !shot) return;
            var k=Keyboard.current;
            bool press=k?.spaceKey.wasPressedThisFrame==true || k?.enterKey.wasPressedThisFrame==true ||
                       k?.numpadEnterKey.wasPressedThisFrame==true || Mouse.current?.leftButton.wasPressedThisFrame==true;
            if (k?.rKey.wasPressedThisFrame==true || (finished && press)) { Replay(); return; }
            if (finished) return;

            float dt=Min(Time.unscaledDeltaTime,1f/15f);
            double next=director.time+dt;
            if (shot.beat!=ZeroScoreBeat.Caption && !string.IsNullOrEmpty(shot.dialogue))
            {
                float stop=Max(.1f,duration-Tail);
                if (press && !advance)
                {
                    if (!full && !panel.LineComplete) { full=true; Render(); return; }
                    full=advance=true;
                }
                if (!advance && elapsed+dt>=stop)
                {
                    // Continue the idle motion without advancing the dialogue.
                    held+=dt;

                    Render();
                    return;
                }
                // A quick double press can finish the text before a gesture has landed.
                float minimum=shot.beat switch {
                    ZeroScoreBeat.Apology => .86f,
                    ZeroScoreBeat.Out => .69f,
                    ZeroScoreBeat.Scold => .59f,
                    _ => .45f
                };
                if (advance && elapsed>=Min(stop,minimum) && elapsed<stop)
                {
                    next+=stop-elapsed;
                }
            }
            double end=director.duration-.001;
            director.time=System.Math.Min(end,next);
            director.Evaluate();
            finished=next>=end;
        }

        public void Pose(ZeroScoreClip clip,float time,float length)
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

        // The caption uses the same bitmap atlas as the speech panel.
        Texture2D caption;
        string cachedLine;
        void OnDisable()
        {
            if (!caption) return;
            if (Application.isPlaying) Destroy(caption);
            else DestroyImmediate(caption);
            caption=null;
        }

        void LastLine(string line)
        {
            room.Draw(veil.still,0,0,320,180);
            if (string.IsNullOrEmpty(line) || !panel.font) { veil.Hide(); return; }
            if (!caption || line!=cachedLine)
            {
                var font=new WishFont(panel.font);
                font.Prepare(line);
                int width=4;
                foreach (char c in line) width+=font[c].advance;
                int height=font.CapHeight+6;
                int x=2;
                var pixels=new Color32[width*height];
                foreach (char c in line)
                {
                    var g=font[c];
                    foreach (var dot in g.dots)
                    {
                        int u=x+dot.x,v=height-4-dot.y;
                        if ((uint)u<width && (uint)v<height) pixels[v*width+u]=new Color32(255,255,255,255);
                    }
                    x+=g.advance;
                }
                if(!caption) caption=new Texture2D(width,height,TextureFormat.RGBA32,false)
                {
                    name="결말 자막", filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp,
                    hideFlags=HideFlags.HideAndDontSave
                };
                else caption.Reinitialize(width,height);
                caption.SetPixels32(pixels);
                caption.Apply(false);
                cachedLine=line;
            }
            float size=Min(1.5f,298f/caption.width);
            float w=caption.width*size,h=caption.height*size;
            veil.Draw(caption,160-w*.5f,90-h*.5f,w,h,Ease(.07f,.49f,elapsed));
        }

        void Render()
        {
            var beat=shot.beat;
            float t=elapsed+held;
            bool home=beat>=ZeroScoreBeat.Home && beat<=ZeroScoreBeat.Leave;
            if(!home)
            {
                room.Hide(); motherShade.Hide(); sonShade.Hide();
                mother.Hide(); son.Hide(); paper.Hide();
            }
            if(beat>ZeroScoreBeat.Frustrated){classroom.Hide();pupil.Hide();quiz.Hide();}
            if(beat!=ZeroScoreBeat.Tear && beat!=ZeroScoreBeat.Grade)closeup.Hide();

            bool dialogue=beat==ZeroScoreBeat.Frustrated || (beat>=ZeroScoreBeat.Question && beat<=ZeroScoreBeat.Out);
            bool mom=beat==ZeroScoreBeat.Question || beat==ZeroScoreBeat.Scold || beat==ZeroScoreBeat.Out;
            float delay=beat==ZeroScoreBeat.Out?.25f:beat==ZeroScoreBeat.Apology?.27f:.12f;
            if (dialogue)
            {
                Beat portrait=beat==ZeroScoreBeat.Apology?Beat.Sorry:beat==ZeroScoreBeat.Explain?Beat.Explain:Beat.Scold;
                panel.Show(mom?"엄마":"태준",shot.dialogue,portrait,elapsed,duration,delay,
                    beat>ZeroScoreBeat.Question,beat>=ZeroScoreBeat.Question && beat<ZeroScoreBeat.Out,full,held);
            }
            else panel.Hide();
            bool talk=dialogue && !full && !panel.LineComplete && t>=delay && Repeat(t-delay,.225f)<.142f;
            if (beat==ZeroScoreBeat.Caption) { LastLine(shot.dialogue); return; }
            if (beat==ZeroScoreBeat.Slam) { veil.Draw(null,0,0,320,180); return; }

            if (home) LivingRoom(beat,t,talk);
            else if (beat<=ZeroScoreBeat.Frustrated) ClassroomView(beat,t,talk);
            else PaperShot(beat,t);
        }

        void ClassroomView(ZeroScoreBeat beat,float t,bool talk)
        {
            bool quiet=beat==ZeroScoreBeat.Desk;
            float approach=quiet?Ease(.02f,duration,t):1;
            float reach=quiet?0:Ease(duration-Tail,duration,elapsed);
            float z=1.42f+.74f*approach+.21f*reach;
            float left=160-233.5f*z,top=90-Lerp(103,119,approach)*z;
            classroom.Draw(null,left,top,368*z,212*z);
            quiz.Draw(null,left+211*z,top+124*z,49*z,14*z);
            bool blink=quiet?t>.635f&&t<.77f:Repeat(t+.32f,2.45f)<.10f;
            var face=quiet&&t<.65f?pupil.still:reach>.1f?faceLook:talk?faceTalk:blink?faceBlink:faceLook;
            int index=reach>.53f?2:reach>.10f||(!quiet&&t<.77f)?1:0;
            float dip=quiet?1.8f*Ease(.46f,1,t):1.8f-3*Arc(.08f,.43f,t)+2*reach;
            pupil.Draw(face,left+182.8f*z,top+(49.9f+dip)*z,104*z,104*z,1,face==faceLook?Tile(index,3):new Rect(0,0,1,1));
            veil.Draw(null,0,0,320,180,quiet?1-Ease(0,.24f,t):0);
        }

        // Each sheet contains hand-posed frames. The camera continues between cels.
        void PaperShot(ZeroScoreBeat beat,float t)
        {
            bool rip=beat==ZeroScoreBeat.Tear;
            int columns=rip?4:3,rows=rip?6:5;
            int cel=rip ? (t<.57f?Min(9,FloorToInt(t*20)):Min(23,9+FloorToInt((t-.57f)*25)))
                        : Clamp(FloorToInt((t-.19f)*24),0,14);
            var crop=new Rect((cel%columns)/(float)columns,1-(cel/columns+1)/(float)rows,1f/columns,1f/rows);
            float recoil=Arc(.89f,1.05f,t)-.46f*Arc(1.05f,1.19f,t);
            float z=rip?1.12f+.08f*Ease(0,.58f,t)-.15f*Ease(.61f,.98f,t)
                       :1.44f+.44f*Ease(0,.86f,t)+.055f*Arc(.65f,.85f,t);
            float cx=rip?160+2*recoil:184+6*Ease(.03f,.88f,t);
            float cy=rip?90+1.5f*recoil:77-5*Ease(0,1,t);
            closeup.Draw(rip?null:grade,160-cx*z,90-cy*z,320*z,180*z,1,crop);
            veil.Draw(null,0,0,320,180,rip?0:Ease(duration-.34f,duration,t));
        }

        const float Foot=2.2f, MomX=152, MomY=150, SonX=232;
        void LivingRoom(ZeroScoreBeat beat,float t,bool talk)
        {
            bool leave=beat==ZeroScoreBeat.Leave;
            bool outburst=beat==ZeroScoreBeat.Out;
            float caution=beat==ZeroScoreBeat.Home?Ease(.06f,duration,t):1;
            float close=beat<ZeroScoreBeat.Scold?0:beat==ZeroScoreBeat.Scold?Ease(0,.53f,t):1;
            float point=beat<ZeroScoreBeat.Out?0:outburst?Ease(.16f,.32f,t):1;
            float reverse=leave?Ease(.18f,1.34f,t):0;
            float hit=outburst?Arc(.27f,.40f,t)-.42f*Arc(.40f,.53f,t):0;
            float z=1.14f+.15f*caution+.13f*close+.09f*point+.045f*hit-.25f*reverse;
            float u=Foot*z;
            float x0=160-(189+5*point+60*reverse)*z+2*hit;
            float y0=125+6*reverse-1.5f*hit-MomY*z;
            float X(float x)=>x0+x*z;
            float Y(float y)=>y0+y*z;
            room.Draw(null,x0,y0,384*z,216*z);

            int m=0,k=0;
            float hop=0;
            switch(beat)
            {
                case ZeroScoreBeat.Home: k=t<.72f?0:3; break;
                case ZeroScoreBeat.Question:
                    m=talk?3:2; k=t<.31f?3:t<.49f?2:0; break;
                case ZeroScoreBeat.Explain:
                    m=2; k=t<.71f?(talk?1:0):talk?7:6; break;
                case ZeroScoreBeat.Scold:
                    m=talk?3:2; k=t<.12f?6:t<.45f?2:6;
                    hop=2.3f*Arc(.12f,.34f,t); break;
                case ZeroScoreBeat.Apology:
                    m=2; k=t<.14f?6:t<.27f?3:t<1.05f?(talk?5:4):t<1.19f?3:talk?7:6; break;
                case ZeroScoreBeat.Out:
                    m=t<.10f?2:t<.20f?4:t<.28f?5:talk||t<.56f?6:7;
                    k=t<.27f?6:t<.63f?2:6; hop=4*Arc(.27f,.55f,t); break;
                case ZeroScoreBeat.Leave: m=t<.65f?7:t<.76f?5:0; k=6; break;
            }
            float step=leave?Clamp01((t-.44f)/1.32f):0;
            float threshold=leave?Ease(1.68f,2.10f,t):0;
            float back=beat<ZeroScoreBeat.Out?0:outburst?Ease(.27f,.56f,t):1;
            float sx=SonX+7*back+114*step;
            float sy=MomY+3*Foot-5*step-14*threshold;
            float mx=X(MomX)+u*(1.25f*hit+.69f*point);
            motherShade.Draw(null,X(MomX)-8.5f*u,Y(MomY)-u,20*u,3.1f*u);
            sonShade.Draw(null,X(sx)-10*u,Y(sy)-u,16*u,3.1f*u);
            mother.Draw(null,mx-12*u,Y(MomY)-31*u,32*u,32*u,1,Tile(m,8));
            bool walking=leave&&t>=.34f;
            var uv=walking?ExitPose(t):Tile(k,8);
            son.Draw(walking?walkingSheet:null,X(sx)-16*u,Y(sy-hop)-30*u,32*u,32*u,1,uv);

            float lift=beat==ZeroScoreBeat.Home?Ease(.42f,.80f,t):
                       beat<ZeroScoreBeat.Scold?1:beat==ZeroScoreBeat.Scold?1-Ease(.05f,.30f,t):0;
            if(lift>.001f)
            {
                float w=u*14.4f*lift;
                float shake=beat==ZeroScoreBeat.Question?Arc(.17f,.34f,t)-.5f*Arc(.34f,.52f,t):0;
                paper.Draw(null,mx+7*u,Y(MomY)-(6+5.1f*lift+shake)*u-w*.56f,w,w*38/39);
            }
            else paper.Hide();
            float fade=leave?Ease(duration-.28f,duration,t):0;
            veil.Draw(null,0,0,320,180,fade);
        }

        static Rect ExitPose(float t)
        {
            if (t<.44f) return new Rect(0,5f/6,1f/8,1f/6);
            if (t<1.74f)
            {
                int stride=FloorToInt((t-.44f)*14)%8;
                return new Rect(stride/8f,.5f,1f/8,1f/6);
            }
            // Only columns 0–3 on this row face away. Plant both feet at the door.
            int rear=t<1.84f?1:t<1.94f?2:t<2.04f?3:0;
            return new Rect(rear/8f,2f/6,1f/8,1f/6);
        }
    }
}
