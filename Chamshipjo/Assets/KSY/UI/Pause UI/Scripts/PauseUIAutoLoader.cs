using Chamshipjo.Game;
using KIJ.Homecoming;
using KSY.Tutorial;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KSY.Pause
{
    /// <summary>
    /// 보스전, 튜토리얼, 컷신 씬이 열리면 일시정지 화면을 저절로 띄운다. 씬 파일은 고치지 않는다.
    /// 끄려면 Resources/KSY/Pause UI 프리팹의 Auto Load를 끈다.
    /// </summary>
    static class PauseUIAutoLoader
    {
        const string PrefabPath = "KSY/Pause UI";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Listen()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (Object.FindAnyObjectByType<PauseUI>() != null) return;
            if (!Has<BossExamFlow>() && !Has<TutorialDirector>() && !Has<LoadSceneAfterCutscene>() && !Has<HomecomingStage>()) return;

            var prefab = Resources.Load<PauseUI>(PrefabPath);
            if (prefab == null || !prefab.AutoLoad) return;
            SceneManager.MoveGameObjectToScene(Object.Instantiate(prefab).gameObject, scene);
        }

        static bool Has<T>() where T : Object => Object.FindAnyObjectByType<T>() != null;
    }
}
