using System.Collections;
using KSY.Tutorial;
using UnityEngine;
using UnityEngine.UI;

namespace KSY.Pause
{
    /// <summary>
    /// 일시정지 메뉴의 모습. 가로선이 그어져 위아래로 펼쳐지고, 하얀 띠가 고른 칸으로 미끄러지고, 고르면 그 줄로 접힌다.
    /// 무엇을 골랐는지만 알려 주고, 고른 뒤에 할 일은 PauseUI가 맡는다. 거리는 도트 단위다.
    /// </summary>
    public sealed class PauseUIMenu : PixelUIAnimatedScreen
    {
        [Tooltip("통째로 켜고 끄는 부분.")]
        [SerializeField] GameObject screen;
        [SerializeField] TutorialHatch hatch;
        [Tooltip("빗금을 뺀 나머지. 1920x1080이고 화면의 가운데에 있다.")]
        [SerializeField] RectTransform stage;
        [Tooltip("검은 판. 색과 투명도는 이 오브젝트의 Image에서 바꾼다.")]
        [SerializeField] PauseUIWindow panel;
        [Tooltip("고른 칸을 덮는 띠. 첫 칸에 맞춰 놓으면 다른 칸도 같은 간격으로 덮는다.")]
        [SerializeField] PauseUIWindow band;
        [SerializeField] Graphic bandFace;
        [SerializeField] Color pressedBand = new Color32(0xb9, 0xb6, 0xc2, 0xff);
        [Tooltip("위에서부터 차례로 넣는다. 처음에는 첫 칸이 골라져 있다.")]
        [SerializeField] PauseUIItem[] items;
        [SerializeField] PauseUISound sound;

        [Header("도트")]
        [SerializeField, Min(0.01f)] float pixelSize = 6f;
        [Tooltip("빗금의 도트 크기. Hatch의 Pixel Size와 같아야 한다.")]
        [SerializeField, Min(0.01f)] float hatchPixelSize = 4f;

        // 여는 연출. 연 뒤에 지난 시간이다.
        const float LineTime = 0.08f, LineHeight = 2f;
        const float UnfoldAt = 0.07f, UnfoldTime = 0.2f, UnfoldBounce = 0.84f;
        const float GatherTime = 0.28f;
        const float WordsAt = 0.15f, WordDelay = 0.04f, RiseTime = 0.2f;
        const float BandAt = 0.27f;
        // 닫는 연출. 고른 뒤에 지난 시간이다. 누르지 않고 닫으면 눌리는 모습을 건너뛴다.
        const float FoldAt = 0.12f, FoldTime = 0.13f;
        const float ClearAt = 0.2f, ClearTime = 0.18f;
        const float CancelAt = 0.14f, CloseEnd = 0.42f;

        PauseUIBand slidingBand;
        PauseUIHatch gatheringHatch;
        Rect plate;
        Vector2 bandOffset;
        PauseUIItem selected;
        bool accepting, chosen, pressed, covered;

        /// <summary>마지막으로 고른 것.</summary>
        public PauseUIChoice Chosen { get; private set; }

        void Awake()
        {
            panel.Setup(pixelSize);
            band.Setup(pixelSize);
            foreach (PauseUIItem item in items)
            {
                item.Setup(pixelSize);
                item.Pointed += Select;
                item.Pressed += Press;
            }
            plate = panel.Home;
            bandOffset = band.Home.position - items[0].Area.position;
            slidingBand = new PauseUIBand(band, bandFace, pressedBand);
            gatheringHatch = new PauseUIHatch(hatch, stage, pixelSize, hatchPixelSize);
            Hide();
        }

        /// <summary>연출 없이 바로 치운다.</summary>
        public void Hide()
        {
            accepting = covered = false;
            selected = items[0];
            screen.SetActive(false);
        }

