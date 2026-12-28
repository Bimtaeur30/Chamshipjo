using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;
namespace KIJ.Wish {
[ExecuteAlways]
public partial class WishStage : MonoBehaviour {
    public RawImage screen;
    public Text who, words;
    public Texture2D home;
    public TextAsset fairy;
    Texture2D frame;
    Color32[] bg, pixels;
    byte[] fly;
    // Two samples per stage pixel, three per character pixel.
    const int W=384,H=216,ActorPixel=3;
    void OnEnable(){
        if(!screen || !home) return;
#if UNITY_EDITOR
        // Show the opening line in Game view without starting playback.
        if(!Application.isPlaying && WishFont.Instance == null){
            // Text assets may still be importing on the first domain reload.
            UnityEditor.EditorApplication.delayCall += RetryPreview;
            return;
        }
        if(!Application.isPlaying && TryGetComponent(out UnityEngine.Playables.PlayableDirector director)
            && director.playableAsset is UnityEngine.Timeline.TimelineAsset timeline){
            foreach(var track in timeline.GetOutputTracks()){
                if(!(track is WishTrack)) continue;
                foreach(var clip in track.GetClips()){
                    if(clip.start > 0 || !(clip.asset is WishClip intro)) continue;
                    Show(intro.pose, intro.speaker, intro.line, (float)clip.duration*.68f, (float)clip.duration);
                    return;
                }
            }
        }
#endif
        Show(Beat.Paper,"","",0,3);
    }
#if UNITY_EDITOR
    void RetryPreview(){
        if(this && isActiveAndEnabled && !Application.isPlaying && WishFont.Instance != null) OnEnable();
    }
#endif
    void OnDisable(){
        if(frame) { if(Application.isPlaying) Destroy(frame); else DestroyImmediate(frame); }
    }
    void Init(){
        frame=new Texture2D(W,H,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,hideFlags=HideFlags.HideAndDontSave};
        screen.texture=frame;
        fly=null;
        pixels=new Color32[W*H];
        bg=new Color32[W*H*2];
        for(int y=0;y<H*2;y++) for(int x=0;x<W;x++){
            // Home.png uses Dai420 Living Room tiles (https://dai420.itch.io/living-room).
            bg[y*W+x]=home.GetPixel(x/2,home.height-1-y/2);
        }
        if(who) who.text = "";
        if(words) words.text = "";
    }
    void Box(int x,int y,int w,int h,int col)=>Fill(x*2,y*2,w*2,h*2,col);
    void Fill(int x,int y,int w,int h,int col){
        var c=new Color32((byte)(col>>16),(byte)(col>>8),(byte)col,255);
        for(int j=Max(0,y);j<Min(H,y+h);j++)
            for(int i=Max(0,x);i<Min(W,x+w);i++) pixels[(H-1-j)*W+i]=c;
    }
    void Person(int x, int pose, bool right, int lift){
        string sprite=FamilyPixels.Frames[pose];
        for(int row=0;row<32;row++){
            for(int col=0;col<32;col++){
                char key=sprite[row*32+col];
                if(key=='.')continue;
                int dx=right?col-16:15-col;
                int y=77*2+(row-30-(row<26?lift:0))*ActorPixel;
                int height=ActorPixel*(row==25?1+lift:1);
                Fill(x*2+dx*ActorPixel,y,ActorPixel,height,FamilyPixels.Color(key));
            }
        }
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
    public void Show(Beat pose,string speaker,string line,float t,float duration){
        if(!frame) Init();
        float u=Clamp01(t/duration), fade=0;
        bool room=pose>=Beat.Enter;
        int offset=room?W*H:0;
        for(int y=0;y<H;y++) System.Array.Copy(bg,offset+y*W,pixels,(H-1-y)*W,W);
        bool walking=pose==Beat.Leave||pose==Beat.Enter, praying=pose==Beat.Pray||pose==Beat.Call||pose==Beat.End;
        int x=room?76:114;
        if(walking) x=RoundToInt(pose==Beat.Leave?Lerp(114,177,u):Lerp(-13,76,u));
        int step=FloorToInt(t*10)%4;
        bool talk=Sin(t*11)>0 && t<duration*.75f;
        const int momX = 66;
        if(!room){
            Box(momX-10,77,20,2,0x713d41);
            int mom=pose==Beat.Scold?1:pose==Beat.Paper||pose==Beat.Explain?0:2;
            Person(momX,mom,true,talk&&speaker=="엄마"?1:0);
        }
        Box(x-9,77,18,2,room?0x2b2143:0x713d41);
        int son=walking?6+step:praying?5:pose==Beat.Sorry||pose==Beat.Scold?4:3;
        int lift=walking?step%2:talk&&speaker=="나"?1:0;
        Person(x,son,room||walking,lift);
        if(pose==Beat.Leave)fade=InverseLerp(.78f,1,u);
        if(pose==Beat.Enter)fade=1-InverseLerp(0,.22f,u);
        if(pose==Beat.Magic || pose==Beat.Reply || pose==Beat.Promise){
            float clock=pose==Beat.Magic?t:3+t;
            Fairy(clock);
            if(pose==Beat.Magic)for(int k=0;k<12;k++)Star(120+RoundToInt(Cos(k*PI/6)*t*29),44+RoundToInt(Sin(k*PI/6)*t*29),RoundToInt(3*(1-u)));
        }
        if(pose==Beat.End)fade=InverseLerp(.3f,1,u);
        if(!string.IsNullOrWhiteSpace(line) && WishFont.Instance != null){
            bool mother = speaker=="엄마", spirit = speaker=="요정";
            int headX = mother ? momX*2-3 : spirit ? 240 : x*2;
            int headY = mother ? 85 : spirit ? 51 : 94;
            Bubble(line, headX, headY, mother || (room && !spirit) ? 1 : -1, t, duration, pose==Beat.Pray, room);
        }
        if(fade>0)for(int i=0;i<pixels.Length;i++)pixels[i]=Color32.Lerp(pixels[i],new Color32(15,12,30,255),fade);
        frame.SetPixels32(pixels);frame.Apply(false);
    }
}
}



