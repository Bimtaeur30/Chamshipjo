using UnityEngine;

namespace KSY.InGame
{
    /// <summary>풀: 학생이 연필을 천천히 움직이게 한다.</summary>
    public sealed class SlowPencilEffect : IItemEffect
    {
        readonly PencilControl pencil;

        public SlowPencilEffect(PencilControl pencil) => this.pencil = pencil;

        public string Apply(Transform user)
        {
            pencil.Slow();
            return "연필이 느려졌어!";
        }
    }
}
