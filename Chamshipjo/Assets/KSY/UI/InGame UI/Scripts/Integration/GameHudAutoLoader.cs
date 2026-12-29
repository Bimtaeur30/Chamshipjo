using Exam;
using KTJ;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KSY.InGame
{
    /// <summary>
    /// Player와 ExamSheet가 함께 있는 씬이 열리면 인게임 화면을 저절로 띄운다. 씬 파일은 고치지 않는다.
    /// 끄려면 Resources/KSY/Game HUD Installer 프리팹의 Auto Load를 끈다.
    /// </summary>
    static class GameHudAutoLoader
    {
        const string PrefabPath = "KSY/Game HUD Installer";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Listen()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (Object.FindAnyObjectByType<GameHudInstaller>() != null) return;
            if (Object.FindAnyObjectByType<Player>() == null) return;
            if (Object.FindAnyObjectByType<ExamSheet>() == null) return;

            var prefab = Resources.Load<GameHudInstaller>(PrefabPath);
            if (prefab == null || !prefab.AutoLoad) return;
            SceneManager.MoveGameObjectToScene(Object.Instantiate(prefab).gameObject, scene);
        }
    }
}
