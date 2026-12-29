using UnityEngine;
using UnityEngine.UI;

namespace KSY.InGame
{
    // 카메라와 플레이 영역이 결정된 후 HUD 위치를 맞춘다.
    [DefaultExecutionOrder(1200)]
    public sealed class PlayerStartMarker : MaskableGraphic
    {
        const float Duration = 3f;
        KTJ.Player player;
        Camera view;
        float elapsed;
        int initialHealth;

        public void Show(KTJ.Player target)
        {
            player = target;
            initialHealth = player.Health.Current;
            view = Camera.main;
            elapsed = 0;
            raycastTarget = false;
            rectTransform.sizeDelta = new Vector2(72, 92);
            gameObject.SetActive(true);
            canvasRenderer.SetAlpha(1);
        }

        void LateUpdate()
        {
            // 피격 시 같은 자리에 하트가 뜨므로 바로 자리를 비운다.
            if (!player || !view || elapsed >= Duration || player.Health.Current < initialHealth)
            {
                gameObject.SetActive(false);
                return;
            }
            elapsed += Time.deltaTime;
            var point = view.WorldToScreenPoint(player.transform.position);
            float bob = 4 * Mathf.Sin(elapsed * Mathf.PI * 3.5f);
            float t = Mathf.Clamp01(elapsed / .24f);
            float pop = 1 + Mathf.Sin(t * Mathf.PI) * .18f - .38f * (1 - t) * (1 - t);
            float scale = canvas.scaleFactor;
            var bounds = view.pixelRect;
            float margin = 40 * scale;
            point.x = Mathf.Clamp(point.x, bounds.xMin + margin, bounds.xMax - margin);
            point.y = Mathf.Min(point.y + (111 + bob) * scale, bounds.yMax - 52 * scale);
            point.z = canvas.transform.position.z;
            rectTransform.position = point;
            rectTransform.localScale = Vector3.one * (.85f * pop);
            canvasRenderer.SetAlpha(1 - Mathf.SmoothStep(0, 1, (elapsed - Duration + .4f) / .4f));
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            void Box(int x, int y, int w, int h, Color32 tint)
            {
                int i = mesh.currentVertCount;
                mesh.AddVert(new Vector3(x, y), tint, Vector2.zero);
                mesh.AddVert(new Vector3(x, y+h), tint, Vector2.zero);
                mesh.AddVert(new Vector3(x+w, y+h), tint, Vector2.zero);
                mesh.AddVert(new Vector3(x+w, y), tint, Vector2.zero);
                mesh.AddTriangle(i,i+1,i+2);
                mesh.AddTriangle(i,i+2,i+3);
            }

            Color32 ink = new Color32(32, 23, 26, 255);
            Box(-23,-7,29,12,ink);
            Box(-23,-7,15,40,ink);
            Box(-1,-11,17,48,ink);
            Box(13,6,12,17,ink);
            // 픽셀 글자 '나'
            Box(-19,-3,7,32,Color.white);
            Box(-19,-3,20,7,Color.white);
            Box(4,-7,8,40,Color.white);
            Box(12,11,9,7,Color.white);
            // 아래쪽 화살표
            for (int i = 0; i < 5; i++)
                Box(-24+5*i,-22-5*i,48-10*i,5,Color.black);
        }
    }
}
