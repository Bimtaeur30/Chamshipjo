using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace KIJ.ZeroScore
{
    public enum ZeroScoreBeat { Desk, Frustrated, Tear, Grade, Home, Question, Explain, Scold, Apology, Out, Leave, Slam, Caption }

    public sealed class ZeroScoreClip : PlayableAsset, ITimelineClipAsset
    {
        public ZeroScoreBeat beat;
        [TextArea] public string dialogue;
        public AudioClip cue;
        [Range(0,1)] public float gain;
        [Min(0)] public float delay;
        public ClipCaps clipCaps => ClipCaps.None;

        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
        {
            var playable=ScriptPlayable<Shot>.Create(graph);
            playable.GetBehaviour().clip=this;
            return playable;
        }

        public sealed class Shot : PlayableBehaviour
        {
            public ZeroScoreClip clip;
            public override void ProcessFrame(Playable p,FrameData info,object binding)
            {
                if (binding is ZeroScoreStage stage && info.effectiveWeight>0)
                    stage.Pose(clip,(float)p.GetTime(),(float)p.GetDuration());
            }
        }
    }
}
