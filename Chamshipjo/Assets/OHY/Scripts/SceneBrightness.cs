using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OHY.Scripts
{
    /// <summary>OHY 씬에서만 100%를 원본 색상으로 표시한다. 저장된 밝기 값은 그대로 둔다.</summary>
    [RequireComponent(typeof(Canvas)), DisallowMultipleComponent]
    public sealed class SceneBrightness : MonoBehaviour
    {
        // 공용 SettingsUIBrightness의 투명한 단계와 그 직전 단계의 검정 농도.
        const int Neutral = 7;
        const float DarkStep = 0.09f;
        Image shade;
        bool overriding;
        bool quitting;

        void OnEnable()
        {
            quitting = false;
            SceneManager.activeSceneChanged += OnSceneChanged;
            SettingsUIData.Changed += Refresh;
            Refresh();
        }

        void OnSceneChanged(Scene previous, Scene current) => Refresh();

        void Refresh()
        {
            if (SceneManager.GetActiveScene() != gameObject.scene)
            {
                Restore();
                return;
            }

            int level = SettingsUIData.Get(SettingsUIKey.Brightness);
            // 공용 적용기가 먼저 동작하므로 어두운 구간은 그대로 사용한다.
            if (level < Neutral)
            {
                Restore();
                return;
            }

            SettingsUIBrightness.Apply(Neutral);
            overriding = true;
            if (!shade)
            {
                var layer = new GameObject("OHY Brightness Shade", typeof(RectTransform), typeof(Image));
                layer.layer = gameObject.layer;
                shade = layer.GetComponent<Image>();
                shade.raycastTarget = false;
                var rect = shade.rectTransform;
                rect.SetParent(transform, false);
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
            }

            float remaining = Mathf.InverseLerp(SettingsUIData.Levels, Neutral - 1, level);
            shade.color = new Color(0f, 0f, 0f, DarkStep * remaining);
            shade.enabled = remaining > 0f;
        }

        void Restore()
        {
            if (shade) shade.enabled = false;
            if (overriding && !quitting)
                SettingsUIBrightness.Apply(SettingsUIData.Get(SettingsUIKey.Brightness));
            overriding = false;
        }

        void OnApplicationQuit() => quitting = true;

        void OnDisable()
        {
            SettingsUIData.Changed -= Refresh;
            SceneManager.activeSceneChanged -= OnSceneChanged;
            Restore();
        }

        void OnDestroy()
        {
            if (shade) Destroy(shade.gameObject);
        }
    }
}
