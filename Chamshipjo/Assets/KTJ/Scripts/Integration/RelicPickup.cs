using TMPro;
using UnityEngine;
using Exam;
using Chamshipjo.Boss;
using System.Collections;

namespace KTJ
{
    public sealed class RelicPickup : MonoBehaviour
    {
        static readonly (string name, string effect)[] Info =
        {
            ("하트", "체력 1칸 회복\n유물 슬롯 소모 없음"),
            ("실내화", "이동속도 +15%"),
            ("전자시계", "대시 쿨타임 -20%"),
            ("양호실 출입증", "즉시 체력 1 회복\n(최대 3)"),
            ("30cm 자", "무기 사거리 +20%"),
            ("지우개", "피격 시 30% 확률로\n받는 피해 1칸 감소"),
            ("스프링 노트", "대시 후 1초간\n위력 +50%"),
            ("먹지", "적중 시 15% 확률로\n한 번 더 타격"),
            ("수정테이프", "오답 게이지\n충전 속도 -30%"),
            ("모범생 배지", "정답마다 위력 +10%"),
            ("정전기", "주변 연필을 계속 밀어냄"),
            ("두 번째 요정", "0.5초 뒤 위력 40%로\n공격 복제"),
            ("무거운 책가방", "위력 +100%\n이동속도 -25%"),
            ("기름 먹은 시험지", "학생 저항 -50%\n연필 관성 +100%"),
            ("고장 난 계산기", "무기 쿨타임 -50%\n공격 후 무작위 무기 교체"),
            ("양날의 사인펜", "정답과 오답 모두\n1.5초에 확정")
        };

        internal static (string name, string effect, string grade) Describe(Relic relic)
        {
            int id = (int)relic;
            string grade = RelicStyle.Tier(relic) switch
            {
                RelicTier.Heart => "회복", RelicTier.Rare => "희귀", RelicTier.Legendary => "전설",
                RelicTier.Cursed => "저주", _ => "일반"
            };
            return (Info[id].name, Info[id].effect, grade);
        }

        readonly System.Random random = new();
        const Relic Heart = 0; // Consumable offer only. Never added to the relic inventory.
        int offerCount;
        readonly bool[] destroyed = new bool[3];
        readonly Relic[] offers = new Relic[3];
        readonly SpriteRenderer[] drawings = new SpriteRenderer[3];
        readonly SpriteRenderer[] crests = new SpriteRenderer[3];
        readonly SpriteRenderer[,] glints = new SpriteRenderer[3,4];
        readonly Material[] inks = new Material[3];
        readonly TextMeshPro[] labels = new TextMeshPro[3];
        readonly TextMeshPro[] descriptions = new TextMeshPro[3];
        readonly Vector3[] points = new Vector3[3];
        ExamSheet sheet;
        BossController boss;
        Player player;
        PlayerInputReader input;
        QuestionHookPickup hook;
        TextMeshPro hint;
        SpriteMask mask;
        Sprite square;
        GameObject board;
        PaperTurn paper;
        bool damageEnabled;

        // 종이를 뒤집는 동안 요정이 비켜서는 책상. 종이 오른쪽 끝에서 바깥으로, 문제 칸 위쪽 끝에서 위로 떨어진 거리.
        static readonly Vector2 AsideMargin = new(1f, .4f);
        const float RunTime = .45f;
        PlayerVisual visual;
        Rigidbody2D body;
        Vector2 home;
        bool aside, running;
        int selected;
        float focusedAt;
        bool choosing;
        WeaponSounds Sounds => player.GetComponent<PlayerWeaponController>().Sounds;

        public void Begin(ExamSheet exam, BossController student, Player owner, Sprite[] icons, Sprite heartIcon)
        {
            if (owner.State == PlayerState.Dead) return;
            hook = owner.GetComponent<PlayerWeaponController>().HookPickup;
            if (!hook || !hook.isActiveAndEnabled || icons == null || icons.Length < Info.Length - 1)
            {
                Debug.LogError("유물 그림 또는 무기 뽑기 연결을 확인하세요.", this);
                return;
            }
            if (!SelectOffers(owner.Health, owner.Relics, icons, heartIcon)) return;
            sheet = exam;
            boss = student;
            player = owner;
            input = owner.GetComponent<PlayerInputReader>();
            visual = owner.GetComponent<PlayerVisual>();
            body = owner.GetComponent<Rigidbody2D>();
            damageEnabled = player.DamageEnabled;
            sheet.PauseTransition();
            LockPlayer();
            StartCoroutine(Draw(icons, heartIcon));
        }

