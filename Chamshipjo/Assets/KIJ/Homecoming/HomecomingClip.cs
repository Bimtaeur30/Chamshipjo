using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace KIJ.Homecoming
{
    public enum HomecomingBeat { Arrive, Hello, Score, Surprise, Praise, Pat, Thanks, End, Reward }

    public sealed class HomecomingClip : PlayableAsset, ITimelineClipAsset
    {
        public HomecomingBeat beat;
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
            public HomecomingClip clip;
            public override void ProcessFrame(Playable p,FrameData info,object binding)
            {
                if (binding is HomecomingStage stage && info.effectiveWeight>0)
                    stage.Pose(clip,(float)p.GetTime(),(float)p.GetDuration());
            }
        }
    }
}
