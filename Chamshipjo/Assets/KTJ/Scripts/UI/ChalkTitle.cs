using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace KTJ
{
    public sealed class ChalkTitle : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
    {
        [SerializeField] RectTransform fairy, plane, logo, underline, cursor, hint;
        [SerializeField] RectTransform[] glints;
        [SerializeField] RawImage[] wings;
        [SerializeField] Text[] labels;
        [SerializeField] ChalkPath chalk;
        [SerializeField] SettingsUI settingsPrefab;
        [SerializeField] AudioClip hover, confirm;
        [SerializeField] AudioSource source;
        [SerializeField] string opening = "StartScene";
        static readonly Color[] Inks = { Color.white, new Color32(255,222,103,255), new Color32(255,142,167,255) };
        static readonly int[] Flap = {0,1,2,3,3,2,1,0};
        RectTransform board;
        Vector2 home, titleHome, pointer, previousMouse, velocity;
        SettingsUI settings;
        int selected, pointerId, ink;
        bool drawing, busy, tried;
        float time, flight, flash, launch, lineVelocity;

        void Awake()
        {
            board = (RectTransform)transform;
            home = fairy.anchoredPosition;
            titleHome = logo.anchoredPosition;
            plane.gameObject.SetActive(false);
        }

        void Sound(AudioClip clip) => source.PlayOneShot(clip, SettingsUIData.EffectsVolume);

        int Hit(Vector2 p)
        {
            for (int i = 0; i < labels.Length; i++)
            {
                Vector2 d = p - labels[i].rectTransform.anchoredPosition;
                if (Mathf.Abs(d.x) < 138 && Mathf.Abs(d.y) < 32) return i;
            }
            return -1;
        }

        void Select(int i)
        {
            if (i < 0 || i == selected) return;
            selected = i;
            Sound(hover);
        }

        Vector2 Local(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(board, screen, null, out var p);
            return p;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (busy || drawing) return;
            var p = Local(e.position);
            if (e.button == PointerEventData.InputButton.Right || (p.y < -280 && p.x > 485))
            {
                Erase();
                return;
            }
            if (e.button != PointerEventData.InputButton.Left) return;
            int hit = Hit(p);
            if (hit >= 0)
            {
                Select(hit);
                StartCoroutine(Choose());
                return;
            }
            if (p.y < -290)
            {
                ink = p.x < -74 ? 0 : p.x < 163 ? 1 : 2;
                cursor.anchoredPosition = new Vector2(ink == 0 ? -296 : ink == 1 ? 92 : 252, -294);
                cursor.gameObject.SetActive(true);
                Sound(hover);
                return;
            }
            drawing = tried = true;
            pointerId = e.pointerId;
            chalk.Begin(p, Inks[ink]);
            plane.gameObject.SetActive(false);
            flash = 1;
        }

        public void OnDrag(PointerEventData e)
        {
            if (!drawing || e.pointerId != pointerId) return;
            var p = Local(e.position);
            chalk.Draw(new Vector2(Mathf.Clamp(p.x,-636,636),Mathf.Clamp(p.y,-304,356)));
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (!drawing || e.pointerId != pointerId) return;
            drawing = false;
            if (chalk.Count < 4) return;
            flight = 0;
            plane.gameObject.SetActive(true);
            Sound(confirm);
        }

        void Erase()
        {
            plane.gameObject.SetActive(false);
            chalk.Clear();
            Sound(hover);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            time += dt;
            var keys = Keyboard.current;
            if (busy)
            {
                if (settings && settings.IsOpen && keys != null && keys.escapeKey.wasPressedThisFrame) settings.Close();
            }
            else if (!drawing)
            {
                if (Mouse.current != null)
                {
                    var mouse = Mouse.current.position.ReadValue();
                    if (mouse != previousMouse)
                    {
                        previousMouse = mouse;
                        pointer = Local(mouse);
                        Select(Hit(pointer));
                    }
                }
                if (keys != null)
                {
                    if (keys.downArrowKey.wasPressedThisFrame || keys.sKey.wasPressedThisFrame) Select((selected+1)%3);
                    if (keys.upArrowKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame) Select((selected+2)%3);
                    if (keys.enterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame) StartCoroutine(Choose());
                    if (keys.backspaceKey.wasPressedThisFrame) Erase();
                }
            }
            Animate(dt);
        }

        void Animate(float dt)
        {
            float bob = Mathf.Sin(time * 2.65f);
            float target = labels[selected].rectTransform.anchoredPosition.y;
            float y = Mathf.SmoothDamp(underline.anchoredPosition.y, target-24, ref lineVelocity, .08f);
            underline.anchoredPosition = new Vector2(titleHome.x, y);
            for (int i=0; i<labels.Length; ++i)
            {
                float k = i == selected ? 1 : 0;
                var label = labels[i];
                label.color = Color.Lerp(label.color, Color.Lerp(Color.white, Inks[1], k), dt*18);
                label.rectTransform.localScale = Vector3.Lerp(label.rectTransform.localScale, Vector3.one * (1 + k*(.13f - flash*.15f)), dt*22);
            }
            flash = Mathf.MoveTowards(flash, 0, dt*3);
            logo.anchoredPosition = titleHome + Vector2.up * (4*bob + 90*Mathf.Exp(-8*time)*Mathf.Cos(time*13));
            hint.gameObject.SetActive(!tried && time < 10);
            for (int i=0; i<glints.Length; ++i)
                glints[i].localScale = Vector3.one * (.16f + .88f*Mathf.Pow(.5f+.5f*Mathf.Sin(time*(2.7f+i*.17f)+i*11),3));
            var goal = home + new Vector2(20*Mathf.Sin(time*1.32f), 14*bob) + Vector2.ClampMagnitude(pointer-home,330)*.048f;
            if (drawing && chalk.Count > 0)
                goal = Vector2.Lerp(home, chalk.Point(chalk.Count-1), .17f);
            if (plane.gameObject.activeSelf)
            {
                flight += dt * Mathf.Max(205, chalk.Count / 2.1f);
                int a = Mathf.Min((int)flight, chalk.Count-2);
                var dir = chalk.Point(a+1) - chalk.Point(a);
                plane.anchoredPosition = Vector2.Lerp(chalk.Point(a), chalk.Point(a+1),flight-a);
                plane.localRotation = Quaternion.Euler(0,0,Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg-28);
                float end = Mathf.Clamp01((flight-chalk.Count)/62);
                plane.localScale = Vector3.one*(1-end);
                if (end >= 1) plane.gameObject.SetActive(false);
            }
            goal += new Vector2(580*launch*launch, 270*launch*launch - 46*Mathf.Sin(launch*Mathf.PI));
            fairy.anchoredPosition = Vector2.SmoothDamp(fairy.anchoredPosition, goal, ref velocity, .1f);
            fairy.localRotation = Quaternion.Euler(0,0,3*bob + 14*launch);
            int frame = Flap[(int)(time*15)%8];
            for(int i=0;i<wings.Length;i++) wings[i].enabled = i==frame;
        }

        IEnumerator Choose()
        {
            busy = true;
            flash = 1;
            Sound(confirm);
            yield return new WaitForSecondsRealtime(.16f);
            if(selected == 1)
            {
                if (!settings)
                {
                    settings = Instantiate(settingsPrefab, board.parent, false);
                    settings.transform.localScale = Vector3.one * (2f/3);
                }
                settings.Open();
                while(settings.IsOpen) yield return null;
            }
            else if(selected == 0)
            {
                if(Application.CanStreamedLevelBeLoaded(opening))
                {
                    while(launch < 1)
                    {
                        launch = Mathf.Min(1,launch + Time.unscaledDeltaTime*2);
                        yield return null;
                    }
                    SceneLoader.Load(opening);
                    yield break;
                }
                Debug.LogError($"시작 씬을 찾을 수 없습니다: {opening}", this);
            }
            else
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.ExitPlaymode();
#else
                Application.Quit();
#endif
            }
            busy = false;
        }
    }
}
