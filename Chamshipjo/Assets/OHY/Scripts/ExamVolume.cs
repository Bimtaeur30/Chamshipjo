using UnityEngine;
using UnityEngine.UI;

namespace OHY.Scripts
{
    /// <summary>시험지의 음량 눈금. 입력, 저장, 효과음은 원래 슬라이더가 담당한다.</summary>
    public sealed class ExamVolume : MaskableGraphic
    {
        [SerializeField] SettingsUIKey key;
        [SerializeField] Color emptyColor;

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
            int value = Application.isPlaying ? SettingsUIData.Get(key) : SettingsUIData.GetDefault(key);
            Rect r = rectTransform.rect;
            float step = r.width / SettingsUIData.Levels;
            float unit = step / 9f;
            float side = unit * 7;
            float y = r.center.y - side / 2;
            for (int n = 0; n < SettingsUIData.Levels; n++)
            {
                float x = r.xMin + step * n + unit;
                if (n < value) Box(x, y, side, side, color);
                else
                {
                    Box(x, y, side, unit, emptyColor);
                    Box(x, y + side - unit, side, unit, emptyColor);
                    Box(x, y + unit, unit, side - 2 * unit, emptyColor);
                    Box(x + side - unit, y + unit, unit, side - 2 * unit, emptyColor);
                }
            }

            void Box(float x, float bottom, float width, float height, Color32 tint)
            {
                int i = mesh.currentVertCount;
                mesh.AddVert(new Vector3(x, bottom), tint, Vector2.zero);
                mesh.AddVert(new Vector3(x, bottom + height), tint, Vector2.zero);
                mesh.AddVert(new Vector3(x + width, bottom + height), tint, Vector2.zero);
                mesh.AddVert(new Vector3(x + width, bottom), tint, Vector2.zero);
                mesh.AddTriangle(i, i + 1, i + 2);
                mesh.AddTriangle(i, i + 2, i + 3);
            }
        }
    }
}
