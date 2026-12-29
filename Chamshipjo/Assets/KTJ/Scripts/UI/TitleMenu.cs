using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace KTJ
{
    public sealed class TitleMenu : MonoBehaviour
    {
        [SerializeField] RectTransform menu, actor, heading;
        [SerializeField] Button start, options, quit;
        [SerializeField] SettingsUI settingsPrefab;
        [SerializeField] string startScene = "StartScene";
        SettingsUI settings;
        CanvasGroup group;
        Quaternion angle;
        float age;
        bool busy;

        void Awake()
        {
            angle = menu.localRotation;
            group = menu.GetComponent<CanvasGroup>();
            start.onClick.AddListener(() => Choose(start));
            options.onClick.AddListener(() => Choose(options));
            quit.onClick.AddListener(() => Choose(quit));
        }

        void Update()
        {
            age += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(age / .59f);
            float spring = Mathf.Pow(1 - u, 3) * Mathf.Cos(6 * u);
            menu.localRotation = angle * Quaternion.Euler(.7f * Mathf.Sin(age * 1.7f), -15 * spring, 0);
            heading.localScale = Vector3.one * (1 - .2f * spring);
            actor.localScale = Vector3.one * (1 - .055f * spring);
            group.alpha = Mathf.Clamp01(age / .22f);
            if (settings && settings.IsOpen && Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                settings.Close();
        }

        void Choose(Button button)
        {
            if (!busy) StartCoroutine(Press(button));
        }

        IEnumerator Press(Button button)
        {
            busy = true;
            group.interactable = group.blocksRaycasts = false;
            button.GetComponent<TitleMenuItem>().Punch();
            yield return new WaitForSecondsRealtime(.12f);
            if (button == options)
            {
                if (!settings)
                {
                    settings = Instantiate(settingsPrefab, transform, false);
                    settings.transform.localScale = Vector3.one * (1280f / 1920);
                }
                settings.Open();
                while (settings.IsOpen) yield return null;
            }
            else if (button == start && Application.CanStreamedLevelBeLoaded(startScene))
            {
                SceneLoader.Load(startScene);
                yield break;
            }
            else if (button == quit)
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.ExitPlaymode();
#else
                Application.Quit();
#endif
            }
            else Debug.LogError($"시작 씬을 찾을 수 없습니다: {startScene}", this);
            group.interactable = group.blocksRaycasts = true;
            busy = false;
            button.Select();
        }
    }
}
