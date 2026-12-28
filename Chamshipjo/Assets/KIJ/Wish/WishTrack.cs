using UnityEngine;
using UnityEngine.Timeline;
namespace KIJ.Wish {
[TrackColor(.26f,.65f,.62f), TrackBindingType(typeof(WishStage)), TrackClipType(typeof(WishClip))]
public class WishTrack : TrackAsset {}
}