        bool SelectOffers(PlayerHealth health, PlayerRelics inventory, Sprite[] icons, bool hasHeartIcon)
        {
            bool heal = hasHeartIcon && health.Current > 0 && health.Current < health.Max;
            int relicCount = inventory.Full ? 0 : offers.Length - (heal ? 1 : 0);
            offerCount = relicCount + (heal ? 1 : 0);
            System.Array.Clear(destroyed, 0, destroyed.Length);
            if (heal) offers[relicCount] = Heart;
            for (int n = 0; n < relicCount; n++)
            {
                int total = 0;
                foreach (var id in PlayerRelics.Available)
                {
                    int i = (int)id;
                    if (id == Relic.Pass && (heal || health.Current == PlayerHealth.Limit)) continue;
                    if (!RelicStyle.Icon(id, icons) || inventory.Has(id) || System.Array.IndexOf(offers, id, 0, n) >= 0) continue;
                    int weight = i <= 4 ? 10 : i <= 9 ? 6 : i <= 11 ? 3 : 5;
                    total += weight;
                    if (random.Next(total) < weight) offers[n] = id;
                }
                if (total == 0) return false;
            }
            return offerCount > 0;
        }

        void LockPlayer()
        {
            player.SetMovementEnabled(false);
            player.SetAttackEnabled(false);
            player.SetDamageEnabled(false);
        }

        /// <summary>요정이 종이를 피해 오른쪽 위 책상으로 달려간다.</summary>
        IEnumerator StepAside()
        {
            home = body.position;
            aside = true;
            player.GetComponent<PlayerWeaponController>().ShowRange(false);
            visual.Show(PlayerState.Move, false);
            // Player가 켜져 있으면 서 있는 그림으로 되돌리므로 잠시 끈다.
            player.enabled = false;
            yield return Run(new Vector2(sheet.Page.Area.xMax + AsideMargin.x,
                boss.Offset.y + sheet.QuestionArea.height*.5f + AsideMargin.y));
        }

        IEnumerator ComeBack()
        {
            yield return Run(home);
            EndAside();
        }

        void EndAside()
        {
            if (!aside) return;
            aside = running = false;
            if (!player) return;
            PlacePlayer(home);
            player.enabled = true;
        }

        IEnumerator Run(Vector2 to)
        {
            running = true;
            Vector2 from = body.position;
            for (float t = 0; t < 1; t += Time.deltaTime/RunTime)
            {
                Vector2 spot = Vector2.Lerp(from, to, t), moved = spot - body.position;
                PlacePlayer(spot);
                visual.StepWalk(PlayerState.Move, moved, Time.deltaTime);
                yield return null;
            }
            PlacePlayer(to);
            visual.StepWalk(PlayerState.Idle, Vector2.zero, 0);
            running = false;
        }

        void PlacePlayer(Vector2 position)
        {
            body.position = position;
            player.transform.position = position;
        }

        IEnumerator Turn(bool back)
        {
            StartCoroutine(StepAside());
            var hand = boss.LeftHand;
            hand.SetPose(HandPose.Back);
            Vector2 edge = boss.Offset + new Vector2(-sheet.Page.Area.width*.46f, -2.6f);
            yield return hand.MoveTo(edge, 0, .2f);
            while (running) yield return null;
            paper ??= new PaperTurn(sheet, boss);
            paper.StartTurn();
            if (Sounds) Sounds.PageTurn();
            for (float t = 0; t < 1; t += Time.deltaTime/.84f)
            {
                float turn = Mathf.SmoothStep(0, 1, t);
                paper.Animate(back ? turn : 1-turn);
                float lift = Mathf.Sin(turn*Mathf.PI);
                float x = boss.Offset.x + (edge.x-boss.Offset.x)*Mathf.Cos(turn*Mathf.PI);
                hand.Place(new Vector2(x,edge.y+lift),lift);
                yield return null;
            }
            paper.Finish(back);
            StartCoroutine(ComeBack());
            yield return hand.ReturnHome(.22f);
            while (running) yield return null;
        }

        TextMeshPro Caption(Vector3 pos, float size)
        {
            var text = new GameObject("Caption").AddComponent<TextMeshPro>();
            text.transform.SetParent(board.transform, false);
            text.transform.position = pos;
            text.font = sheet.CurrentBlock.Passage.font;
            text.alignment = TextAlignmentOptions.Center;
            text.sortingOrder = 12;
            text.fontSize = size;
            text.color = new Color32(42, 49, 65, 255);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            return text;
        }

