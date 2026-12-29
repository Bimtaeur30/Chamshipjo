using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace OHY.Scripts
{
    /// <summary>OHY 전용 창의 입력과 표시. 창을 닫아도 ESC를 받을 수 있게 캔버스는 유지한다.</summary>
    [DefaultExecutionOrder(1000), DisallowMultipleComponent, RequireComponent(typeof(SettingsUI))]
    public sealed class PanelInput : MonoBehaviour
    {
        [SerializeField] RectTransform board;
        [SerializeField] RectTransform saveLabel;
        [SerializeField] GameObject audioPage;
        [SerializeField] Text videoTab;
        [SerializeField] Text audioTab;

        SettingsUI settings;
        InputAction escape;
        Vector2 saveCenter;
        Color selectedInk, otherInk;
        bool closing, settled, closeRequested;

        void Start()
        {
            settings = GetComponent<SettingsUI>();
            saveCenter = saveLabel.anchoredPosition;
            selectedInk = videoTab.color;
            otherInk = audioTab.color;
        }

        void OnEnable()
        {
            escape = new InputAction("Toggle settings", InputActionType.Button, "<Keyboard>/escape");
            escape.Enable();
            // 처음에는 닫힌 채로 기다리고, 외부에서 재활성화하면 바로 연다.
            if (settings) Open();
        }

        void OnDisable()
        {
            escape.Disable();
            escape.Dispose();
        }

        void Open()
        {
            closing = settled = closeRequested = false;
            settings.Open();
        }

        public void BeginClosing()
        {
            closing = true;
            closeRequested = false;
        }

#if UNITY_EDITOR
        // 에디터에서는 Game 뷰로만 전달되는 키 입력도 받는다.
        bool editorHeld, editorPressed;
        int lastEscapeFrame = -2;

        void OnGUI()
        {
            var e = Event.current;
            if (e.keyCode != KeyCode.Escape) return;
            if (e.type == EventType.KeyUp) editorHeld = false;
            if (e.type == EventType.KeyDown && !editorHeld)
                editorPressed = editorHeld = true;
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused) editorPressed = editorHeld = false;
        }
#endif

        void Update()
        {
            bool pressed = escape.WasPressedThisFrame();
#if UNITY_EDITOR
            // 같은 키 입력이 두 경로에서 연속 프레임에 도착해도 한 번만 처리한다.
            pressed = (pressed || editorPressed) && Time.frameCount - lastEscapeFrame > 1;
            editorPressed = false;
            if (pressed) lastEscapeFrame = Time.frameCount;
#endif
            if (pressed)
            {
                if (!settings.IsOpen) Open();
                else if (!closing) closeRequested = true;
            }

            // 열리는 도중 들어온 ESC도 공용 창이 닫을 수 있는 시점에 처리한다.
            if (closeRequested) settings.Close();
        }

        void LateUpdate()
        {
            if (!settings.IsOpen) return;

            // 공용 창의 배치가 끝난 뒤 열린 위치를 고정한다. 진입과 퇴장은 그대로 둔다.
            if (!closing)
            {
                if (board.anchoredPosition.y <= 0f) settled = true;
                if (settled) board.anchoredPosition = Vector2.zero;
            }

            // 체크 표시를 뺀 만큼 '저장됨'도 기본 문구와 같은 중심에 둔다.
            saveLabel.anchoredPosition = saveCenter;
            bool audio = audioPage.activeSelf;
            videoTab.color = audio ? otherInk : selectedInk;
            audioTab.color = audio ? selectedInk : otherInk;
        }
    }
}
