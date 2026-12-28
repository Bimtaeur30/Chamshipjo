using Exam;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using static UnityEngine.Mathf;

namespace KTJ
{
    [DefaultExecutionOrder(20)]
    public sealed class QuestionHookPickup : MonoBehaviour
    {
        [SerializeField] ExamSheet sheet;
        [SerializeField] Player player;
        [SerializeField] Shader glyphShader;
        [SerializeField] TMP_FontAsset cartoon;

        enum Phase { Hidden, Ready, Pull, Recoil, Reveal }
        Phase phase;
        PlayerWeaponController weapons;
        PlayerVisual visual;
        PlayerInputReader input;
        Rigidbody2D body;
        CinemachineCamera rig;
        HookPresentation fx;
        TMP_Text passage;
        TMP_CharacterInfo printed;
        readonly Vector3[] corners = new Vector3[4];
        int glyphIndex, hits, lastBeat, startFrame;
        float lastPull, age, pulse, savedTimeScale, savedSize;
        Vector3 mark, stance, landing, cameraOrigin, bodyScale;
        float side;
        bool directionVisible;
        const float Beat = .53f;
        internal DriveWeapon Hook { get; private set; }
        internal bool Collected { get; private set; }
        internal bool Active => phase is Phase.Pull or Phase.Recoil or Phase.Reveal;
        bool InReach => sheet.IsQuestionReady && Vector2.Distance(player.transform.position,mark) <= 1.35f;

        void Awake()
        {
            weapons = player.GetComponent<PlayerWeaponController>();
            visual = player.GetComponent<PlayerVisual>();
            body = player.GetComponent<Rigidbody2D>();
            input = player.GetComponent<PlayerInputReader>();
            rig = sheet.GetComponentInChildren<CinemachineCamera>(true);
            Hook = weapons.Grapple;
        }

        void OnEnable()
        {
            weapons.HookPickup = this;
            Hook.SetSymbol(true);
            sheet.ExamStarted += ResetPickup;
            sheet.QuestionShown += Place;
            sheet.AnswerConfirmed += OnAnswerConfirmed;
        }

        void OnDisable()
        {
            sheet.ExamStarted -= ResetPickup;
            sheet.QuestionShown -= Place;
            sheet.AnswerConfirmed -= OnAnswerConfirmed;
            if (player && weapons && Hook)
            {
                Restore();
                weapons.HookPickup = null;
                Hook.SetSymbol(false);
            }
            fx?.Dispose();
            fx = null;
        }

        void ResetPickup()
        {
            Restore();
            Collected = false;
            weapons.LockHook();
            fx?.Clear();
        }

        void Place(int index)
        {
            ResetPickup();
            passage = sheet.CurrentBlock.Passage;
            passage.ForceMeshUpdate();
            for (int i = passage.textInfo.characterCount - 1; i >= 0; i--)
            {
                var glyph = passage.textInfo.characterInfo[i];
                if (!glyph.isVisible || glyph.character != '?') continue;
                mark = passage.transform.TransformPoint((glyph.bottomLeft + glyph.topRight) * .5f);
                glyphIndex = glyph.index;
                printed = glyph;
                fx ??= new HookPresentation(transform,glyph.fontAsset,cartoon,glyphShader);
                Enter(Phase.Ready);
                return;
            }
        }

        void OnAnswerConfirmed(AnswerResult result)
        {
            if (Collected) return;
            Restore();
            fx?.Clear();
        }

        void Enter(Phase next)
        {
            phase = next;
            age = 0;
        }

        public bool TryStart()
        {
            if (phase != Phase.Ready || !InReach) return false;
            startFrame = Time.frameCount;
            hits = 0;
            lastBeat = -1;
            lastPull = -1;
            pulse = 0;
            stance = player.transform.position;
            side = stance.x > mark.x ? 1 : -1;
            bodyScale = visual.Body.transform.localScale;
            directionVisible = visual.Direction.enabled;
            visual.Direction.enabled = false;
            weapons.Current.gameObject.SetActive(false);
            visual.ResetHands();
            visual.ResetWalk();
            visual.Show(PlayerState.Idle,false);
            passage.ForceMeshUpdate();
            var mesh = passage.textInfo.meshInfo[printed.materialReferenceIndex];
            System.Array.Copy(mesh.vertices,printed.vertexIndex,corners,0,4);
            Enter(Phase.Pull);
            return true;
        }

