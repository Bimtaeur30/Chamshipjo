using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace KSY.InGame
{
    // 슬롯 레이아웃과 획득 연출은 그대로 두고 별도 레이어에 한 장만 띄운다.
    sealed class RelicTooltip
    {
        const int Width = 400, Height = 164;
        readonly RectTransform canvas, root, pointer;
        readonly CanvasGroup group;
        readonly Image picture, badge;
        readonly Text title, effect, grade;
        readonly Color32 ink = new(48,22,32,255);
        readonly Sprite panel;
        Image target;
        Vector3 restScale;
        float age, closing, startScale;
        bool leaving;

        public RelicTooltip(Canvas parent, Font font)
        {
            canvas = (RectTransform)parent.transform;
            root = new GameObject("Relic tooltip",typeof(RectTransform),typeof(CanvasGroup)).GetComponent<RectTransform>();
            root.SetParent(canvas,false);
            root.pivot = new Vector2(.5f,0);
            root.sizeDelta = new Vector2(Width,Height);
            group = root.GetComponent<CanvasGroup>();
            group.blocksRaycasts = group.interactable = false;

            Image Box(string name, float x, float y, float w, float h, Color color)
            {
                var image = new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                var rect = image.rectTransform;
                rect.SetParent(root,false);
                rect.anchorMin = rect.anchorMax = new Vector2(.5f,0);
                rect.anchoredPosition = new Vector2(x,y);
                rect.sizeDelta = new Vector2(w,h);
                image.color = color;
                image.raycastTarget = false;
                return image;
            }

            Text Label(string name,float x,float y,float w,float h,int size,Color color,TextAnchor align)
            {
                var text = new GameObject(name,typeof(RectTransform),typeof(Text)).GetComponent<Text>();
                var rect = text.rectTransform;
                rect.SetParent(root,false);
                rect.anchorMin = rect.anchorMax = new Vector2(.5f,0);
                rect.anchoredPosition = new Vector2(x,y);
                rect.sizeDelta = new Vector2(w,h);
                text.font = font;
                text.fontSize = size;
                text.alignment = align;
                text.alignByGeometry = true;
                text.color = color;
                text.raycastTarget = false;
                text.verticalOverflow = VerticalWrapMode.Overflow;
                text.horizontalOverflow = HorizontalWrapMode.Overflow;
                return text;
            }

            panel = CreatePanel();
            Box("Shadow",6,75,Width,Height,new Color(0,0,0,.4f)).sprite = panel;
            pointer = Box("Pointer",0,1,26,26,ink).rectTransform;
            pointer.localRotation = Quaternion.Euler(0,0,45);
            Box("Panel",0,Height/2,Width,Height,Color.white).sprite = panel;
            picture = Box("Relic",-159,128,44,44,Color.white);
            picture.preserveAspect = true;
            badge = Box("Rarity",144,128,76,38,Color.white);
            title = Label("Name",-13,128,228,54,32,Color.white,TextAnchor.MiddleLeft);
            grade = Label("Grade",144,128,76,40,24,ink,TextAnchor.MiddleCenter);
            effect = Label("Effect",0,51,366,86,28,ink,TextAnchor.MiddleCenter);
            root.gameObject.SetActive(false);
        }

        Sprite CreatePanel()
        {
            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
            {
                name = "Relic tooltip panel", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[Width * Height];
            Color32 header = new(103,35,45,255), white = Color.white;
            for (int y = 0; y < Height; y++)
            {
                int edge = Min(y, Height - 1 - y);
                int cut = edge < 4 ? 16 : edge < 8 ? 8 : edge < 16 ? 4 : 0;
                int inner = edge < 5 ? Width : edge < 9 ? 16 : edge < 16 ? 9 : 5;
                Color32 fill = y >= 97 ? header : white;
                for (int x = cut; x < Width - cut; x++)
                    pixels[y * Width + x] = x < inner || x >= Width - inner ? ink : fill;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0,0,Width,Height), Vector2.one*.5f, 100, 0, SpriteMeshType.FullRect);
        }

        public void Show(Image icon, KTJ.Relic relic)
        {
            if (target == icon && !leaving) return;
            if (target) target.rectTransform.localScale = restScale;
            startScale = target ? .84f : .42f;
            target = icon;
            restScale = icon.rectTransform.localScale;
            var info = KTJ.RelicPickup.Describe(relic);
            title.text = info.name;
            effect.text = info.effect;
            grade.text = info.grade;
            badge.color = KTJ.RelicStyle.Accent(KTJ.RelicStyle.Tier(relic));
            picture.sprite = icon.sprite;
            age = closing = 0;
            leaving = false;
            root.gameObject.SetActive(true);
            root.SetAsLastSibling();
        }

        public void Animate(bool over, float dt)
        {
            if (!target) return;
            age += dt;
            leaving = !over;
            if (leaving) closing += dt;
            float exit = Clamp01(closing/.115f);
            if (exit >= 1) { Hide(); return; }

            float spring = Exp(-15*age)*Cos(31*age);
            float scale = (1-(1-startScale)*spring)*(1-.28f*exit*exit);
            group.alpha = Clamp01(age/.055f)*(1-exit);
            root.localScale = Vector3.one*scale;
            root.localRotation = Quaternion.Euler(0,0,-6*spring+3*exit);
            float bounce = Sin(34*age)*Exp(-13*age);
            target.rectTransform.localScale = restScale*(1+(.16f+.36f*bounce)*(1-exit));
            picture.rectTransform.localRotation = Quaternion.Euler(0,0,26*bounce);

            Vector3 slot = canvas.InverseTransformPoint(target.transform.position);
            float margin = Width*.5f*scale+12;
            float x = Clamp(slot.x,canvas.rect.xMin+margin,canvas.rect.xMax-margin);
            root.localPosition = new Vector3(x,slot.y+66-23*spring-16*exit,0);
            pointer.anchoredPosition = new Vector2((slot.x-x)/scale,1);
        }

        public void Hide()
        {
            if (target) target.rectTransform.localScale = restScale;
            target = null;
            if (root) root.gameObject.SetActive(false);
        }

        public void Dispose()
        {
            if (panel)
            {
                Object.Destroy(panel.texture);
                Object.Destroy(panel);
            }
            if (root) Object.Destroy(root.gameObject);
        }
    }
}
