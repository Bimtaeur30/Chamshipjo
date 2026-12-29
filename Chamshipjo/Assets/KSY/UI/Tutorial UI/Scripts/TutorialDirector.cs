using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace KSY.Tutorial
{
    /// <summary>튜토리얼의 진행. 단계를 차례로 실행하고, 건너뛰기와 끝난 뒤를 맡는다.</summary>
    public sealed class TutorialDirector : MonoBehaviour
    {
        [SerializeField] TutorialStage stage;
        [SerializeField] TutorialView view;
        [Tooltip("컷 씬에서 이어지는 첫 장면.")]
        [SerializeField] TutorialOpening opening;
        [Tooltip("위에서부터 차례로 한다. 수를 바꾸면 화면 왼쪽 아래의 진행 점도 같이 맞춘다.")]
        [SerializeField] TutorialStep[] steps = new TutorialStep[0];
        [Tooltip("100점을 받고 시험 날 아침이 되는 마지막 장면.")]
        [SerializeField] TutorialFinale finale;
        [Tooltip("끝나거나 건너뛰면 여는 씬. Build Profiles의 씬 목록에 있어야 한다.")]
        [SerializeField] string nextScene = "GameTest";
        [Tooltip("통과 도장이 찍힐 때 게임 화면이 흔들리는 세기.")]
        [SerializeField, Min(0f)] float stampShake = 0.55f;

        void Start()
        {
            foreach (TutorialPart part in Parts) part.Setup(stage, view);
            view.Skipped += Skip;
            view.Stamped += () => stage.Shake(stampShake);
            Begin(false);
        }

        IEnumerable<TutorialPart> Parts
        {
            get
            {
                yield return opening;
                foreach (TutorialStep step in steps) yield return step;
                yield return finale;
            }
        }

        /// <summary>마무리 종이의 답안 칸에 연결한다.</summary>
        public void GoToExam() => OpenNextScene();

        /// <summary>마무리 종이의 답안 칸에 연결한다.</summary>
        public void PracticeAgain() => Begin(true);

        /// <param name="again">다시 연습하는 것이면 첫 이야기는 건너뛴다.</param>
        void Begin(bool again)
        {
            StopAll();
            view.ResetScreen();
            stage.ResetPlayer();
            StartCoroutine(Run(again));
        }

        IEnumerator Run(bool again)
        {
            yield return opening.Play(again);
            for (int i = 0; i < steps.Length; i++)
            {
                yield return steps[i].Prepare();
                view.Open(i, steps[i].Title, steps[i].Goal);
                yield return steps[i].Play();
                yield return view.Pass(i);
            }
            stage.Controls.Allow(TutorialAbility.None);
            yield return finale.Play();
            TutorialRecord.Done = true;
            view.ShowEnding();
        }

        void Skip()
        {
            StopAll();
            TutorialRecord.Done = true;
            // 씬 목록에 없으면 넘어갈 수 없으므로, 멈춘 화면 대신 마무리 종이를 보여 준다.
            if (Application.CanStreamedLevelBeLoaded(nextScene)) OpenNextScene();
            else view.ShowEnding();
        }

        void OpenNextScene() => SceneLoader.Load(nextScene);

        void StopAll()
        {
            StopAllCoroutines();
            foreach (TutorialPart part in Parts) part.Stop();
            stage.Halt();
        }
    }
}
