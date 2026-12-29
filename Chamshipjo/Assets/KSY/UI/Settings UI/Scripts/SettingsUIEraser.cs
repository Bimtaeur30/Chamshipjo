using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>받침대의 지우개. 칠판을 문질러 지우고 제자리로 돌아온다. 거리는 칠판의 왼쪽 위에서 잰 도트 단위고 아래로 갈수록 커진다.</summary>
public class SettingsUIEraser
{
    static readonly Vector2 Home = new Vector2(96f, 150f);
    const float Width = 38f;
    const float FirstStroke = 43f;
    const float RubDustPerSecond = 42f;

    readonly SettingsUIBoard board;
    readonly RectTransform rect;
    readonly Graphic shadow; // 받침대에 닿아 있을 때만 보인다
    readonly SettingsUISmear smear;
    readonly PixelUITimeline timeline;

    Vector2 position = Home;
    float lift;

    public SettingsUIEraser(SettingsUIBoard board, RectTransform rect, Graphic shadow, SettingsUISmear smear, PixelUITimeline timeline)
    {
        this.board = board;
        this.rect = rect;
        this.shadow = shadow;
        this.smear = smear;
        this.timeline = timeline;
        smear.Setup(board.Erase, board.PixelSize);
    }

    /// <summary>받침대에 바로 내려놓고 문지른 자국을 없앤다.</summary>
    public void Clear()
    {
        position = Home;
        lift = 0f;
        smear.Clear();
    }

    public void Tick(float deltaTime) => smear.Tick(deltaTime);

    public void Place()
    {
        rect.anchoredPosition = new Vector2(Mathf.Round(position.x), Mathf.Round(lift) - Mathf.Round(position.y)) * board.PixelSize;
        shadow.enabled = position == Home && lift <= 0f;
    }

    /// <summary>
    /// 지우개를 집어 올려 위에서부터 한 줄씩 쓱싹 문지른다.
    /// everything이면 막대까지 지우고 화살표도 치고 지나간다.
    /// </summary>
    public IEnumerator Wipe(SettingsUIRow[] rows, float left, float right, float strokeTime, bool everything)
    {
        Vector2 from = position;
        board.Erase.Begin(everything);
        yield return timeline.Animate(0.09f, t =>
        {
            position = Vector2.Lerp(from, new Vector2(left, FirstStroke), PixelUIEase.Out(t));
            lift = 5f * Mathf.Sin(Mathf.PI * t);
        });
        for (int band = 0; band < SettingsUIErasedArea.BandCount; band++)
        {
            bool rightward = band % 2 == 0;
            float start = rightward ? left : right - Width;
            float end = rightward ? right - Width : left;
            float direction = rightward ? 1f : -1f;
            float y = FirstStroke + SettingsUIErasedArea.BandHeight * band;
            if (band > 0)
                yield return timeline.Animate(0.018f, t => position = new Vector2(start, Mathf.Lerp(y - SettingsUIErasedArea.BandHeight, y, t)));

            board.Sound.Rub();
            int current = band;
            yield return timeline.Animate(strokeTime, t =>
            {
                float before = position.x;
                position = new Vector2(Mathf.Lerp(start, end, EaseStroke(t)), y);
                board.Erase.Wipe(current, Mathf.Min(before, position.x), Mathf.Max(before, position.x) + Width);
                smear.Refresh();
                foreach (SettingsUIRow row in rows)
                {
                    row.Write(row.Written);
                    if (everything && row.IsBetween(SettingsUIErasedArea.BandTop(current), SettingsUIErasedArea.BandBottom(current)))
                        row.Knock(position.x, position.x + Width, direction);
                }
                if (Random.Range(0f, 1f) < RubDustPerSecond * timeline.Delta)
                    board.Puff(new Vector2(position.x + (rightward ? Width - 2f : 2f), -y - Random.Range(2f, 12f)), 1, rightward ? 20f : 160f, 50f, 70f, 0.35f);
            });
            board.Shake(new Vector2(0.65f * direction, 0f));
        }
    }

    /// <summary>받침대로 돌아가 탁 놓인다.</summary>
    public IEnumerator Return()
    {
        if (position == Home) yield break;
        Vector2 from = position;
        yield return timeline.Animate(0.17f, t =>
        {
            float hop = 14f * Mathf.Sin(Mathf.PI * t);
            position = new Vector2(Mathf.Lerp(from.x, Home.x, PixelUIEase.Out(t)), Mathf.Lerp(from.y, Home.y, t * t) - hop);
            lift = 4f * (1f - t);
        });
        position = Home;
        lift = 0f;
        board.Shake(new Vector2(0f, -1.4f));
        board.Puff(new Vector2(Home.x + Width * 0.5f, -163f), 8, 90f, 75f, 60f, 0.28f);
        board.Sound.EraserDown();
    }

    static float EaseStroke(float t) => t < 0.5f ? 2f * t * t : 1f - 2f * (1f - t) * (1f - t);
}
