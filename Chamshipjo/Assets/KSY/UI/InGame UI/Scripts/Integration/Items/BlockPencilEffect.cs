using UnityEngine;

namespace KSY.InGame
{
    /// <summary>포스트잇: 서 있는 자리에 연필이 지나가지 못하는 곳을 만든다.</summary>
    public sealed class BlockPencilEffect : IItemEffect
    {
        readonly PencilControl pencil;

        public BlockPencilEffect(PencilControl pencil) => this.pencil = pencil;

        public string Apply(Transform user)
        {
            pencil.Block(user.position);
            return "여기는 못 지나가!";
        }
    }
}
