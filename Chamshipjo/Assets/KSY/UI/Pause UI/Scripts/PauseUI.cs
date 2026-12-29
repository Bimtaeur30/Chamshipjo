using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace KSY.Pause
{
    /// <summary>
    /// ESC로 여닫는 일시정지 화면. 게임을 멈추고 메뉴를 보여 준 뒤, 고른 것을 한다.
    /// 게임, 튜토리얼, 컷신 씬이 열리면 PauseUIAutoLoader가 저절로 띄우므로 씬에 놓지 않아도 된다.
    /// </summary>
    public sealed class PauseUI : MonoBehaviour
    {
        [SerializeField] PauseUIMenu menu;
        [SerializeField] SettingsUI settingsPrefab;
        [Tooltip("설정 화면을 놓는 곳. 메뉴보다 앞에 보여야 한다.")]
        [SerializeField] RectTransform settingsParent;
        [Tooltip("타이틀 가기를 고르면 여는 씬. Build Profiles의 씬 목록에 있어야 한다.")]
        [SerializeField] string titleScene = "Start_OHY";
        [Tooltip("끄면 게임 씬에 저절로 뜨지 않는다. 그러면 씬에 원래 있던 PauseMenu가 쓰인다.")]
        [SerializeField] bool autoLoad = true;
        [Tooltip("켜 두면 씬이 시작될 때 바로 열린다. 이 화면만 따로 볼 때 쓴다.")]
        [SerializeField] bool openOnStart;

        // 같은 ESC에 두 메뉴가 함께 열리지 않게 끄는 스크립트. 팀원이 지워도 오류가 나지 않게 이름으로 찾는다.
        const string OtherMenu = "PauseMenu";

        readonly PauseUIFreeze freeze = new PauseUIFreeze();
        PauseUIExit exit;
        SettingsUI settings;
        bool running;

        public bool AutoLoad => autoLoad;

        void Awake()
        {
            exit = new PauseUIExit(freeze);
            settings = Instantiate(settingsPrefab, settingsParent);
            foreach (MonoBehaviour script in FindObjectsByType<MonoBehaviour>())
                if (script.GetType().Name == OtherMenu) script.gameObject.SetActive(false);
        }

        // 열린 채로 꺼졌다가 다시 켜져도 닫힌 모습에서 시작한다.
        void OnEnable() => menu.Hide();

        void Start()
        {
            // 게임 소리가 멈춰 있는 동안에도 메뉴와 설정 화면의 소리는 나야 한다.
            foreach (AudioSource voice in GetComponentsInChildren<AudioSource>(true)) voice.ignoreListenerPause = true;
            // 버튼이 눌리려면 필요하다. 게임 씬에는 없어서 없을 때만 만든다.
            if (EventSystem.current == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)).transform.SetParent(transform);
            if (openOnStart) Open();
        }

        void Update()
        {
            if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
            if (!running) Open();
            else if (settings.IsOpen) settings.Close();
            else menu.Cancel();
        }

        void LateUpdate() => freeze.Hold();

        void OnDisable()
        {
            StopAllCoroutines();
            running = false;
            freeze.End();
        }

        void Open()
        {
            if (!running && PauseUIFreeze.Allowed) StartCoroutine(Run());
        }

        // 설정을 닫거나 씬을 열지 못하면 메뉴로 돌아온다.
        IEnumerator Run()
        {
            running = true;
            freeze.Start();
            while (true)
            {
                yield return menu.Show();
                switch (menu.Chosen)
                {
                    case PauseUIChoice.Continue:
                        freeze.End();
                        running = false;
                        yield break;
                    case PauseUIChoice.Settings:
                        settings.Open();
                        while (settings.IsOpen) yield return null;
                        break;
                    case PauseUIChoice.Restart:
                        if (exit.Restart()) yield break;
                        break;
                    case PauseUIChoice.Title:
                        if (exit.Load(titleScene)) yield break;
                        break;
                }
            }
        }
    }
}
