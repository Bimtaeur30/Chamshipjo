using System.Collections.Generic;
using UnityEngine;

namespace KSY.InGame
{
    /// <summary>일회용 아이템 카드들. 칸 수만큼 카드를 만든다.</summary>
    public sealed class ItemBarView : HudView<IItemSlots>
    {
        [Tooltip("복제해서 쓰는 카드. 꺼 둔 채로 둔다.")]
        [SerializeField] ItemCardView cardTemplate;

        readonly List<ItemCardView> cards = new();

        protected override void Show(IItemSlots items, bool instant)
        {
            while (cards.Count < items.Count) cards.Add(CreateCard());
            for (int i = 0; i < cards.Count; i++)
            {
                cards[i].gameObject.SetActive(i < items.Count);
                if (i >= items.Count) continue;
                if (items.TryGetItem(i, out HudEntry item)) cards[i].ShowItem(item);
                else cards[i].ShowEmpty();
                cards[i].SetSelected(i == items.SelectedIndex);
            }
        }

        ItemCardView CreateCard()
        {
            ItemCardView card = Instantiate(cardTemplate, cardTemplate.transform.parent);
            card.SetNumber(cards.Count + 1);
            return card;
        }
    }
}
