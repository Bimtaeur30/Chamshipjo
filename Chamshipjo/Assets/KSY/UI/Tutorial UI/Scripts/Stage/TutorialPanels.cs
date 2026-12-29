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
        public TutorialSpot Relics => Spot(Find<RelicBarView>(), Vector2.one * 1.2f);

        /// <summary>
        /// 시험을 시작할 때 요정 위에 뜨는 '나' 표시를 치운다.
        /// 첫 장면에서는 요정이 아직 화면 밖에 있어서, 두면 화면 끝에 혼자 떠 있다.
        /// </summary>
        public void HideStartMarker()
        {
            var marker = Object.FindAnyObjectByType<PlayerStartMarker>();
            if (marker != null) marker.gameObject.SetActive(false);
        }

        T Find<T>() where T : Component => Hud != null ? Hud.GetComponentInChildren<T>() : null;

        static TutorialSpot Spot(Component part, Vector2 scale) =>
            part != null ? TutorialSpot.On((RectTransform)part.transform, scale) : TutorialSpot.None;
    }
}
