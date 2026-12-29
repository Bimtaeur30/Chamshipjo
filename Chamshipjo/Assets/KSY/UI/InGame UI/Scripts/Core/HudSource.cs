using System;

namespace KSY.InGame
{
    /// <summary>화면이 지켜보는 값의 바탕. 값을 바꾼 뒤 NotifyChanged만 부르면 된다.</summary>
    public abstract class HudSource : IHudSource
    {
        public event Action Changed;

        protected void NotifyChanged() => Changed?.Invoke();
    }
}
