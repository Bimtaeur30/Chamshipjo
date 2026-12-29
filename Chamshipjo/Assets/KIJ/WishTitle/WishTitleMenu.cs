using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace KIJ.Title
{
    // One art pixel is eight canvas units on the 1920 x 1080 reference canvas.
    [DisallowMultipleComponent]
    public sealed class WishTitleMenu : MonoBehaviour
    {
        [System.Serializable]
        public struct Option
        {
            public RawImage image;
            public Texture2D normal, highlighted;
        }

        [System.Serializable]
        public struct Spark
        {
            public RawImage image;
            [Range(1, 5)] public int size;
            [Range(0, 1)] public float offset;
        }

        public const string Intro = "Assets/KIJ/Scenen/New Scene.unity";
        public const string Exam = "Assets/AJ/GameTest.unity";
        const float Dot = 8f;
        static readonly int[] WingCycle = { 0, 0, 1, 2, 3, 3, 2, 1, 0, 0 };

        [Header("Illustration")]
        public RectTransform fairy, plane, paper;
        public RawImage[] wings;
        public Spark[] stars;
        public Texture2D[] glints;

        [Header("Menu")]
        public RectTransform pointer;
        public Option[] choices;
        public SettingsUI settingsPrefab;
        public CanvasGroup artwork;
        public AudioSource sound;
        public AudioClip hover, confirm;

        SettingsUI settings;
        int selected, wing = -1;
        float clock;
        bool locked;
        Vector2 fairyOrigin, planeOrigin, paperOrigin, pointerOrigin;

        void Awake()
        {
            fairyOrigin = fairy.anchoredPosition;
            planeOrigin = plane.anchoredPosition;
            paperOrigin = paper.anchoredPosition;
            pointerOrigin = pointer.anchoredPosition;
            settings = Instantiate(settingsPrefab, artwork.transform.parent, false);
            Select(0, false);
            Animate(0);
        }

        void Update()
        {
            clock = (clock + Time.unscaledDeltaTime) % 6f;
            Animate(clock);
            if (locked) return;
            var keys = Keyboard.current;
            if (settings.IsOpen)
            {
                if (keys != null && keys.escapeKey.wasPressedThisFrame) settings.Close();
                return;
            }

            var mouse = Mouse.current;
            if (mouse != null && (mouse.delta.ReadValue() != Vector2.zero || mouse.leftButton.wasPressedThisFrame))
                Point(mouse.position.ReadValue(), mouse.leftButton.wasPressedThisFrame);
            var touch = Touchscreen.current;
            if (!locked && touch != null && touch.primaryTouch.press.wasPressedThisFrame)
                Point(touch.primaryTouch.position.ReadValue(), true);
            if (locked || keys == null) return;
            if (keys.upArrowKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame)
                Select((selected + choices.Length - 1) % choices.Length);
            if (keys.downArrowKey.wasPressedThisFrame || keys.sKey.wasPressedThisFrame)
                Select((selected + 1) % choices.Length);
            if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame ||
                keys.spaceKey.wasPressedThisFrame) Activate();
        }

        void Point(Vector2 position, bool pressed)
        {
            for (int i = 0; i < choices.Length; i++)
            {
                RectTransform hit = choices[i].image.rectTransform;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(hit, position, null, out var p)) continue;
                // Exclude transparent pixels around the paper tabs.
                Rect area = hit.rect;
                area.xMin += 5 * Dot; area.xMax -= 5 * Dot;
                area.yMin += Dot; area.yMax -= Dot;
                if (!area.Contains(p)) continue;
                if (selected != i) Select(i, !pressed);
                if (pressed) Activate();
                break;
            }
        }

        void Select(int index, bool playSound = true)
        {
            selected = index;
            for (int i = 0; i < choices.Length; i++)
                choices[i].image.texture = i == selected ? choices[i].highlighted : choices[i].normal;
            if (playSound) sound.PlayOneShot(hover, SettingsUIData.EffectsVolume);
            PositionPointer(clock);
        }

        void PositionPointer(float t)
        {
            float y = choices[selected].image.rectTransform.anchoredPosition.y
                    - choices[0].image.rectTransform.anchoredPosition.y;
            pointer.anchoredPosition = pointerOrigin + new Vector2(1.25f * Dot * Mathf.Sin(t * 4 * Mathf.PI / 3), y);
        }

        void Activate()
        {
            if (locked || settings.IsOpen) return;
            locked = true;
            sound.PlayOneShot(confirm, SettingsUIData.EffectsVolume);
            StartCoroutine(Press(selected));
        }

        IEnumerator Press(int index)
        {
            var button = choices[index].image.rectTransform;
            for (float t = 0; t < .15f; t += Time.unscaledDeltaTime)
            {
                button.localScale = Vector3.one * (1f - .055f * Mathf.Sin(t * Mathf.PI / .15f));
                yield return null;
            }
            button.localScale = Vector3.one;
            if (index == 1)
            {
                settings.Open();
                locked = false;
                yield break;
            }
            if (index == 2)
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
                locked = false;
                yield break;
            }
            int introIndex = SceneUtility.GetBuildIndexByScenePath(Intro);
            int gameIndex = SceneUtility.GetBuildIndexByScenePath(Exam);
            if (introIndex < 0 || gameIndex < 0)
            {
                Debug.LogError($"Build Profiles에서 {Intro} 및 {Exam} 씬을 활성화해 주세요.", this);
                locked = false;
                yield break;
            }
            for (float t = 0; t < .32f; t += Time.unscaledDeltaTime)
            {
                artwork.alpha = Mathf.SmoothStep(1, 0, t / .32f);
                yield return null;
            }
            artwork.alpha = 0;
            WishExamFlow.Begin(introIndex, gameIndex);
        }

        void Animate(float t)
        {
            float phase = t * Mathf.PI / 3;
            float bob = Mathf.Sin(2 * phase) * Dot;
            fairy.anchoredPosition = fairyOrigin + Vector2.up * (2 * bob);
            paper.anchoredPosition = paperOrigin + new Vector2(-bob, -2 * bob);
            plane.anchoredPosition = planeOrigin + new Vector2(2, 1) * (Mathf.Sin(phase) * Dot);
            PositionPointer(t);
            int frame = WingCycle[Mathf.FloorToInt(t * 10) % WingCycle.Length];
            if (frame != wing)
            {
                for (int i = 0; i < wings.Length; ++i) wings[i].enabled = i == frame;
                wing = frame;
            }
            foreach (var spark in stars)
            {
                float pulse = .5f + .5f * Mathf.Cos(2 * (phase + spark.offset * Mathf.PI));
                int step = spark.size == 5 ? Mathf.RoundToInt(4.25f + .75f * Mathf.Cos(4 * phase))
                         : Mathf.RoundToInt((spark.size - .2f) * (.23f + .77f * pulse * pulse * pulse));
                spark.image.enabled = step > 0;
                if (step > 0) spark.image.texture = glints[step - 1];
            }
        }
    }
}
