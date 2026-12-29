using System.Collections;
using KSY.Tutorial;
using KTJ;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace KIJ.ExamTitle
{
    [RequireComponent(typeof(Camera))]
    public sealed class ExamTitleMenu : MonoBehaviour
    {
        [SerializeField] Transform sheet;
        [SerializeField] Transform paperShadow;
        [SerializeField] AudioClip paperLand;
        [SerializeField] AudioSource titleMusic;
        [SerializeField] Sprite openHand;
        [SerializeField, InspectorName("시작하기")] TextMeshPro startButton;
        [SerializeField] TextMeshPro nameLabel;
        [SerializeField] SpriteRenderer nameLine;
        [SerializeField] KIJ.Wish.WishBubble speechBubble;
        [SerializeField] TMP_FontAsset speechFont;
        ExamNameEntry entry;
        const int NameChoice = 3;
        [SerializeField, InspectorName("설정하기")] TextMeshPro settingsButton;
        [SerializeField, InspectorName("종료하기")] TextMeshPro quitButton;
        [SerializeField] Texture2D inkOrb;
        [SerializeField, Range(1f,1.2f)] float hoverScale = 1.1f;
        TextMeshPro[] choices;
        [SerializeField] PlayerVisual actorPrefab;
        [SerializeField] SettingsUI settingsPrefab;
        [SerializeField] TMP_FontAsset cartoon;
        [SerializeField] Shader glyphShader;
        [Tooltip("처음 시작하면 여는 컷신. 끝나면 튜토리얼로 이어진다.")]
        [SerializeField] string cutsceneScene = "StartScene";
        [Tooltip("튜토리얼을 이미 끝냈거나 건너뛰었으면 바로 여는 씬.")]
        [SerializeField] string gameScene = "BuildInGameScene";
        [SerializeField, Range(0, 25)] float tilt = 10;
        [SerializeField, Range(30, 65)] float fieldOfView = 40;

        Camera view;
        Transform stage;
        TitleHandDance hands;
        PlayerVisual actor;
        SettingsUI settings;
        HookPresentation fx;
        readonly Bounds[] hit = new Bounds[3];
        readonly Vector3[] centers = new Vector3[3];
        readonly Color[] ink = new Color[3];
        readonly Transform[] drops = new Transform[64];
        readonly Vector3[] baseScale = new Vector3[3];
        readonly TitleBounce[] bounces = new TitleBounce[3];
        readonly Matrix4x4[] hitSpace = new Matrix4x4[3];
        readonly float[] expansion = new float[3], speed = new float[3];
        readonly Sprite[] orbFrames = new Sprite[4];
        Transform ball;
        SpriteRenderer orb;
        Sprite dot, blot;
        Texture2D texture, blotTexture;
        Vector3 originalFocus, restScale;
        float punch, shake;
        int selected = -1, previous = -1;
        bool busy;

        void Start()
        {
            choices = new[] { startButton, settingsButton, quitButton };
            view = GetComponent<Camera>();
            originalFocus = transform.position;
            originalFocus.z = 0;
            view.orthographic = false;
            FrameDesk();
            stage = new GameObject("Title performance").transform;
            if (openHand && titleMusic && titleMusic.clip)
                hands = new TitleHandDance(stage, openHand, titleMusic);
            sheet.Find("Paper").gameObject.AddComponent<TitlePaperCurl>().Build(paperShadow.GetComponent<SpriteRenderer>());
            entry = new ExamNameEntry(nameLabel, nameLine, speechBubble, speechFont, stage, view);
            actor = Instantiate(actorPrefab, stage);
            restScale = actor.Body.transform.localScale;
            actor.Direction.enabled = false;
            fx = new HookPresentation(stage, choices[0].font, cartoon, glyphShader);
            for (int i = 0; i < choices.Length; ++i)
            {
                var label = choices[i];
                label.ForceMeshUpdate();
                hit[i] = label.textBounds;
                centers[i] = label.transform.TransformPoint(hit[i].center);
                hit[i].Expand(new Vector3(.62f, .42f, 1));
                ink[i] = label.color;
                baseScale[i] = label.transform.localScale;
                hitSpace[i] = label.transform.worldToLocalMatrix;
            }
            actor.transform.position = Stand(0) + Vector3.left * 1.65f;
            Idle();
            CreateInk();
            StartCoroutine(Entrance());
        }

        static float Pop(float seconds)
        {
            if (seconds <= 0) return 0;
            if (seconds >= .39f) return 1;
            return 1 - Exp(-15*seconds)*(Cos(23*seconds)+15f/23*Sin(23*seconds));
        }

        IEnumerator Entrance()
        {
            busy = true;
            var origin = sheet.localPosition;
            var angle = sheet.localRotation;
            var paperScale = sheet.localScale;
            var shadowRest = paperShadow.localPosition;
            var labels = sheet.GetComponentsInChildren<TextMeshPro>();
            var scales = new Vector3[labels.Length];
            var delays = new float[labels.Length];
            for (int i=0; i<labels.Length; i++)
            {
                scales[i] = labels[i].transform.localScale;
                float depth = -sheet.InverseTransformPoint(labels[i].transform.position).y;
                delays[i] = .31f + Clamp(depth,0,11)*.059f;
            }
            float travel = view.orthographicSize * Max(1,1.53f/view.aspect)*1.4f + origin.y;
            foreach (var label in labels) label.transform.localScale = Vector3.zero;
            actor.transform.localScale = Vector3.zero;
            // Sweep in above the desk. The shadow closes the gap as the sheet drops.
            for (float t=0; t<1; t+=Min(.04f,Time.unscaledDeltaTime)/.29f)
            {
                float slide = 1-t*t*(2-t);
                float lift = (1-t*t);
                sheet.localPosition = origin + new Vector3(-1.9f,-travel,0)*slide;
                sheet.localRotation = angle * Quaternion.Euler(0,0,11*slide-2.2f*Sin(PI*t));
                sheet.localScale = paperScale*(1+.16f*lift);
                paperShadow.localPosition = shadowRest + new Vector3(.65f,-1.1f)*lift;
                punch = -.04f*t;
                FrameDesk();
                yield return null;
            }
            paperShadow.localPosition = shadowRest;
            if (paperLand)
            {
                var sound = gameObject.AddComponent<AudioSource>();
                sound.playOnAwake = false;
                sound.PlayOneShot(paperLand,SettingsUIData.EffectsVolume);
                Destroy(sound,paperLand.length+.1f);
            }
            // Hold the contact pose briefly, then release the compression in two diminishing rebounds.
            for (float t=0; t<1.13f; t+=Min(.04f,Time.unscaledDeltaTime))
            {
                float release = Max(0,t-.048f);
                float rebound = Exp(-10*release)*Cos(26*release);
                sheet.localPosition = origin + Vector3.up*(.22f*rebound);
                sheet.localRotation = angle*Quaternion.Euler(0,0,-1.4f*rebound);
                sheet.localScale = Vector3.Scale(paperScale,new Vector3(1+.042f*rebound,1-.06f*rebound,1));
                punch = .086f*Exp(-9*release)*Cos(17*release);
                shake = .105f*Pow(1-Clamp01(t/.23f),2);
                FrameDesk();
                if (t<.33f) LandingMarks(t);
                for (int i=0; i<labels.Length; i++)
                {
                    float age = t+.29f-delays[i];
                    labels[i].transform.localScale = Vector3.Scale(scales[i],
                        new Vector3(Pop(age),Pop(age-.022f),1));
                }
                float arrival = Pop(t-.53f);
                actor.transform.localScale = new Vector3(arrival,arrival,1);
                yield return null;
            }
            sheet.localPosition = origin;
            sheet.localRotation = angle;
            sheet.localScale = paperScale;
            punch = shake = 0;
            FrameDesk();
            for (int i=0; i<labels.Length; i++) labels[i].transform.localScale = scales[i];
            actor.transform.localScale = Vector3.one;
            busy = false;
        }

        void LandingMarks(float age)
        {
            // Reuse the black spatter sprites as short outward strokes along the paper edges.
            for (int i=0; i<16; i++)
            {
                var mark = drops[i];
                int pair = i/2;
                float side = i%2==0 ? -1 : 1;
                float u = (age-.012f*(pair%3))/.235f;
                bool visible = u>=0 && u<1;
                mark.gameObject.SetActive(visible);
                if (!visible) continue;
                float y = pair<3 ? -.72f : pair<6 ? -4.5f : -8.3f;
                float slope = .63f-.38f*(pair%3)-pair*.088f;
                var axis = new Vector3(side,slope).normalized;
                float reach = 1-Pow(1-u,3);
                Vector3 edge = sheet.TransformPoint(new Vector3(side*8.95f,y));
                mark.SetPositionAndRotation(edge+axis*(.18f+reach*(1.25f+.28f*(pair%3))),
                    Quaternion.Euler(0,0,Atan2(axis.y,axis.x)*Rad2Deg));
                mark.localScale = new Vector3((pair%3==1 ? 1.1f : .65f)*(1-u*u),.1f*(1-u),1);
            }
        }

        // Use the gameplay framing calculation with a fixed focus instead of a Cinemachine brain.
        void FrameDesk()
        {
            float angle = tilt * Deg2Rad, half = fieldOfView * Deg2Rad * .5f;
            float size = view.orthographicSize * Max(1, 1.53f / view.aspect);
            float distance = size * (1 / Tan(half) + Sin(angle));
            float top = Cos(angle) * Tan(angle + half) - Sin(angle);
            float bottom = Cos(angle) * Tan(angle - half) - Sin(angle);
            var focus = originalFocus - Vector3.up * ((top + bottom) * distance * .5f);
            var rotation = Quaternion.Euler(-tilt, 0, 0);
            focus += new Vector3(Sin(Time.unscaledTime * 107), Cos(Time.unscaledTime * 83)) * shake;
            view.fieldOfView = fieldOfView;
            transform.SetPositionAndRotation(focus - rotation * Vector3.forward * (distance * (1 - punch)), rotation);
        }

        Vector3 Stand(int i) => centers[i] - choices[i].transform.right * (hit[i].extents.x + .46f);

        int Pick(Vector2 point)
        {
            Ray ray = view.ScreenPointToRay(point);
            for (int i = 0; i < choices.Length; i++)
            {
                var tr = choices[i].transform;
                if (new Plane(tr.forward, tr.position).Raycast(ray, out float distance))
                {
                    // Keep the hit area fixed while the text springs in and out.
                    var p = hitSpace[i].MultiplyPoint3x4(ray.GetPoint(distance));
                    p.z = hit[i].center.z;
                    if (hit[i].Contains(p)) return i;
                }
            }
            return entry.Contains(ray) ? NameChoice : -1;
        }

        void Update()
        {
            var mouse = Mouse.current;
            bool down = mouse != null && mouse.leftButton.isPressed;
            bool click = (down && !held) || (mouse != null && mouse.leftButton.wasPressedThisFrame);
            held = down;
            if (busy) return;
            FrameDesk();
            if (settings && settings.IsOpen)
            {
                if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) settings.Close();
                return;
            }

            var keys = Keyboard.current;
            int next = selected;

            if (mouse != null && (mouse.delta.ReadValue() != Vector2.zero || click || Time.frameCount < 3 || !pointerSeen))
            {
                pointerSeen = true;
                next = Pick(mouse.position.ReadValue());
            }
            if (entry.Focused)
            {
                if (click && next != NameChoice) entry.Blur();
                else if (entry.HandleKeys(keys)) next = 0;
            }
            else if (keys != null)
            {
                if (keys.downArrowKey.wasPressedThisFrame) next = (next+1)%4;
                if (keys.upArrowKey.wasPressedThisFrame) next = next < 0 ? NameChoice : (next+3)%4;
                click |= keys.enterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame;
            }
            if (next != selected) Highlight(next);
            AnimateHover();
            if (click && selected >= 0)
            {
                if (selected == NameChoice) entry.Focus();
                else if (selected != 0 || entry.ValidateStart())
                {
                    entry.ClearFeedback();
                    StartCoroutine(Extract(selected));
                    return;
                }
            }
            if (selected == NameChoice || entry.Speaking || (entry.Focused && selected < 0))
                RunTo(entry.Stand);
            else if (selected >= 0) RunTo(Stand(selected));
            else Idle();
            entry.Tick(actor.transform.position, selected == NameChoice);
        }
        void LateUpdate() => hands?.Tick();
        void OnDisable() => entry?.Blur();
        bool pointerSeen, held;

        void Highlight(int index)
        {
            if (index >= 0 && index < choices.Length && index != selected)
                bounces[index].Play();
            selected = index;
            if (index >= 0) previous = index;
        }

        void AnimateHover()
        {
            // Exact damped spring step. Carry momentum through quick pointer reversals.
            float dt = Time.unscaledDeltaTime;
            float c = Cos(28*dt), s = Sin(28*dt), decay = Exp(-17*dt);
            for (int i=0; i<choices.Length; i++)
            {
                float goal = i==selected ? hoverScale-1 : 0;
                float a = expansion[i]-goal, b = (speed[i]+17*a)/28;
                float value = decay*(a*c+b*s);
                speed[i] = 28*decay*(b*c-a*s)-17*value;
                expansion[i] = goal+value;
                if (Abs(value)<.0001f && Abs(speed[i])<.002f)
                {
                    expansion[i]=goal;
                    speed[i]=0;
                }
                choices[i].transform.localScale = Vector3.Scale(baseScale[i], bounces[i].Scale()) * (1+expansion[i]);
            }
        }

        bool RunTo(Vector3 target)
        {
            var tr = actor.transform;
            var delta = target - tr.position;
            float dt = Time.unscaledDeltaTime;
            if (delta.sqrMagnitude < .0001f) { Idle(); return true; }
            tr.position = Vector3.MoveTowards(tr.position, target, dt * 9.5f);
            actor.StepWalk(PlayerState.Move, delta, dt * 1.42f);
            float swing = Sin(Time.unscaledTime * 26);
            Pose(.085f * Abs(swing), -delta.normalized.x * 9, .04f * swing,
                new Vector3(-.25f, .14f*swing), new Vector3(.25f, -.14f*swing));
            return false;
        }

        void Idle()
        {
            actor.StepWalk(PlayerState.Idle, previous < 0 ? Vector2.down : new Vector2(1,-1), 0);
            float bob = Sin(Time.unscaledTime * 4) * .026f;
            Pose(bob, 0, bob, new Vector3(-.26f,-.09f), new Vector3(.27f,-.09f));
        }

        void Pose(float height, float roll, float stretch, Vector3 left, Vector3 right)
        {
            var body = actor.Body.transform;
            body.localPosition = Vector3.up * height;
            body.localRotation = Quaternion.Euler(0,0,roll);
            body.localScale = Vector3.Scale(restScale, new Vector3(1-stretch*.6f, 1+stretch, 1));
            actor.LeftHand.localPosition = left + Vector3.up * height;
            actor.RightHand.localPosition = right + Vector3.up * height;
        }

        // Sample each glyph from its untouched mesh so the pull is independent of frame rate.
        void LiftLetters(TextMeshPro text, TMP_MeshInfo[] original, Vector3 point, float t)
        {
            var info = text.textInfo;
            Vector3 end = text.transform.InverseTransformPoint(point);
            for (int i=0; i<info.characterCount; ++i)
            {
                var c = info.characterInfo[i];
                if (!c.isVisible) continue;
                int m = c.materialReferenceIndex;
                float u = SmoothStep(0,1, (t - .32f*i/Max(1,info.characterCount-1))/.68f);
                for (int j=0; j<4; j++)
                {
                    int k = c.vertexIndex+j;
                    var v = original[m].vertices[k];
                    info.meshInfo[m].vertices[k] = Vector3.Lerp(v, end, u)
                        + Vector3.up * (Sin(PI*u) * (.24f + .17f*(i%2)));
                }
            }
            text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
        }

        IEnumerator Extract(int index)
        {
            busy = true;
            var label = choices[index];
            while (!RunTo(Stand(index))) { AnimateHover(); yield return null; }
            Highlight(-1);
            label.color = Color.black;
            label.ForceMeshUpdate();
            var original = label.textInfo.CopyMeshInfoVertexData();
            var home = actor.transform.position;
            var anchor = centers[index];
            var grip = anchor + new Vector3(-.32f,.14f);
            var near = grip - Vector3.right * .4f;
            actor.StepWalk(PlayerState.Idle, Vector2.right, 0);
            for (float s=0; s<1; s+=Time.unscaledDeltaTime/.21f)
            {
                float t = SmoothStep(0,1,s);
                AnimateHover();
                actor.transform.position = Vector3.Lerp(home,near,t);
                Pose(-.13f*t,-24*t,-.22f*t,new Vector3(.19f,.1f),new Vector3(.4f,.06f));
                yield return null;
            }
            for (int i=0; i<choices.Length; i++)
            {
                choices[i].transform.localScale = baseScale[i];
                bounces[i] = default;
                speed[i] = expansion[i] = 0;
            }
            var lifted = home + new Vector3(.46f,.68f);
            for (float s=0; s<1; s+=Time.unscaledDeltaTime/.56f)
            {
                float t = s*s;
                var hand = Vector3.Lerp(grip,lifted,t) + Vector3.right * (.038f*Sin(54*s)*s);
                actor.transform.position = Vector3.Lerp(near,home,t);
                Pose(-.13f+.22f*t, -24+46*t, -.22f+.34f*t, new Vector3(.18f,.13f+.24f*t),
                    hand-actor.transform.position-Vector3.up*(.09f+.22f*t));
                fx.StretchInk(anchor,hand-anchor);
                LiftLetters(label,original,hand,s);
                Orb(hand,.08f+.56f*s,1+.12f*Sin(s*25));
                punch = .075f*t;
                FrameDesk();
                yield return null;
            }
            label.enabled = false;
            fx.BreakInk();
            actor.transform.position = home;
            actor.StepWalk(PlayerState.Idle, Vector2.down, 0);
            var windup = home + new Vector3(-.46f,.93f);
            for (float t=0; t<1; t+=Time.unscaledDeltaTime/.39f)
            {
                var hand = Vector3.Lerp(lifted,windup,SmoothStep(0,1,t)) + Vector3.up*(.44f*Sin(PI*t));
                float hop = .34f*Sin(PI*t);
                Pose(hop, 17+15*t,.13f-.26f*t, hand-home-Vector3.up*hop, new Vector3(.39f,.1f));
                Orb(hand,.7f+.1f*Sin(PI*t),1);
                fx.Burst(anchor,t,1.55f,blackInk:true);
                shake = .065f*Max(0,1-4*t);
                FrameDesk();
                yield return null;
            }
            fx.Clear();
            shake = 0;
            var launch = home + new Vector3(.35f,.37f,-.5f);
            for (float t=0; t<1; t+=Time.unscaledDeltaTime/.12f)
            {
                var hand = Vector3.Lerp(windup,launch,t*t);
                Pose(.12f*t,32-55*t,.14f*t,hand-home-Vector3.up*.12f*t,new Vector3(.34f,-.16f));
                Orb(hand,.72f,1-.18f*t);
                yield return null;
            }

            // The projectile travels in depth. Its apparent size increases through perspective.
            for (float t=0; t<1; t+=Time.unscaledDeltaTime/.39f)
            {
                punch = .075f*(1-t);
                FrameDesk();
                var lens = transform.position + transform.forward*3.3f;
                var pos = Vector3.Lerp(launch,lens,t) + transform.up * (1.55f*Sin(PI*t));
                Orb(pos,.72f+.17f*t,1+.18f*Sin(PI*t));
                Pose(.12f-.16f*t,-23+23*t,.14f-.2f*t,new Vector3(.32f,.27f-.4f*t),new Vector3(.28f,-.15f));
                yield return null;
            }
            yield return LensImpact();
            yield return new WaitForSecondsRealtime(.2f);
            if (index == 0)
            {
                string startScene = TutorialRecord.Done ? gameScene : cutsceneScene;
                if (Application.CanStreamedLevelBeLoaded(startScene))
                {
                    SceneLoader.Load(startScene);
                    yield break;
                }
                Debug.LogError("Missing title destination: " + startScene, this);
            }
            if (index == 2)
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
                yield break;
            }
            label.enabled = true;
            label.color = ink[index];
            label.ForceMeshUpdate();
            Idle();
            if (index == 1) OpenSettings();
            for (float t=1; t>0; t-=Time.unscaledDeltaTime/.26f)
            {
                Splash(t, false);
                yield return null;
            }
            foreach (var d in drops) d.gameObject.SetActive(false);
            ball.gameObject.SetActive(false);
            pointerSeen = false;
            busy = false;
        }

        void OpenSettings()
        {
            if (!settings)
            {
                if (!EventSystem.current)
                    new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
                var canvas = new GameObject("Settings",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
                canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = canvas.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920,1080);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
                settings = Instantiate(settingsPrefab,canvas.transform,false);
            }
            settings.Open();
        }

        void CreateInk()
        {
            const int n = 64;
            texture = new Texture2D(n,n,TextureFormat.RGBA32,false) {filterMode=FilterMode.Point};
            for (int y=0;y<n;y++)
            for (int x=0;x<n;x++)
            {
                float dx=x-31.5f, dy=y-31.5f;
                texture.SetPixel(x,y,dx*dx+dy*dy < 1024 ? Color.white : Color.clear);
            }
            texture.Apply();
            dot = Sprite.Create(texture,new Rect(0,0,n,n),Vector2.one*.5f,n,0,SpriteMeshType.FullRect);
            CreateBlot();
            Transform Make(string title, int order, Color color)
            {
                var sr = new GameObject(title).AddComponent<SpriteRenderer>();
                sr.transform.SetParent(stage,false);
                sr.sprite = dot;
                sr.sortingOrder = order;
                sr.color = color;
                sr.gameObject.SetActive(false);
                return sr.transform;
            }
            ball = Make("Ink Orb",110,Color.white);
            orb = ball.GetComponent<SpriteRenderer>();
            int side = inkOrb.height;
            for (int i=0; i<orbFrames.Length; i++)
                orbFrames[i] = Sprite.Create(inkOrb,new Rect(side*i,0,side,side),Vector2.one*.5f,
                    side-2,0,SpriteMeshType.FullRect);
            for (int i=0;i<drops.Length;i++) drops[i]=Make("Spatter",109,Color.black);
        }

        void Orb(Vector3 point,float size,float stretch)
        {
            ball.gameObject.SetActive(true);
            orb.sprite = orbFrames[FloorToInt(Time.unscaledTime*12)%orbFrames.Length];
            orb.color = Color.white;
            ball.SetPositionAndRotation(point,transform.rotation);
            ball.localScale = new Vector3(size/stretch,size*stretch,1);
        }

        // A solid centre with uneven fingers of ink. Keep the silhouette pixel-sharp on the lens.
        void CreateBlot()
        {
            const int n = 192;
            var pixels = new Color32[n*n];
            for (int y=0; y<n; y++)
            for (int x=0; x<n; x++)
            {
                float dx=(2*x+1-n)/(float)n, dy=(2*y+1-n)/(float)n;
                float a=Atan2(dy,dx);
                float edge=.56f+.065f*Sin(5*a)+.045f*Cos(9*a)+.024f*Sin(23*a);
                float fingers=Pow(Max(0,Cos(13*a+1.6f*Sin(4*a))),6);
                edge+=fingers*(.25f+.08f*Sin(7*a));
                if (dx*dx+dy*dy<edge*edge) pixels[y*n+x]=new Color32(255,255,255,255);
            }
            blotTexture = new Texture2D(n,n,TextureFormat.RGBA32,false) { filterMode=FilterMode.Point };
            blotTexture.SetPixels32(pixels);
            blotTexture.Apply(false,true);
            blot = Sprite.Create(blotTexture,new Rect(0,0,n,n),Vector2.one*.5f,n,0,SpriteMeshType.FullRect);
        }

        IEnumerator LensImpact()
        {
            orb.sprite = blot;
            orb.color = Color.black;
            const float duration = .46f;
            for (float age=0; age<duration; age+=Min(.035f,Time.unscaledDeltaTime))
            {
                // Kick immediately, then recoil. Draw the ink after moving the camera so it sticks to the glass.
                float kick = Pow(1-Clamp01(age/.30f),2);
                punch = .115f*kick*Cos(38*age);
                FrameDesk();
                transform.Translate(new Vector3(.21f*Sin(95*age),-.32f*Cos(78*age),0)*kick,Space.Self);
                transform.Rotate(0,0,1.85f*kick*Cos(58*age),Space.Self);
                Splash(age/duration,true);
                yield return null;
            }
            punch = shake = 0;
            FrameDesk();
            Splash(1,true);
        }

        void Splash(float t, bool impact)
        {
            float half = Tan(view.fieldOfView*Deg2Rad*.5f);
            float diagonal = half*Sqrt(1+view.aspect*view.aspect);
            Vector3 center = transform.position+transform.forward;
            // Let the first spray read against the desk before the heavier ink floods the corners.
            float flood = SmoothStep(0,1,(t-.25f)/.75f);
            float start = impact ? half*(.58f+.39f*(1-Pow(1-t,6))) : half*Min(1,t*4);
            float radius = Lerp(start,diagonal*2.55f,flood);
            ball.SetPositionAndRotation(center,transform.rotation);
            ball.localScale = Vector3.one*(2*radius);
            for (int i=0; i<drops.Length; ++i)
            {
                var d=drops[i];
                float u=Clamp01((t-.028f*(i%5))*(2.3f+.19f*(i%4)));
                d.gameObject.SetActive(u>0 && t<1);
                if (u<=0 || t>=1) continue;
                float angle=i*137.508f*Deg2Rad;
                float x=Cos(angle), y=Sin(angle);
                // Measure to the actual viewport edge in this direction, including on ultrawide screens.
                float edge=half/Max(Abs(x)/view.aspect,Abs(y));
                float travel=1-Pow(1-u,3);
                bool jet=i%4==0;
                float reach=jet ? .78f : .64f+.075f*(i%7);
                float dist=Lerp(.21f*half,reach*edge,travel);
                var offset=new Vector3(x*dist,y*dist-.13f*half*u*u,0);
                var axis=transform.rotation*Quaternion.Euler(0,0,angle*Rad2Deg-90);
                d.SetPositionAndRotation(center+transform.rotation*offset,axis);
                float width=half*(jet ? .105f : .036f+.035f*(i%6))*Min(1,9*u);
                float length=jet ? width+edge*.65f*Sin(PI*u) : width*(1+2.7f*(1-u)*(1-u));
                d.localScale=new Vector3(width,length,1);
            }
        }

        void OnDestroy()
        {
            if (stage) { fx?.Dispose(); Destroy(stage.gameObject); }
            if (dot) Destroy(dot);
            if (blot) Destroy(blot);
            if (blotTexture) Destroy(blotTexture);
            foreach (var frame in orbFrames) if (frame) Destroy(frame);
            if (texture) Destroy(texture);
        }
    }
}

