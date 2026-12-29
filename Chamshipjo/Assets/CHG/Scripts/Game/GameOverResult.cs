using System.Collections;
using UnityEngine;

/// <summary>게임 오버와 클리어 씬의 성적표에 방금 끝난 게임의 기록을 넣고, 답안지에서 고른 곳으로 보낸다.</summary>
public class GameOverResult : MonoBehaviour
{
    [Tooltip("Play On Start는 꺼 둔다.")]
    [SerializeField] ResultReport report;
    [SerializeField] string gameScene = "BuildInGameScene";
    [SerializeField] string titleScene = "ExamTitle";

    IEnumerator Start()
    {
        // 씬 전환이 화면을 다 열 때까지는 시간이 멈춰 있다. 가려진 채로 연출이 시작되지 않게 기다린다.
        while (Time.timeScale == 0f) yield return null;
        report.Show(GameRecord.Solved, GameRecord.Parried, GameRecord.Seconds);
    }

    /// <summary>"다시 하기"에 연결한다.</summary>
    public void Retry() => SceneLoader.Load(gameScene);

    /// <summary>"타이틀로"에 연결한다.</summary>
    public void GoToTitle() => SceneLoader.Load(titleScene);

    /// <summary>클리어 성적표의 "계속하기"에 연결한다.</summary>
    public void GoToStory() => SceneLoader.Load("Homecoming");
}
