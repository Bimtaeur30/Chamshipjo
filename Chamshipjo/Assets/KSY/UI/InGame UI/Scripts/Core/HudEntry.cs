using UnityEngine;

namespace KSY.InGame
{
    /// <summary>무기나 아이템 하나를 화면에 보여 줄 때 필요한 정보.</summary>
    public readonly struct HudEntry
    {
        public readonly string Name;
        public readonly Sprite Icon;
        public readonly Color Tint;
        public readonly float IconScale;
        public readonly float Wear;

        public HudEntry(string name, Sprite icon, Color? tint = null, float iconScale = 1f, float wear = 0)
        {
            Name = name;
            Icon = icon;
            Tint = tint ?? Color.white;
            IconScale = iconScale;
            Wear = wear;
        }
    }
}
