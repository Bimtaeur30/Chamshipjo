using UnityEngine;
using UnityEngine.Playables;
namespace KIJ.Wish {
public enum Beat { Paper, Explain, Scold, Sorry, Leave, Enter, Call, Pray, Magic, Reply, Promise, End }
public class WishClip : PlayableAsset {
    public Beat pose;
    public string speaker;
    [TextArea] public string line;
    public override Playable CreatePlayable(PlayableGraph graph,GameObject owner){
        var p=ScriptPlayable<Action>.Create(graph);
        p.GetBehaviour().clip=this;
        return p;
    }
    public class Action : PlayableBehaviour {
        public WishClip clip;
        public override void ProcessFrame(Playable p,FrameData info,object binding){
            if(binding is WishStage stage && info.effectiveWeight>0)
                stage.Show(clip.pose,clip.speaker,clip.line,(float)p.GetTime(),(float)p.GetDuration());
        }
    }
}
}
