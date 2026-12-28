using System.Collections.Generic;
using TMPro;
using UnityEngine;
using static UnityEngine.Mathf;

namespace KTJ
{
    // World-space effects share the same pixel grid as the player (16 PPU at .64 scale).
    internal sealed class HookPresentation
    {
        readonly List<Object> assets = new();
        readonly Transform root;
        readonly SpriteRenderer ring, halo, bar, needle, dim;
        readonly SpriteRenderer[] pips = new SpriteRenderer[3];
        readonly SpriteRenderer wave;
        readonly SpriteRenderer[] sparks = new SpriteRenderer[20];
        readonly TextMeshPro hint, glyph;
        readonly Color dark = new Color32(43, 31, 47, 255);
        static readonly Color Gold = new Color32(255, 195, 42, 255);
        static readonly Color Coral = new Color32(255, 79, 48, 255);
        const float Unit = .04f;

        public HookPresentation(Transform parent, TMP_FontAsset font, TMP_FontAsset cartoon, Shader shader)
        {
            root = new GameObject("Question mark effects").transform;
            root.SetParent(parent, false);
            ring = Pixels("Extract marker", 34, 34, 39, (x,y) =>
            {
                float r = Sqrt(x*x+y*y);
                float gap = Min(Abs(x), Abs(y));
                if (gap < 2 || r < 11 || r > 16) return Color.clear;
                return gap < 3 || r < 12 || r > 15 ? dark : Color.white;
            });
            dim = Pixels("Spotlight backdrop", 2, 2, 29, (x,y) => Color.white);
            dim.transform.localScale = Vector3.one * 600;
            halo = Pixels("Sunburst", 78, 78, 30, (x,y) =>
            {
                float a = Atan2(y,x);
                float r = Sqrt(x*x+y*y);
                float ray = Cos(12*a);
                if (r > 33 + 5 * Cos(6*a) || ray < -.5f + r*.033f) return Color.clear;
                return r < 17 || ray > .88f ? new Color32(255,239,129,255) : Gold;
            });
            bar = Pixels("Timing", 78, 10, 80, (x,y) =>
            {
                if (Abs(x)+Abs(y)>41) return Color.clear;
                if (Abs(x)>37 || Abs(y)>3) return dark;
                if (Abs(x)<11) return Abs(y)>2 ? Gold : new Color32(255,234,94,255);
                return new Color32(109,76,101,255);
            });
            needle = Pixels("Cursor", 5, 14, 82, (x,y) =>
                Abs(x)>1 || Abs(y)>5 ? dark : Color.white);
            for (int i=0; i<pips.Length; i++)
                pips[i] = Pixels("Pull " + (i+1), 6, 6, 81, (x,y) =>
                    Abs(x)+Abs(y)>4 ? Color.clear : Max(Abs(x),Abs(y))>2 ? dark : Color.white);

            wave = Pixels("Shock ring", 64, 64, 31, (x,y) =>
            {
                float r = Sqrt(x*x+y*y);
                return r < 27 || r > 30 ? Color.clear : r > 29 ? Gold : Color.white;
            });
            var star = Pixels("Glint", 11, 11, 63, (x,y) =>
            {
                float d = Abs(x)+Abs(y);
                if (d <= 2) return Color.white;
                return x*y == 0 || d == 3 ? Gold : Color.clear;
            });
            var streak = Pixels("Ink fleck", 4, 12, 62, (x,y) =>
                Abs(y) > 4 && Abs(x) > 1 ? Color.clear : Color.white);
            for (int i=0; i<sparks.Length; i++)
            {
                var source = i%3 == 0 ? star : streak;
                sparks[i] = i < 2 ? source : Object.Instantiate(source,root);
            }

            glyph = Label("Printed ?", font, shader, 34, out var ink);
            ink.SetFloat("_SquareEdges",1);
            glyph.text = "?";
            glyph.fontSize = 8;
            glyph.ForceMeshUpdate();
            hint = Label("Pull prompt", cartoon, shader, 83, out var caption);
            caption.SetColor("_FaceColor", Color.white);
            caption.SetColor("_OutlineColor", dark);
            caption.SetColor("_OuterColor", dark);
            caption.SetFloat("_InnerEdge", .34f);
            caption.SetFloat("_OuterEdge", .16f);
            hint.fontSize = 5.4f;
            hint.text = "스페이스바 연타로 뽑기";
            Clear();
        }

        TextMeshPro Label(string name, TMP_FontAsset font, Shader shader, int order, out Material mat)
        {
            var label = new GameObject(name).AddComponent<TextMeshPro>();
            label.transform.SetParent(root, false);
            label.font = font;
            mat = new Material(font.material) { shader = shader, name = name };
            assets.Add(mat);
            mat.SetFloat("_OutlineWidth", .95f);
            mat.SetColor("_FaceColor", Color.black);
            mat.SetColor("_OutlineColor", Color.white);
            mat.SetColor("_OuterColor", Color.black);
            label.fontSharedMaterial = mat;
            label.extraPadding = true;
            label.alignment = TextAlignmentOptions.Center;
            label.sortingOrder = order;
            label.rectTransform.sizeDelta = new Vector2(14, 2);
            return label;
        }

