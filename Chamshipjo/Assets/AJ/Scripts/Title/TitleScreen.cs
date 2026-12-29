using System.Collections;
using KSY.Tutorial;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Chamshipjo.Game
{
    /// <summary>
    /// 타이틀 화면. 시험지의 보기가 메뉴다. 고른 보기 쪽으로 연필이 요정을 밀며 따라가고, 누르면 콕 찍고 넘어간다.
    /// 화면을 320x180 도트로 보고, 모든 위치를 왼쪽 위에서 잰 도트로 적는다.
    /// </summary>
    public class TitleScreen : MonoBehaviour
    {
        const float Dot = 1f / 18f;                  // 카메라 크기 5 에서 화면 높이가 180 도트
        const int Rows = 3;
        const float FirstRow = 109f, RowGap = 22f;    // 보기 동그라미 가운데의 높이
        const float CircleX = 61f;
        const float RestX = 178f;                    // 평소 연필심 자리
        static readonly Vector2 PencilLead = new(4f, 32f);   // 손 그림 안에서 연필심의 자리

        [Header("그림")]
        [SerializeField] SpriteRenderer hand;
        [SerializeField] SpriteRenderer handShadow;
        [SerializeField] SpriteRenderer fairy;
        [SerializeField] SpriteRenderer ring;
        [SerializeField] SpriteRenderer check;
        [SerializeField, Tooltip("동그라미가 그어지는 그림을 가로로 이어 붙인 것")] Texture2D ringStrip;
        [SerializeField, Min(1)] int ringFrames = 14;
        [SerializeField] Vector2 ringAt = new(72f, 26f);
        [SerializeField, Tooltip("체크가 그어지는 그림을 가로로 이어 붙인 것")] Texture2D checkStrip;
        [SerializeField, Min(1)] int checkFrames = 6;
        [SerializeField] Vector2 checkAt = new(57f, 98f);
        [SerializeField, Tooltip("요정이 날갯짓하는 그림")] Sprite[] fairyFly;

        [Header("메뉴")]
        [SerializeField, Tooltip("시작하기: 튜토리얼을 아직 안 했을 때 여는 씬")] string cutsceneScene = "StartScene";
        [SerializeField, Tooltip("시작하기: 튜토리얼을 끝냈으면 바로 여는 씬")] string gameScene = "BuildInGameScene";
        [SerializeField] SettingsUI settings;

        [Header("소리")]
        [SerializeField] AudioSource music;
        [SerializeField] AudioSource effects;
        [SerializeField, Range(0f, 1f)] float musicVolume = 0.5f;
        [SerializeField] AudioClip ringClip, checkClip, stabClip;

        Sprite[] ringSprites, checkSprites;
        Camera view;
        Vector3 viewHome;
        int selected;
        bool ready;
        float row = FirstRow, rowSpeed;      // 손과 요정의 높이
        float handX = 330f, fairyX = 152f, fairyLift, push = 1f;
        float checkTime = -1f, shake;

        void Awake()
        {
            view = Camera.main;
            viewHome = view.transform.position;
            ringSprites = Cut(ringStrip, ringFrames);
            checkSprites = Cut(checkStrip, checkFrames);
            ring.enabled = check.enabled = false;
            Draw();
        }

        void OnEnable()
        {
            SettingsUIData.Changed += ApplyVolume;
            ApplyVolume();
        }

        void OnDisable() => SettingsUIData.Changed -= ApplyVolume;

        void ApplyVolume()
        {
            music.volume = musicVolume * SettingsUIData.MusicVolume;
            effects.volume = SettingsUIData.EffectsVolume;
        }

        IEnumerator Start()
        {
            // "만점"에 빨간 동그라미를 치고, 손이 들어온다.
            yield return new WaitForSeconds(0.3f);
            effects.PlayOneShot(ringClip);
            ring.enabled = true;
            yield return Animate(0.45f, k => Show(ring, ringSprites, k, ringAt));
            yield return Animate(0.4f, k => handX = Mathf.Lerp(330f, RestX, 1f - Mathf.Pow(1f - k, 3f)));
            Select(0);
            ready = true;
        }

        void Update()
        {
            if (ready) ReadInput();

            row = Mathf.SmoothDamp(row, FirstRow + RowGap * selected, ref rowSpeed, 0.09f);
            if (checkTime >= 0f)
            {
                checkTime += Time.deltaTime;
                Show(check, checkSprites, checkTime / 0.14f, checkAt + Vector2.up * (RowGap * selected));
            }
            shake = Mathf.MoveTowards(shake, 0f, 18f * Time.deltaTime);
            Draw();
        }

        // ───────── 고르기 ─────────

        void ReadInput()
        {
            var keys = Keyboard.current;
            if (keys != null)
            {
                if (keys.downArrowKey.wasPressedThisFrame || keys.sKey.wasPressedThisFrame) Select((selected + 1) % Rows);
                if (keys.upArrowKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame) Select((selected + Rows - 1) % Rows);
                if (keys.enterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame)
                {
                    StartCoroutine(Pick());
                    return;
                }
            }

            var mouse = Mouse.current;
            if (mouse == null) return;
            bool clicked = mouse.leftButton.wasPressedThisFrame;
            // 가만히 있는 마우스가 키보드로 고른 것을 되돌리지 않게 한다.
            if (!clicked && mouse.delta.ReadValue() == Vector2.zero) return;
            int over = RowAt(mouse.position.ReadValue());
            if (over < 0) return;
            if (over != selected) Select(over);
            if (clicked) StartCoroutine(Pick());
        }

        int RowAt(Vector2 screen)
        {
            Vector2 world = view.ScreenToWorldPoint(screen);
            float x = world.x / Dot + 160f, y = 90f - world.y / Dot;
            int index = Mathf.RoundToInt((y - FirstRow) / RowGap);
            return x is > 46f and < 150f && index is >= 0 and < Rows ? index : -1;
        }

        void Select(int index)
        {
            selected = index;
            checkTime = 0f;
            effects.PlayOneShot(checkClip);
        }

        /// <summary>요정이 폴짝 비키고, 연필이 고른 보기를 콕 찍는다.</summary>
        IEnumerator Pick()
        {
            ready = false;
            int picked = selected;
            yield return Animate(0.1f, k => fairyLift = 24f * k);
            push = 0f;
            yield return Animate(0.13f, k => handX = Mathf.Lerp(RestX, CircleX, k * k));
            effects.PlayOneShot(stabClip);
            shake = 3f;
            yield return new WaitForSeconds(0.25f);

            if (picked == 0) SceneLoader.Load(TutorialRecord.Done ? gameScene : cutsceneScene);
            else if (picked == 2) Quit();
            else
            {
                settings.Open();
                while (settings.IsOpen) yield return null;
                yield return Animate(0.25f, k => handX = Mathf.Lerp(CircleX, RestX, Mathf.SmoothStep(0f, 1f, k)));
                yield return Animate(0.12f, k => fairyLift = 24f * (1f - k));
                push = 1f;
                ready = true;
            }
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ───────── 그리기 ─────────

        void Draw()
        {
            // 연필은 밀고 요정은 버틴다: 둘이 같이 조금씩 밀렸다 밀어낸다.
            float struggle = push * (Mathf.Sin(Time.time * 3.1f) * 2f + Mathf.Sin(Time.time * 7.3f));
            var corner = new Vector2(handX + struggle, row) - PencilLead;
            Place(hand, corner);
            handShadow.sprite = hand.sprite;
            Place(handShadow, corner + new Vector2(8f, 6f));

            if (fairyFly.Length > 0) fairy.sprite = fairyFly[(int)(Time.time * 12f) % fairyFly.Length];
            Place(fairy, new Vector2(fairyX + struggle, row - 16f - fairyLift + Mathf.Sin(Time.time * 5f)));

            view.transform.position = viewHome + (Vector3)(Vector2.one * (Mathf.Round(shake * Mathf.Sin(Time.time * 70f)) * Dot));
        }

        static void Show(SpriteRenderer target, Sprite[] frames, float k, Vector2 at)
        {
            target.enabled = true;
            target.sprite = frames[Mathf.Clamp((int)(k * frames.Length), 0, frames.Length - 1)];
            Place(target, at);
        }

        /// <summary>그림의 왼쪽 위를 도트 자리에 맞춘다. PPU 가 다른 그림도 도트 크기가 같아진다.</summary>
        static void Place(SpriteRenderer target, Vector2 corner)
        {
            var sprite = target.sprite;
            target.transform.localScale = Vector3.one * (sprite.pixelsPerUnit * Dot);
            target.transform.position = new Vector3(
                (Mathf.Round(corner.x) - 160f + sprite.pivot.x) * Dot,
                (90f - Mathf.Round(corner.y) - sprite.rect.height + sprite.pivot.y) * Dot);
        }

        static Sprite[] Cut(Texture2D strip, int count)
        {
            var frames = new Sprite[count];
            float width = (float)strip.width / count;
            for (int i = 0; i < count; i++)
                frames[i] = Sprite.Create(strip, new Rect(i * width, 0f, width, strip.height), Vector2.zero, 18f, 0, SpriteMeshType.FullRect);
            return frames;
        }

        static IEnumerator Animate(float seconds, System.Action<float> step)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                step(t / seconds);
                yield return null;
            }
            step(1f);
        }
    }
}
