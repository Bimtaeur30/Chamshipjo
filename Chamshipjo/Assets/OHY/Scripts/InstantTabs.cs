using UnityEngine;

namespace OHY.Scripts
{
    /// <summary>OHY 설정창에서만 지우개 연출 없이 두 탭을 전환한다.</summary>
    [DisallowMultipleComponent]
    public sealed class InstantTabs : MonoBehaviour
    {
        [SerializeField] SettingsUITab[] tabs;
        [SerializeField] GameObject[] pages;
        [SerializeField] SettingsUIBox resetBox;
        [SerializeField] SettingsUISound sound;
        [SerializeField] float pixelSize = 6f;

        SettingsUIRow[][] rows;
        int selected;
        bool closing;

        // 공용 창은 열릴 때마다 첫 페이지를 표시한다.
        void OnEnable()
        {
            selected = 0;
            closing = false;
        }

        // 돌아가는 중에는 임시 설정을 다시 바꾸지 않는다.
        public void BeginClosing() => closing = true;

        void Start()
        {
            // 이 프리팹의 탭과 초기화 버튼에 Awake에서 등록된 지우개 동작만 교체한다.
            rows = new SettingsUIRow[pages.Length][];
            for (int i = 0; i < pages.Length; i++)
            {
                int index = i;
                rows[i] = pages[i].GetComponentsInChildren<SettingsUIRow>(true);
                var click = tabs[i].Button.onClick;
                click.RemoveAllListeners();
                click.AddListener(() => Select(index));
            }
            resetBox.Button.onClick.RemoveAllListeners();
            resetBox.Button.onClick.AddListener(ResetSelected);
        }

        void Select(int index)
        {
            if (closing) return;
            sound.Tab();
            if (index == selected) return;

            pages[selected].SetActive(false);
            selected = index;
            pages[selected].SetActive(true);
            for (int i = 0; i < tabs.Length; i++)
                tabs[i].Select(i == selected, pixelSize);

            // 비활성 페이지의 화살표도 처음 보이는 프레임부터 사용할 수 있게 한다.
            foreach (var row in rows[selected])
            {
                row.Write(1f);
                row.AttachPieces(1f);
            }
        }

        void ResetSelected()
        {
            if (closing) return;
            resetBox.Press();
            sound.Press();
            foreach (var row in rows[selected])
            {
                SettingsUIData.Set(row.Key, SettingsUIData.GetDefault(row.Key));
                row.Refresh();
            }
        }

        void LateUpdate()
        {
            // 공용 창이 매 프레임 첫 탭을 높게 배치하므로 선택한 탭과 높이를 맞바꾼다.
            if (selected == 0) return;
            var first = (RectTransform)tabs[0].transform;
            var active = (RectTransform)tabs[selected].transform;
            Vector2 a = first.anchoredPosition, b = active.anchoredPosition;
            first.anchoredPosition = new Vector2(a.x, b.y);
            active.anchoredPosition = new Vector2(b.x, a.y);
        }
    }
}
