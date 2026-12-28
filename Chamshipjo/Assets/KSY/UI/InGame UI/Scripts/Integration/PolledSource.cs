namespace KSY.InGame
{
    /// <summary>바뀌었다고 알려 주지 않는 값의 바탕. 매 프레임 Poll로 확인하고, 달라졌을 때만 알린다.</summary>
    public abstract class PolledSource : HudSource
    {
        public void Poll()
        {
            if (Read()) NotifyChanged();
        }

        /// <summary>값을 새로 읽는다. 달라졌으면 true.</summary>
        protected abstract bool Read();
    }
}
