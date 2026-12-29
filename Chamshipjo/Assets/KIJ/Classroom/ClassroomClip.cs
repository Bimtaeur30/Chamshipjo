using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace KIJ.Classroom
{
    public enum ClassroomBeat { Door, Walk, Sit, Notice, Question, Zoom, Reply }

    public sealed class ClassroomClip : PlayableAsset, ITimelineClipAsset
    {
        public ClassroomBeat beat;
        [TextArea] public string dialogue;
        public ClipCaps clipCaps => ClipCaps.None;

        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
        {
            var p=ScriptPlayable<Shot>.Create(graph);
            p.GetBehaviour().clip=this;
            return p;
        }

        public sealed class Shot : PlayableBehaviour
        {
            public ClassroomClip clip;
            public override void ProcessFrame(Playable p,FrameData info,object binding)
            {
                if (binding is ClassroomStage stage && info.effectiveWeight > 0)
                    stage.Pose(clip,(float)p.GetTime(),(float)p.GetDuration());
            }
        }
    }
}
