using UnityEngine;
using UnityEngine.UI;

namespace KSY.InGame
{
    /// <summary>일회용 아이템 카드 한 장.</summary>
    public sealed class ItemCardView : MonoBehaviour
    {
        [SerializeField] EntryView entry;
        [SerializeField] Image card;
        [SerializeField] Text numberText;
        [SerializeField] GameObject selectedFrame;
        [Tooltip("아이템을 써서 비었을 때의 카드 색.")]
        [SerializeField] Color emptyColor = new Color(1f, 1f, 1f, 0.35f);

        public void SetNumber(int number) => numberText.text = number.ToString();

        public void SetSelected(bool selected) => selectedFrame.SetActive(selected);

        public void ShowItem(HudEntry item)
        {
            card.color = Color.white;
            entry.Show(item);
        }

        public void ShowEmpty()
        {
            card.color = emptyColor;
            entry.Clear();
        }
    }
}
