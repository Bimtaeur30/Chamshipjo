using System.Collections;
using UnityEngine;

/// <summary>성적표의 답안지. 칸을 하나 고르면 체크를 긋고 그 칸의 동작을 실행한다. 한 번 고르면 바꿀 수 없다.</summary>
public class ResultAnswerSheet
{
    // 다 그은 체크를 보여 주는 시간.
    const float ChosenDelay = 0.35f;

    readonly MonoBehaviour runner;
    readonly ResultAnswer[] answers;
    readonly ResultSound sound;
    readonly PixelUITimeline timeline;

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

    /// <summary>체크를 지우고 고를 수 없게 한다. 다시 고르게 하려면 이다음에 Open을 부른다.</summary>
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
        foreach (ResultAnswer answer in answers) answer.Lock(answer == chosen);
        runner.StartCoroutine(CheckAndRun(chosen));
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
