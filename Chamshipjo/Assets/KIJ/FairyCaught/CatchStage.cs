using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.InputSystem;
using KIJ.Classroom;
using KIJ.Wish;
using static UnityEngine.Mathf;

namespace KIJ.Defeat
{
    // Independent preview. No battle state, scene transitions or global time changes.
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(PlayableDirector))]
    public sealed class CatchStage : MonoBehaviour
    {
        [Header("320 × 180")]
        public RectTransform screen;
        public ClassroomLayer room, desk, book, child, contact, shadow, fairy, hand, burst, tell, spark, glint, veil;
        public Texture2D pencilHop;
        public Texture2D[] front, left;
        public WishDialoguePanel panel;
        public AudioSource sound;

        static readonly int[] WingCycle={0,1,2,3,2,1};
        const float Tail=.26f;
        PlayableDirector director;
        CatchClip current;
        float elapsed, duration, held;
        bool full, released, sounded, finished;

        static float E(float a,float b,float t) => SmoothStep(0,1,InverseLerp(a,b,t));
        static float Arc(float a,float b,float t) => Sin(PI*InverseLerp(a,b,t));
        static float Bounce(float a,float b,float t)
        {
            float u=InverseLerp(a,b,t);
            return 4*u*(1-u);
        }
        static Rect Tile(int i,int count) => new Rect((float)i/count,0,1f/count,1);

        void OnEnable()
        {
            director=GetComponent<PlayableDirector>();
            if (!screen || !(director.playableAsset is TimelineAsset story)) return;
            if (Application.IsPlaying(gameObject)) { Replay(); return; }
            foreach (var track in story.GetOutputTracks())
                if (track is CatchTrack)
                    foreach (var clip in track.GetClips())
                        if (clip.asset is CatchClip first && clip.start==0)
                        { Pose(first,.33f,(float)clip.duration); return; }
        }

        void Replay()
        {
            sound.Stop();
            director.timeUpdateMode=DirectorUpdateMode.Manual;
            current=null;
            finished=false;
            director.time=0;
            director.Play();
            director.Evaluate();
        }

        void Update()
        {
            if (!Application.IsPlaying(gameObject) || !director || !current) return;
            var keys=Keyboard.current;
            if (keys?.rKey.wasPressedThisFrame==true) { Replay(); return; }
            bool ok=keys?.spaceKey.wasPressedThisFrame==true || keys?.enterKey.wasPressedThisFrame==true ||
                    keys?.numpadEnterKey.wasPressedThisFrame==true || Mouse.current?.leftButton.wasPressedThisFrame==true;
            if (finished) { if (ok) Replay(); return; }

            // Loading the scene or returning to the game can take longer than a shot.
            float dt=Min(Time.unscaledDeltaTime,1f/15f);
            double next=director.time+dt;
            if (current.beat==CatchBeat.Taunt && !released && !string.IsNullOrWhiteSpace(current.dialogue))
            {
                float stop=Max(.1f,duration-Tail);
                if (ok && elapsed>.06f)
                {
                    if (!full && !panel.LineComplete) { full=true; Render(); return; }
                    full=released=true;
                    next+=Max(0,stop-elapsed);
                }
                else if (elapsed+dt>=stop)
                {
                    held+=dt;
                    Render();
                    return;
                }
            }
            double last=director.duration-.001;
            director.time=System.Math.Min(last,next);
            director.Evaluate();
            finished=next>=last;
        }

        public void Pose(CatchClip shot,float time,float length)
        {
            if (!screen || !panel || !room) return;
            if (current!=shot)
            {
                current=shot;
                full=released=sounded=false;
                held=0;
            }
            duration=Max(.01f,length);
            elapsed=Clamp(time,0,duration);
            if (Application.IsPlaying(gameObject) && !sounded && current.cue && elapsed>=current.delay)
            {
                sound.PlayOneShot(current.cue,current.gain);
                sounded=true;
            }
            Render();
        }

        void Render()
        {
            var beat=current.beat;
            float p=elapsed/duration;
            burst.Hide(); tell.Hide(); glint.Hide(); spark.Hide();
            if (beat==CatchBeat.Falter || beat==CatchBeat.Reach || beat==CatchBeat.Catch)
            {
                room.Hide(); panel.Hide();
                CloseUp(beat,p);
            }
            else
            {
                desk.Hide(); fairy.Hide(); shadow.Hide(); hand.Hide(); contact.Hide();
                Reaction(beat,p);
            }
            float dark=beat==CatchBeat.Falter ? 1-E(0,.11f,p) : beat==CatchBeat.Curtain ? E(.18f,.96f,p) : 0;
            veil.Draw(null,0,0,320,180,dark);
        }

        void Star(ClassroomLayer layer,float x,float y,float size,float phase)
        {
            if (phase<0 || phase>=1) return;
            layer.Draw(null,x-size*.5f,y-size*.5f,size,size,1,Tile(FloorToInt(phase*8),8));
        }

        void Desk(float zoom,float dx,float dy,float strikeTime)
        {
            // Push in around the centre of contact, keeping the page and pencil registered.
            float x=160-256*zoom+dx, y=90-54.2f*zoom+dy-6.5f*(1-E(1.62f,1.81f,zoom));
            desk.Draw(null,x,y,512*zoom,384*zoom);
            if (!pencilHop || strikeTime<=.060f || strikeTime>=.302f)
            {
                book.Hide(); child.Hide();
                return;
            }
            // These two layers sit just above the desk and below the palm. The
            // paper and cast shadow stay down while the pencil bounces twice.
            float lift=Bounce(.060f,.219f,strikeTime)+.24f*Bounce(.219f,.302f,strikeTime);
            float px=x+86*zoom, py=y+30*zoom;
            book.Draw(pencilHop,px,py,128*zoom,80*zoom,1,Tile(0,2));
            child.Draw(pencilHop,px-1.2f*zoom*lift,py-4.4f*zoom*lift,128*zoom,80*zoom,1,Tile(1,2));
        }

        void CloseUp(CatchBeat beat,float p)
        {
            bool tired=beat==CatchBeat.Falter, reach=beat==CatchBeat.Reach;
            float drop=tired ? p : 1;
            float lunge=tired ? 0 : reach ? p : 1;
            float hit=beat==CatchBeat.Catch ? p : 0;
            // Hold the contact pose for two frames at 30 fps, then rebound once.
            // Only local shot time is used, so Timeline scrubbing works both ways.
            bool landed=beat==CatchBeat.Catch;
            float strike=landed ? elapsed : 0;
            float release=E(.060f,.105f,strike);
            float recoil=landed ? 1-1.55f*release+.76f*E(.105f,.155f,strike)-.21f*E(.155f,.225f,strike) : 0;
            float dx=-2.6f*recoil, dy=4.4f*recoil;
            float z=1.62f+.19f*E(.02f,.94f,drop)+.09f*E(.14f,.63f,lunge);
            z+=landed ? .095f*(1-E(.06f,.205f,strike)) : -.034f*Arc(.55f,1,lunge);
            Desk(z,dx,dy,strike);

            // The fairy tires, catches itself, then skims the paper. The wing
            // cycle slows until the approaching shadow causes one last jump.
            float x=151+9*E(.04f,.74f,drop)-9*E(.66f,.96f,lunge);
            float y=57+12*E(.02f,.30f,drop)-7*Arc(.23f,.57f,drop)+29*E(.49f,.76f,drop)
                    -7*Arc(.76f,.95f,drop)+3*Arc(.30f,.55f,lunge)-16*E(.58f,.85f,lunge);
            float close=InverseLerp(54,98,y);
            float w=22+14*close;
            shadow.Draw(null,x-w*.5f-4,112,w,7+4*close,(.24f+.22f*close)*(1-E(.86f,1,lunge)));
            if (landed) fairy.Hide();
            else
            {
                float cycles=2.8f*drop-1.15f*drop*drop+.13f*E(0,.3f,lunge)+.92f*E(.55f,1,lunge);
                int n=WingCycle[FloorToInt(Repeat(cycles,1)*6)%6];
                var cel=drop<.37f || lunge>=.33f ? left[n] : front[n];
                float cell=2.14f+.15f*drop;
                fairy.Draw(cel,x-16*cell,y-16*cell,32*cell,32*cell);
                if (reach && p>.22f && p<.73f)
                {
                    float pop=(E(.22f,.32f,p)+.21f*Arc(.25f,.47f,p))*(1-E(.61f,.73f,p));
                    tell.Draw(null,x+12,y-34-6*pop,19*pop,16*pop);
                }
            }

            // The shadow lands first. Hold the spread palm until the cut to Taejun.
            float swept=.80f*E(.01f,.48f,lunge)+.20f*E(.68f,.97f,lunge);
            float palmX=160+dx, palmY=90+dy;
            const float h=2.26f;
            float sx=palmX+91*(1-swept)-3, sy=palmY-123*(1-swept)+5;
            contact.Draw(null,sx-48*h,sy-79*h,112*h,120*h,.42f*swept,Tile(0,3));
            // A hint of fingertips, a check, then a fast diagonal downstroke.
            float fall=.21f*E(.43f,.61f,lunge)-.028f*Arc(.61f,.76f,lunge)
                       +.79f*Pow(InverseLerp(.73f,1,lunge),1.85f);
            float hx=palmX+77*(1-fall),hy=palmY-199*(1-fall);
            int pose=landed ? 1 : 0;
            hand.Draw(null,hx-48*h,hy-79*h,112*h,120*h,1,Tile(pose,3));
            if (landed)
            {
                if (strike<.205f)
                {
                    int frame=strike<.06f ? 0 : strike<.10f ? 1 : strike<.15f ? 2 : 3;
                    burst.Draw(null,-2+dx,-9+dy,324,202,1,Tile(frame,4));
                }
                // Three little wing cels follow the two palm shadows in the atlas.
                if (hit>.35f && hit<.92f)
                {
                    float peek=E(.35f,.44f,hit)*(1-E(.78f,.92f,hit))-.24f*Arc(.54f,.69f,hit);
                    int flap=hit<.44f ? 1 : hit<.52f ? 0 : hit<.56f ? 1 : hit<.65f ? 2 :
                             hit<.73f ? 0 : hit<.80f ? 1 : 2;
                    float u=(224+12*flap)/336f;
                    fairy.Draw(contact.still,hx-(28+11*peek)*h,hy+(10+4*peek)*h,
                               12*h,9*h,1,new Rect(u,111f/120,12f/336,9f/120));
                }
                Star(spark,67,144,23,(hit-.38f)/.42f);
                Star(glint,61,125,14,(hit-.56f)/.31f);
            }
        }

        void Reaction(CatchBeat beat,float p)
        {
            bool check=beat==CatchBeat.Peek, talking=beat==CatchBeat.Taunt;
            float look=check ? p : 1;
            float t=talking ? elapsed+held : 0;
            // Keep the framing change as the line begins.
            float boast=check ? 0 : talking ? E(.04f,.29f,t) : 1;
            // Keep the desk, hands and glints in the same camera space. The panel stays full size.
            const float framing=.84f;
            float scale=(2.19f-.20f*E(0,.38f,look)+.13f*boast)*framing;
            float lip=105-2*boast;
            if (check) lip+=2.2f*Arc(.48f,.66f,p)-2.8f*Arc(.66f,.90f,p);
            if (talking) lip-=1.6f*Arc(.13f,.36f,t)+1.1f*Arc(.54f,.77f,t);
            float handY=lip+6*framing;
            // Pin the seated drawing at the knuckles.
            room.Draw(null,160-233.5f*scale,lip-122.7f*scale,368*scale,212*scale);
            book.Draw(null,160-23.8f*scale,lip+2.2f*scale,52*scale,14*scale);
            const float textDelay=.09f;
            float textEnd=duration-.02f;
            if (talking) panel.Show("태준",current.dialogue,Beat.Explain,elapsed,textEnd,textDelay,
                                    false,false,full,held);
            else panel.Hide();

            // These two dot-eye poses differ only at the mouth.
            const int closedMouth=3, openMouth=5;
            bool speaking=talking && !full && !panel.LineComplete && t>=textDelay && elapsed<textEnd;
            int cel=speaking && Repeat(t-textDelay,.23f)<.15f ? openMouth : closedMouth;
            float cell=2.0007f*scale;
            child.Draw(null,160-19.5f*cell,handY-28.8f*cell,40*cell,40*cell,1,Tile(cel,8));
            if (talking)
            {
                Star(spark,160+54*framing,lip-(52+7*E(.55f,1.04f,t))*framing,24*framing,(t-.54f)/.49f);
                Star(glint,160+65*framing,lip-45*framing,14*framing,(t-.70f)/.38f);
            }
        }
    }
}
