using UnityEngine;

namespace KSY.InGame
{
    /// <summary>웹슈터: 연필을 그 자리에 멈춘다.</summary>
    public sealed class FreezePencilEffect : IItemEffect
    {
        readonly PencilControl pencil;

        public FreezePencilEffect(PencilControl pencil) => this.pencil = pencil;

        public string Apply(Transform user)
        {
            pencil.Freeze();
            return "연필이 멈췄어!";
        }
    }
}
