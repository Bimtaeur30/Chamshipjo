using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;
namespace KIJ.Wish {
[ExecuteAlways]
public partial class WishStage : MonoBehaviour {
    public RawImage screen;
    public WishActor mother, son;
    public WishDialoguePanel dialoguePanel;
    public Texture2D home;
    public TextAsset fairy;
    Texture2D frame;
    Color32[] bg, pixels;
    byte[] fly;
    [System.NonSerialized] WishShot currentShot;
    [System.NonSerialized] WishClip previousCue, nextCue;
    [System.NonSerialized] WishLens lens;
    [System.NonSerialized] UnityEngine.Playables.PlayableDirector clockSource;
    // Two samples per stage pixel, three per original 32px character pixel.
    internal const int W=384,H=216;
    const int ActorPixel=3;
    internal static readonly Color32 FadeColor = new Color32(15,12,30,255);
    [System.NonSerialized] Beat currentPose;
    [System.NonSerialized] string currentSpeaker, currentLine;
    [System.NonSerialized] float currentTime, currentDuration;
    internal bool Drives(WishPixelLayer layer) => layer == mother || layer == son || layer == dialoguePanel;
    internal void RefreshPose(){
        if(isActiveAndEnabled && screen && home && currentDuration > 0)
            Show(currentPose,currentSpeaker,currentLine,currentTime,currentDuration,currentShot,previousCue,nextCue);
    }

