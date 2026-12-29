using UnityEngine;

namespace KTJ
{
    // The sheets are uniform 40px cells. Slice them here because the importer trims every frame differently.
    internal sealed class PencilOrbit
    {
        const int Cell = 40;
        const float PixelsPerUnit = 16, Fps = 30, FadeIn = .1f, FadeOut = .25f;
        // The pencil and the student's hand are drawn at 39 to 41.
        const int BackOrder = 38, FrontOrder = 46;
        readonly Transform root;
        readonly SpriteRenderer back, front;
        readonly Sprite[] backFrames, frontFrames;
        float start;

        public PencilOrbit(Texture2D backSheet, Texture2D frontSheet, Material material)
        {
            root = new GameObject("Pencil Orbit").transform;
            backFrames = Slice(backSheet);
            frontFrames = Slice(frontSheet);
            back = Layer("Back", BackOrder);
            front = Layer("Front", FrontOrder);
            Hide();

            SpriteRenderer Layer(string label, int order)
            {
                var image = new GameObject(label).AddComponent<SpriteRenderer>();
                image.transform.SetParent(root, false);
                image.sharedMaterial = material;
                image.sortingOrder = order;
                return image;
            }
        }

        static Sprite[] Slice(Texture2D sheet)
        {
            if (!sheet) return System.Array.Empty<Sprite>();
            int columns = sheet.width / Cell, rows = sheet.height / Cell;
            var frames = new Sprite[columns * rows];
            for (int i = 0; i < frames.Length; i++)
                frames[i] = Sprite.Create(sheet,
                    new Rect(i % columns * Cell, (rows - 1 - i / columns) * Cell, Cell, Cell),
                    new Vector2(.5f, .5f), PixelsPerUnit, 0, SpriteMeshType.FullRect);
            return frames;
        }

        public void Show(Vector2 point)
        {
            start = Time.time;
            root.gameObject.SetActive(true);
            Follow(point, FadeOut);
        }

        public void Follow(Vector2 point, float secondsLeft)
        {
            float age = Time.time - start;
            root.position = point;
            // Pop slightly larger on impact, then settle around the pencil.
            root.localScale = Vector3.one * (1 + .35f * Mathf.Exp(-age * 9));
            var tint = new Color(1, 1, 1, Mathf.Clamp01(age / FadeIn + .4f) * Mathf.Clamp01(secondsLeft / FadeOut));
            Draw(back, backFrames);
            Draw(front, frontFrames);

            void Draw(SpriteRenderer image, Sprite[] frames)
            {
                if (frames.Length > 0) image.sprite = frames[(int)(age * Fps) % frames.Length];
                image.color = tint;
            }
        }

        public void Hide()
        {
            if (root) root.gameObject.SetActive(false);
        }

        public void Destroy()
        {
            foreach (var frame in backFrames) Object.Destroy(frame);
            foreach (var frame in frontFrames) Object.Destroy(frame);
            if (root) Object.Destroy(root.gameObject);
        }
    }
}
