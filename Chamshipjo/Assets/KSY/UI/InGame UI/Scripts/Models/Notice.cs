namespace KSY.InGame
{
    /// <summary>할 말을 담아 두는 곳. 같은 말을 다시 해도 알린다.</summary>
    public sealed class Notice : HudSource, INotice
    {
        public string Text { get; private set; } = string.Empty;

        public void Say(string text)
        {
            Text = text;
            NotifyChanged();
        }
    }
}