        /// <summary>메뉴를 펼치고, 하나를 골라 다 접힐 때까지 기다린다. 고른 것은 Chosen에 남는다.</summary>
        public IEnumerator Show()
        {
            Prepare();
            sound.Open();
            float opened = 0f;
            while (!chosen)
            {
                Unfold(opened);
                slidingBand.Draw();
                yield return null;
                opened += Step();
            }
            accepting = false;

            sound.Close();
            float closed = pressed ? 0f : CancelAt;
            while (closed < CloseEnd)
            {
                Unfold(opened);
                Fold(closed);
                yield return null;
                float delta = Step();
                opened += delta;
                closed += delta;
            }

            // 게임으로 돌아가지 않으면 빗금은 그대로 두고 메뉴만 치운다.
            covered = Chosen != PauseUIChoice.Continue;
            stage.gameObject.SetActive(false);
            hatch.Exclude(null);
            if (covered) gatheringHatch.Open(plate.center, 0f);
            else Hide();
        }

        /// <summary>아무것도 누르지 않고 닫는다. 계속하기를 고른 것과 같다.</summary>
        public void Cancel()
        {
            if (accepting) Choose(PauseUIChoice.Continue, false);
        }

        void Prepare()
        {
            chosen = false;
            accepting = true;
            slidingBand.Hide(BandArea(selected));
            foreach (PauseUIItem item in items) item.Rest();
            // 켜기 전에 자리를 잡아, 지난번 모습이 한 프레임 비치지 않게 한다.
            Unfold(0f);
            stage.gameObject.SetActive(true);
            screen.SetActive(true);
        }

        void Select(PauseUIItem item)
        {
            if (!accepting || item == selected) return;
            selected = item;
            slidingBand.MoveTo(BandArea(item));
            item.Hop();
            sound.Slide();
        }

        void Press(PauseUIItem item)
        {
            if (!accepting) return;
            Select(item);
            sound.Press();
            Choose(item.Choice, true);
        }

        void Choose(PauseUIChoice choice, bool byPress)
        {
            Chosen = choice;
            pressed = byPress;
            chosen = true;
            accepting = false;
        }

        Rect BandArea(PauseUIItem item) => new Rect(item.Area.position + bandOffset, band.Home.size);

        float Step()
        {
            float delta = Timeline.Delta;
            slidingBand.Tick(delta);
            foreach (PauseUIItem item in items) item.Tick(delta);
            return delta;
        }

        void Unfold(float time)
        {
            float half = plate.width * 0.5f * PixelUIEase.Out(time / LineTime);
            float unfolded = (time - UnfoldAt) / UnfoldTime;
            // 살짝 지나쳤다가 제 크기로 돌아온다.
            float height = unfolded <= 0f ? LineHeight : Mathf.LerpUnclamped(LineHeight, plate.height,
                Mathf.Lerp(PixelUIEase.Out(unfolded), PixelUIEase.Overshoot(unfolded), UnfoldBounce));
            Vector2 center = plate.center;
            panel.SetVisible(true);
            panel.Place(center.x - half, center.y - height * 0.5f, center.x + half, center.y + height * 0.5f);
            hatch.Exclude((RectTransform)panel.transform);

            gatheringHatch.Open(center, covered ? 0f : 1f - PixelUIEase.Out(time / GatherTime));
            for (int i = 0; i < items.Length; i++) items[i].Rise((time - WordsAt - WordDelay * i) / RiseTime);
            if (time >= BandAt) slidingBand.Show();
        }

        // 고른 줄로 접힌다.
        void Fold(float time)
        {
            Rect row = BandArea(selected);
            float folded = Mathf.Clamp01((time - FoldAt) / FoldTime);
            folded *= folded * folded;
            panel.SetVisible(folded < 1f);
            panel.Place(plate.xMin, Mathf.Lerp(plate.yMin, row.center.y, folded), plate.xMax, Mathf.Lerp(plate.yMax, row.center.y, folded));
            hatch.Exclude(folded < 1f ? (RectTransform)panel.transform : null);

            float cleared = Mathf.Clamp01((time - ClearAt) / ClearTime);
            if (Chosen == PauseUIChoice.Continue && cleared > 0f)
                gatheringHatch.Open(new Vector2(plate.center.x, row.center.y), PixelUIEase.In(cleared));
            slidingBand.DrawChosen(time);
        }
    }
}
