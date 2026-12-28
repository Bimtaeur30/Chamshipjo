using UnityEngine;
using UnityEngine.UI;

/// <summary>저장했다는 표시. 테두리를 노란 분필로 긋고, "저장됨"과 빨간 체크를 보여 준 뒤 원래대로 돌아온다.</summary>
public class SettingsUISaveMark
{
    const float ShownTime = 1.3f;
    const float StrokeTime = 0.18f;
    const float TextAt = 0.1f;
    // 체크가 들어갈 자리만큼 글자를 옮기는 거리 (도트)
    const float TextShift = 6f;

    const float CheckAt = 0.12f;
    // 체크를 긋기 시작한 뒤 각 장면이 끝나는 때
    const float DrawnAt = 0.12f;
    static readonly float[] SwellUntil = { 0.18f, 0.23f };
    const float RubAt = 0.95f;
    const float RubTime = 0.2f;

    static readonly Color32 DustColor = new Color32(0xff, 0xe0, 0x7a, 0xff);

    readonly SettingsUIBoard board;
    readonly SettingsUIBox box;
    readonly RawImage check;
    readonly string label;

    float time = float.PositiveInfinity;

    public SettingsUISaveMark(SettingsUIBoard board, SettingsUIBox box, RawImage check, string label)
    {
        this.board = board;
        this.box = box;
        this.check = check;
        this.label = label;
    }

    public void Show()
    {
        Hide();
        time = 0f;
        board.Sound.SaveStroke();
    }

    public void Hide()
    {
        time = float.PositiveInfinity;
        box.Unmark();
        check.enabled = false;
    }

    public void Tick(float deltaTime)
    {
        if (time >= ShownTime) return;
        float before = time;
        time += deltaTime;
        if (time >= ShownTime)
        {
            Hide();
            return;
        }

        box.Stroke(Mathf.Clamp01(time / StrokeTime));
        if (before < TextAt && time >= TextAt) box.Mark(label, TextShift * board.PixelSize);
        if (before < StrokeTime && time >= StrokeTime)
        {
            board.Shake(new Vector2(0f, -1.6f));
            board.Puff(new Vector2(197f, -142f), 12, 90f, 180f, 95f, 0.3f, DustColor);
            board.Sound.SavePop();
        }

        int frame = CheckFrame(time - CheckAt);
        check.enabled = frame != PixelUICheckFrames.Empty;
        check.uvRect = PixelUICheckFrames.Cell(frame);
    }

    static int CheckFrame(float time)
    {
        if (time <= 0f) return PixelUICheckFrames.Empty;
        if (time < DrawnAt) return PixelUICheckFrames.Drawn(time / DrawnAt);
        for (int i = 0; i < SwellUntil.Length; i++)
            if (time < SwellUntil[i]) return PixelUICheckFrames.Swell(i);
        return time < RubAt ? PixelUICheckFrames.Drawn(1f) : PixelUICheckFrames.Rubbed((time - RubAt) / RubTime);
    }
}
