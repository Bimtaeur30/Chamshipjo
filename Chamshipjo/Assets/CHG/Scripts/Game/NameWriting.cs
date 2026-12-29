using System.Collections.Generic;
using UnityEngine;

/// <summary>시험지의 성명 칸에 "김태준"을 한 획씩 쓴다. 다 쓴 글씨는 시험지에 남는다.</summary>
public class NameWriting : MonoBehaviour
{
    const int DotsPerUnit = 16;
    const float Width = 4.4f, Height = 1.3f;
    const float LetterSize = 1.05f, LetterGap = 1.32f, Margin = 0.3f;
    const float LiftTime = 0.45f; // 획 사이에 연필을 드는 시간. 글자 크기만큼 긋는 시간이 1이다.
    static readonly Color32 Lead = new(52, 50, 58, 255);

    // 글자마다 획 순서대로. 글자의 왼쪽 아래가 (0, 0), 오른쪽 위가 (1, 1)이다.
    static readonly Vector2[][][] Letters =
    {
        new[] // 김
        {
            Stroke(.06f, .92f, .56f, .95f, .40f, .54f),
            Stroke(.84f, 1.02f, .82f, .50f),
            Stroke(.22f, .38f, .24f, .02f),
            Stroke(.22f, .38f, .84f, .40f, .82f, .02f),
            Stroke(.24f, .03f, .82f, .04f),
        },
        new[] // 태
        {
            Stroke(.06f, .86f, .52f, .89f),
            Stroke(.08f, .50f, .48f, .52f),
            Stroke(.07f, .86f, .08f, .12f, .54f, .17f),
            Stroke(.70f, .96f, .69f, .06f),
            Stroke(.70f, .52f, .94f, .53f),
            Stroke(.95f, 1.04f, .94f, -.02f),
        },
        new[] // 준
        {
            Stroke(.16f, .96f, .82f, .98f, .50f, .82f, .14f, .62f),
            Stroke(.52f, .82f, .90f, .62f),
            Stroke(.00f, .46f, 1.0f, .48f),
            Stroke(.52f, .46f, .51f, .24f),
            Stroke(.20f, .28f, .20f, .03f, .86f, .05f),
        },
    };

    struct Segment
    {
        public Vector2 from, to;
        public float start, length;
        public bool draws;
    }

    readonly List<Segment> segments = new();
    Texture2D paper;
    Sprite sprite;
    float total, written;

    /// <summary>연필 끝의 자리 (월드 좌표)</summary>
    public Vector2 Tip { get; private set; }
    /// <summary>연필이 종이에서 떨어진 정도 (0~1)</summary>
    public float Lift { get; private set; }

    static Vector2[] Stroke(params float[] points)
    {
        var stroke = new Vector2[points.Length / 2];
        for (int i = 0; i < stroke.Length; i++) stroke[i] = new Vector2(points[i * 2], points[i * 2 + 1]);
        return stroke;
    }

    /// <param name="corner">글씨가 들어갈 칸의 왼쪽 아래 (header 기준)</param>
    public static NameWriting Create(Transform header, Vector2 corner, int order)
    {
        var writing = new GameObject("Name").AddComponent<NameWriting>();
        writing.transform.SetParent(header, false);
        writing.transform.localPosition = corner;
        writing.Prepare(order);
        return writing;
    }

    void Prepare(int order)
    {
        int width = Mathf.CeilToInt(Width * DotsPerUnit), height = Mathf.CeilToInt(Height * DotsPerUnit);
        paper = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        paper.SetPixels32(new Color32[width * height]);
        paper.Apply();
        sprite = Sprite.Create(paper, new Rect(0, 0, width, height), Vector2.zero, DotsPerUnit, 0, SpriteMeshType.FullRect);
        var view = gameObject.AddComponent<SpriteRenderer>();
        view.sprite = sprite;
        view.sortingOrder = order;

        Vector2? last = null;
        for (int i = 0; i < Letters.Length; i++)
            foreach (Vector2[] stroke in Letters[i])
            {
                Vector2 At(Vector2 point) => new Vector2(Margin + i * LetterGap, 0.1f) + point * LetterSize;
                if (last.HasValue) Add(last.Value, At(stroke[0]), LiftTime, false);
                for (int p = 1; p < stroke.Length; p++)
                    Add(At(stroke[p - 1]), At(stroke[p]), Vector2.Distance(stroke[p - 1], stroke[p]), true);
                last = At(stroke[^1]);
            }
        Write(0f);
    }

    void Add(Vector2 from, Vector2 to, float length, bool draws)
    {
        segments.Add(new Segment { from = from, to = to, start = total, length = length, draws = draws });
        total += length;
    }

    /// <summary>전체의 어디까지 쓸지 (0~1). 앞으로만 간다.</summary>
    public void Write(float progress)
    {
        float until = Mathf.Clamp01(progress) * total;
        bool changed = false;
        foreach (Segment segment in segments)
        {
            float end = segment.start + segment.length;
            if (end < written) continue;
            if (segment.start > until) break;
            float from = Mathf.InverseLerp(segment.start, end, written), to = Mathf.InverseLerp(segment.start, end, until);
            Vector2 tip = Vector2.Lerp(segment.from, segment.to, to);
            Tip = transform.TransformPoint(tip);
            Lift = segment.draws ? 0f : Mathf.Sin(to * Mathf.PI);
            if (!segment.draws || to <= from) continue;
            Draw(Vector2.Lerp(segment.from, segment.to, from), tip);
            changed = true;
        }
        written = Mathf.Max(written, until);
        if (changed) paper.Apply();
    }

    // 두 도트 굵기로 긋는다.
    void Draw(Vector2 from, Vector2 to)
    {
        int steps = Mathf.CeilToInt(Vector2.Distance(from, to) * DotsPerUnit * 2f);
        for (int i = 0; i <= steps; i++)
        {
            Vector2 dot = Vector2.Lerp(from, to, steps == 0 ? 0f : (float)i / steps) * DotsPerUnit;
            int x = Mathf.RoundToInt(dot.x), y = Mathf.RoundToInt(dot.y);
            for (int dx = -1; dx <= 0; dx++)
                for (int dy = -1; dy <= 0; dy++)
                    if (x + dx >= 0 && x + dx < paper.width && y + dy >= 0 && y + dy < paper.height)
                        paper.SetPixel(x + dx, y + dy, Lead);
        }
    }

    void OnDestroy()
    {
        Destroy(sprite);
        Destroy(paper);
    }
}