        IEnumerator Draw(Sprite[] icons, Sprite heartIcon)
        {
            yield return new WaitForSeconds(.25f);
            yield return Turn(true);
            board = new GameObject("Relic sketches");
            board.transform.SetParent(transform, false);
            Vector3 center = boss.Arena.center;
            hint = Caption(center + Vector3.down*2.35f, 4.5f);
            mask = new GameObject("Pencil reveal").AddComponent<SpriteMask>();
            mask.transform.SetParent(board.transform, false);
            var tex = Texture2D.whiteTexture;
            square = Sprite.Create(tex, new Rect(0,0,tex.width,tex.height), Vector2.one*.5f, tex.width);
            mask.sprite = square;
            var pen = boss.RightHand;
            for (int i=0; i<offerCount; i++)
            {
                int id = (int)offers[i];
                points[i] = center + new Vector3((i-(offerCount-1)*.5f)*boss.Arena.width*.28f,.65f);
                var icon = drawings[i] = new GameObject(Info[id].name).AddComponent<SpriteRenderer>();
                icon.transform.SetParent(board.transform,false);
                icon.sprite = offers[i] == Heart ? heartIcon : RelicStyle.Icon(offers[i], icons);
                // 마스크 해제 후에도 각 그림이 자기 텍스처를 쓰도록 분리한다.
                inks[i] = icon.material;
                inks[i].mainTexture = icon.sprite.texture;
                ResetDrawing(i);
                icon.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                icon.enabled = false;
                Vector3 start = points[i]+new Vector3(-.8f,.8f);
                yield return pen.MoveTo(start,.15f,.22f);
                icon.enabled = true;
                if (Sounds) Sounds.Sketch(i);
                for (float t=0; t<1; t+=Time.deltaTime/.56f)
                {
                    float x = Mathf.PingPong(t*10,1)*1.6f;
                    pen.Place(start + new Vector3(x,-1.6f*t),0);
                    mask.transform.position = points[i]+Vector3.up*(.85f*(1-t));
                    mask.transform.localScale = new Vector3(2,1.7f*t+.01f,1);
                    yield return null;
                }
                icon.maskInteraction = SpriteMaskInteraction.None;
                var tier = RelicStyle.Tier(offers[i]);
                Decorate(i, tier);
                var label = labels[i] = Caption(points[i]+Vector3.down*1.24f, 3.9f);
                var info = Describe(offers[i]);
                label.text = $"<color=#{ColorUtility.ToHtmlStringRGB(RelicStyle.Ink(tier))}>[{info.grade}]</color> {info.name}";
                var effect = descriptions[i] = Caption(points[i]+Vector3.down*1.57f, 3.15f);
                effect.alignment = TextAlignmentOptions.Top;
                effect.rectTransform.pivot = new Vector2(.5f,1);
                effect.transform.position = points[i]+Vector3.down*1.57f;
                effect.text = info.effect;
                effect.color = new Color32(72,77,93,255);
            }
            mask.enabled = false;
            yield return pen.ReturnHome(.25f);
            Choose();
        }

        void Decorate(int i, RelicTier tier)
        {
            var sprite = RelicStyle.Crest(tier);
            if (!sprite) return;
            var crest = crests[i] = new GameObject("Relic crest").AddComponent<SpriteRenderer>();
            crest.transform.SetParent(board.transform,false);
            crest.transform.position = points[i]+Vector3.up*1.03f;
            crest.sprite = sprite;
            crest.sortingOrder = 10;
            int count = tier == RelicTier.Legendary ? 4 : 2;
            for (int j=0; j<count; j++)
            {
                var star = glints[i,j] = new GameObject("Glint").AddComponent<SpriteRenderer>();
                star.transform.SetParent(crest.transform,false);
                star.sprite = square;
                star.color = RelicStyle.Accent(tier);
                star.sortingOrder = 10;
                star.transform.localRotation = Quaternion.Euler(0,0,45);
                star.transform.localScale = Vector3.zero;
            }
        }

        void Sparkle(int i, bool close)
        {
            float t = Time.time*2.8f+i;
            crests[i].transform.position = points[i]+Vector3.up*(1.03f+.04f*Mathf.Sin(t));
            for (int j=0; j<4 && glints[i,j]; j++)
            {
                float phase = Mathf.Repeat(t*.38f+j*.37f,1);
                var star = glints[i,j].transform;
                star.position = points[i]+new Vector3(j%2==0 ? -.89f : .89f, (j<2 ? .26f : -.68f)+.47f*phase);
                star.localScale = Vector3.one * ((close ? .17f : .11f)*Mathf.Sin(phase*Mathf.PI));
            }
        }

