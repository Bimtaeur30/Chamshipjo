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
        if(isActiveAndEnabled && screen && (home || HasApartment) && currentDuration > 0)
            Show(currentPose,currentSpeaker,currentLine,currentTime,currentDuration,currentShot,previousCue,nextCue);
    }

    void OnEnable(){
        if(!screen || (!home && !HasApartment)) return;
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
        if (Application.IsPlaying(gameObject) && clockSource)
            clockSource.stopped += ResetPlayback;
    }
#if UNITY_EDITOR
    // An artist can move either character in Scene view while the director is paused.
    Matrix4x4 previousMom, previousSon;
    bool momEnabled, sonEnabled;
    void RefreshEditorTransforms(){
        if(!mother || !son) return;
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
        if (clockSource) clockSource.stopped -= ResetPlayback;
        ResetPlayback(clockSource);
        if(frame) { if(Application.isPlaying) Destroy(frame); else DestroyImmediate(frame); }
    }
    void Init(){
        frame=new Texture2D(W,H,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
        screen.texture=frame;
        ResetFairy();
        pixels=new Color32[W*H];
        // Fallback Home.png uses Dai420 Living Room tiles (https://dai420.itch.io/living-room).
        PrepareRooms();
        lens=screen.GetComponent<WishLens>();
        clockSource=GetComponent<UnityEngine.Playables.PlayableDirector>();
    }
    public void Show(Beat pose,string speaker,string line,float t,float duration, WishShot shot=default,
                     WishClip before=null,WishClip after=null){
        if (pose!=currentPose || line!=currentLine || t<currentTime-.001f)
            reading=default;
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
        if(lens) lens.Frame(shot,pose,t,duration,before,after,reading.FromView,reading.SeekTime);
        bool sky = WishClip.InSky(pose);
        if (sky) {
            if (mother) mother.Hide();
            if (son) son.Hide();
            fade = DrawFairyScene(pose,t,duration,clock+idleSeconds);
        } else {
            RoomLight(room,clock,wish);
            if(pose==Beat.Paper)fade=1-SmoothStep(0,1,InverseLerp(0,.24f,t));
            if(pose==Beat.Leave)fade=SmoothStep(0,1,InverseLerp(.78f,.995f,u));
            if(pose==Beat.Enter)fade=1-SmoothStep(0,1,InverseLerp(.035f,.24f,u));
            if(pose==Beat.End)fade=SmoothStep(0,1,InverseLerp(.22f,.96f,u));
            PoseFamily(pose,t,u,clock+idleSeconds,room,fade);
        }
        if(dialoguePanel && dialoguePanel.isActiveAndEnabled){
            // Leave a beat of darkness between the remark at the door and the bedroom.
            bool carryIn = before && !string.IsNullOrWhiteSpace(before.line);
            bool carryOut = after && !string.IsNullOrWhiteSpace(after.line);
            float cut = carryOut ? duration : pose==Beat.Leave ? duration*.90f : duration-.10f;
            if (reading.Released && pose==Beat.Leave) cut=Min(cut,reading.ExitTime+.16f);
            dialoguePanel.Show(speaker,line,pose,t,cut,shot.speechDelay,carryIn,carryOut,
                reading.Revealed,reading.HeldSeconds,sky ? fairyPortrait : null);
        }
        if(fade>0)for(int i=0;i<pixels.Length;i++)pixels[i]=Color32.Lerp(pixels[i],FadeColor,fade);
        frame.SetPixels32(pixels);frame.Apply(false);
    }
}
}
