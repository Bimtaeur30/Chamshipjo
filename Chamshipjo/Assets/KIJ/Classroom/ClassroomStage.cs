using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using KIJ.Wish;
using static UnityEngine.Mathf;

namespace KIJ.Classroom
{
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(PlayableDirector))]
    public sealed class ClassroomStage : MonoBehaviour
    {
        [Header("Frame • 320 × 180")]
        public RectTransform screen;
        public ClassroomLayer room, door, contact, child, aisle, foreground, desk, notebook, backdrop;
        public ClassroomLayer fairyShadow, fairy, mark, flash;
        public ClassroomLayer[] dust, sparks;
        public WishBubble bubble;
        [Header("Taejun")]
        public Texture2D front, idle, settle, seated, look, blink, speaking;
        public Texture2D[] walk, up, down;
        public Texture2D across, standingBack, sittingBack;
        [Header("Fairy")]
        public Texture2D[] appear, left, reply;
        public Texture2D speck;
        [Header("Foley")]
        public AudioSource sound;
        public AudioClip slide, steps, chair, paper, zoom, wings, magic;

        static readonly int[] Cycle={0,1,2,3,2,1};
        // Desks at x = 39, 99 | 221, 281. The notebook is in the second row.
        const float EntryX=37, AisleX=157, SeatX=221, Floor=150;
        const float SitPose=.24f;
        const float AimX=233.5f, AimY=127.70f;
        const float Tail=.36f;
        PlayableDirector clock;
        ClassroomClip shot;
        float elapsed, length, holdTime, idleTime, clockSeconds, replyStart;
        float cx,cy,scale;
        bool full, released, atEnd;

        void OnEnable()
        {
            clock=GetComponent<PlayableDirector>();
            if (!screen || !clock.playableAsset || !across) return;
            if (Application.IsPlaying(gameObject)) Restart();
            else ShowFirstFrame();
        }

        void ShowFirstFrame()
        {
            if (!(clock.playableAsset is TimelineAsset timeline)) return;
            foreach (var track in timeline.GetOutputTracks())
                if (track is ClassroomTrack)
                    foreach (var item in track.GetClips())
                        if (item.start<.001 && item.asset is ClassroomClip first)
                        { Pose(first,.93f,(float)item.duration); return; }
        }

        void Restart()
        {
            if (sound) sound.Stop();
            clock.timeUpdateMode=DirectorUpdateMode.Manual;
            clock.time=0;
            atEnd=false;
            shot=null;
            idleTime=holdTime=clockSeconds=0;
            clock.Play();
            clock.Evaluate();
        }

        void Update()
        {
            if (!Application.IsPlaying(gameObject) || !shot || !clock) return;
            var keys=Keyboard.current;
            if (keys?.rKey.wasPressedThisFrame==true) { Restart(); return; }
            float dt=Time.unscaledDeltaTime;
            bool ok=keys?.spaceKey.wasPressedThisFrame==true || keys?.enterKey.wasPressedThisFrame==true ||
                    keys?.numpadEnterKey.wasPressedThisFrame==true || Mouse.current?.leftButton.wasPressedThisFrame==true;
            double time=clock.time;
            if (atEnd) { idleTime+=dt; Render(); return; }
            if (!released && !string.IsNullOrEmpty(shot.dialogue))
            {
                float limit=Max(.1f,length-Tail);
                if (ok && elapsed >= .07f)
                {
                    // A single press reveals the line OR advances. Never both.
                    float ready=(shot.dialogue.Length-1)/(float)Max(1,bubble.lettersPerSecond)+.08f;
                    if (!full && elapsed+holdTime<ready) { full=true; Render(); return; }
                    full=released=true;
                    idleTime-=Max(0,limit-elapsed);
                    time+=Max(0,limit-elapsed);
                }
                else if (elapsed+dt >= limit)
                {
                    holdTime+=dt; idleTime+=dt;
                    Render();
                    return;
                }
            }
            double end=clock.duration-.001;
            clock.time=System.Math.Min(time+dt,end);
            clock.Evaluate();
            if (clock.time>=end-.00001) atEnd=true;
        }

        public void Pose(ClassroomClip clip,float t,float duration)
        {
            if (!screen || !room || !bubble || !across) return;
            if (!clock) clock=GetComponent<PlayableDirector>();
            if (clip!=shot)
            {
                full=released=false;
                holdTime=0;
                if (clip.beat==ClassroomBeat.Reply)
                    replyStart=(float)clock.time+idleTime-t;
                if (Application.IsPlaying(gameObject)) Cue(clip.beat);
            }
            shot=clip;
            length=Max(.01f,duration);
            elapsed=Clamp(t,0,length);
            clockSeconds=(float)clock.time;
            Render();
        }

        void Cue(ClassroomBeat beat)
        {
            if (!sound) return;
            switch(beat)
            {
                case ClassroomBeat.Door: Play(slide,.28f);break;
                case ClassroomBeat.Walk: Play(steps,.5f);break;
                case ClassroomBeat.Sit: Play(chair,.46f);break;
                case ClassroomBeat.Notice: Play(paper,.4f);break;
                case ClassroomBeat.Zoom: Play(zoom,.38f);break;
                case ClassroomBeat.Reply: Play(magic,.4f); Play(wings,.42f);break;
            }
        }

        void Play(AudioClip clip,float volume) { if (clip) sound.PlayOneShot(clip,volume); }
        static float Ease(float a,float b,float value) => SmoothStep(0,1,InverseLerp(a,b,value));
        float X(float x) => 160+(x-cx)*scale;
        float Y(float y) => 90+(y-cy)*scale;
        void Put(ClassroomLayer obj,float x,float y,float w,float h,float alpha=1,Texture2D image=null)
            => obj.Draw(image,X(x),Y(y),w*scale,h*scale,alpha);
        void Center(ClassroomLayer obj,float x,float y,float w,float h,float alpha=1,Texture2D image=null)
            => Put(obj,x-w*.5f,y-h*.5f,w,h,alpha,image);

        void Render()
        {
            int beat=(int)shot.beat;
            float p=Clamp01(elapsed/length), now=clockSeconds+idleTime;
            float s=beat==0?0:beat==1?Ease(.18f,1,p):1;
            float lean=beat<3?0:beat==3?Ease(0,.87f,p):1;
            float rush=beat<5?0:beat==5?p:1;
            // Move the point of interest in screen space. Zoom in log space, so
            // that the tiny desk target stays inside the frame at every focal length.
            bool reverse=beat>=3;
            float initialScale=reverse?1.86f+.22f*lean:1+.78f*s;
            float lockOn=Ease(.015f,.68f,rush);
            float curve=Ease(.07f,.88f,rush);
            float punch=Sin(PI*InverseLerp(.68f,1,rush));
            scale=initialScale*Pow(21f/initialScale,curve)*(1+.036f*punch);
            float targetX=reverse?AimX:160+(SeatX-165)*s;
            float targetY=reverse?101.6f:90+38*s;
            cx=AimX-(AimX-targetX)*(1-lockOn)*initialScale/scale;
            cy=AimY-(AimY-targetY)*(1-lockOn)*initialScale/scale;
            float macro=Ease(5.1f,8.5f,scale);
            Put(room,0,0,368,212,1,reverse?across:null);
            if (!reverse)
            {
                float slideT=beat==0?Ease(.02f,.42f,p):1;
                float stop=beat==0?Sin(PI*InverseLerp(.35f,.57f,p)):0;
                Put(door,15-44*slideT-1.25f*stop,10,66,95);
                // Chair slides back as he turns in, then settles against his back.
                float chairY=beat==1?2*Ease(.895f,.988f,p):beat==2?
                    2-1.5f*Ease(.11f,.4f,p)+.5f*Ease(.4f,.61f,p):0;
                DrawChair(chairY,beat==2 && p>=SitPose);
                Put(foreground,0,0,368,212);
                desk.Hide(); notebook.Hide();
                fairyShadow.Hide(); fairy.Hide();
                foreach (var i in sparks) i.Hide();
            }
            else
            {
                door.Hide(); aisle.Hide(); foreground.Hide();
                Put(backdrop,193.5f,102,80,24,macro);
                Put(desk,209,125,52,14,macro);
                // Use the coarse grid painted into the classroom until the camera
                // is close enough to distinguish individual lines on the page.
                // Leave a small gap between the pencil point and the hand at full zoom.
                Put(notebook,210-.56f*macro,125,52,14,Ease(2.15f,4.55f,scale));
                DrawFairy(beat,p,now,rush);
            }
            DrawChild(beat,p,now);
            Dust(now,macro);
            float hit=Sin(PI*InverseLerp(.46f,.61f,rush));
            flash.Draw(null,0,0,320,180,.055f*hit*hit);
            if (beat==4 || beat==6)
            {
                bool end=elapsed>length-Tail && (!Application.IsPlaying(gameObject) || released);
                float outT=end?Ease(length-Tail,length-.09f,elapsed):0;
                if (outT>.995f || string.IsNullOrEmpty(shot.dialogue)) {bubble.Hide();return;}
                float tick=full?length:elapsed+holdTime;
                // Anchor to the hover midpoint so the fairy can move independently of the text.
                Vector2 head=new Vector2(X(AimX),Y(beat==4?80.5f:AimY-1.47f));
                if(beat==6)head.y-=7; // Keep the tail clear of the windowsill.
                head.y-=4*outT;
                bubble.canvasRenderer.SetAlpha(1-outT);
                bubble.SayClassroom(shot.dialogue,head*1.2f,tick,length,screen);
            }
            else bubble.Hide();
        }

        void DrawChair(float offset,bool seatedPose)
        {
            // Aisle holds three aligned tiles. The seat goes behind the actor
            // and the empty or occupied backrest goes in front of him.
            const float tile=1f/3;
            float x=X(SeatX-20), y=Y(Floor-14+offset);
            backdrop.Draw(aisle.still,x,y,40*scale,26*scale,1,new Rect(0,0,tile,1));
            aisle.Draw(aisle.still,x,y,40*scale,26*scale,1,new Rect(seatedPose?2*tile:tile,0,tile,1));
        }

        void DrawChild(int beat,float p,float now)
        {
            if (beat<3)
            {
                float x=SeatX,y=Floor,f=1.65f;
                Texture2D cel=standingBack;
                float step=0;
                if (beat==0)
                {
                    float u=Ease(.32f,.92f,p);
                    x=EntryX;y=54+17*u;f=1.41f+.09f*u;
                    cel=p<.34f?front:p<.90f?down[FloorToInt(u*4.95f)%4]:idle;
                }
                else if (beat==1)
                {
                    float u=p<.06f?p*p/.1128f:p>.94f?1-(1-p)*(1-p)/.1128f:(p-.03f)/.94f;
                    // Let the ends of successive strides overlap around the corners.
                    float a=InverseLerp(0,.451f,u);
                    float b=InverseLerp(.415f,.729f,u);
                    float c=InverseLerp(.699f,.948f,u);
                    float d=Ease(.933f,1,u);
                    x=EntryX+(AisleX-EntryX)*a+(SeatX-AisleX)*c;
                    y=71+4*a+80*b-5*d;
                    f=1.50f+.15f*b;
                    int index=FloorToInt(u*34);
                    cel=u<.435f?walk[index%8]:u<.714f?down[index%4]:
                        u<.944f?walk[index%8]:u<.986f?up[index%4]:standingBack;
                }
                else
                {
                    cel=p<SitPose?standingBack:sittingBack;
                    step=-1.25f*Ease(.02f,.20f,p)+2.75f*Ease(.20f,.39f,p)
                        -3.25f*Ease(.39f,.58f,p)+.5f*Ease(.58f,.76f,p);
                }
                float contactAlpha=beat==2?0:beat==1?.45f*(1-Ease(.84f,.96f,p)):.45f;
                Center(contact,x,y,14*f,2.25f*f,contactAlpha);
                Put(child,x-19.5f*f,y-35*f+step,40*f,40*f,1,cel);
            }
            else
            {
                contact.Hide();
                Texture2D cel;
                if (beat==3) cel=p<.33f?seated:p<.45f?blink:look;
                else
                {
                    bool talking=beat==4 && !full && elapsed+holdTime<.77f;
                    cel=talking && Sin(38*elapsed)>-.1f?speaking:look;
                    if (!talking && Repeat(now+.75f,3.21f)<.11f) cel=blink;
                }
                float dip=beat==3?1.23f*Sin(PI*InverseLerp(.28f,.7f,p)):0;
                const float f=2.60f;
                // Match cut when the close-up replaces the room, keeping the hands opaque.
                if (scale<8.5f) Put(child,AimX-19.5f*f,122.7f-28*f+dip,40*f,40*f,1,cel);
                else child.Hide();
            }
            if (beat==3 && p>.45f && p<.94f)
            {
                float t=InverseLerp(.45f,.94f,p);
                Center(mark,259,100-5*Ease(0,.46f,t),12,13,Ease(0,.14f,t)*(1-Ease(.66f,1,t)));
            }
            else mark.Hide();
        }

        void DrawFairy(int beat,float p,float now,float rush)
        {
            // Use continuous time through both the input hold and early dismissal.
            float age=beat==6 ? Max(0,now-replyStart) : 0;
            float dip=Ease(.33f,.57f,age)-Ease(.57f,.78f,age);
            float rise=Ease(.62f,.89f,age)-Ease(.89f,1.35f,age);
            float y=AimY+.81f+1.03f*(1-Ease(.06f,.76f,rush));
            y+=.32f*(beat==3?1-Ease(.19f,.66f,p):0);
            y+=.16f*dip-.10f*rise-.074f*Sin(now*2*PI/1.76f);
            float ground=InverseLerp(AimY+.55f,AimY+2.05f,y);
            Center(fairyShadow,AimX,130.72f,2.62f+.72f*ground,.44f+.12f*ground,.30f+.15f*ground);
            foreach (var star in sparks) star.Hide();
            if(beat<5 || rush<.28f)
            {
                Center(fairy,AimX,y+.14f-.15f*Sin(10*now),3.42f,3.9f,1,speck);
                return;
            }

            // At full zoom, a source pixel spans exactly four stage pixels.
            float cell=scale*(4f/21f), x=X(AimX), centerY=Y(y);
            int n=Cycle[FloorToInt(Repeat(now/.52f,1)*Cycle.Length)%Cycle.Length];
            bool turned=age>=.28f && age<1.95f;
            Texture2D pose=turned?left[n]:appear[n];
            Rect uv=new Rect(0,0,1,1);
            // The three 32x32 hand poses share the same wing phase.
            float gesture=Min(age-.52f,1.81f-age);
            if(gesture>=0)
            {
                pose=reply[n];
                int hand=gesture<.09f?0:gesture<.17f?1:2;
                uv=new Rect(hand/3f,0,1f/3,1);
            }
            fairy.Draw(pose,x-16*cell,centerY-16*cell,32*cell,32*cell,1,uv);

            // One four-point glint just above the palm. It only fires once.
            float light=age-.81f;
            if(light>=0 && light<.72f && sparks.Length>0)
            {
                int frame=Min(7,FloorToInt(light/.09f));
                float size=17*cell*.5f;
                float sx=x-11.25f*cell, sy=centerY+(.25f-Ease(0,.72f,light)*1.65f)*cell;
                sparks[0].Draw(null,sx-size*.5f,sy-size*.5f,size,size,1,new Rect(frame/8f,0,1f/8,1));
            }
        }

        void Dust(float now,float macro)
        {
            for(int i=0;i<dust.Length;i++)
            {
                float t=Repeat(now*.136f+i*.616f,1);
                float y=64+Repeat(i*43.5f,105)-15*t;
                float x=267+Repeat(i*137.5f,85)-(y-60)*1.42f+2*Sin(t*PI*2+i);
                if ((int)shot.beat >= (int)ClassroomBeat.Notice) x=153+Repeat(i*17.5f,48)+2*Sin(t*PI*2+i);
                if (X(x)>93 && X(x)<227 && Y(y)>37 && (int)shot.beat >= (int)ClassroomBeat.Notice) { dust[i].Hide(); continue; }
                float size=i%4==0?1.6f:1f;
                Center(dust[i],x,y,size,size,.38f*Sin(t*PI)*(1-macro));
            }
        }
    }
}