        SpriteRenderer Pixels(string name, int w, int h, int order, System.Func<float,float,Color> paint)
        {
            var tex = new Texture2D(w,h,TextureFormat.RGBA32,false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y=0;y<h;y++)
                for (int x=0;x<w;x++) tex.SetPixel(x,y,paint(x-(w-1)*.5f,y-(h-1)*.5f));
            tex.Apply(false,true);
            var sprite = Sprite.Create(tex,new Rect(0,0,w,h),Vector2.one*.5f,1/Unit,0,SpriteMeshType.FullRect);
            assets.Add(sprite);
            assets.Add(tex);
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(root,false);
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            return renderer;
        }

        public void Mark(Vector3 pos, bool near, float age, Rect area)
        {
            ring.enabled = true;
            ring.transform.position = pos;
            float beat = Repeat(age,1.15f);
            float pulse = Sin(beat*18)*Exp(-beat*5);
            float scale = (near ? 1.08f : 1f) + .27f*pulse;
            ring.transform.localScale = Vector3.one * scale;
            ring.transform.rotation = Quaternion.Euler(0,0,12*pulse);
            ring.color = near ? Gold : Color.white;
            hint.enabled = near;
            pos.x = Clamp(pos.x,area.xMin+2.9f,area.xMax-2.9f);
            hint.transform.position = pos + Vector3.down * (1.24f + .06f*Sin(age*7));
            hint.transform.localRotation = Quaternion.Euler(0,0,2*Sin(age*6));
        }

        public void Timing(Vector3 center, float cursor, int hits, float feedback)
        {
            ring.enabled = hint.enabled = false;
            bar.enabled = needle.enabled = true;
            center.y += .07f*Abs(feedback);
            bar.transform.position = center;
            bar.transform.localScale = new Vector3(1,1+.4f*Abs(feedback),1);
            bar.color = Color.Lerp(Color.white,feedback>0 ? Gold : Coral,Abs(feedback));
            needle.transform.position = center + Vector3.right * (cursor*36*Unit);
            for (int i=0;i<pips.Length;i++)
            {
                var pip = pips[i];
                pip.enabled = true;
                pip.color = i<hits ? Gold : Color.gray;
                pip.transform.position = center + new Vector3((i-1)*.35f,-.45f);
                pip.transform.localScale = Vector3.one*(1+(i==hits-1 ? Max(0,feedback)*.6f : 0));
            }
        }

        // Sample the phase clock directly so the burst keeps moving during the freeze.
        public void Burst(Vector3 center, float t, float radius, bool prize = false)
        {
            wave.enabled = t >= 0 && t < .6f;
            if (wave.enabled)
            {
                float u = t/.6f;
                wave.transform.position = center;
                wave.transform.localScale = Vector3.one * (radius*.85f*(1-Pow(1-u,3)));
                wave.color = new Color(1,1,1,1-u*u);
            }
            for (int i=0; i<sparks.Length; i++)
            {
                var part = sparks[i];
                bool star = i%3 == 0;
                float u = t*(star ? 1 : 1.65f) + (i%4)*.035f;
                part.enabled = t >= 0 && u < 1;
                if (!part.enabled) continue;
                float angle = i*137.51f + (star ? u*22 : 0);
                var axis = Quaternion.Euler(0,0,angle);
                float distance = radius*(.18f+.82f*(1-Pow(1-u,3)))*(.72f+(i%5)*.091f);
                var pos = center + axis*Vector3.up*distance;
                if (!prize) pos.y -= radius*.38f*u*u;
                part.transform.SetPositionAndRotation(pos, star ? Quaternion.identity : axis);
                float size = Min(1,radius)*Sin(PI*Pow(u,.6f));
                part.transform.localScale = star ? Vector3.one*size :
                    new Vector3(.55f*size, size*(2.1f-1.6f*u),1);
                part.color = star || i%4==1 ? Color.white : i%2==0 ? Gold : Coral;
            }
        }

        public void Display(Vector3 position, float scale, float angle)
        {
            glyph.enabled = true;
            glyph.sortingOrder = 70;
            glyph.transform.SetPositionAndRotation(position,Quaternion.Euler(0,0,angle));
            glyph.transform.localScale = Vector3.one*scale;
        }

        public void Shine(Vector3 pos, float t, float scale)
        {
            dim.enabled = true;
            dim.transform.position = pos;
            dim.color = new Color(.035f,.02f,.105f,.97f*Clamp01(scale*1.6f));
            halo.enabled = true;
            halo.transform.position = pos;
            halo.transform.localScale = Vector3.one*scale;
            halo.transform.rotation = Quaternion.Euler(0,0,Floor((t*62+75*(1-Exp(-7*t)))/3)*3);
        }

        public void Equip(Transform anchor)
        {
            Clear();
            glyph.transform.SetParent(anchor,false);
            glyph.transform.localPosition = Vector3.zero;
            glyph.transform.localRotation = Quaternion.identity;
            glyph.transform.localScale = Vector3.one*1.5f;
            glyph.sortingOrder = 37;
            glyph.enabled = true;
        }

        public void Clear()
        {
            glyph.transform.SetParent(root,false);
            glyph.enabled = hint.enabled = ring.enabled = bar.enabled = needle.enabled = halo.enabled = dim.enabled = false;
            foreach (var p in pips) p.enabled = false;
            wave.enabled = false;
            foreach (var spark in sparks) spark.enabled = false;
        }

        public void Dispose()
        {
            if (glyph) Object.Destroy(glyph.gameObject);
            Object.Destroy(root.gameObject);
            foreach (var asset in assets) Object.Destroy(asset);
        }
    }
}
