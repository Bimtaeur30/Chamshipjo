using System.Collections;
using UnityEngine;

/// <summary>성적표의 답안지. 칸을 하나 고르면 체크를 긋고 그 칸의 동작을 실행한다.</summary>
public class ResultAnswerSheet
{
    // 다 그은 체크를 보여 주는 시간.
    const float ChosenDelay = 0.35f;

    readonly MonoBehaviour runner;
    readonly ResultAnswer[] answers;
    readonly ResultSound sound;
    readonly PixelUITimeline timeline;

    Coroutine choosing;

    /// <param name="runner">체크를 긋는 코루틴을 돌리는 화면.</param>
    public ResultAnswerSheet(MonoBehaviour runner, ResultAnswer[] answers, ResultSound sound, PixelUITimeline timeline)
    {
        this.runner = runner;
        this.answers = answers;
        this.sound = sound;
        this.timeline = timeline;
        foreach (ResultAnswer answer in answers)
        {
            ResultAnswer chosen = answer;
            answer.Setup(sound);
            answer.Button.onClick.AddListener(() => Choose(chosen));
        }
    }

    /// <summary>체크를 지우고 고를 수 없게 한다.</summary>
    public void Close()
    {
        foreach (ResultAnswer answer in answers)
        {
            answer.ClearCheck();
            answer.SetInteractable(false);
        }
    }

    /// <summary>고를 수 있게 한다.</summary>
    public void Open()
    {
        foreach (ResultAnswer answer in answers) answer.SetInteractable(true);
    }

    void Choose(ResultAnswer chosen)
    {
        // 체크하는 동안 다른 칸을 고르면 마지막에 고른 것만 실행한다.
        if (choosing != null) runner.StopCoroutine(choosing);
        foreach (ResultAnswer answer in answers) answer.ClearCheck();
        choosing = runner.StartCoroutine(CheckAndRun(chosen));
    }

    IEnumerator CheckAndRun(ResultAnswer chosen)
    {
        sound.DrawDown();
        bool goingUp = false;
        for (float time = 0f; time < ResultAnswer.CheckTime; time += timeline.Delta)
        {
            if (!goingUp && time >= ResultAnswer.UpStart)
            {
                goingUp = true;
                sound.DrawUp();
            }
            chosen.DrawCheck(time);
            yield return null;
        }
        chosen.FinishCheck();
        sound.CheckPop();
        yield return timeline.Wait(ChosenDelay);
        chosen.InvokeChosen();
    }
}
