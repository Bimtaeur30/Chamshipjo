using System;

namespace KSY.InGame
{
    /// <summary>효과를 함수 하나로 받는 아이템. 효과가 간단하면 클래스를 새로 만들지 않아도 된다.</summary>
    public sealed class ActionItem : IUsableItem
    {
        readonly Func<bool> use;

        public HudEntry Display { get; }

        public ActionItem(HudEntry display, Func<bool> use)
        {
            Display = display;
            this.use = use;
        }

        public bool TryUse() => use();
    }
}
