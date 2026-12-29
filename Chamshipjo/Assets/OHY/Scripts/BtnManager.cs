using KSY.Tutorial;
using UnityEngine;

namespace OHY.Scripts
{
    public class BtnManager : MonoBehaviour
    {
        [Tooltip("처음 시작하면 여는 컷씬. 끝나면 튜토리얼로 이어진다.")]
        [SerializeField] private string cutsceneScene = "StartScene";
        [Tooltip("튜토리얼을 이미 끝냈거나 건너뛰었으면 바로 여는 씬.")]
        [SerializeField] private string gameScene = "BuildInGameScene";

        /// <summary>"시작하기"에 연결한다.</summary>
        public void StartGame() => SceneLoader.Load(TutorialRecord.Done ? gameScene : cutsceneScene);

        /// <summary>"게임 종료"에 연결한다.</summary>
        public void ExitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
