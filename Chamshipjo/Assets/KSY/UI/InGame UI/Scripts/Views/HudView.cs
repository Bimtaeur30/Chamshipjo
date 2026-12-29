using UnityEngine;

namespace KSY.InGame
{
    /// <summary>
    /// 값 하나를 지켜보다가 바뀔 때마다 다시 그리는 화면.
    /// 새 화면은 이것을 상속해 Show만 채우면 된다.
    /// </summary>
    public abstract class HudView<TSource> : MonoBehaviour where TSource : class, IHudSource
    {
        TSource source;

        public void Bind(TSource newSource)
        {
            Unbind();
            source = newSource;
            source.Changed += Refresh;
            Show(source, true);
        }

        /// <summary>instant면 움직임 없이 바로 그 모습으로 바꾼다.</summary>
        protected abstract void Show(TSource source, bool instant);

        void Refresh() => Show(source, false);

        void Unbind()
        {
            if (source != null) source.Changed -= Refresh;
            source = null;
        }

        protected virtual void OnDestroy() => Unbind();
    }
}
