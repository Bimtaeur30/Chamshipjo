using UnityEngine;

namespace KSY.InGame
{
    /// <summary>일회용 아이템 카드들. 칸 수만큼 카드를 만든다.</summary>
    public sealed class ItemBarView : HudView<IItemSlots>
    {
        [Tooltip("복제해서 쓰는 카드. 꺼 둔 채로 둔다.")]
        [SerializeField] ItemCardView cardTemplate;

        TemplateList<ItemCardView> cards;

        protected override void Show(IItemSlots items, bool instant)
        {
            cards ??= new TemplateList<ItemCardView>(cardTemplate, (card, index) => card.SetNumber(index + 1));
            cards.SetCount(items.Count);
            for (int i = 0; i < items.Count; i++)
            {
                if (items.TryGetItem(i, out HudEntry item)) cards[i].ShowItem(item);
                else cards[i].ShowEmpty();
                cards[i].SetSelected(i == items.SelectedIndex);
            }
        }
    }
}
