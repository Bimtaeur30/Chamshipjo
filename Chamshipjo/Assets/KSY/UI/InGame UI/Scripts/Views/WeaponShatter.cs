using UnityEngine;
using UnityEngine.UI;

namespace KSY.InGame
{
    // 원본 아이콘의 UV를 나누어 별도 조각 이미지 없이 깨뜨린다.
    public sealed class WeaponShatter : MaskableGraphic
    {
        HudEntry broken;
        Image replacement;
        float elapsed;
        public override Texture mainTexture => broken.Icon ? broken.Icon.texture : Texture2D.whiteTexture;

        public void Play(HudEntry entry, Image next)
        {
            broken = entry;
            replacement = next;
            elapsed = 0;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            raycastTarget = false;
            rectTransform.position = next.transform.position;
            rectTransform.sizeDelta = next.rectTransform.rect.size * entry.IconScale;
            replacement.canvasRenderer.SetAlpha(0);
            SetAllDirty();
        }

        public void Stop()
        {
            if (replacement) replacement.canvasRenderer.SetAlpha(1);
            replacement = null;
            gameObject.SetActive(false);
        }

        void Update()
        {
            elapsed += HudClock.Timeline.Delta;
            if (elapsed >= .57f) { Stop(); return; }
            replacement.canvasRenderer.SetAlpha(Mathf.SmoothStep(0, 1, (elapsed-.18f)/.14f));
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (!broken.Icon) return;
            var uv = UnityEngine.Sprites.DataUtility.GetOuterUV(broken.Icon);
            float t = Mathf.Clamp01((elapsed-.09f)/.48f);
            float spread = 1 - (1-t)*(1-t);
            float kick = Mathf.Sin(Mathf.PI * Mathf.Clamp01(elapsed/.09f));
            float size = rectTransform.rect.width * (1 + .18f*kick);
            Color tint = Color.Lerp(broken.Tint, new Color(1, .38f, .25f), kick);
            tint.a = 1 - Mathf.SmoothStep(0, 1, (t-.4f)/.6f);
            const int grid = 6;
            for (int row = 0; row < grid; row++)
            for (int col = 0; col < grid; col++)
            {
                var axis = new Vector2(col-2.5f, row-2.5f);
                int seed = (row*7 + col*13) % 11;
                var p = axis * (size/grid) + axis.normalized * ((68+seed*7)*spread);
                p.y += 92*t - 196*t*t;
                float angle = (seed-5)*38*spread;
                var spin = Quaternion.Euler(0,0,angle);
                float half = size/(grid*2) * (1 - t*.45f);
                int n = mesh.currentVertCount;
                Corner(0,0);
                Corner(0,1);
                Corner(1,1);
                Corner(1,0);
                mesh.AddTriangle(n,n+1,n+2);
                mesh.AddTriangle(n,n+2,n+3);

                void Corner(int x, int y)
                {
                    var offset = new Vector3(2*x-1, 2*y-1) * half;
                    mesh.AddVert((Vector3)p + spin*offset, tint, new Vector2(
                        Mathf.Lerp(uv.x, uv.z, (col+x)/(float)grid),
                        Mathf.Lerp(uv.y, uv.w, (row+y)/(float)grid)));
                }
            }
        }
    }
}
