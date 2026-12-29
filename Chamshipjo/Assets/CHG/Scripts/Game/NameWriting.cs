using System.Collections.Generic;
using UnityEngine;

/// <summary>시험지의 성명 칸에 타이틀에서 입력한 이름을 한 획씩 쓴다.</summary>
public class NameWriting : MonoBehaviour
{
    const int DotsPerUnit = 24;
    const float Width = 4.4f, Height = 1.3f;
    const float LetterSize = 1.05f, LetterGap = 1.32f, Margin = 0.3f;
    const float LiftTime = 0.45f; // 획 사이에 연필을 드는 시간. 글자 크기만큼 긋는 시간이 1이다.
    static readonly Color32 Lead = new(52, 50, 58, 255);

    Vector2? last;
    readonly List<(float start, TMPro.TextMeshPro glyph)> printed = new();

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

    void Stroke(Rect box, string path)
    {
        // Each digit pair is an (x,y) point on a 0..9 grid, starting at bottom left.
        for (int i = 0; i < path.Length; i += 2)
        {
            Vector2 point = Rect.NormalizedToPoint(box, new Vector2(path[i]-'0', path[i+1]-'0') / 9f);
            if (last.HasValue)
                Add(last.Value, point, i == 0 ? LiftTime : Vector2.Distance(last.Value, point), i != 0);
            last = point;
        }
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

        string name = KTJ.ExamStudent.FullName;
        for (int i = 0; i < name.Length; i++)
        {
            var box = new Rect(Margin + i * LetterGap, .1f, LetterSize, LetterSize);
            if (KTJ.NameStrokes.Write(name[i], box, Stroke)) continue;

            // Non-Hangul characters use the same typeface as the paper's name label.
            var glyph = Instantiate(transform.parent.Find("NameLabel").GetComponent<TMPro.TextMeshPro>(), transform);
            glyph.transform.localPosition = box.center;
            glyph.fontSize = 10;
            glyph.sortingOrder = order;
            glyph.color = Lead;
            glyph.richText = false;
            glyph.text = name[i].ToString();
            printed.Add((total, glyph));
            var top = new Vector2(box.xMin,box.yMax);
            if (last.HasValue) Add(last.Value,top,LiftTime,false);
            last = new Vector2(box.xMax,box.yMin);
            Add(top,last.Value,2f,false);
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
        foreach (var item in printed) item.glyph.enabled = until > item.start + 1f;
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