    void OnEnable(){
        if(!screen || !home) return;
#if UNITY_EDITOR
        // Show the opening line in Game view without starting playback.
        if(!Application.isPlaying && TryGetComponent(out UnityEngine.Playables.PlayableDirector director)
            && director.playableAsset is UnityEngine.Timeline.TimelineAsset timeline){
            foreach(var track in timeline.GetOutputTracks()){
                if(!(track is WishTrack)) continue;
                foreach(var clip in track.GetClips()){
                    if(clip.start > 0 || !(clip.asset is WishClip intro)) continue;
                    Show(intro.pose, intro.speaker, intro.line, (float)clip.duration*.68f, (float)clip.duration, intro.shot);
                    return;
                }
            }
        }
#endif
        Show(Beat.Paper,"","",0,3);
    }
#if UNITY_EDITOR
    // An artist can move either character in Scene view while the director is paused.
    Matrix4x4 previousMom, previousSon;
    bool momEnabled, sonEnabled;
    void Update(){
        if(Application.isPlaying || !mother || !son) return;
        var m=mother.rectTransform.localToWorldMatrix;
        var s=son.rectTransform.localToWorldMatrix;
        if(m==previousMom && s==previousSon && momEnabled==mother.isActiveAndEnabled && sonEnabled==son.isActiveAndEnabled) return;
        momEnabled=mother.isActiveAndEnabled;
        sonEnabled=son.isActiveAndEnabled;
        previousMom=m;
        previousSon=s;
        RefreshPose();
    }
#endif
    void OnDisable(){
        if(frame) { if(Application.isPlaying) Destroy(frame); else DestroyImmediate(frame); }
    }
    void Init(){
        frame=new Texture2D(W,H,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
        screen.texture=frame;
        fly=null;
        pixels=new Color32[W*H];
        // Home.png uses Dai420 Living Room tiles (https://dai420.itch.io/living-room).
        PrepareRooms();
        lens=screen.GetComponent<WishLens>();
        clockSource=GetComponent<UnityEngine.Playables.PlayableDirector>();
    }
    void Box(int x,int y,int w,int h,int col)=>Fill(x*2,y*2,w*2,h*2,col);
    void Fill(int x,int y,int w,int h,int col){
        var c=new Color32((byte)(col>>16),(byte)(col>>8),(byte)col,255);
        for(int j=Max(0,y);j<Min(H,y+h);j++)
            for(int i=Max(0,x);i<Min(W,x+w);i++) pixels[(H-1-j)*W+i]=c;
    }
    void Star(int x,int y,int r){
        Box(x-r,y,2*r+1,1,0xffdf66);Box(x,y-r,1,2*r+1,0xffef97);Box(x,y,1,1,0xffffff);
    }
    void Fairy(float t){
        if(!fairy)return;
        if(fly==null)fly=fairy.bytes;
        int f=0,ms=RoundToInt(t*100);
        while(f<63 && ms>=fly[f*4097]){ms-=fly[f*4097];f++;}
        if(t>2.2f) f=46+FloorToInt(t*10)%4;
        int cy=42+RoundToInt(2*Sin(t*4)+10*Exp(-4*t));
        for(int i=0;i<1024;i++){
            int j=f*4097+1+i*4;
            if(fly[j+3]>0)
                Fill(240+(i%32-16)*ActorPixel,cy*2+(15-i/32)*ActorPixel,
                    ActorPixel,ActorPixel,(fly[j]<<16)|(fly[j+1]<<8)|fly[j+2]);
        }
        for(int k=0;k<12;k++){
            float a=k*2.4f+t*.55f,r=20+5*Sin(k+t*2);
            if(Sin(k*4+t*5)>0)Star(120+RoundToInt(Cos(a)*r),cy+RoundToInt(Sin(a)*r),k%3);
        }
    }
    public void Show(Beat pose,string speaker,string line,float t,float duration, WishShot shot=default,
                     WishClip before=null,WishClip after=null){
        previousCue=before;
        nextCue=after;
        currentShot=shot;
        currentPose=pose;
        currentSpeaker=speaker;
        currentLine=line;
        currentTime=t;
        currentDuration=duration;
        if(!frame) Init();
        float u=Clamp01(t/duration), fade=0;
        bool room=WishClip.InBedroom(pose);
        float clock = clockSource && clockSource.time > 0 ? (float)clockSource.time : t;
        if(room) clock = Max(0,clock-16);
        float wish = pose==Beat.End ? 1 : pose==Beat.Pray ? SmoothStep(0,1,InverseLerp(.5f,3.1f,t)) : 0;
        if(!lens) lens=screen.GetComponent<WishLens>();
        if(lens) lens.Frame(shot,pose,t,duration,before,after);
        RoomLight(room,clock,wish);
        if(pose==Beat.Paper)fade=1-SmoothStep(0,1,InverseLerp(0,.24f,t));
        if(pose==Beat.Leave)fade=SmoothStep(0,1,InverseLerp(.78f,.995f,u));
        if(pose==Beat.Enter)fade=1-SmoothStep(0,1,InverseLerp(.035f,.24f,u));
        if(pose==Beat.Magic || pose==Beat.Reply || pose==Beat.Promise){
            Fairy(pose==Beat.Magic?t:3+t);
            if(pose==Beat.Magic)for(int k=0;k<12;k++)Star(120+RoundToInt(Cos(k*PI/6)*t*29),44+RoundToInt(Sin(k*PI/6)*t*29),RoundToInt(3*(1-u)));
        }
        if(pose==Beat.End)fade=SmoothStep(0,1,InverseLerp(.22f,.96f,u));
        PoseFamily(pose,t,u,clock,room,fade);
        if(dialoguePanel && dialoguePanel.isActiveAndEnabled){
            // Leave a beat of darkness between the remark at the door and the bedroom.
            bool carryIn = before && !string.IsNullOrWhiteSpace(before.line);
            bool carryOut = after && !string.IsNullOrWhiteSpace(after.line);
            float cut = carryOut ? duration : pose==Beat.Leave ? duration*.90f : duration-.10f;
            dialoguePanel.Show(speaker,line,pose,t,cut,shot.speechDelay,carryIn,carryOut);
        }
        if(fade>0)for(int i=0;i<pixels.Length;i++)pixels[i]=Color32.Lerp(pixels[i],FadeColor,fade);
        frame.SetPixels32(pixels);frame.Apply(false);
    }
}
}
