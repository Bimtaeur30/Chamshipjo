using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

/// <summary>
/// 씬과 스크립트가 한꺼번에 바뀌면, Unity는 새 스크립트를 컴파일하기 전에 열려 있던 씬부터 다시 불러온다.
/// 그러면 새로 생긴 칸은 씬 파일에 값이 있어도 빈 채로 남아 NullReferenceException이 난다.
/// 컴파일이 끝난 뒤 열려 있는 KSY 씬을 파일에서 한 번 더 불러와 채운다.
/// 저장하지 않은 변경이 있거나 재생 중이면 건드리지 않는다.
/// </summary>
[InitializeOnLoad]
static class PixelUISceneRefresher
{
    const string Folder = "Assets/KSY/";
    const string SeenKey = "PixelUISceneRefresher.";

    static PixelUISceneRefresher() => EditorApplication.delayCall += Refresh;

    static void Refresh()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.sceneCount != 1) return;

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.path.StartsWith(Folder) || !File.Exists(scene.path)) return;

        // 마지막으로 불러온 뒤에 파일이 바뀌지 않았으면 그대로 둔다.
        string key = SeenKey + scene.path;
        string written = File.GetLastWriteTimeUtc(scene.path).Ticks.ToString();
        if (SessionState.GetString(key, string.Empty) == written || scene.isDirty) return;

        SessionState.SetString(key, written);
        EditorSceneManager.OpenScene(scene.path);
    }
}
