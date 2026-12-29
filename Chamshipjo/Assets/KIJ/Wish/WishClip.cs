using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
namespace KIJ.Wish {
public enum Beat { Paper, Explain, Scold, Sorry, Leave, Enter, Call, Pray, Magic, Reply, Promise, End, Compare }
public class WishClip : PlayableAsset {
    // Poses are serialized by number. New living-room cues can follow the ending.
    internal static bool InBedroom(Beat beat) => beat == Beat.Enter || beat == Beat.Call || beat == Beat.Pray || beat == Beat.End;
    internal static bool InSky(Beat beat) => beat == Beat.Magic || beat == Beat.Reply || beat == Beat.Promise;
    public Beat pose;
    public string speaker;
    [TextArea] public string line;
    public WishShot shot;
    public override Playable CreatePlayable(PlayableGraph graph,GameObject owner){
        var p=ScriptPlayable<Action>.Create(graph);
        var action = p.GetBehaviour();
        action.clip = this;
        // Resolve neighbours once when Timeline builds the graph. A gap or
        // a change of rooms breaks the camera move.
        if (graph.GetResolver() is PlayableDirector director && director.playableAsset is TimelineAsset timeline)
        {
            foreach (var track in timeline.GetOutputTracks())
            {
                if (!(track is WishTrack)) continue;
                TimelineClip previous = null;
                foreach (var next in track.GetClips())
                {
                    if (previous != null && System.Math.Abs(next.start - previous.end) < .0001 &&
                        previous.asset is WishClip a && next.asset is WishClip b &&
                        InBedroom(a.pose) == InBedroom(b.pose) && InSky(a.pose) == InSky(b.pose))
                    {
                        if (a == this) action.after = b;
                        if (b == this) action.before = a;
                    }
                    previous = next;
                }
            }
        }
        return p;
    }
    public class Action : PlayableBehaviour {
        public WishClip clip, before, after;
        public override void ProcessFrame(Playable p,FrameData info,object binding){
            if(binding is WishStage stage && info.effectiveWeight>0)
                stage.Show(clip.pose,clip.speaker,clip.line,(float)p.GetTime(),(float)p.GetDuration(),clip.shot,before,after);
        }
    }
}
}
