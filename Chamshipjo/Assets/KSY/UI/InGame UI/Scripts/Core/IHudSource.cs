using System;

namespace KSY.InGame
{
    /// <summary>화면이 지켜보는 값. 값이 바뀌면 Changed로 알린다.</summary>
    public interface IHudSource
    {
        event Action Changed;
    }
}
