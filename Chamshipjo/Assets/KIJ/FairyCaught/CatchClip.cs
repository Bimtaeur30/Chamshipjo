using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace KIJ.Defeat
{
    public enum CatchBeat { Falter, Reach, Catch, Peek, Taunt, Curtain }

    public sealed class CatchClip : PlayableAsset, ITimelineClipAsset
    {
        public CatchBeat beat;
        [TextArea] public string dialogue;
        public AudioClip cue;
        [Range(0,1)] public float gain;
        [Min(0)] public float delay;
        public ClipCaps clipCaps => ClipCaps.None;

        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
        {
            var result=ScriptPlayable<Shot>.Create(graph);
            result.GetBehaviour().clip=this;
            return result;
        }

        public sealed class Shot : PlayableBehaviour
        {
            public CatchClip clip;
            public override void ProcessFrame(Playable playable, FrameData info, object binding)
            {
                if (binding is CatchStage stage && info.effectiveWeight>0)
                    stage.Pose(clip,(float)playable.GetTime(),(float)playable.GetDuration());
            }
        }
    }
}
