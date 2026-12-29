using UnityEngine;

namespace OHY.Scripts
{
    /// <summary>설정 캔버스의 활성 상태와 설정 창의 열기, 닫기를 맞춘다.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(SettingsUI), typeof(Canvas))]
    public sealed class SettingsCanvas : MonoBehaviour
    {
        SettingsUI settings;

        void Start()
        {
            // 첫 활성화에서는 SettingsUI.Awake가 모든 항목을 준비한 뒤 연다.
            settings = GetComponent<SettingsUI>();
            settings.Open();
        }

        void OnEnable()
        {
            if (settings) settings.Open();
        }

        void LateUpdate()
        {
            // 돌아가기 애니메이션이 끝난 뒤 다음 SetActive(true)를 받을 수 있게 한다.
            if (settings && !settings.IsOpen) gameObject.SetActive(false);
        }
    }
}
