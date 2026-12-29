using UnityEngine;
using UnityEngine.UI;

namespace KIJ.Wish
{
    // A prefab owns its graphic. Seeking a Timeline changes only the temporary
    // texture and mesh, so it doesn't write keyframes into the scene as overrides.
    [ExecuteAlways, RequireComponent(typeof(CanvasRenderer))]
    public abstract class WishPixelLayer : MaskableGraphic
    {
        [System.NonSerialized] Texture2D surface;
        [System.NonSerialized] Color32[] pixels;
        [System.NonSerialized] protected Vector2 offset;
        [System.NonSerialized] protected float magnification = 1;
        [System.NonSerialized] bool visible;
        [System.NonSerialized] float heightScale;

        public override Texture mainTexture => surface ? surface : Texture2D.whiteTexture;
        protected abstract void Preview();

        protected override void OnEnable()
        {
            base.OnEnable();
            var stage = GetComponentInParent<WishStage>();
            if (stage && stage.Drives(this)) stage.RefreshPose();
            else Preview();
        }

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();
            UnityEditor.EditorApplication.delayCall -= RefreshPreview;
            UnityEditor.EditorApplication.delayCall += RefreshPreview;
        }

        void RefreshPreview()
        {
            if (!this || !isActiveAndEnabled || Application.isPlaying || UnityEditor.EditorUtility.IsPersistent(this)) return;
            var stage = GetComponentInParent<WishStage>();
            if (stage && stage.Drives(this)) stage.RefreshPose();
            else Preview();
        }
#endif

        protected override void OnDisable()
        {
            ReleaseSurface();
            visible = false;
            base.OnDisable();
        }

        protected override void OnDestroy()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.delayCall -= RefreshPreview;
#endif
            ReleaseSurface();
            base.OnDestroy();
        }

        void ReleaseSurface()
        {
            if (!surface) return;
            if (Application.isPlaying) Destroy(surface);
            else DestroyImmediate(surface);
            surface = null;
        }

        protected void Begin(int width, int height)
        {
            if (!surface || surface.width != width || surface.height != height)
            {
                ReleaseSurface();
                surface = new Texture2D(width, height, TextureFormat.RGBA32, false)
                {
                    name = name + " (pixels)",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave
                };
                pixels = new Color32[width * height];
                SetMaterialDirty();
            }
            else System.Array.Clear(pixels, 0, pixels.Length);
        }

        protected void Fill(int x, int y, int w, int h, int rgb)
        {
            Fill(x, y, w, h, new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255));
        }

        protected void Fill(int x, int y, int w, int h, Color32 ink)
        {
            int width = surface.width, height = surface.height;
            int right = Mathf.Min(width, x + w), bottom = Mathf.Min(height, y + h);
            for (int j = Mathf.Max(0, y); j < bottom; j++)
            {
                int row = (height - 1 - j) * width;
                for (int i = Mathf.Max(0, x); i < right; i++) pixels[row + i] = ink;
            }
        }

        public void Hide()
        {
            if (!visible) return;
            visible = false;
            SetVerticesDirty();
        }

        protected void Present(float fade, Vector2 displacement, float verticalScale = 1, float zoom = 1)
        {
            if (fade > 0)
                for (int i = 0; i < pixels.Length; i++)
                    if (pixels[i].a > 0) pixels[i] = Color32.Lerp(pixels[i], WishStage.FadeColor, fade);
            surface.SetPixels32(pixels);
            surface.Apply(false);
            if (visible && offset == displacement && heightScale == verticalScale && magnification == zoom) return;
            magnification = zoom;
            heightScale = verticalScale;
            visible = true;
            offset = displacement;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (!surface || !visible) return;
            Rect r = rectTransform.rect;
            r.yMin = r.yMax - r.height * heightScale;
            r.position = r.position * magnification + offset;
            r.size *= magnification;
            vh.AddVert(new Vector3(r.xMin, r.yMin), color, new Vector2(0, 0));
            vh.AddVert(new Vector3(r.xMin, r.yMax), color, new Vector2(0, 1));
            vh.AddVert(new Vector3(r.xMax, r.yMax), color, new Vector2(1, 1));
            vh.AddVert(new Vector3(r.xMax, r.yMin), color, new Vector2(1, 0));
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(2, 3, 0);
        }
    }
}