        void Update()
        {
            if (phase == Phase.Hidden) return;
            age += Time.unscaledDeltaTime;
            switch (phase)
            {
                case Phase.Ready:
                    fx.Mark(mark, InReach && player.State != PlayerState.Dead, age, sheet.QuestionArea);
                    break;
                case Phase.Pull:
                    Pull();
                    break;
                case Phase.Recoil:
                    Recoil();
                    break;
                case Phase.Reveal:
                    Reveal();
                    break;
            }
        }

        void Pull()
        {
            if (age >= 5f)
            {
                Restore();
                Enter(Phase.Ready);
                return;
            }
            int beat = FloorToInt(age/Beat);
            float cursor = PingPong(age/Beat,1)*2-1;
            pulse = MoveTowards(pulse,0,Time.unscaledDeltaTime*4.5f);
            if (Time.frameCount != startFrame && input.Grab && lastBeat != beat)
            {
                if (Abs(cursor) <= 11f/36f)
                {
                    lastBeat = beat;
                    pulse = 1;
                    lastPull = age;
                    hits++;
                    weapons.Feedback.Burst(mark,Vector2.up,Color.yellow,.3f);
                }
                else pulse = -.5f;
            }
            float elapsed = age-lastPull;
            float snap = SmoothStep(0,1,elapsed/.055f)*Exp(-Max(0,elapsed-.085f)*11);
            float brace = Pow(1-Abs(cursor),2);
            float tug = (.22f+.065f*hits)*snap + hits*.055f;
            float shake = Sin(age*94)*(.015f*hits+.02f*brace);
            fx.Burst(mark,elapsed/.34f,.56f+.18f*hits);
            var offset = new Vector3(side*tug*.32f+shake,tug*.76f);
            // Stretch the printed character from its baseline without disturbing adjacent text.
            var mesh = passage.textInfo.meshInfo[printed.materialReferenceIndex];
            for (int i=0; i<4; i++)
                mesh.vertices[printed.vertexIndex+i] = corners[i] +
                    passage.transform.InverseTransformVector(offset) * (i==1 || i==2 ? 1 : .2f);
            passage.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
            var grip = mark + offset + Vector3.down*.08f;
            Vector3 lean = new Vector3(side*(.42f+tug*.63f-.12f*brace),-.32f-.10f*brace);
            Vector3 pose = Vector3.Lerp(stance,grip+lean,SmoothStep(0,1,age/.14f));
            Pose(pose,-side*(9+74*tug-16*brace),1-.21f*brace+.19f*snap,
                grip+Vector3.left*.115f,grip+Vector3.right*.115f);
            var barPos = mark+Vector3.down*1.24f;
            var area = sheet.QuestionArea;
            barPos.x = Clamp(barPos.x,area.xMin+1.7f,area.xMax-1.7f);
            fx.Timing(barPos,cursor,hits,pulse);
            if (hits == 3 && elapsed >= .085f) Release(pose);
        }

        void Release(Vector3 pose)
        {
            // Only remove the ink on success. Preserve line breaks and the original glyph advance.
            passage.text = passage.text.Remove(glyphIndex,1).Insert(glyphIndex,"<color=#00000000>?</color>");
            Collected = true;
            fx.Clear();
            stance = pose;
            Rect area = player.GetComponent<PlayerMovement>().Area;
            landing = pose + new Vector3(side*1.85f,-1.12f);
            landing.x = Clamp(landing.x,area.xMin+.5f,area.xMax-.5f);
            landing.y = Clamp(landing.y,area.yMin+.5f,area.yMax-.5f);
            savedTimeScale = Time.timeScale;
            cameraOrigin = rig.transform.position;
            savedSize = rig.Lens.OrthographicSize;
            Time.timeScale = 0;
            Enter(Phase.Recoil);
            Recoil();
        }

        void Recoil()
        {
            // A brief catch, a fast launch, then two progressively shorter contacts.
            float flight = Clamp01((age-.085f)/.405f);
            float bounce = Clamp01((age-.49f)/.24f);
            float recover = SmoothStep(0,1,(age-.71f)/.27f);
            float hit = Exp(-Abs(age-.49f)*32);
            float hop = 4*flight*(1-flight)*.98f + bounce*(1-bounce)*1.12f;
            float travel = 1-Pow(1-flight,2);
            Vector3 pos = Vector3.Lerp(stance,landing,travel)+Vector3.up*hop;
            float roll = -side*(Lerp(43,102,flight)-26*Sin(bounce*PI))*(1-recover);
            float squash = 1+.23f*Sin(flight*PI)-.36f*hit-.18f*Exp(-Abs(age-.73f)*31);
            var prize = Vector3.Lerp(mark+Vector3.up*.22f,pos+new Vector3(-side*.44f,.26f),travel);
            prize.y += Sin(flight*PI)*.35f;
            Pose(pos,roll,squash,pos+new Vector3(side*.31f,.1f),prize+Vector3.down*.15f);
            fx.Display(prize,1+.42f*Exp(-age*14),side*24*Sin(flight*PI));
            if (age < .49f) fx.Burst(mark,age/.47f,1.65f);
            else fx.Burst(landing+Vector3.down*.24f,(age-.49f)/.34f,.85f);
            float kick = .15f*Exp(-age*12)+.07f*hit;
            rig.transform.position = cameraOrigin + Jolt(age,kick);
            rig.Lens.OrthographicSize = savedSize*(1-.085f*Exp(-age*9));
            if (age < 1) return;
            body.position = landing;
            player.transform.position = landing;
            Enter(Phase.Reveal);
        }

