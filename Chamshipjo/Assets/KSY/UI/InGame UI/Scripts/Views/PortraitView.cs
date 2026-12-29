using UnityEngine;
using UnityEngine.UI;

namespace KSY.InGame
{
    /// <summary>요정 얼굴. 다치면 잠깐 울고, 체력이 0이면 계속 운다.</summary>
    public sealed class PortraitView : HudView<IHealth>
    {
        [SerializeField] Image face;
        [SerializeField] Sprite normalSprite;
        [SerializeField] Sprite hurtSprite;
        [SerializeField, Min(0f)] float hurtTime = 0.8f;

        int lastHealth;
        HudCountdown hurt;

        protected override void Show(IHealth health, bool instant)
        {
            if (!instant && health.Current < lastHealth) hurt.Start(hurtTime);
            else hurt.Stop();
            lastHealth = health.Current;
            UpdateFace();
        }

        void Update()
        {
            if (hurt.Tick()) UpdateFace();
        }

        void UpdateFace() => face.sprite = hurt.Running || lastHealth == 0 ? hurtSprite : normalSprite;
    }
}
