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
        public const int MarkOrder = 3;
        int layers;

        /// <summary>자국끼리는 나중에 생긴 것이 위에 오도록 깊이를 조금씩 당긴다.</summary>
        public float NextDepth() => -0.01f - 0.001f * ++layers;
        static readonly int Fade = Shader.PropertyToID("_Fade");
        static readonly Color Graphite = new(0.2f, 0.2f, 0.24f, 0.8f);
        static readonly Color RedPencil = new(0.9f, 0.1f, 0.12f, 0.95f);

        [SerializeField] Material printMaterial;
        [SerializeField] Material effectMaterial;

        readonly List<GameObject> spawned = new();
        readonly List<GameObject> marks = new();
        readonly List<LineRenderer> slashes = new();
        DoodleFx fx;
        Sprite vignette;

        DoodleFx Fx => fx ? fx : fx = DoodleFx.Create(effectMaterial);

        public bool HasSlashes => slashes.Count > 0;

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
                print.sortingOrder = MarkOrder;
                StartCoroutine(SettlePrint(print));
            }
            Fx.Shockwave(position, 3f * power, new Color(0.35f, 0.3f, 0.3f, 0.8f));
            Fx.Scraps(position, Vector2.up, Mathf.RoundToInt(12 * power), 1.2f * power);
            Fx.Crumbs(position, Mathf.RoundToInt(8 * power));
            if (stop) Fx.HitStop(0.07f);
        }

        /// <summary>종이가 찢기는 순간 튀는 조각.</summary>
        public void Rip(Vector2 position, Vector2 direction)
        {
            Fx.Scraps(position, direction, 3, 1.1f);
            Fx.Crumbs(position, 1);
        }

        /// <summary>종이나 테이프를 탁 누르는 순간.</summary>
        public void Thud(Vector2 position, float power)
        {
            Fx.Shockwave(position, 2.6f * power, new Color(0.45f, 0.4f, 0.35f, 0.7f));
            Fx.Crumbs(position, Mathf.RoundToInt(10 * power));
        }

        /// <summary>페이즈가 끝나도 지우지 않고 시험지에 남긴다.</summary>
        public void Keep(GameObject mark)
        {
            spawned.Remove(mark);
            marks.Add(mark);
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

        /// <summary>연필심이 부러지며 흑연 획이 남는다.</summary>
        public void LeadBreak(Vector2 position)
        {
            var angle = Random.Range(20f, 70f) * Mathf.Deg2Rad;
            var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            var line = Line("Lead", Graphite, 0.22f, MarkOrder);
            line.widthCurve = new AnimationCurve(new Keyframe(0f, 0.3f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.05f));
            line.positionCount = 2;
            Vector3 depth = Vector3.forward * NextDepth();
            line.SetPosition(0, (Vector3)(position - direction * 0.35f) + depth);
            line.SetPosition(1, (Vector3)(position + direction * 0.55f) + depth);
            Keep(line.gameObject);
            Fx.Scraps(position, direction, 3, 0.7f);
            Fx.Sparkles(position, 2, 0.2f, new Color(0.35f, 0.35f, 0.4f));
        }

        /// <summary>빨간 색연필 채점 빗금. 지우개로 지울 때까지 남는다.</summary>
        public void Slash(Vector2 position) => StartCoroutine(DrawSlash(position));

        IEnumerator DrawSlash(Vector2 position)
        {
            Vector2 from = position + new Vector2(1.1f, 1.2f), to = position - new Vector2(1.1f, 1.2f);
            var line = Line("Slash", RedPencil, 0.3f, 27);
            line.widthCurve = new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0.25f));
            line.positionCount = 9;
            slashes.Add(line);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.11f)
            {
                Bend(line, from, Vector2.Lerp(from, to, t));
                yield return null;
            }
            Bend(line, from, to);
            Fx.Scraps(to, (to - from).normalized, 5, 0.8f);
            Fx.Sparkles(position, 5, 0.9f, RedPencil);
            Fx.Flash(0.2f);
        }

        // 손으로 그은 듯 살짝 휘고 떨리는 선
        static void Bend(LineRenderer line, Vector2 from, Vector2 to)
        {
            var side = Vector2.Perpendicular((to - from).normalized);
            int last = line.positionCount - 1;
            for (int i = 0; i <= last; i++)
            {
                float k = (float)i / last;
                float wobble = Mathf.Sin(k * Mathf.PI) * 0.16f + (i % 2 == 0 ? 0.03f : -0.03f);
                line.SetPosition(i, Vector2.Lerp(from, to, k) + side * wobble);
            }
        }

        /// <summary>학생이 지우개로 빗금을 하나씩 지운다. 판정은 없다.</summary>
        public IEnumerator EraseSlashes(BossContext ctx)
        {
            var hand = ctx.RightHand;
            hand.SetPose(HandPose.Eraser);
            foreach (var line in slashes)
            {
                if (!line) continue;
                Vector2 from = line.GetPosition(0), to = line.GetPosition(line.positionCount - 1);
                yield return hand.MoveTo(from, 0f, ctx.Scaled(0.16f));
                var side = Vector2.Perpendicular((to - from).normalized);
                float duration = ctx.Scaled(0.3f), nextCrumb = 0f;
                for (float t = 0f; t < duration; t += Time.deltaTime)
                {
                    float k = t / duration;
                    var along = Vector2.Lerp(from, to, k);
                    hand.Place(along + side * (Mathf.Sin(k * Mathf.PI * 7f) * 0.35f), 0f);
                    Bend(line, along, to);
                    if ((nextCrumb -= Time.deltaTime) <= 0f)
                    {
                        nextCrumb = 0.05f;
                        Fx.Crumbs(along, 3);
                        Fx.Sparkles(along, 1, 0.4f, new Color(0.35f, 0.75f, 1f));
                    }
                    yield return null;
                }
                Destroy(line.gameObject);
            }
            slashes.Clear();
        }

        /// <summary>색이 바뀔 때의 심장 박동 한 번.</summary>
        public void Heartbeat(Vector2 position)
        {
            Fx.Shockwave(position, 2.2f, new Color(0.9f, 0.1f, 0.15f, 0.8f));
            Fx.Sparkles(position, 8, 0.8f, RedPencil);
        }

        /// <summary>색이 바뀐 동안: 옅게 붉은 가장자리, 연필 끝의 붉은 기운과 잔상. 돌려받은 것을 지우면 끝난다.</summary>
        public GameObject BeginAura(Transform pencilTip)
        {
            var root = Track(new GameObject("RedAura"));

            var edge = new GameObject("Edge").AddComponent<SpriteRenderer>();
            edge.transform.SetParent(root.transform, false);
            if (Camera.main) edge.transform.position = (Vector2)Camera.main.transform.position;
            if (!vignette) vignette = MakeVignette();
            edge.sprite = vignette;
            edge.transform.localScale = new Vector3(19f, 11f, 1f);
            edge.sharedMaterial = effectMaterial;
            edge.sortingOrder = 40;

            var trail = new GameObject("Trail").AddComponent<TrailRenderer>();
            trail.transform.SetParent(root.transform, false);
            trail.transform.position = pencilTip.position;
            trail.sharedMaterial = effectMaterial;
            trail.time = 0.3f;
            trail.widthMultiplier = 0.55f;
            trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            trail.startColor = new Color(0.95f, 0.1f, 0.12f, 0.65f);
            trail.endColor = new Color(0.95f, 0.1f, 0.12f, 0f);
            trail.sortingOrder = 18;

            StartCoroutine(Pulse(root, edge, trail.transform, pencilTip));
            return root;
        }

        public void EndAura(GameObject aura, Vector2 pencilTip)
        {
            if (aura) Destroy(aura);
            Fx.Gather(pencilTip, 0.3f);
        }

        IEnumerator Pulse(GameObject root, SpriteRenderer edge, Transform trail, Transform pencilTip)
        {
            float nextSpark = 0f;
            while (root && pencilTip)
            {
                float beat = Mathf.Pow(Mathf.Abs(Mathf.Sin(Time.time * 4f)), 6f);
                edge.color = new Color(0.85f, 0.05f, 0.1f, 0.2f + 0.18f * beat);
                trail.position = pencilTip.position;
                if ((nextSpark -= Time.deltaTime) <= 0f)
                {
                    nextSpark = 0.09f;
                    Fx.Sparkles(pencilTip.position, 1, 0.45f, RedPencil);
                }
                yield return null;
            }
        }

        /// <summary>페이즈가 중간에 끝나면 남은 자국을 모두 지운다.</summary>
        public void Clear()
        {
            StopAllCoroutines();
            foreach (var go in spawned)
                if (go) Destroy(go);
            spawned.Clear();
            slashes.Clear();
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