        void ResetDrawing(int i)
        {
            var icon = drawings[i];
            icon.transform.SetPositionAndRotation(points[i], Quaternion.identity);
            icon.color = RelicStyle.Ink(RelicStyle.Tier(offers[i]));
            icon.transform.localScale = Vector3.one * (1.55f / Mathf.Max(icon.sprite.bounds.size.x, icon.sprite.bounds.size.y));
            icon.sortingOrder = 6+i;
        }

        void Choose()
        {
            choosing = true;
            selected = -1;
            player.SetMovementEnabled(true);
            hint.text = offerCount == 1 ? "하트에 다가가 체력을 회복하세요" : "그림에 다가가 하나를 선택하세요";
            hint.transform.position = (Vector3)boss.Arena.center + Vector3.down*2.65f;
            hint.enabled = true;
            for (int i=0; i<offerCount; i++)
            {
                if (destroyed[i]) continue;
                ResetDrawing(i);
                if (crests[i]) crests[i].gameObject.SetActive(true);
                descriptions[i].enabled = labels[i].enabled = drawings[i].enabled = true;
            }
        }

        void Update()
        {
            if (!choosing || Time.timeScale == 0) return;
            int previous = selected;
            selected = -1;
            for (int i=0; i<offerCount; i++)
            {
                if (destroyed[i]) continue;
                bool close = Vector2.Distance(player.transform.position, points[i]) <= 1.35f;
                if (crests[i]) Sparkle(i, close);
                descriptions[i].fontStyle = labels[i].fontStyle = close ? FontStyles.Bold : FontStyles.Normal;
                // 아래에서 접근하더라도 요정이 이름을 가리지 않게 한다.
                float offset = close ? Mathf.Max(1.24f, points[i].y-player.transform.position.y+.72f) : 1.24f;
                labels[i].transform.position = points[i]+Vector3.down*offset;
                descriptions[i].transform.position = points[i]+Vector3.down*(offset+.33f);
                if (close) selected = i;
            }
            hint.enabled = selected < 0;
            if (selected != previous) focusedAt = Time.time;
            if (selected < 0) hook.ClearRelicFocus();
            else hook.FocusRelic(points[selected], Time.time - focusedAt, offers[selected] == Heart);
            if (selected < 0 || !input.Pull || player.State is not (PlayerState.Move or PlayerState.Idle)) return;
            choosing = false;
            LockPlayer();
            hint.enabled = false;
            for (int i=0; i<offerCount; i++)
            {
                descriptions[i].enabled = labels[i].enabled = false;
                if (crests[i]) crests[i].gameObject.SetActive(false);
                drawings[i].enabled = i == selected;
            }
            hook.PullRelic(drawings[selected], FinishPull);
        }

        void FinishPull(bool success)
        {
            var icon = drawings[selected];
            icon.enabled = false;
            if (!success)
            {
                destroyed[selected] = true;
                if (System.Array.IndexOf(destroyed, false, 0, offerCount) >= 0) Choose();
                else StartCoroutine(ReturnToExam());
                return;
            }
            var id = offers[selected];
            if (id == Heart)
            {
                hint.enabled = player.Health.RecoverHeart(icon.transform.position);
                hint.text = "체력 1칸 회복!";
            }
            else if (player.Relics.AcquireAt(id, icon.transform.position))
            {
                if (Sounds) Sounds.Doodle();
                hint.text = Info[(int)id].name + " 획득!";
                hint.enabled = true;
            }
            StartCoroutine(ReturnToExam());
        }

        IEnumerator ReturnToExam()
        {
            yield return new WaitForSeconds(1.05f);
            board.SetActive(false);
            yield return Turn(false);
            Hide();
        }

        void OnDisable() => Hide();

        public void Hide()
        {
            if (!sheet) return;
            StopAllCoroutines();
            choosing = false;
            EndAside();
            if (hook) hook.CancelRelic();
            foreach (var crest in crests)
            {
                if (!crest) continue;
                Destroy(crest.sprite.texture);
                Destroy(crest.sprite);
            }
            System.Array.Clear(crests,0,crests.Length);
            System.Array.Clear(glints,0,glints.Length);
            if (board) Destroy(board);
            foreach (var ink in inks)
                if (ink) Destroy(ink);
            if (square) Destroy(square);
            paper?.Dispose();
            paper = null;
            if (boss)
            {
                boss.LeftHand.ResetToHome();
                boss.RightHand.ResetToHome();
            }
            if (player)
            {
                player.SetMovementEnabled(true);
                player.SetAttackEnabled(true);
                player.SetDamageEnabled(damageEnabled);
            }
            sheet.ResumeTransition();
            sheet = null;
        }
    }
}
