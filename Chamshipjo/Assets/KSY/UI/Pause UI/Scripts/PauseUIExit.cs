using UnityEngine;
using UnityEngine.SceneManagement;

namespace KSY.Pause
{
    /// <summary>일시정지 화면에서 다른 씬으로 나간다. 팀의 씬 전환(SceneLoader)을 쓴다.</summary>
    public sealed class PauseUIExit
    {
        readonly PauseUIFreeze freeze;

        public PauseUIExit(PauseUIFreeze freeze)
        {
            this.freeze = freeze;
        }

        /// <returns>열 수 없는 씬이면 false. 이때는 게임이 멈춘 채로 남는다.</returns>
        public bool Load(string sceneName)
        {
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"'{sceneName}' 씬을 열 수 없습니다. 이름이 맞는지, Build Profiles의 씬 목록에 있는지 확인하세요.");
                return false;
            }
            // 화면이 덮이는 동안에도 게임은 멈춰 있어야 하고, 시간은 새 씬이 다 열린 뒤 SceneLoader가 되돌린다.
            freeze.LeaveTimeStopped();
            SceneLoader.Load(sceneName);
            return true;
        }

        /// <summary>지금 씬을 처음부터 다시 연다.</summary>
        public bool Restart()
        {
            Scene scene = SceneManager.GetActiveScene();
#if UNITY_EDITOR
            // 에디터에서는 씬 목록에 없는 시험용 씬도 다시 열 수 있다. 이때는 전환 효과가 없다.
            if (!Application.CanStreamedLevelBeLoaded(scene.name))
            {
                freeze.End();
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single));
                return true;
            }
#endif
            return Load(scene.name);
        }
    }
}
