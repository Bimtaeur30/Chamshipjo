using UnityEngine;
using UnityEngine.UI;

namespace KSY.InGame
{
    public sealed class DurabilityBar : MaskableGraphic
    {
        int remaining, maximum;

        public void Show(int value, int max)
        {
            if (remaining == value && maximum == max) return;
            remaining = value;
            maximum = max;
            gameObject.SetActive(max > 0);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (maximum <= 0) return;
            void Bar(float x, float width, float height, Color32 tint)
            {
                int i = mesh.currentVertCount;
                mesh.AddVert(new Vector3(x, -height), tint, Vector2.zero);
                mesh.AddVert(new Vector3(x, height), tint, Vector2.zero);
                mesh.AddVert(new Vector3(x+width, height), tint, Vector2.zero);
                mesh.AddVert(new Vector3(x+width, -height), tint, Vector2.zero);
                mesh.AddTriangle(i,i+1,i+2);
                mesh.AddTriangle(i,i+2,i+3);
            }
            Bar(-96, 192, 9, new Color32(45, 17, 26, 255));
            float fraction = (float)remaining / maximum;
            var tint = fraction <= .3f ? new Color32(255, 77, 62, 255) :
                fraction <= .5f ? new Color32(255, 195, 78, 255) : new Color32(139, 240, 191, 255);
            if (maximum > 20)
            {
                Bar(-92, 184 * fraction, 5, tint);
                return;
            }
            float step = 188f / maximum;
            for (int i = 0; i < remaining; i++) Bar(-92 + step*i, step-4, 5, tint);
        }
    }
}
