using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>씬 전환을 확인하는 임시 테스트용. Space를 누르면 정한 씬으로 넘어간다.</summary>
public class SceneLoadTestDriver : MonoBehaviour
{
    [Tooltip("Build Profiles의 씬 목록에 들어 있는 씬 이름")]
    [SerializeField] string sceneName = "ExamTest";

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) SceneLoader.Load(sceneName);
    }
}
