using UnityEngine;

namespace KTJ
{
    [RequireComponent(typeof(SpriteRenderer))]
    internal sealed class TitlePaperCurl : MonoBehaviour
    {
        const int Size = 32;
        Sprite fold, cut;
        Material shadowMaterial;

        public void Build(SpriteRenderer shadow)
        {
            var paper = GetComponent<SpriteRenderer>();
            var corner = new GameObject("Curled corner").transform;
            corner.SetParent(transform, false);
            corner.localPosition = new Vector3(-paper.size.x, paper.size.y) * .5f;

            var mask = corner.gameObject.AddComponent<SpriteMask>();
            mask.sprite = cut = MakeSprite(true);
            mask.isCustomRangeActive = true;
            mask.frontSortingOrder = paper.sortingOrder + 1;
            mask.backSortingOrder = shadow.sortingOrder - 1;
            // Keep the flat shadow texture out of the tiled paper's masked draw batch.
            shadowMaterial = new Material(shadow.sharedMaterial);
            shadow.sharedMaterial = shadowMaterial;
            shadow.maskInteraction = SpriteMaskInteraction.VisibleOutsideMask;
            paper.maskInteraction = SpriteMaskInteraction.VisibleOutsideMask;

            var face = new GameObject("Paper underside").AddComponent<SpriteRenderer>();
            face.transform.SetParent(corner, false);
            face.sprite = fold = MakeSprite(false);
            face.sharedMaterial = paper.sharedMaterial;
            face.sortingOrder = paper.sortingOrder + 1;
        }

        static Sprite MakeSprite(bool mask)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float u = (x + .5f) / 25f, v = (y + .5f) / 21f;
                float crease = u + v - 1;
                int index = (Size - 1 - y) * Size + x;
                if (mask)
                {
                    if (crease < 0) pixels[index] = Color.white;
                    continue;
                }
                if (crease < -.045f) continue;
                // Bow the two free edges inward and offset the shadow down and right.
                float right = 1 - .16f * v - .28f * v * (1 - v) - u;
                float bottom = 1 - .09f * u - .42f * u * (1 - u) - v;
                float edge = Mathf.Min(right, bottom);
                Color32 color;
                if (edge < 0)
                {
                    if (right < -.11f || bottom < -.18f || crease < .1f) continue;
                    color = new Color32(58, 43, 65, (byte)(edge > -.08f ? 72 : 38));
                }
                else if (crease < .052f || edge < .055f) color = new Color32(44, 36, 49, 255);
                else if (crease < .14f) color = new Color32(182, 173, 195, 255);
                else if (crease < .26f) color = new Color32(215, 209, 225, 255);
                else if (crease < .42f) color = new Color32(240, 236, 245, 255);
                else color = new Color32(255, 253, 245, 255);
                pixels[index] = color;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, Size, Size), Vector2.up, 13f, 0, SpriteMeshType.FullRect);
        }

        void OnDestroy()
        {
            if (shadowMaterial) Destroy(shadowMaterial);
            if (fold) { Destroy(fold.texture); Destroy(fold); }
            if (cut) { Destroy(cut.texture); Destroy(cut); }
        }
    }
}
