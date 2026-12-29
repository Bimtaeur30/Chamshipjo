using UnityEngine;
using UnityEngine.UI;

namespace KSY.InGame
{
    /// <summary>무기나 아이템의 그림과 이름.</summary>
    public sealed class EntryView : MonoBehaviour
    {
        [SerializeField] Image icon;
        internal Image Icon => icon;
        [Tooltip("이름을 보여 주지 않으려면 비워 둔다.")]
        [SerializeField] Text nameText;

        public void Show(HudEntry entry)
        {
            icon.enabled = entry.Icon != null;
            icon.sprite = entry.Icon;
            icon.color = entry.Tint;
            icon.rectTransform.localScale = Vector3.one * entry.IconScale;
            if (nameText != null) nameText.text = entry.Name;
        }

        public void Clear() => Show(new HudEntry(string.Empty, null));
    }
}
