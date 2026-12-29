using System.Collections;
using UnityEngine;
using UnityEngine.Playables;

/// <summary>컷씬 타임라인이 끝까지 재생되면 전환 효과와 함께 다음 씬을 연다. 타임라인이 있는 오브젝트에 붙인다.</summary>
[RequireComponent(typeof(PlayableDirector))]
public class LoadSceneAfterCutscene : MonoBehaviour
{
    // 타임라인의 시간은 끝에 딱 맞지 않을 수 있다.
    const double EndMargin = 0.001;

    [Tooltip("컷씬이 끝나면 여는 씬. Build Profiles의 씬 목록에 있어야 한다.")]
    [SerializeField] string nextScene;

    IEnumerator Start()
    {
        PlayableDirector director = GetComponent<PlayableDirector>();
        // 대사를 기다리느라 여러 번 멈추므로 재생 상태가 아니라 시간으로 끝을 안다.
        while (director.time < director.duration - EndMargin) yield return null;
        SceneLoader.Load(nextScene);
    }
}
