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
        float lastPull, age, releaseDelay, savedTimeScale, savedSize;
        Vector3 mark, stance, landing, cameraOrigin, bodyScale;
        float side;
        bool directionVisible, revealed, traceApplied;
        // 문제에 필요한 글자를 뽑은 자리에 남기는 옅은 자국.
        const string Trace = "#00000080";
        const float Beat = .53f;
        internal const float HitRadius = 11f/36f;
        const string Symbols = "?!=⊥*^";
        readonly System.Collections.Generic.HashSet<WeaponBase> unlocked = new();
        WeaponBase reward;
        SpriteRenderer relic;
        Vector3 relicScale;
        Color relicTint;
        System.Action<bool> finishRelic;
        internal bool Available(WeaponBase weapon) => weapon.Symbol == '\0' || unlocked.Contains(weapon);
        internal void Forget(WeaponBase weapon) => unlocked.Remove(weapon);
        internal bool Active => phase is Phase.Pull or Phase.Recoil or Phase.Reveal;
        /// <summary>글자를 뽑으려고 타이밍을 맞추는 동안에는 맞을 수 있다. 유물을 뽑거나 보상을 보여 주는 동안에는 맞지 않는다.</summary>
        internal bool Vulnerable => phase == Phase.Pull && !relic;
        bool InReach => sheet.IsQuestionReady && Vector2.Distance(player.transform.position,mark) <= 1.35f;

        void Awake()
        {
            weapons = player.GetComponent<PlayerWeaponController>();
            visual = player.GetComponent<PlayerVisual>();
            body = player.GetComponent<Rigidbody2D>();
            input = player.GetComponent<PlayerInputReader>();
            rig = sheet.GetComponentInChildren<CinemachineCamera>(true);
        }

        void OnEnable()
        {
            weapons.HookPickup = this;
            sheet.ExamStarted += ResetPickup;
            sheet.QuestionShown += Place;
            sheet.AnswerConfirmed += OnAnswerConfirmed;
        }

        void OnDisable()
        {
            sheet.ExamStarted -= ResetPickup;
            sheet.QuestionShown -= Place;
            sheet.AnswerConfirmed -= OnAnswerConfirmed;
            if (player && weapons)
            {
                Restore();
                weapons.HookPickup = null;
            }
            fx?.Dispose();
            fx = null;
        }

        void ResetPickup()
        {
            Restore();
            unlocked.Clear();
            weapons.ResetWeapons();
        }

        void Place(int index)
        {
            Restore();
            reward = null;
            string letter = sheet.CurrentQuestion.weaponLetter;
            traceApplied = false;
            bool ownLetter = !string.IsNullOrEmpty(letter);
            if (ownLetter)
            {
                // 문제에 정해진 무기만 나온다. 이미 가지고 있으면 뽑을 글자가 없다.
                var candidate = weapons.FindWeapon(letter[0]);
                if (candidate && !Available(candidate)) reward = candidate;
            }
            else for (int i = 0; i < Symbols.Length; i++)
            {
                var candidate = weapons.FindWeapon(Symbols[(index+i)%Symbols.Length]);
                if (!candidate || Available(candidate)) continue;
                reward = candidate;
                break;
            }
            if (!reward) return;
            passage = sheet.CurrentBlock.Passage;
            passage.ForceMeshUpdate();
            fx ??= new HookPresentation(transform, passage.font, cartoon, glyphShader);
            char symbol = reward.Symbol;
            if (symbol == '⊥' && !passage.font.HasCharacter(symbol, false, true)) symbol = 'T';
            fx.Prepare(symbol, reward);
            // Never erase an operator needed to solve an equation, unless the question is made for it.
            glyphIndex = -1;
            for (int i = passage.textInfo.characterCount - 1; i >= 0; i--)
            {
                var glyph = passage.textInfo.characterInfo[i];
                if (!glyph.isVisible || glyph.character != symbol || !(ownLetter || symbol is '?' or '!')) continue;
                printed = glyph;
                glyphIndex = glyph.index;
                break;
            }
            if (glyphIndex < 0)
            {
                // Print a separate mark in the margin without reflowing the question.
                passage = fx.PrintInMargin(passage);
                printed = passage.textInfo.characterInfo[0];
            }
            mark = passage.transform.TransformPoint((printed.bottomLeft + printed.topRight) * .5f);
            Enter(Phase.Ready);
        }

        void OnAnswerConfirmed(AnswerResult result)
        {
            Restore();
        }

        void Enter(Phase next)
        {
            phase = next;
            age = 0;
        }

        public bool TryStart()
        {
            if (phase != Phase.Ready || !InReach || weapons.Current.Busy) return false;
            passage.ForceMeshUpdate();
            var mesh = passage.textInfo.meshInfo[printed.materialReferenceIndex];
            System.Array.Copy(mesh.vertices,printed.vertexIndex,corners,0,4);
            StartPull();
            return true;
        }

        internal void FocusRelic(Vector3 point, float elapsed, bool isHeart)
        {
            fx ??= new HookPresentation(transform, sheet.CurrentBlock.Passage.font, cartoon, glyphShader);
            fx.FocusRelic(player.transform.position, point, elapsed, isHeart);
        }

        internal void ClearRelicFocus() => fx?.ClearFocus();

        internal void PullRelic(SpriteRenderer drawing, System.Action<bool> finish)
        {
            ClearRelicFocus();
            relic = drawing;
            relicScale = drawing.transform.localScale;
            relicTint = drawing.color;
            mark = drawing.transform.position;
            finishRelic = finish;
            StartPull();
        }

        internal void CancelRelic()
        {
            ClearRelicFocus();
            if (finishRelic != null) Restore();
        }

        void StartPull()
        {
            startFrame = Time.frameCount;
            hits = 0;
            lastBeat = -1;
            lastPull = -1;
            stance = player.transform.position;
            side = stance.x > mark.x ? 1 : -1;
            bodyScale = visual.Body.transform.localScale;
            directionVisible = visual.Direction.enabled;
            visual.Direction.enabled = false;
            weapons.Current.gameObject.SetActive(false);
            visual.ResetHands();
            visual.ResetWalk();
            visual.Show(PlayerState.Idle,false);
            Enter(Phase.Pull);
        }

        void Update()
        {
            if (phase == Phase.Hidden) return;
            age += Time.unscaledDeltaTime;
            switch (phase)
            {
                case Phase.Ready:
                    Vector2? tip = sheet.IsAnswerPhase && sheet.PencilTip ? (Vector2)sheet.PencilTip.position : null;
                    fx.Mark(mark, InReach && player.State != PlayerState.Dead, age, sheet.QuestionArea, tip);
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

        /// <summary>놓친 글자는 옅게 남고 처음부터 다시 뽑을 수 있다.</summary>
        internal void Drop()
        {
            Restore();
            if (glyphIndex < 0) passage.enabled = true;
            else LeaveTrace();
            Enter(Phase.Ready);
        }

        void LeaveTrace()
        {
            // 재시도할 때 같은 글자에 색상 태그를 중복 삽입하지 않는다.
            if (traceApplied || glyphIndex < 0) return;
            passage.text = passage.text.Remove(glyphIndex,1).Insert(glyphIndex,
                $"<color={Trace}>{printed.character}</color>");
            traceApplied = true;
        }

        void Pull()
        {
            if (age >= 5f)
            {
                if (relic)
                {
                    var retry = finishRelic;
                    Restore();
                    retry(false);
                    return;
                }
                Drop();
                return;
            }
            int beat = FloorToInt(age/Beat);
            float cursor = PingPong(age/Beat,1)*2-1;
            if (Time.frameCount != startFrame && input.Pull && lastBeat != beat)
            {
                bool success = Abs(cursor) <= HitRadius;
                fx.Press(age,cursor,success);
                if (success)
                {
                    lastBeat = beat;
                    lastPull = age;
                    hits++;
                    if (weapons.Sounds) weapons.Sounds.Timing(hits);
                    weapons.Feedback.Burst(mark,Vector2.up,HookPresentation.FairyWing,.3f);
                }
                else if (weapons.Sounds) weapons.Sounds.Miss();
            }
            float elapsed = age-lastPull;
            float snap = SmoothStep(0,1,elapsed/.055f)*Exp(-Max(0,elapsed-.085f)*11);
            float brace = Pow(1-Abs(cursor),2);
            float tug = (.22f+.065f*hits)*snap + hits*.055f;
            float shake = Sin(age*94)*(.015f*hits+.02f*brace);
            fx.Burst(mark,elapsed/.34f,.56f+.18f*hits,!relic);
            var offset = new Vector3(side*tug*.32f+shake,tug*.76f);
            if (relic)
            {
                relic.transform.position = mark + offset * .5f;
                relic.transform.localScale = Vector3.Scale(relicScale, new Vector3(1-.25f*tug, 1+tug*.5f, 1));
            }
            else
            {
                // The paper end stays fixed. Peak tension follows the existing timing window.
                offset += Vector3.up * (.22f * (1-cursor*cursor));
                var anchor = passage.transform.InverseTransformPoint(mark);
                anchor.y = printed.baseLine;
                fx.StretchInk(passage.transform.TransformPoint(anchor), offset);
                var lift = passage.transform.InverseTransformVector(offset);
                var mesh = passage.textInfo.meshInfo[printed.materialReferenceIndex];
                for (int i=0; i<4; i++)
                    mesh.vertices[printed.vertexIndex+i] = corners[i] + lift;
                passage.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
            }
            var grip = mark + offset + Vector3.down*.08f;
            Vector3 lean = new Vector3(side*(.42f+tug*.63f-.12f*brace),-.32f-.10f*brace);
            Vector3 pose = Vector3.Lerp(stance,grip+lean,SmoothStep(0,1,age/.14f));
            if (!relic)
            {
                // 맞을 수 있으므로 몸도 보이는 자리에 둔다.
                body.position = pose;
                player.transform.position = new Vector3(pose.x,pose.y,stance.z);
            }
            Pose(pose,-side*(9+74*tug-16*brace),1-.21f*brace+.19f*snap,
                grip+Vector3.left*.115f,grip+Vector3.right*.115f);
            fx.Timing(mark,sheet.QuestionArea,cursor,hits,age);
            if (hits == 3 && elapsed >= .085f) Release(pose);
        }

        void Release(Vector3 pose)
        {
            fx.BreakInk();
            if (!relic && glyphIndex >= 0)
            {
                LeaveTrace();
                // 재시도 성공 시에도 위로 당긴 글자를 원래 위치로 돌린다.
                passage.ForceMeshUpdate();
            }
            releaseDelay = age - lastPull;
            revealed = false;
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
            fx.FinishTiming(mark, sheet.QuestionArea, releaseDelay + age);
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
            if (relic)
            {
                relic.sortingOrder = 70;
                relic.transform.SetPositionAndRotation(prize, Quaternion.Euler(0,0,side*24*Sin(flight*PI)));
                relic.transform.localScale = relicScale * (.7f+.42f*Exp(-age*14));
            }
            else fx.Display(prize,1+.42f*Exp(-age*14),side*24*Sin(flight*PI));
            if (age < .49f) fx.Burst(mark,age/.47f,1.65f,!relic);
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
            // Hold the first full-size weapon pose for a few frames, then catch up
            // before the exit. Only the presentation clock is affected.
            const float change = .88f, peak = .075f, hold = .045f;
            float elapsed = age - change;
            float magic = elapsed - Clamp(elapsed-peak,0,hold)
                + hold*SmoothStep(0,1,(elapsed-peak-hold)/.42f);
            float brace = Sin(PI*Clamp01((magic+.13f)/.13f));
            float kick = magic < 0 ? 0 : 1-Pow(1-Clamp01(magic/peak),3);
            float decay = Max(0,magic-peak);
            float rebound = kick*Cos(decay*28)*Exp(-decay*14);
            float strike = age-.18f;
            float crouch = Sin(PI*Clamp01(age/.18f));
            float up = Clamp01(strike/.145f);
            float settle = Max(0,strike-.145f);
            float pop = Sin(up*PI)*.24f + .12f*Sin(settle*25)*Exp(-settle*8);
            float exit = SmoothStep(0,1,(age-1.62f)/.34f);
            float zoom = SmoothStep(0,1,age/.31f)*(1-exit);
            float punch = Exp(-Abs(strike-.13f)*14);
            Vector3 target = new Vector3(landing.x,landing.y+.44f,cameraOrigin.z);
            // 보상 섬광에 맞춰 흔들고, 보상 포즈가 잠시 멈춰도 진동은 계속 감쇠한다.
            float shake = elapsed < 0 ? 0 : .085f*Pow(1-Clamp01(elapsed/.22f),2);
            rig.transform.position = Vector3.Lerp(cameraOrigin,target,zoom)
                + Vector3.up*(.035f*rebound) + Jolt(elapsed,shake);
            rig.Lens.OrthographicSize = Lerp(savedSize,1.75f,zoom)-.09f*punch+.04f*brace-.12f*rebound;
            float lift = 1-Pow(1-up,3);
            Vector3 pos = landing + Vector3.up*(.1f*pop-.11f*crouch+.12f*Sin(PI*Clamp01(strike/.37f)));
            float spring = rebound-brace;
            Vector3 hand = pos + Vector3.up*(.08f+(.4f*lift+.25f*pop+.08f*spring)*(1-exit));
            Vector3 reach = Vector3.right*(.20f+.06f*spring);
            Pose(pos,side*crouch*12,1-.26f*crouch+.72f*pop+.11f*spring,hand-reach,hand+reach);
            Vector3 prize = pos+new Vector3(-side*.44f*(1-lift),.26f+.70f*lift+.42f*pop);
            prize.y += .09f*spring;
            float charge = SmoothStep(0,1,(age-.38f)/.50f);
            float collapse = SmoothStep(0,1,(age-.62f)/.26f);
            float flash = Exp(-Abs(magic)*(magic < 0 ? 16 : 42));
            fx.Shine(pos+Vector3.up*.4f,Max(0,strike),lift*(1-exit)*(1+pop+.32f*flash+.055f*Sin(age*12)));
            if (relic)
            {
                // 양손으로 높이 들어 보인 뒤 뒤로 당겼다가 던진다.
                float windup = SmoothStep(0,1,(age-1.66f)/.27f);
                float toss = Pow(Clamp01((age-1.93f)/.14f),2);
                float tilt = 18*windup - 43*toss;
                float scale = .7f + .14f*lift + .4f*pop + .12f*spring - .28f*exit;
                prize += new Vector3(-.48f*windup+1.22f*toss,.23f*lift-.43f*windup+.37f*toss);
                relic.transform.SetPositionAndRotation(prize,Quaternion.Euler(0,0,tilt-side*14*crouch));
                relic.transform.localScale = relicScale*scale;
                relic.color = Color.Lerp(relicTint,Color.white,Clamp01(lift*2-exit*1.2f));
                Vector3 grip = prize-Vector3.up*(.69f*scale);
                Vector3 spread = Vector3.right*(.15f+.13f*lift);
                Pose(pos,tilt,1-.23f*crouch+.65f*pop+.1f*spring-.18f*windup+.32f*toss,grip-spread,grip+spread);
            }
            else if (magic < 0)
            {
                fx.Display(prize,(1+.25f*lift+.7f*pop)*(1-.78f*collapse),-side*16*crouch+360*collapse);
            }
            else
            {
                if (!revealed && weapons.Sounds) weapons.Sounds.Reward();
                revealed = true;
                float grow = kick+.23f*rebound;
                float bob = .10f*Sin(magic*18)*Exp(-magic*4);
                fx.ShowWeapon(Vector3.Lerp(prize+Vector3.up*bob,landing,exit),grow*(1-exit),magic);
            }
            fx.Magic(prize, visual.LeftHand.position, visual.RightHand.position, charge, flash, magic);
            if (relic)
            {
                if (age < 2.07f) return;
                var finish = finishRelic;
                Restore();
                finish(true);
                return;
            }
            if (age < 1.96f) return;
            Restore();
            unlocked.Add(reward);
            weapons.EquipReward(reward);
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
            if (phase == Phase.Pull && !relic && passage) passage.ForceMeshUpdate();
            relic = null;
            finishRelic = null;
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
            }
            fx?.Clear();
            Enter(Phase.Hidden);
        }
    }
}
