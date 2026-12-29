using UnityEngine;
using UnityEngine.UI;

namespace KSY.InGame
{
    // 피격 순간의 화면 좌표에 남겨 이동하는 플레이어와 조준점을 가리지 않는다.
    public sealed class HeartBurst : MaskableGraphic
    {
        // HeartCracked의 위에서부터 각 행에 있는 금의 x 좌표 (13 x 12 픽셀).
        static readonly int[] Seam = { 6, 6, 6, 6, 5, 6, 7, 6, 5, 6, 6, 6 };
        Sprite heart;
        int lost;
        float age;
        public override Texture mainTexture => heart ? heart.texture : Texture2D.whiteTexture;

        public void Play(Camera view, Vector3 target, Sprite sprite, int amount)
        {
            heart = sprite;
            lost = amount;
            age = 0;
            raycastTarget = false;
            gameObject.SetActive(true);
            float scale = canvas.scaleFactor;
            var p = view.WorldToScreenPoint(target);
            var area = view.pixelRect;
            float margin = (54 * lost + 18) * scale;
            p.x = Mathf.Clamp(p.x, area.xMin + margin, area.xMax - margin);
            p.y += (p.y > area.yMax - 205 * scale ? -105 : 105) * scale;
            transform.position = new Vector3(p.x, p.y, canvas.transform.position.z);
            rectTransform.sizeDelta = new Vector2(108 * lost + 128, 240);
            SetAllDirty();
        }

        void Update()
        {
            age += HudClock.Timeline.Delta;
            if (age >= .64f) gameObject.SetActive(false);
            else SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (!heart) return;
            var uv = UnityEngine.Sprites.DataUtility.GetOuterUV(heart);
            float t = Mathf.Clamp01((age - .16f) / .48f);
            float spread = 1 - (1-t)*(1-t);
            float pop = Mathf.Clamp01(age / .16f);
            float pixel = 6 * (.6f + .4f * pop + .46f * Mathf.Sin(Mathf.PI * pop) - .32f * t);
            float y = 20 * pop + 48 * t - 95 * t * t;
            Color32 tint = HeartView.HeartTint(1 - Mathf.SmoothStep(0, 1, (t-.5f)*2));

            for (int i = 0; i < lost; i++)
            {
                float x = (i - (lost - 1) * .5f) * 108;
                for (int side = -1; side <= 1; side += 2)
                {
                    var rotation = Quaternion.Euler(0, 0, -side * 38 * spread);
                    var origin = new Vector3(x + side * spread * (lost == 1 ? 45 : 21), y);
                    for (int row = 0; row < Seam.Length; row++)
                    {
                        // 두 조각 양쪽에 금의 검은 외곽선을 한 픽셀씩 남긴다.
                        int left = side < 0 ? 0 : Seam[row];
                        int right = side < 0 ? Seam[row]+1 : 13;
                        int n = mesh.currentVertCount;
                        Vertex(left, row+1);
                        Vertex(left, row);
                        Vertex(right, row);
                        Vertex(right, row+1);
                        mesh.AddTriangle(n,n+1,n+2);
                        mesh.AddTriangle(n,n+2,n+3);
                    }

                    void Vertex(int col, int row)
                    {
                        var point = new Vector3(col - 6.5f, 6 - row) * pixel;
                        mesh.AddVert(origin + rotation * point, tint, new Vector2(
                            Mathf.Lerp(uv.x, uv.z, col / 13f), Mathf.Lerp(uv.w, uv.y, row / 12f)));
                    }
                }
            }
        }
    }
}
