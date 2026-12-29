using System;
using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>칠판에 항목을 써 나가는 분필.</summary>
public class SettingsUIChalk
{
    const float WriteTime = 0.2f;
    const float WriteDelay = 0.045f;
    const float DustPerSecond = 33f;

    readonly SettingsUIBoard board;
    readonly PixelUITimeline timeline;

    public SettingsUIChalk(SettingsUIBoard board, PixelUITimeline timeline)
    {
        this.board = board;
        this.timeline = timeline;
    }

    /// <summary>줄마다 조금씩 늦게, 왼쪽부터 분필로 써 나간다. canceled가 참이 되면 그만둔다.</summary>
    public IEnumerator Write(SettingsUIRow[] rows, Func<bool> canceled)
    {
        int started = 0;
        float from = 1f;
        foreach (SettingsUIRow row in rows) from = Mathf.Min(from, row.Written);

        float total = WriteTime + WriteDelay * rows.Length;
        for (float time = 0f; time < total; time += timeline.Delta)
        {
            if (canceled()) yield break;
            for (int i = 0; i < rows.Length; i++)
            {
                float progress = Mathf.Clamp01((time - i * WriteDelay) / WriteTime);
                if (progress <= 0f) continue;
                if (started <= i)
                {
                    started = i + 1;
                    board.Sound.Chalk();
                }
                SettingsUIRow row = rows[i];
                if (row.Written < 1f) row.Write(Mathf.Max(row.Written, Mathf.Lerp(from, 1f, progress)));
                row.AttachPieces(progress);
                if (progress < 1f && Random.Range(0f, 1f) < DustPerSecond * timeline.Delta)
                    board.Puff(row.ChalkPoint + new Vector2(0f, Random.Range(-5f, 5f)), 1, 60f, 60f, 45f, 0.25f);
            }
            yield return null;
        }
        foreach (SettingsUIRow row in rows)
        {
            row.Write(1f);
            row.AttachPieces(1f);
        }
    }
}
