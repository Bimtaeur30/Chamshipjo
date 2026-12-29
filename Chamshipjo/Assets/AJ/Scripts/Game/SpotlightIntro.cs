using System.Collections;
using KIJ.Wish;
using KSY.Tutorial;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Chamshipjo.Game
{
    /// <summary>
    /// 처음 나오는 것을 요정이 설명한다: 게임을 멈추고, 튜토리얼의 빗금과 동그라미로 짚으며 이야기 장면의 대화창에서 말한다.
    /// 부른 패턴이 중간에 끊겨도 스스로 끝까지 하고 시간을 되돌린다.
    /// </summary>
    public class SpotlightIntro : MonoBehaviour
    {
        /// <summary>대화창이 가리는 높이. 화면 아래에서부터 0~1.</summary>
        public const float Covered = 0.33f;

        [SerializeField] Canvas canvas;
        [SerializeField] TutorialSpotlight spotlight;
        [SerializeField] TutorialSound sound;
        [SerializeField, Tooltip("KIJ 의 대화창")] WishDialoguePanel panel;
        [SerializeField, Tooltip("대화창에 넣을 요정 얼굴 (KIJ/Wish/Fairy)")] TextAsset fairy;
        [SerializeField] string speaker = "요정";
        [SerializeField, Min(0f), Tooltip("글이 다 나온 뒤 누르지 않아도 넘어가기까지(실제 초)")] float autoNext = 4f;

        // 튜토리얼처럼, 때리느라 누르던 것 때문에 바로 넘어가지 않게 한다.
        const float ClickGuard = 0.9f, SpaceGuard = 0.2f;
        // 대화창은 타임라인의 한 대사(ClipTime)를 기준으로 움직인다. HoldTime 에서 멈춰 두었다가 넘길 때 나머지를 돌린다.
        const float ClipTime = 3f, HoldTime = 2.8f, Delay = 0.1f;
        const float ContentShift = 27f;      // 그림이 대화창 가운데보다 왼쪽에 그려져 있는 만큼

        public bool Playing { get; private set; }

        /// <summary>글은 두 줄까지. 길면 알아서 줄을 바꾼다.</summary>
        public static SpotlightIntro Play(SpotlightIntro prefab, params (TutorialSpot spot, string text)[] steps)
        {
            var intro = Instantiate(prefab);
            intro.panel.Hide();              // 켜질 때 나오는 미리보기 대사
            intro.Playing = true;
            intro.StartCoroutine(intro.Run(steps));
            return intro;
        }

        IEnumerator Run((TutorialSpot spot, string text)[] steps)
        {
            var face = FairyFace();
            Seat();
            for (int i = 0; i < steps.Length; i++)
            {
                var (spot, text) = steps[i];
                spotlight.Show(spot);
                sound.Circle();
                yield return Say(text, face, i > 0, i + 1 < steps.Length);    // 창은 두고 글만 바꾼다
            }
            panel.Hide();
            spotlight.Hide();
            Resume();
            yield return new WaitForSecondsRealtime(0.4f);   // 빗금이 걷히는 동안
            Destroy(gameObject);
        }

        // 글이 나오는 중에 누르면 글을 다 보여 주고, 다 나온 뒤에 누르면 넘어간다.
        IEnumerator Say(string text, Color32[] face, bool carryIn, bool carryOut)
        {
            bool revealed = false;
            float read = 0f, time = 0f;
            while (read < autoNext)
            {
                float t = Mathf.Min(time, HoldTime);
                panel.Show(speaker, text, Beat.Reply, t, ClipTime, Delay, carryIn, carryOut, revealed, time - t, face);
                yield return null;
                float dt = PixelUITimeline.LimitFrame(Time.unscaledDeltaTime);
                time += dt;
                if (panel.LineComplete) read += dt;
                if (!NextPressed(time)) continue;
                if (panel.LineComplete) break;
                revealed = true;
            }
            sound.Press();
            float held = Mathf.Max(0f, time - HoldTime);
            for (float t = HoldTime; t < ClipTime; t += PixelUITimeline.LimitFrame(Time.unscaledDeltaTime))
            {
                panel.Show(speaker, text, Beat.Reply, t, ClipTime, Delay, carryIn, carryOut, true, held, face);
                yield return null;
            }
        }

        static bool NextPressed(float time) =>
            (time >= SpaceGuard && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) ||
            (time >= ClickGuard && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);

        void Update()
        {
            if (Playing) Time.timeScale = 0f;      // 타격 멈칫이 시간을 되돌려도 다시 멈춘다
        }

        // ───────── 자리 ─────────

        // 언제나 시험지 화면의 아래쪽 가운데.
        void Seat()
        {
            var rect = panel.rectTransform;
            var screen = Camera.main.pixelRect;
            float scale = canvas.scaleFactor;
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0f);
            float x = screen.center.x / scale + ContentShift * rect.localScale.x;
            rect.anchoredPosition = new Vector2(Mathf.Round(x), Mathf.Round(screen.yMin / scale));
        }

        // Fairy.bytes 의 첫 장: 시간 1바이트 뒤에 32x32 RGBA. KIJ 의 WishFairy 와 같은 방식으로 읽는다.
        Color32[] FairyFace()
        {
            var face = new Color32[32 * 32];
            if (!fairy) return face;
            var data = fairy.bytes;
            for (int i = 0; i < face.Length; i++)
            {
                int at = 1 + i * 4;
                face[i] = new Color32(data[at], data[at + 1], data[at + 2], data[at + 3]);
            }
            return face;
        }

        void Resume()
        {
            Playing = false;
            Time.timeScale = 1f;
        }

        void OnDisable()
        {
            if (Playing) Resume();
        }
    }
}
