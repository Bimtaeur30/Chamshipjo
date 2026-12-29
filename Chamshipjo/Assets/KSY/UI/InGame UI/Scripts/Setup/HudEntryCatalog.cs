using System;
using UnityEngine;

namespace KSY.InGame
{
    /// <summary>
    /// 무기나 아이템의 이름과 그림을 모아 둔 표.
    /// 새 무기나 아이템이 생기면 코드를 고치지 않고 여기에 한 줄을 추가한다.
    /// </summary>
    [CreateAssetMenu(menuName = "KSY/HUD Entry Catalog")]
    public sealed class HudEntryCatalog : ScriptableObject
    {
        [Serializable]
        struct Row
        {
            [Tooltip("찾을 때 쓰는 이름. 무기는 프리팹 이름과 같아야 한다.")]
            public string id;
            [Tooltip("화면에 보이는 이름.")]
            public string displayName;
            public Sprite icon;
        }

        [SerializeField] Row[] rows = Array.Empty<Row>();

        public int Count => rows.Length;

        /// <summary>표에 없는 번호면 빈 정보를 돌려준다.</summary>
        public HudEntry GetAt(int index) =>
            index >= 0 && index < rows.Length ? ToEntry(rows[index]) : new HudEntry(string.Empty, null);

        /// <summary>표에 없으면 그림 없이 id를 이름으로 보여 준다.</summary>
        public HudEntry Find(string id)
        {
            foreach (Row row in rows)
                if (row.id == id) return ToEntry(row);
            return new HudEntry(id, null);
        }

        static HudEntry ToEntry(Row row) => row.id == "GiantHand"
            ? new HudEntry(row.displayName, row.icon, KTJ.GiantHandWeapon.PalmTint, KTJ.GiantHandWeapon.VisualScale)
            : new HudEntry(row.displayName, row.icon);
    }
}
