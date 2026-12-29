using KSY.InGame;
using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>오른쪽 인게임 화면에서 짚어 줄 부분을 찾는다. 화면은 시작한 뒤에 생기므로 쓸 때 찾는다.</summary>
    public sealed class TutorialPanels
    {
        InGameHud hud;

        InGameHud Hud => hud != null ? hud : hud = Object.FindAnyObjectByType<InGameHud>();

        public TutorialSpot Weapons => Spot(Find<WeaponView>(), new Vector2(1.03f, 1.2f));
        public TutorialSpot Items => Spot(Find<ItemBarView>(), Vector2.one * 1.24f);

        /// <param name="slot">0부터 센 칸.</param>
        public TutorialSpot Item(int slot)
        {
            // 꺼 둔 틀은 빼고, 보이는 카드만 왼쪽부터 온다.
            ItemCardView[] cards = Hud != null ? Hud.GetComponentsInChildren<ItemCardView>() : new ItemCardView[0];
            return slot < cards.Length ? Spot(cards[slot], Vector2.one * 1.16f) : Items;
        }

        T Find<T>() where T : Component => Hud != null ? Hud.GetComponentInChildren<T>() : null;

        static TutorialSpot Spot(Component part, Vector2 scale) =>
            part != null ? TutorialSpot.On((RectTransform)part.transform, scale) : TutorialSpot.None;
    }
}
