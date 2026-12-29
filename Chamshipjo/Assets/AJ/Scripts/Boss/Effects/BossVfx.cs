using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 공격이 시험지에 남기는 자국과 타격 연출. 자국은 장식이라 판정이 없다.
    /// 손바닥 자국, 연필 획, 덧댄 종이는 시험이 끝날 때까지 남는다.
    /// Boss 오브젝트에 붙인다.
    /// </summary>
    public class BossVfx : MonoBehaviour
    {
        // 남는 자국은 글자(1)·선택지(2) 위, 채점 표시(4) 아래. 덧댄 종이는 덮은 곳을 가린다.
        public const int PatchOrder = 4;   // 방금 붙인 종이
        const int OldPatchOrder = 3;       // 그 전에 붙인 종이 (새 종이 밑)
        public const int MarkOrder = 5;    // 테이프, 손·연필 자국, X표
        const int DeskMarkOrder = 12;      // 빈 책상(11) 위의 손·주먹 자국
        static readonly Color DeskInk = new(0.08f, 0.04f, 0.02f, 1f); // 나무색 위에서도 보이게 더 진하게
        static readonly Color DeskShine = new(0.78f, 0.64f, 0.49f, 1f); // 책상에서는 종이 결 대신 밝은 나무색
        const int MaxDeskPrints = 4;
        readonly Queue<SpriteRenderer> deskPrints = new();
        readonly List<SpriteRenderer> patches = new();
        int layers;

        /// <summary>자국끼리는 나중에 생긴 것이 위에 오도록 깊이를 조금씩 당긴다.</summary>
        public float NextDepth() => -0.01f - 0.001f * ++layers;
        static readonly int Fade = Shader.PropertyToID("_Fade");
        static readonly Color Graphite = new(0.2f, 0.2f, 0.24f, 0.8f);
        static readonly Color RedPencil = new(0.9f, 0.1f, 0.12f, 0.95f);

        [SerializeField, Tooltip("처음 보는 패턴을 알려 주는 손글씨 글꼴")] TMPro.TMP_FontAsset hintFont;
        public TMPro.TMP_FontAsset HintFont => hintFont;
        [SerializeField] Material printMaterial;
        [SerializeField] Material effectMaterial;
        [SerializeField] FxPrefabs particles = new();
        [SerializeField] TelegraphSkin telegraphs = new();
        [SerializeField, Tooltip("정답 확신 표시 (31×31, 가로 2칸)")] Texture2D confidence;
        [SerializeField, Tooltip("색연필 선 (16×4, 가로 반복)")] Material pencilLine;

        [SerializeField, Tooltip("시험지를 움켜쥐는 오른 주먹 (피벗 = 쥐는 곳)")] Sprite fist;
        public Sprite Fist => fist;
        [SerializeField, Tooltip("손가락을 편 왼손 (구기고 던질 때)")] Sprite openHand;
        public Sprite OpenHand => openHand;
        [SerializeField, Tooltip("뭉치를 위에서 덮는 손 (피벗 = 손 안쪽)")] Sprite cupTop;
        [SerializeField, Tooltip("뭉치를 아래에서 받치는 손 (피벗 = 손바닥 위)")] Sprite cupBottom;
        [SerializeField, Tooltip("옆으로 세워 쓸어 모으는 왼손")] Sprite sweep;
        public Sprite CupTop => cupTop;
        public Sprite CupBottom => cupBottom;
        public Sprite Sweep => sweep;

        [Header("화남 표시")]
        [SerializeField, Tooltip("가로 2칸 (작게, 크게)")] Texture2D anger;
        [SerializeField, Tooltip("연필 끝 기준 위치 (손등 위)")] Vector2 angerOffset = new(2.8f, -2f);
        BossController controller;
        SpriteRenderer angerView;
        Sprite[] angerFrames;
        Sprite[] confidenceFrames;

        /// <summary>"이게 정답이다!" 표시의 두 프레임.</summary>
        public Sprite[] ConfidenceFrames
        {
            get
            {
                if (confidenceFrames == null && confidence)
                {
                    int side = confidence.height;
                    confidenceFrames = new Sprite[confidence.width / side];
                    for (int i = 0; i < confidenceFrames.Length; i++)
                        confidenceFrames[i] = Sprite.Create(confidence, new Rect(i * side, 0, side, side),
                            Vector2.one * 0.5f, TelegraphSkin.PixelsPerUnit);
                }
                return confidenceFrames;
            }
        }

        void Awake()
        {
            Telegraph.Skin = telegraphs;
            controller = GetComponent<BossController>();
        }

        /// <summary>학생이 화난 동안 손 옆에 화남 표시가 두근거린다.</summary>
        void LateUpdate()
        {
            if (!anger || !controller) return;
            bool angry = controller.IsRunning && controller.Mood.Current == BossMood.Annoyed;
            if (!angry)
            {
                if (angerView) angerView.enabled = false;
                return;
            }

            if (!angerView) CreateAnger();
            angerView.enabled = true;
            angerView.sprite = angerFrames[(int)(Time.time / 0.18f) % angerFrames.Length];
            // 손이 화면 밖으로 가도 표시는 책상 안에 둔다.
            var area = controller.Arena;
            var position = controller.RightHand.Position + angerOffset;
            angerView.transform.position = new Vector2(
                Mathf.Clamp(position.x, area.xMin + 1.2f, area.xMax - 1.2f),
                Mathf.Clamp(position.y, area.yMin + 1.2f, area.yMax - 1.2f));
        }

        void CreateAnger()
        {
            int side = anger.height;
            angerFrames = new Sprite[anger.width / side];
            for (int i = 0; i < angerFrames.Length; i++)
                angerFrames[i] = Sprite.Create(anger, new Rect(i * side, 0, side, side),
                    Vector2.one * 0.5f, TelegraphSkin.PixelsPerUnit);
            angerView = new GameObject("AngerMark").AddComponent<SpriteRenderer>();
            angerView.transform.SetParent(transform, false);
            angerView.sortingOrder = 46; // 손과 연필 위
        }

        readonly List<GameObject> spawned = new();
        readonly List<GameObject> marks = new();
        public IReadOnlyList<GameObject> PaperMarks => marks;
        // 빨간 색연필이 남긴 것 (선, 빗금). 지우개로 한 번에 지운다.
        readonly List<LineRenderer> red = new();
        LineRenderer redLine;
        Vector2 redLast;
        Material crayon;
        Sprite dentSprite;
        LineRenderer scratch;
        Vector2 scratchLast;
        DoodleFx fx;

        DoodleFx Fx => fx ? fx : fx = DoodleFx.Create(effectMaterial, particles);

        public bool HasRed => red.Count > 0;

        /// <summary>시험지를 치워 맨 책상이 됐는지. 손·주먹 자국은 책상에도 남고, 종잇조각이나 연필 자국은 안 생긴다.</summary>
        public bool BareDesk { get; set; }
        public FxPrefabs Particles => particles;

        /// <summary>손바닥으로 내려친 자리: 손 모양 자국, 충격파, 종잇조각.</summary>
        public void Slap(Sprite hand, Vector2 position, float power, bool stop)
        {
            if (hand && printMaterial)
            {
                var print = new GameObject("Handprint").AddComponent<SpriteRenderer>();
                marks.Add(print.gameObject);
                print.transform.position = new Vector3(position.x, position.y, NextDepth());
                print.sprite = hand;
                print.sharedMaterial = printMaterial;
                print.sortingOrder = BareDesk ? DeskMarkOrder : MarkOrder;
                FitPrint(print);
                StartCoroutine(SettlePrint(print));
            }
            Fx.Shockwave(position, 3f * power, new Color(0.35f, 0.3f, 0.3f, 0.8f));
            if (!BareDesk) Fx.Scraps(position, Vector2.up, Mathf.RoundToInt(12 * power), 1.2f * power);
            Fx.Crumbs(position, Mathf.RoundToInt(8 * power));
            Fx.Smoke(position, Mathf.RoundToInt(9 * power), 2.6f * power);
            if (stop) Fx.HitStop(0.07f);
        }

        // 셰이더의 파임 깊이·일그러짐은 도트 수라서, 손 그림의 PPU 에 맞춰 환산한다.
        void FitPrint(SpriteRenderer print)
        {
            var sprite = print.sprite;
            float ppu = sprite.pixelsPerUnit;
            var block = new MaterialPropertyBlock();
            print.GetPropertyBlock(block);
            block.SetFloat("_Depth", 0.21f * ppu);
            block.SetFloat("_Jag", 0.09f * ppu);
            block.SetFloat("_Edge", Mathf.Max(1.2f, 0.045f * ppu));
            // 손바닥 가운데(피벗)에서 한 칸쯤 아래가 손목이다.
            block.SetFloat("_CutY", Mathf.Max(0f, (sprite.pivot.y - ppu) / sprite.rect.height));
            if (BareDesk)
            {
                block.SetColor("_Ink", DeskInk);
                block.SetColor("_Shine", DeskShine);
            }
            print.SetPropertyBlock(block);
            if (BareDesk) LimitDeskPrints(print);
        }

        // 책상이 자국으로 뒤덮이면 요정과 예고가 안 보여서, 오래된 것부터 사라지게 한다.
        void LimitDeskPrints(SpriteRenderer print)
        {
            deskPrints.Enqueue(print);
            while (deskPrints.Count > MaxDeskPrints) StartCoroutine(FadePrint(deskPrints.Dequeue()));
        }

        IEnumerator FadePrint(SpriteRenderer print)
        {
            var block = new MaterialPropertyBlock();
            for (float t = 0f; print && t < 0.8f; t += Time.deltaTime)
            {
                print.GetPropertyBlock(block);
                block.SetFloat(Fade, Mathf.Lerp(0.7f, 0f, t / 0.8f));
                print.SetPropertyBlock(block);
                yield return null;
            }
            if (print) Destroy(print.gameObject);
        }

        /// <summary>주먹으로 내리친 자리: 주먹 그림 모양 그대로 파인다. 남는다.</summary>
        public void FistPrint(Sprite fist, bool flip, Vector2 position)
        {
            if (!fist || !printMaterial) return;
            var print = new GameObject("FistPrint").AddComponent<SpriteRenderer>();
            marks.Add(print.gameObject);
            print.transform.position = new Vector3(position.x, position.y, NextDepth());
            print.sprite = fist;
            print.flipX = flip;
            print.sharedMaterial = printMaterial;
            print.sortingOrder = BareDesk ? DeskMarkOrder : MarkOrder;
            FitPrint(print);
            StartCoroutine(SettlePrint(print));
        }

        /// <summary>아주 잠깐 멈칫한다.</summary>
        public void Freeze(float seconds) => Fx.HitStop(seconds);

        /// <summary>잠깐 느리게. seconds 는 실제 시간.</summary>
        public void SlowMotion(float scale, float seconds) => Fx.SlowMotion(scale, seconds);

        /// <summary>종이가 찢기는 순간 튀는 조각.</summary>
        public void Rip(Vector2 position, Vector2 direction)
        {
            Fx.Scraps(position, direction, 3, 1.1f);
            Fx.Crumbs(position, 1);
        }

        /// <summary>종이나 테이프를 탁 누르는 순간.</summary>
        public void Thud(Vector2 position, float power, bool ring = true)
        {
            if (ring) Fx.Shockwave(position, 2.6f * power, new Color(0.45f, 0.4f, 0.35f, 0.7f));
            Fx.Crumbs(position, Mathf.RoundToInt(10 * power));
        }

        /// <summary>
        /// 새 종이를 붙이면 그 전에 생긴 자국은 종이 모양 안에서 안 보이게 한다.
        /// 종이 뒤에 생기는 자국은 영향을 받지 않아 종이 위에 그대로 남는다.
        /// </summary>
        public void Cover(SpriteRenderer patch)
        {
            var mask = patch.gameObject.AddComponent<SpriteMask>();
            mask.sprite = patch.sprite;
            mask.alphaCutoff = 0.1f;
            // 가리개는 자국 층에만 적용한다. 종이까지 가리면 먼저 붙인 종이가 자기 가리개에 걸려 사라진다.
            mask.isCustomRangeActive = true;
            mask.backSortingOrder = MarkOrder - 1;
            mask.frontSortingOrder = MarkOrder;

            patches.RemoveAll(x => !x);
            foreach (var old in patches) old.sortingOrder = OldPatchOrder;
            patches.Add(patch);

            foreach (var go in marks) HideUnderPaper(go, patch);
            foreach (var go in spawned) HideUnderPaper(go, patch);
            // 긋던 선을 이어 그으면 가려진 채로 남으므로 새 선에서 다시 시작한다.
            scratch = null;
            redLine = null;
        }

        static void HideUnderPaper(GameObject go, SpriteRenderer paper)
        {
            if (!go) return;
            if (go.TryGetComponent(out PaperTear hole)) hole.Hide(paper);
            foreach (var view in go.GetComponentsInChildren<Renderer>())
            {
                if (view is SpriteRenderer sprite) sprite.maskInteraction = SpriteMaskInteraction.VisibleOutsideMask;
                else if (view is LineRenderer line) line.maskInteraction = SpriteMaskInteraction.VisibleOutsideMask;
                else if (view is TrailRenderer trail) trail.maskInteraction = SpriteMaskInteraction.VisibleOutsideMask;
            }
        }

        /// <summary>페이즈가 끝나도 지우지 않고 시험지에 남긴다.</summary>
        public void Keep(GameObject mark)
        {
            spawned.Remove(mark);
            marks.Add(mark);
        }

        /// <summary>area 안의 시험지가 더러운 정도. 손바닥·주먹·낙서 같은 큰 자국은 1, 연필 자국이나 X 는 0.3. 덧댄 종이는 세지 않는다.</summary>
        public float Dirt(Rect area)
        {
            float sum = 0f;
            foreach (var go in marks)
            {
                if (!go || go.TryGetComponent(out SpriteMask _)) continue;
                var view = go.GetComponentInChildren<Renderer>();
                if (!view || !area.Contains((Vector2)view.bounds.center)) continue;
                sum += Mathf.Max(view.bounds.size.x, view.bounds.size.y) > 1.5f ? 1f : 0.3f;
            }
            return sum;
        }

        /// <summary>시험을 처음부터 다시 할 때 남은 자국을 모두 치운다.</summary>
        public void ClearMarks()
        {
            foreach (var go in marks)
                if (go) Destroy(go);
            marks.Clear();
            layers = 0;
        }

        /// <summary>휩쓸기 자국. 돌려받은 선의 끝을 손을 따라 늘린다.</summary>
        public LineRenderer BeginSmear(Vector2 start, float width)
        {
            var line = Line("Smear", new Color(0.3f, 0.28f, 0.34f, 0.22f), width, MarkOrder);
            line.positionCount = 2;
            line.SetPosition(0, start);
            line.SetPosition(1, start);
            return line;
        }

        /// <summary>손이 지나가며 일으키는 바람 선과 먼지.</summary>
        public void Wind(Vector2 position, Vector2 direction, float spread)
        {
            var from = position + new Vector2(Random.Range(-1f, 0.5f), Random.Range(-spread, spread));
            var line = Line("Wind", new Color(0.45f, 0.5f, 0.6f, 0.75f), 0.07f, 26);
            line.positionCount = 2;
            line.SetPosition(0, from);
            line.SetPosition(1, from + direction * Random.Range(1f, 2.2f));
            StartCoroutine(FadeLine(line, 0f, 0.22f));
            Fx.Crumbs(from, 1);
        }

        public void FadeSmear(LineRenderer line) => StartCoroutine(FadeLine(line, 1f, 1f));

        /// <summary>연필로 세게 찍은 자리가 움푹 파이고 가장자리가 일그러진다. 남는다.</summary>
        public void Dent(Vector2 position, float size)
        {
            Fx.Smoke(position, 4, 0.5f);
            if (!printMaterial || BareDesk) return;
            if (!dentSprite) dentSprite = MakeDisk();
            var view = new GameObject("Dent").AddComponent<SpriteRenderer>();
            marks.Add(view.gameObject);
            view.transform.position = new Vector3(position.x, position.y, NextDepth());
            view.transform.localScale = Vector3.one * size;
            view.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(-25f, 25f));
            view.sprite = dentSprite;
            view.sharedMaterial = printMaterial;
            view.sortingOrder = MarkOrder;
            var block = new MaterialPropertyBlock();
            block.SetFloat(Fade, 0.45f);
            // 손바닥의 붉은 그늘·거친 뜯김은 구멍처럼 보여서, 옅은 회색의 완만한 눌림으로.
            block.SetColor("_Ink", new Color(0.3f, 0.28f, 0.28f, 1f));
            block.SetFloat("_Jag", 7f);
            // 손바닥용 팔 자르기를 끈다.
            block.SetFloat("_CutY", -1f);
            view.SetPropertyBlock(block);
        }

        /// <summary>강한 무기로 연필을 친 순간 연필심 가루가 튄다.</summary>
        public void HeavyBlow(Vector2 position, Vector2 direction, float power) =>
            Fx.Lead(position, direction, Mathf.RoundToInt(20 * power), power);

        /// <summary>종이가 우지직하며 조각이 튄다.</summary>
        public void Crunch(Vector2 position)
        {
            Fx.Scraps(position, Vector2.up, 14, 1.2f);
            Fx.Crumbs(position, 8);
            Fx.Smoke(position, 8, 1.3f);
            Fx.HitStop(0.05f);
        }

        /// <summary>박힌 연필이 끌려가며 긁은 흑연 자국. 남는다.</summary>
        public void Scratch(Vector2 point)
        {
            if (BareDesk) return;
            if (!scratch || Vector2.Distance(point, scratchLast) > 1f)
            {
                scratch = Crayon("Scratch", Graphite, 0.16f, MarkOrder);
                scratch.positionCount = 1;
                scratch.SetPosition(0, new Vector3(point.x, point.y, NextDepth()));
                Keep(scratch.gameObject);
                scratchLast = point;
                return;
            }
            if (Vector2.Distance(point, scratchLast) < 0.12f) return;
            var last = new Vector3(point.x, point.y, scratch.GetPosition(0).z);
            scratch.positionCount++;
            scratch.SetPosition(scratch.positionCount - 1, last);
            scratchLast = point;
            Fx.Crumbs(point, 1);
        }

        // 가운데가 꽉 찬 둥근 모양. 가장자리 일그러짐이 잘리지 않게 여백을 둔다.
        static Sprite MakeDisk()
        {
            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), Vector2.one * (size / 2f));
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((size * 0.32f - d) / 6f)));
                }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f, size * 0.64f, 0, SpriteMeshType.FullRect);
        }

        /// <summary>연필심이 부러지며 조각이 튄다.</summary>
        public void LeadBreak(Vector2 position)
        {
            var direction = Random.insideUnitCircle.normalized;
            Fx.Scraps(position, direction, 3, 0.7f);
            Fx.Sparkles(position, 2, 0.2f, new Color(0.35f, 0.35f, 0.4f));
        }

        /// <summary>X표 하나를 준비한다. 긋는 것은 CrossMark.Draw.</summary>
        public CrossMark BeginCross(Vector2 center, float half, bool mirrored)
        {
            var mark = CrossMark.Create(new Vector3(center.x, center.y, NextDepth()), half, null, MarkOrder, mirrored: mirrored);
            spawned.Add(mark.gameObject);
            return mark;
        }

        /// <summary>학생이 갸우뚱하며 그리는 ?.</summary>
        public CrossMark BeginQuestion(Vector2 center, float half)
        {
            var mark = CrossMark.Create(new Vector3(center.x, center.y, NextDepth()), half, null, MarkOrder, true);
            spawned.Add(mark.gameObject);
            return mark;
        }

        /// <summary>다 그은 것은 시험지에 남긴다.</summary>
        public void KeepCross(CrossMark mark)
        {
            if (mark) Keep(mark.gameObject);
        }

        /// <summary>X나 ?를 가루로 흩어 지운다.</summary>
        public void BreakCross(CrossMark mark)
        {
            if (!mark) return;
            RedBurst(mark.Center);
            Destroy(mark.gameObject);
        }

        /// <summary>색연필 끝이 지나간 자리를 잇는다. 지우기 쉽게 짧은 토막으로 나눈다.</summary>
        public void RedLine(Vector2 point)
        {
            if (!redLine || Vector2.Distance(point, redLast) > 1.5f)
            {
                redLine = NewRedPiece(point);
                return;
            }
            if (Vector2.Distance(point, redLast) < 0.08f) return;
            redLine.positionCount++;
            redLine.SetPosition(redLine.positionCount - 1, point);
            redLast = point;
            if (redLine.positionCount < 9) return;
            redLine = NewRedPiece(point);
            if (Random.value < 0.6f) Fx.Crumbs(point, 1);
        }

        LineRenderer NewRedPiece(Vector2 point)
        {
            var line = Crayon("RedLine", new Color(RedPencil.r, RedPencil.g, RedPencil.b, 0.85f), 0.2f, MarkOrder);
            line.positionCount = 1;
            line.SetPosition(0, new Vector3(point.x, point.y, NextDepth()));
            red.Add(line);
            redLast = point;
            return line;
        }

        /// <summary>빨간 색연필을 꺼내 들 때 터지는 가루. 바닥에 고리가 없어서 공격으로 보이지 않는다.</summary>
        public void RedPowder(Vector2 position) => Fx.RedPowder(position, 26);

        /// <summary>색연필 가루가 터진다.</summary>
        public void RedBurst(Vector2 position)
        {
            Fx.Sparkles(position, 9, 0.5f, RedPencil);
            Fx.Shockwave(position, 1.2f, new Color(0.9f, 0.1f, 0.12f, 0.5f));
        }

        /// <summary>지우개로 빨간 선과 빗금을 가까운 것부터 따라가며 지운다.</summary>
        public IEnumerator EraseRed(BossContext ctx)
        {
            var hand = ctx.RightHand;
            float nextCrumb = 0f;
            while (true)
            {
                red.RemoveAll(line => !line);
                if (red.Count == 0) break;

                Vector2 from = hand.Position, to = Middle(red[0]);
                foreach (var line in red)
                    if (Vector2.Distance(from, Middle(line)) < Vector2.Distance(from, to))
                        to = Middle(line);

                var side = Vector2.Perpendicular((to - from).normalized);
                float duration = ctx.Scaled(Mathf.Clamp(Vector2.Distance(from, to) / 25f, 0.08f, 0.25f));
                for (float t = 0f; t < duration; t += Time.deltaTime)
                {
                    float k = t / duration;
                    var point = Vector2.Lerp(from, to, k) + side * (Mathf.Sin(k * Mathf.PI * 4f) * 0.35f);
                    hand.Place(point, 0f);
                    Rub(point, 1.4f);
                    if ((nextCrumb -= Time.deltaTime) <= 0f)
                    {
                        nextCrumb = 0.05f;
                        Fx.Crumbs(point, 3);
                        Fx.Sparkles(point, 1, 0.4f, new Color(0.35f, 0.75f, 1f));
                    }
                    yield return null;
                }
                hand.Place(to, 0f);
                Rub(to, 1.4f);
                ctx.Shake(0.12f);
                yield return null;
            }
            ClearRed();
        }

        static Vector2 Middle(LineRenderer line) => line.GetPosition(line.positionCount / 2);

        // 지우개 근처의 빨간 토막을 지운다.
        void Rub(Vector2 point, float radius)
        {
            for (int i = red.Count - 1; i >= 0; i--)
            {
                var line = red[i];
                if (line && line.positionCount > 0 &&
                    Vector2.Distance(point, line.GetPosition(line.positionCount / 2)) > radius) continue;
                if (line) Destroy(line.gameObject);
                red.RemoveAt(i);
            }
        }

        void ClearRed()
        {
            foreach (var line in red)
                if (line) Destroy(line.gameObject);
            red.Clear();
            redLine = null;
        }

        // 16×4px 색연필 그림을 길이 방향으로 반복한다.
        LineRenderer PixelLine(string name, int order)
        {
            if (!pencilLine) return Crayon(name, RedPencil, 0.28f, order);
            var line = Line(name, Color.white, 4f / TelegraphSkin.PixelsPerUnit, order);
            line.sharedMaterial = pencilLine;
            line.textureMode = LineTextureMode.Tile;
            line.textureScale = new Vector2(TelegraphSkin.PixelsPerUnit / 16f, 1f);
            line.numCapVertices = 0;
            return line;
        }

        // 색연필처럼 알갱이가 빠진 선
        LineRenderer Crayon(string name, Color color, float width, int order)
        {
            var line = Line(name, color, width, order);
            if (!crayon) crayon = MakeCrayon();
            line.sharedMaterial = crayon;
            line.textureMode = LineTextureMode.Tile;
            line.textureScale = new Vector2(0.8f, 1f);
            line.numCapVertices = 2;
            return line;
        }

        Material MakeCrayon()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float edge = 1f - Mathf.Abs((y + 0.5f) / size * 2f - 1f);
                    float grain = Mathf.PerlinNoise(x * 0.31f, y * 0.47f) * 0.6f + Random.value * 0.4f;
                    float alpha = Mathf.Clamp01((grain - 0.2f) * 2.4f) * Mathf.Clamp01(edge * 3.5f - grain * 0.6f);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            texture.Apply();
            return new Material(effectMaterial) { mainTexture = texture };
        }

        /// <summary>페이즈가 중간에 끝나면 남은 자국을 모두 지운다.</summary>
        public void Clear()
        {
            StopAllCoroutines();
            foreach (var go in spawned)
                if (go) Destroy(go);
            spawned.Clear();
            red.Clear();
            redLine = null;
        }

        GameObject Track(GameObject go)
        {
            spawned.RemoveAll(x => !x);
            spawned.Add(go);
            return go;
        }

        LineRenderer Line(string name, Color color, float width, int order)
        {
            var line = Track(new GameObject(name)).AddComponent<LineRenderer>();
            line.sharedMaterial = effectMaterial;
            line.startColor = line.endColor = color;
            line.widthMultiplier = width;
            line.numCapVertices = 4;
            line.sortingOrder = order;
            return line;
        }

        IEnumerator SettlePrint(SpriteRenderer print)
        {
            var block = new MaterialPropertyBlock();
            // 찍힌 직후에는 진하고, 살짝 가라앉은 뒤 그대로 남는다.
            for (float t = 0f; print && t < 0.35f; t += Time.deltaTime)
            {
                print.GetPropertyBlock(block);
                block.SetFloat(Fade, Mathf.Lerp(1f, 0.7f, t / 0.35f));
                print.SetPropertyBlock(block);
                yield return null;
            }
            if (!print) yield break;
            print.GetPropertyBlock(block);
            block.SetFloat(Fade, 0.7f);
            print.SetPropertyBlock(block);
        }

        IEnumerator FadeLine(LineRenderer line, float hold, float fade)
        {
            yield return new WaitForSeconds(hold);
            var color = line.startColor;
            float alpha = color.a;
            for (float t = 0f; t < fade; t += Time.deltaTime)
            {
                color.a = alpha * (1f - t / fade);
                line.startColor = line.endColor = color;
                yield return null;
            }
            Destroy(line.gameObject);
        }

        // 가운데는 투명하고 가장자리로 갈수록 진해지는 막
        static Sprite MakeVignette()
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs((x + 0.5f) / size * 2f - 1f), dy = Mathf.Abs((y + 0.5f) / size * 2f - 1f);
                    float edge = Mathf.Pow(Mathf.Pow(dx, 4f) + Mathf.Pow(dy, 4f), 0.25f);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, (edge - 0.65f) / 0.4f)));
                }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f, size);
        }
    }
}