        static Vector3 Jolt(float t, float amplitude) =>
            new Vector3(Sin(t*111),Cos(t*93),0)*amplitude;

        void Reveal()
        {
            // Crouch first. The prize, hands, light and lens all hit on the same beat.
            float strike = age-.18f;
            float crouch = Sin(PI*Clamp01(age/.18f));
            float up = Clamp01(strike/.145f);
            float settle = Max(0,strike-.145f);
            float pop = Sin(up*PI)*.24f + .12f*Sin(settle*25)*Exp(-settle*8);
            float exit = SmoothStep(0,1,(age-1.13f)/.34f);
            float zoom = SmoothStep(0,1,age/.31f)*(1-exit);
            float punch = Exp(-Abs(strike-.13f)*14);
            Vector3 target = new Vector3(landing.x,landing.y+.44f,cameraOrigin.z);
            rig.transform.position = Vector3.Lerp(cameraOrigin,target,zoom) + Jolt(age,.052f*punch);
            rig.Lens.OrthographicSize = Lerp(savedSize,1.75f,zoom)-.21f*punch;
            float lift = 1-Pow(1-up,3);
            Vector3 pos = landing + Vector3.up*(.1f*pop-.11f*crouch+.12f*Sin(PI*Clamp01(strike/.37f)));
            Vector3 hand = pos + Vector3.up*(.08f+(.4f*lift+.25f*pop)*(1-exit));
            Pose(pos,side*crouch*12,1-.26f*crouch+.72f*pop,hand+Vector3.left*.20f,hand+Vector3.right*.20f);
            Vector3 prize = pos+new Vector3(-side*.44f*(1-lift),.26f+.70f*lift+.42f*pop);
            Vector3 aim = weapons.Current.transform.parent.right;
            Vector3 equipped = landing + aim*.68f;
            fx.Shine(pos+Vector3.up*.4f,Max(0,strike),lift*(1-exit)*(1+pop+.055f*Sin(age*12)));
            fx.Burst(pos+Vector3.up*.62f,strike/1.06f,1.76f,true);
            float angle = LerpAngle(-side*16*crouch,DriveWeapon.SymbolAngle(aim),exit);
            fx.Display(Vector3.Lerp(prize,equipped,exit),Lerp(1+.25f*lift+.7f*pop,.96f,exit),angle);
            if (age < 1.47f) return;
            Restore();
            fx.Equip(Hook.SymbolAnchor);
            weapons.EquipHook();
        }

        void Pose(Vector3 pos, float angle, float stretch, Vector3 left, Vector3 right)
        {
            var sprite = visual.Body.transform;
            sprite.SetPositionAndRotation(pos, Quaternion.Euler(0,0,angle));
            sprite.localScale = Vector3.Scale(bodyScale,new Vector3(1/stretch,stretch,1));
            visual.LeftHand.position = left;
            visual.RightHand.position = right;
        }

        void Restore()
        {
            if (phase == Phase.Pull && passage) passage.ForceMeshUpdate();
            if (phase is Phase.Recoil or Phase.Reveal)
            {
                if (rig)
                {
                    rig.transform.position = cameraOrigin;
                    rig.Lens.OrthographicSize = savedSize;
                }
                if (Time.timeScale == 0) Time.timeScale = savedTimeScale;
            }
            if (Active)
            {
                var sprite = visual.Body.transform;
                sprite.localPosition = Vector3.zero;
                sprite.localRotation = Quaternion.identity;
                sprite.localScale = bodyScale;
                visual.ResetHands();
                visual.Direction.enabled = directionVisible;
                weapons.Current.gameObject.SetActive(true);
                fx.Clear();
            }
            Enter(Phase.Hidden);
        }
    }
}
