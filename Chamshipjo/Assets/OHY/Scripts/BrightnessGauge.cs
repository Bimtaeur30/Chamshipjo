using UnityEngine;
using UnityEngine.UI;

namespace OHY.Scripts
{
    /// <summary>OHY 설정 씬 전용 표시부. 입력과 저장은 기존 밝기 슬라이더가 담당한다.</summary>
    public sealed class BrightnessGauge : MaskableGraphic
    {
        [SerializeField] Color emptyColor = new Color32(0x86, 0xb0, 0x97, 0xff);

        protected override void OnEnable()
        {
            base.OnEnable();
            if (Application.isPlaying) SettingsUIData.Changed += SetVerticesDirty;
        }

        protected override void OnDisable()
        {
            SettingsUIData.Changed -= SetVerticesDirty;
            base.OnDisable();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            int filled = Application.isPlaying
                ? SettingsUIData.Get(SettingsUIKey.Brightness)
                : SettingsUIData.GetDefault(SettingsUIKey.Brightness);

            // 한 칸은 9도트 간격, 네모는 7도트. 지우개 효과가 자를 수 있게 사각형 단위로 그린다.
            Rect bounds = rectTransform.rect;
            float step = bounds.width / SettingsUIData.Levels;
            float dot = step / 9f;
            float size = 7f * dot;
            float y = bounds.center.y - size / 2f;
            for (int i = 0; i < SettingsUIData.Levels; i++)
            {
                float x = bounds.xMin + i * step + dot;
                if (i < filled)
                {
                    Box(mesh, x, y, size, size, color);
                    continue;
                }

                Box(mesh, x, y, size, dot, emptyColor);
                Box(mesh, x, y + size - dot, size, dot, emptyColor);
                Box(mesh, x, y + dot, dot, size - 2f * dot, emptyColor);
                Box(mesh, x + size - dot, y + dot, dot, size - 2f * dot, emptyColor);
            }
        }

        static void Box(VertexHelper mesh, float x, float y, float width, float height, Color32 tint)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(new Vector3(x, y), tint, Vector2.zero);
            mesh.AddVert(new Vector3(x, y + height), tint, Vector2.zero);
            mesh.AddVert(new Vector3(x + width, y + height), tint, Vector2.zero);
            mesh.AddVert(new Vector3(x + width, y), tint, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start + 2, start + 3, start);
        }
    }
}
