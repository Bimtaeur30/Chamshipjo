using System.Collections;
using KIJ.Wish;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

namespace KIJ.Title
{
    // Created only by the title. Opening the cutscene directly still previews it in isolation.
    public sealed class WishExamFlow : MonoBehaviour
    {
        public static void Begin(int intro, int exam)
        {
            var flow = new GameObject("Wish • Intro to exam").AddComponent<WishExamFlow>();
            DontDestroyOnLoad(flow.gameObject);
            flow.StartCoroutine(flow.Play(intro, exam));
        }

        IEnumerator Play(int intro, int exam)
        {
            yield return SceneManager.LoadSceneAsync(intro);
            var stage = FindAnyObjectByType<WishStage>();
            if (!stage || stage.gameObject.scene.buildIndex != intro ||
                !stage.TryGetComponent(out PlayableDirector director) || !director.playableAsset)
            {
                Debug.LogError("소원 컷씬의 WishStage 또는 PlayableDirector를 찾지 못했습니다.");
                Destroy(gameObject);
                yield break;
            }

            // Dialogue pauses many times. Wait for the end of the final silent fade.
            while (director && director.time < director.duration - .001)
                yield return null;
            if (director && SceneManager.GetActiveScene().buildIndex == intro)
                SceneManager.LoadSceneAsync(exam);
            Destroy(gameObject);
        }
    }
}
