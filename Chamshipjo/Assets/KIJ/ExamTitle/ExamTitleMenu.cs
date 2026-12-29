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
        [SerializeField] TextMeshPro[] choices;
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
        PlayerVisual actor;
        SettingsUI settings;
        HookPresentation fx;
        readonly Bounds[] hit = new Bounds[3];
        readonly Vector3[] centers = new Vector3[3];
        readonly Color[] ink = new Color[3];
        readonly Transform[] drops = new Transform[32];
        Transform ball, shine, underline;
        Sprite dot;
        Texture2D texture;
        Vector3 originalFocus, restScale;
        float punch, shake;
        int selected = -1, previous = -1;
        bool busy;

        void Start()
        {
            view = GetComponent<Camera>();
            originalFocus = transform.position;
            originalFocus.z = 0;
            view.orthographic = false;
            FrameDesk();
            stage = new GameObject("Title performance").transform;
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
            }
            actor.transform.position = Stand(0) + Vector3.left * 1.65f;
            Idle();
            CreateInk();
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
                    var p = tr.InverseTransformPoint(ray.GetPoint(distance));
                    p.z = hit[i].center.z;
                    if (hit[i].Contains(p)) return i;
                }
            }
            return -1;
        }

        void Update()
        {
            if (busy) return;
            FrameDesk();
            if (settings && settings.IsOpen)
            {
                if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) settings.Close();
                return;
            }
            var mouse = Mouse.current;
            var keys = Keyboard.current;
            int next = selected;
            bool click = mouse != null && mouse.leftButton.wasPressedThisFrame;
            if (mouse != null && (mouse.delta.ReadValue() != Vector2.zero || click || Time.frameCount < 3 || !pointerSeen))
            {
                pointerSeen = true;
                next = Pick(mouse.position.ReadValue());
            }
            if (keys != null)
            {
                if (keys.downArrowKey.wasPressedThisFrame) next = (next+1)%3;
                if (keys.upArrowKey.wasPressedThisFrame) next = next < 0 ? 2 : (next+2)%3;
                click |= keys.enterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame;
            }
            if (next != selected) Highlight(next);
            if (selected < 0) { Idle(); return; }
            if (click) StartCoroutine(Extract(selected));
            else RunTo(Stand(selected));
        }
        bool pointerSeen;

        void Highlight(int index)
        {
            if (selected >= 0) choices[selected].color = ink[selected];
            selected = index;
            underline.gameObject.SetActive(index >= 0);
            if (index < 0) return;
            var label = choices[index];
            label.color = new Color32(158, 37, 41, 255);
            underline.SetPositionAndRotation(centers[index] - label.transform.up * hit[index].extents.y, label.transform.rotation);
            underline.localScale = new Vector3(hit[index].size.x - .42f, .065f, 1);
            previous = index;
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
            while (!RunTo(Stand(index))) yield return null;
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
                actor.transform.position = Vector3.Lerp(home,near,t);
                Pose(-.13f*t,-24*t,-.22f*t,new Vector3(.19f,.1f),new Vector3(.4f,.06f));
                yield return null;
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
                fx.Burst(anchor,t,1.55f,true);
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
                var lens = transform.position + transform.forward*.95f;
                var pos = Vector3.Lerp(launch,lens,t) + transform.up * (1.55f*Sin(PI*t));
                Orb(pos,.72f+.17f*t,1+.18f*Sin(PI*t));
                Pose(.12f-.16f*t,-23+23*t,.14f-.2f*t,new Vector3(.32f,.27f-.4f*t),new Vector3(.28f,-.15f));
                yield return null;
            }
            punch = 0;
            FrameDesk();
            shine.gameObject.SetActive(false);
            for (float t=0; t<1; t+=Time.unscaledDeltaTime/.27f)
            {
                Splash(t, true);
                yield return null;
            }
            Splash(1, true);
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
                Splash(t);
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
            underline = Make("Red pencil",4,new Color32(176,37,36,255));
            ball = Make("Ink",110,Color.black);
            shine = Make("Reflection",111,new Color32(180,179,196,255));
            for (int i=0;i<drops.Length;i++) drops[i]=Make("Spatter",109,Color.black);
        }

        void Orb(Vector3 point,float size,float stretch)
        {
            ball.gameObject.SetActive(true);
            ball.SetPositionAndRotation(point,transform.rotation);
            ball.localScale = new Vector3(size/stretch,size*stretch,1);
            shine.gameObject.SetActive(true);
            shine.SetPositionAndRotation(point+transform.rotation*new Vector3(-.18f,.23f,-.01f)*size,
                transform.rotation * Quaternion.Euler(0,0,38));
            shine.localScale = new Vector3(.24f*size,.11f*size,1);
        }

        void Splash(float t, bool impact = false)
        {
            float half = Tan(view.fieldOfView*Deg2Rad*.5f);
            float radius = half*Sqrt(1+view.aspect*view.aspect);
            Vector3 center = transform.position+transform.forward;
            float spread = 1-Pow(1-t,3);
            ball.SetPositionAndRotation(center,transform.rotation);
            ball.localScale = Vector3.one * (2.3f*radius*spread + .9f*(impact ? 1 : Min(1,t*10)));
            for(int i=0;i<drops.Length;i++)
            {
                var d = drops[i];
                float u = Clamp01(t*2-i%5*.055f);
                var axis = transform.rotation*Quaternion.Euler(0,0,i*137.508f);
                float dist = radius*(.53f+.088f*(i%7))*(1-Pow(1-u,3));
                d.gameObject.SetActive(u>0);
                d.SetPositionAndRotation(center+axis*Vector3.up*dist,axis);
                float width = radius*u*(.09f+.07f*(i%4));
                d.localScale = new Vector3(width,width*(1.3f+i%3),1);
            }
        }

        void OnDestroy()
        {
            if (stage) { fx?.Dispose(); Destroy(stage.gameObject); }
            if (dot) Destroy(dot);
            if (texture) Destroy(texture);
        }
    }
}

