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
        float hurtLeft;

        protected override void Show(IHealth health, bool instant)
        {
            hurtLeft = !instant && health.Current < lastHealth ? hurtTime : 0f;
            lastHealth = health.Current;
            UpdateFace();
        }

        void Update()
        {
            if (hurtLeft <= 0f) return;
            hurtLeft -= Time.unscaledDeltaTime;
            UpdateFace();
        }

        void UpdateFace() => face.sprite = hurtLeft > 0f || lastHealth == 0 ? hurtSprite : normalSprite;
    }
}
