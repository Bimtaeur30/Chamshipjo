using UnityEngine;

namespace KSY.InGame
{
    /// <summary>무기나 아이템 하나를 화면에 보여 줄 때 필요한 정보.</summary>
    public readonly struct HudEntry
    {
        public readonly string Name;
        public readonly Sprite Icon;

        public HudEntry(string name, Sprite icon)
        {
            Name = name;
            Icon = icon;
        }
    }
}
