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
        readonly SpriteRenderer bubble, halo, prompt, bar, needle, dim;
        SpriteRenderer arrow, spotlight;
        readonly SpriteRenderer[] pips = new SpriteRenderer[3];
        readonly Transform slip;
        readonly SpriteRenderer keyFill, check;
        readonly SpriteRenderer[] flecks = new SpriteRenderer[8];
        readonly Sprite[] bubbleFrames = new Sprite[13];
        readonly TextMeshPro space;
        float expansion, dodge, pressTime, pressCursor;
        readonly Transform breakRoot;
        readonly SpriteRenderer smoke, ring;
        readonly Sprite[] smokeFrames, ringFrames;
        readonly SpriteRenderer[] debris = new SpriteRenderer[14];
        readonly TextMeshPro broken, shadow;
        Vector3 textOrigin;
        float breakAge;
        readonly SpriteRenderer wave;
        readonly SpriteRenderer inkPool, inkThread;
        readonly SpriteRenderer[] sparks = new SpriteRenderer[20];
        readonly TextMeshPro key, hint, glyph, margin, title;
        readonly SpriteRenderer flash, seal;
        readonly SpriteRenderer[] twinkles = new SpriteRenderer[18];
        readonly Material ink;
        static readonly Color Scarlet = new Color32(255, 38, 63, 255);
        static readonly Color Rose = new Color32(255, 135, 153, 255);
        readonly SpriteRenderer[] prize = new SpriteRenderer[5];
        readonly Transform display;
        float displayAngle;
        readonly Color dark = new Color32(43, 31, 47, 255);
        static readonly Color Gold = new Color32(255, 195, 42, 255);
        internal static readonly Color FairyWing = new Color32(139, 216, 172, 255);
        static readonly Color Coral = new Color32(255, 79, 48, 255);
        const float Unit = .04f;
        const float PaperPixel = .016f;
        const int PromptWidth = 246, BarWidth = 380, TrackRadius = 84;
        const int TrackCenter = 199;
        const int FirstBubble = 318, BubbleStep = 24;

        public HookPresentation(Transform parent, TMP_FontAsset font, TMP_FontAsset cartoon, Shader shader, TMP_FontAsset spaceFont = null)
        {
            root = new GameObject("Symbol extraction").transform;
            root.SetParent(parent, false);
            breakRoot = new GameObject("Pull destruction").transform;
            breakRoot.SetParent(root, false);
            smokeFrames = Frames("smoke", Unit*1.5f);
            ringFrames = Frames("ring", Unit*.8f);
            var scraps = Frames("scrap_variants", Unit);
            var crumbs = Frames("crumb_variants", Unit);
            smoke = Fragment(smokeFrames[0], 73, new Color32(142,133,145,255));
            ring = Fragment(ringFrames[0], 74, Scarlet);
            for (int i=0; i<debris.Length; i++)
                debris[i] = i%2 == 0 ? Fragment(scraps[i/2 % scraps.Length],75,Color.white)
                                     : Fragment(crumbs[i/2 % crumbs.Length],76,dark);
            broken = PaperText("파괴됨!",font);
            shadow = PaperText(broken.text,font);
            broken.sortingOrder = 91;
            shadow.sortingOrder = 90;
            StopBreak();
            bubble = new GameObject("Weapon bubble").AddComponent<SpriteRenderer>();
            bubble.transform.SetParent(root,false);
            bubble.sortingOrder = 79;
            for (int i=0; i<bubbleFrames.Length; i++) bubbleFrames[i] = BubbleFrame(i*4);
            space = PaperText("SPACE", spaceFont ? spaceFont : font);
            space.transform.SetParent(bubble.transform,false);
            space.fontSize = 4.1f;
            space.color = dark;
            dim = Pixels("Spotlight backdrop", 2, 2, 29, (x,y) => Color.white);
            dim.transform.localScale = Vector3.one * 600;
            halo = Pixels("Sunburst", 78, 78, 30, (x,y) =>
            {
                float a = Atan2(y,x);
                float r = Sqrt(x*x+y*y);
                float reach = 24 + 12*Pow(.5f+.5f*Cos(9*a),3);
                if (r > reach) return Color.clear;
                return new Color(1,.035f,.16f,.12f+.48f*Floor(5*(1-r/reach))/5);
            });
            prompt = PaperStrip(PromptWidth);
            bar = PaperStrip(BarWidth);
            needle = Pixels("Timing cursor", 20, 28, 82, (x,y) =>
                Abs(x) < (y > 6 ? 4 + 2 * Floor((y-6)/2) : 4)
                    ? new Color32(255,16,16,255) : Color.clear, PaperPixel);
            for (int i=0; i<pips.Length; i++)
                pips[i] = Pixels("Pull " + (i+1), 14, 14, 81, (x,y) =>
                    Abs(x)+Abs(y)>10 ? Color.clear : Color.black, PaperPixel);

            inkPool = Pixels("Wet ink", 24, 6, 11, (x,y) =>
                x*x/91 + y*y/6 < 1 || (x+10)*(x+10)+y*y < 1 || (x-10)*(x-10)+(y-1)*(y-1)<2
                    ? Color.black : Color.clear);
            inkThread = Pixels("Ink strand", 14, 24, 12, (x,y) =>
            {
                float width = 1.1f + (y < 0 ? 6 : 3)*Pow(Abs(y)/12,3);
                return Abs(x) <= width ? Color.black : Color.clear;
            });
            wave = Pixels("Shock ring", 64, 64, 31, (x,y) =>
            {
                float r = Sqrt(x*x+y*y);
                return r < 27 || r > 30 ? Color.clear : r > 29 ? FairyWing : Color.white;
            });
            var star = Pixels("Glint", 11, 11, 63, (x,y) =>
            {
                float d = Abs(x)+Abs(y);
                if (d <= 2) return Color.white;
                return x*y == 0 || d == 3 ? FairyWing : Color.clear;
            });
            var streak = Pixels("Ink fleck", 4, 12, 62, (x,y) =>
                Abs(y) > 4 && Abs(x) > 1 ? Color.clear : Color.white);
            for (int i=0; i<sparks.Length; i++)
            {
                var source = i%3 == 0 ? star : streak;
                sparks[i] = i < 2 ? source : Object.Instantiate(source,root);
            }

            display = new GameObject("Transformed weapon").transform;
            display.SetParent(root,false);
            for (int i=0;i<prize.Length;i++)
            {
                var part = new GameObject("Weapon part").AddComponent<SpriteRenderer>();
                part.transform.SetParent(display,false);
                part.sortingOrder = 71-i;
                prize[i] = part;
            }
            var sparkle = Pixels("Fairy spark",13,13,73,(x,y) =>
            {
                float d = Abs(x)+Abs(y);
                if (d <= 2) return Color.white;
                if (x*y == 0 || d <= 3) return Rose;
                return d <= 4 || (Min(Abs(x),Abs(y)) == 1 && d <= 6) ? Scarlet : Color.clear;
            });
            for (int i=0;i<twinkles.Length;i++)
                twinkles[i] = i == 0 ? sparkle : Object.Instantiate(sparkle,root);
            flash = Pixels("Transmutation", 56,56,75,(x,y) =>
            {
                float d = Sqrt(Abs(x))+Sqrt(Abs(y));
                if (d > 5.45f) return Color.clear;
                return d < 4.1f ? Color.white : d < 4.8f ? Rose : Scarlet;
            });
            seal = Pixels("Spell circle", 49,49,65,(x,y) =>
            {
                float r = Sqrt(x*x+y*y);
                float sector = Repeat(Atan2(y,x)+PI/8,PI/4)-PI/8;
                float diamond = Abs(r-20)+Abs(r*sector);
                if (diamond < 2.8f) return Color.white;
                if (r < 14 || r > 21 || diamond < 4) return Color.clear;
                if (r > 19.5f || Abs(r-16)<.65f || Abs(sector)<.035f)
                    return r > 19 ? Scarlet : Rose;
                return Color.clear;
            });
            margin = new GameObject("Margin symbol").AddComponent<TextMeshPro>();
            margin.transform.SetParent(root,false);
            margin.font = font;
            margin.alignment = TextAlignmentOptions.Center;
            margin.sortingOrder = 10;
            margin.rectTransform.sizeDelta = new Vector2(1.5f,1.5f);
            glyph = Label("Extracted symbol", font, shader, 70, out ink);
            ink.SetFloat("_SquareEdges",1);

            glyph.fontSize = 8;

            key = PaperText("SPACE", spaceFont ? spaceFont : font);
            hint = PaperText("무기 뽑기", font);
            slip = new GameObject("OMR slip").transform;
            slip.SetParent(root, false);
            keyFill = Pixels("Pressed key", 93, 30, 81, (x,y) =>
                x < -44 && Abs(y) > 13 ? Color.clear : Color.white, PaperPixel);
            check = Pixels("Graded", 64, 58, 85, (x,y) =>
            {
                // A short downstroke and a longer, tapering red upstroke.
                float d = x < -10 ? -16 - (x+10)*.85f : -16 + (x+10)*1.1f;
                return Abs(y-d) < 6 - Max(0,x)*.13f ? Scarlet : Color.clear;
            }, PaperPixel);
            var fleck = Pixels("Stamp ink", 5, 12, 84, (x,y) =>
                Abs(x) == 2 && Abs(y) > 4 ? Color.clear : Color.white, PaperPixel);
            for (int i=0; i<flecks.Length; i++)
                flecks[i] = i == 0 ? fleck : Object.Instantiate(fleck, root);
            foreach (var part in new Component[] { prompt, key, hint, bar, keyFill, needle, check })
                part.transform.SetParent(slip, false);
            foreach (var pip in pips) pip.transform.SetParent(slip, false);
            foreach (var part in flecks) part.transform.SetParent(slip, false);
            title = Label("Reward name", cartoon, shader, 83, out var caption);
            caption.SetColor("_FaceColor", Color.white);
            caption.SetColor("_OutlineColor", dark);
            caption.SetColor("_OuterColor", dark);
            caption.SetFloat("_InnerEdge", .34f);
            caption.SetFloat("_OuterEdge", .16f);
            title.fontSize = 4.5f;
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

        TextMeshPro PaperText(string text, TMP_FontAsset font)
        {
            var label = new GameObject(text).AddComponent<TextMeshPro>();
            label.transform.SetParent(root, false);
            label.font = font;
            label.fontSize = 24 * PaperPixel * 10;
            label.color = Color.black;
            label.alignment = TextAlignmentOptions.Midline;
            label.sortingOrder = 83;
            label.text = text;
            return label;
        }

        SpriteRenderer PaperStrip(int width)
        {
            // Coordinates from the left edge of the OMR slip, with y centered.
            return Pixels(width == BarWidth ? "Timing" : "Pull prompt", width, 42, 80, (x,y) =>
            {
                int col = (int)(x + width / 2);
                int dxEdge = Min(col, width-1-col);
                int dyEdge = (int)(21-Abs(y));
                int corner = dxEdge + dyEdge;
                if (corner < 6) return Color.clear;
                if (Min(dxEdge,dyEdge) < 6 || corner < 14) return Color.black;
                bool timing = width == BarWidth;
                if ((col == 99 || col == 100 || timing && (col == 297 || col == 298))
                    && (int)(y + 18) % 7 < 4) return Color.black;
                if (!timing) return Color.white;
                if (col >= FirstBubble - 7 && Abs(y) < 7)
                {
                    float dx = Abs(x + width / 2 - FirstBubble);
                    dx = Abs(dx - BubbleStep * Round(dx / BubbleStep));
                    if (dx < 7 && dx + Abs(y) <= 10 && (Max(dx,Abs(y)) > 4 || dx + Abs(y) > 6))
                        return Color.black;
                }

                float d = Abs(x + width / 2 - TrackCenter);
                if (d <= TrackRadius + 1)
                {
                    float edge = Round(TrackRadius * QuestionHookPickup.HitRadius);
                    if (Abs(d - edge) < 1 && Abs(y) < 13) return Color.black;
                    if (d < edge && Abs(y) < 16) return FairyWing;
                }
                return Color.white;
            }, PaperPixel);
        }

        SpriteRenderer Pixels(string name, int w, int h, int order, System.Func<float,float,Color> paint, float pixelSize = Unit)
        {
            var tex = new Texture2D(w,h,TextureFormat.RGBA32,false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y=0;y<h;y++)
                for (int x=0;x<w;x++) tex.SetPixel(x,y,paint(x-(w-1)*.5f,y-(h-1)*.5f));
            tex.Apply(false,true);
            return PixelSprite(name,tex,order,pixelSize);
        }

        SpriteRenderer PixelSprite(string name, Texture2D tex, int order, float pixelSize)
        {
            int w = tex.width, h = tex.height;
            var sprite = Sprite.Create(tex,new Rect(0,0,w,h),Vector2.one*.5f,1/pixelSize,0,SpriteMeshType.FullRect);
            assets.Add(sprite);
            assets.Add(tex);
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(root,false);
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            return renderer;
        }

        SpriteRenderer CreateSpotlight()
        {
            // 요정과 같은 월드 픽셀(0.64 / 16). 경계에만 4x4 Bayer 패턴을 적용한다.
            const int size = 896, center = size / 2;
            const float inner = 2.18f / Unit, outer = 3.14f / Unit;
            int[] bayer = { 0,8,2,10, 12,4,14,6, 3,11,1,9, 15,7,13,5 };
            Color32 lit = new Color(1,.78f,.25f,.08f);
            Color32 shade = new Color(.09f,.055f,.16f,.6f);
            var tex = new Texture2D(size,size,TextureFormat.RGBA32,false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var pixels = tex.GetPixelData<Color32>(0);
            int radius = CeilToInt(outer);
            for (int i=0; i<pixels.Length; i++) pixels[i] = shade;
            for (int y=-radius; y<radius; y++)
            for (int x=-radius; x<radius; x++)
            {
                float d = Sqrt((x+.5f)*(x+.5f)+(y+.5f)*(y+.5f));
                float threshold = (bayer[(y&3)*4+(x&3)]+.5f)/16f;
                if (SmoothStep(0,1,(d-inner)/(outer-inner)) < threshold)
                    pixels[(center+y)*size+center+x] = lit;
            }
            tex.Apply(false,true);
            return PixelSprite("Relic spotlight",tex,17,Unit);
        }

        public void FocusRelic(Vector3 player, Vector3 point, float age, bool isHeart)
        {
            if (!arrow)
            {
                arrow = Pixels("Pull arrow", 15, 13, 84, (x,y) =>
                {
                    float edge = y > 1 ? 3 : y+6;
                    if (Abs(x)>edge) return Color.clear;
                    return Abs(x)>=edge-1 || y==6 || (y==1 && Abs(x)>2) ? dark : Gold;
                });
                spotlight = CreateSpotlight();
            }
            spotlight.enabled = arrow.enabled = prompt.enabled = hint.enabled = key.enabled = true;
            spotlight.transform.position = point + Vector3.down*.82f;
            spotlight.color = new Color(1,1,1,SmoothStep(0,1,age/.12f));
            hint.text = isHeart ? "하트 뽑기" : "유물 뽑기";
            key.transform.localPosition = Vector3.left * ((PromptWidth/2-50)*PaperPixel);
            hint.transform.localPosition = Vector3.right * ((172-PromptWidth/2)*PaperPixel);
            float bob = .065f*Sin(6*age);
            slip.position = new Vector3(player.x,Max(player.y+1.52f,point.y+1.64f)+bob,0);
            slip.localRotation = Quaternion.identity;
            slip.localScale = Vector3.one*(1-.18f*Exp(-age*15)*Cos(age*24));
            arrow.transform.position = player + Vector3.up*(.82f+bob);
        }

        public void ClearFocus()
        {
            if (!arrow || !arrow.enabled) return;
            arrow.enabled = spotlight.enabled = prompt.enabled = hint.enabled = key.enabled = false;
            hint.text = "무기 뽑기";
        }

        static bool SwordPixel(int u, int v)
        {
            int along = u+v, across = Abs(u-v);
            bool handle = along>=-16 && along<=-7 && across<=3;
            bool blade = along>=-7 && across<=5 && Max(u,v)<=8;
            bool guard = Abs(along+7)<=3 && across<=9;
            return handle || blade || guard;
        }

        // 검 아래 꼬리를 피벗으로 사용한다. 반대쪽으로 펼칠 때는 그림만 뒤집는다.
        Sprite BubbleFrame(int extra)
        {
            int w = 30+extra;
            var tex = new Texture2D(w,31,TextureFormat.RGBA32,false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            Color32 edge = new(41,41,41,255), red = new(231,51,17,255), shade = new(152,23,17,255);
            Color32 shine = new(255,116,53,255);
            for (int y=0;y<31;y++)
            for (int x=0;x<w;x++)
            {
                int dx = Abs(x-extra-15);
                int border = Min(Min(x,w-1-x),Min(y-6,30-y));
                int corner = Min(x,w-1-x)+Min(y-6,30-y);
                Color col = Color.clear;
                if (y<8 && dx<=y)
                    col = dx>=y-2 ? edge : shade;
                else if (border>=0 && corner>=3)
                    col = border<2 || corner<6 ? edge : y<11 ? shade : y>=27 ? shine : red;

                if (extra>4 && x>=4 && x<extra+2 && y>=11 && y<=25)
                    col = x==4 || x==extra+1 || y==11 || y==25 ? edge : Color.white;

                int u=x-extra-15, v=y-18;
                if (SwordPixel(u,v))
                {
                    col = Color.black;
                    for (int j=-1; j<=1; j++)
                    for (int i=-1; i<=1; i++)
                        if (!SwordPixel(u+i,v+j)) col = Color.white;
                }
                tex.SetPixel(x,y,col);
            }
            tex.Apply(false,true);
            assets.Add(tex);
            var sprite = Sprite.Create(tex,new Rect(0,0,w,31),new Vector2((extra+15f)/w,0),
                1/Unit,0,SpriteMeshType.FullRect);
            assets.Add(sprite);
            return sprite;
        }

        public void Mark(Vector3 pos, bool near, float age, Rect area, Vector2? pencil)
        {
            float dt = Time.unscaledDeltaTime;
            expansion = MoveTowards(expansion, near ? 1 : 0, dt*7);
            float open = 1-Pow(1-expansion,3);
            int frame = RoundToInt(open*(bubbleFrames.Length-1));
            bubble.sprite = bubbleFrames[frame];
            bubble.enabled = true;
            float stretch = frame*4*Unit;
            // 화면 안에 넣으려고 피벗을 밀면 여백 기호와 실제 뽑기 위치가 어긋난다.
            // 최대 폭으로 방향을 정해 펼쳐지는 도중에 좌우가 바뀌지 않게 한다.
            float fullWidth = .7f + (bubbleFrames.Length-1)*4*Unit;
            bool right = pos.x-area.xMin < fullWidth && pos.x < area.center.x;
            bubble.flipX = right;
            float leftEdge = pos.x-.6f-(right ? 0 : stretch);
            float rightEdge = pos.x+.6f+(right ? stretch : 0);
            float y = pos.y+.46f+.07f*Sin(age*5);
            // 연필이 글자를 덮을 때는 타격 링 위로 비켜난다.
            bool overlap = pencil is Vector2 tip && tip.x>leftEdge-.8f && tip.x<rightEdge+.8f
                && tip.y>pos.y-.65f && tip.y<y+2;
            dodge = MoveTowards(dodge,overlap ? 1 : 0,dt*8);
            y += SmoothStep(0,1,dodge)*.88f;
            y = Min(y,area.yMax-1.4f);
            bubble.transform.position = new Vector3(pos.x,y,pos.z);
            float pop = Sin(expansion*PI);
            bubble.transform.localScale = new Vector3(1+.04f*pop,1-.09f*pop,1);
            space.enabled = frame>=6;
            // SpriteRenderer.flipX는 자식 텍스트를 반전시키지 않는다.
            space.transform.localPosition = new Vector3((right ? 1 : -1)*(12+frame*2)*Unit,18*Unit);
            space.transform.localScale = new Vector3(Clamp01((frame-1)/11f),1,1);
        }
        Vector3 PlaceStrip(Vector3 mark, Rect area, int width)
        {
            float half = width * PaperPixel / 2;
            var center = mark + Vector3.down * 1.24f;
            center.x = Clamp(center.x, area.xMin + half + .12f, area.xMax - half - .12f);
            if (center.y < area.yMin + .45f) center.y = mark.y + 1.24f;
            slip.position = center;
            var left = Vector3.left * half;
            key.transform.localPosition = left + Vector3.right * (50 * PaperPixel);
            return left;
        }

        Sprite[] Frames(string name, float pixelSize)
        {
            var sheet = Resources.Load<Texture2D>("PullBreak/" + name);
            int size = sheet.height;
            var frames = new Sprite[sheet.width/size];
            for (int i=0; i<frames.Length; i++)
            {
                frames[i] = Sprite.Create(sheet,new Rect(i*size,0,size,size),Vector2.one*.5f,
                    1/pixelSize,0,SpriteMeshType.FullRect);
                assets.Add(frames[i]);
            }
            return frames;
        }

        SpriteRenderer Fragment(Sprite sprite, int order, Color color)
        {
            var part = new GameObject("Fragment").AddComponent<SpriteRenderer>();
            part.transform.SetParent(breakRoot,false);
            part.sprite = sprite;
            part.sortingOrder = order;
            part.color = color;
            return part;
        }

        public void PlayBreak(Vector3 point, Vector3 player)
        {
            breakRoot.position = point;
            breakRoot.gameObject.SetActive(true);
            textOrigin = player + Vector3.up*.68f;
            broken.enabled = shadow.enabled = true;
            breakAge = 0;
            TickBreak(0);
        }

        public void StopBreak()
        {
            breakRoot.gameObject.SetActive(false);
            broken.enabled = shadow.enabled = false;
        }

        // Continue after the timing UI closes and control returns to the player.
        public void TickBreak(float dt)
        {
            if (!breakRoot.gameObject.activeSelf) return;
            breakAge += dt;
            if (breakAge >= .9f) { StopBreak(); return; }
            int frame = FloorToInt(breakAge*24);
            smoke.enabled = ring.enabled = frame < smokeFrames.Length;
            if (smoke.enabled)
            {
                smoke.sprite = smokeFrames[frame];
                ring.sprite = ringFrames[frame];
            }
            for (int i=0; i<debris.Length; i++)
            {
                var part = debris[i];
                float t = breakAge / (.32f+.042f*(i%5));
                part.enabled = t < 1;
                if (!part.enabled) continue;
                float angle = i*2.4f;
                float radius = (.9f+.25f*(i%4))*t*(2-t);
                part.transform.localPosition = new Vector3(Cos(angle)*radius,
                    Sin(angle)*radius*.65f + t*(1.1f-1.85f*t));
                part.transform.localRotation = Quaternion.Euler(0,0,90*Floor(t*5+i));
                part.color = new Color(part.color.r,part.color.g,part.color.b,1-SmoothStep(0,1,(t-.55f)/.45f));
            }
            float u = breakAge/.9f;
            float alpha = 1-SmoothStep(0,1,(u-.32f)/.68f);
            broken.transform.position = textOrigin + Vector3.up*(1.1f*u*(2-u));
            shadow.transform.position = broken.transform.position + new Vector3(Unit,-Unit);
            broken.color = new Color(1,1,1,alpha);
            shadow.color = new Color(0,0,0,alpha*.85f);
        }

        public void Press(float age, float cursor)
        {
            pressTime = age;
            pressCursor = cursor;
        }

        public void Timing(Vector3 mark, Rect area, float cursor, int hits, float age)
        {
            bubble.enabled = space.enabled = prompt.enabled = hint.enabled = false;
            key.enabled = bar.enabled = needle.enabled = true;
            var left = PlaceStrip(mark, area, BarWidth);
            float t = age - pressTime;
            bool final = hits == pips.Length;
            float kick = Exp(-t*16)*Cos(t*38);
            float impact = kick*(final ? 1.45f : 1);
            float open = Exp(-age*22)*Cos(age*34);
            float close = final ? SmoothStep(0,1,(t-.16f)/.10f) : 0;
            slip.localScale = new Vector3(1-.24f*open-.03f*impact-.22f*close,
                (1-.35f*open-.26f*impact)*(1-close),1);
            slip.localRotation = Quaternion.Euler(0,0,-1.6f*impact+5*close);
            slip.position += Vector3.down*(.115f*impact+.3f*close);
            keyFill.enabled = t < .085f || age < .065f;
            keyFill.transform.localPosition = left + Vector3.right * (52.5f*PaperPixel);
            keyFill.color = Color.black;
            key.color = keyFill.enabled ? Color.white : Color.black;
            bar.color = Color.Lerp(Color.white, FairyWing, Exp(-t*18)*.55f);
            // Hold the mark after a hit. The next pass still uses the original clock.
            cursor = Lerp(pressCursor,cursor,SmoothStep(0,1,(t-.045f)/.055f));
            needle.transform.localPosition = left + Vector3.right * ((TrackCenter + cursor * TrackRadius) * PaperPixel);
            needle.transform.localScale = new Vector3(1+Max(0,impact),1+.32f*impact,1);
            for (int i=0;i<pips.Length;i++)
            {
                var pip = pips[i];
                pip.enabled = i < hits;
                pip.transform.localPosition = left + Vector3.right * ((FirstBubble + BubbleStep*i) * PaperPixel);
                pip.transform.localScale = Vector3.one*(1+(i==hits-1 ? impact*.85f : 0));
            }
            check.enabled = final;
            check.transform.localPosition = left + new Vector3(340,15,0)*PaperPixel;
            check.transform.localScale = Vector3.one*(1.12f+.5f*kick);
            float u = Clamp01(t/.21f);
            for (int i=0;i<flecks.Length;i++)
            {
                var part = flecks[i];
                part.enabled = hits > 0 && u < 1;
                if (!part.enabled) continue;
                var angle = Quaternion.Euler(0,0,45*i+12);
                float reach = (.19f + .5f*(1-Pow(1-u,3)))*(final ? 1.35f : 1);
                part.transform.localPosition = pips[hits-1].transform.localPosition + angle*Vector3.up*reach;
                part.transform.localRotation = angle;
                part.transform.localScale = new Vector3(1-u, 1.6f*(1-u), 1);
                part.color = i%2 == 0 ? Color.black : final ? Scarlet : FairyWing;
            }
        }

        public void FinishTiming(Vector3 mark, Rect area, float elapsed)
        {
            if (!bar.enabled) return;
            margin.enabled = false;
            if (elapsed >= .26f) Clear();
            else Timing(mark, area, pressCursor, pips.Length, pressTime + elapsed);
        }

        public void StretchInk(Vector3 anchor, Vector3 lift)
        {
            float length = lift.magnitude;
            float tension = Clamp01(length/.55f);
            inkPool.enabled = true;
            inkPool.transform.position = anchor;
            inkPool.transform.localScale = new Vector3(.7f+.35f*tension, .65f, 1);
            inkThread.enabled = length > .01f;
            inkThread.transform.SetPositionAndRotation(anchor + lift*.5f,
                Quaternion.Euler(0,0,Atan2(-lift.x,lift.y)*Rad2Deg));
            inkThread.transform.localScale = new Vector3(1.1f-.58f*tension, length/(24*Unit), 1);
        }

        public void BreakInk()
        {
            inkPool.enabled = inkThread.enabled = false;
        }

        // Sample the phase clock directly so the burst keeps moving during the freeze.
        public void Burst(Vector3 center, float t, float radius, bool inkDrops = false, bool blackInk = false)
        {
            wave.enabled = t >= 0 && t < .6f;
            if (wave.enabled)
            {
                float u = t/.6f;
                wave.transform.position = center;
                wave.transform.localScale = Vector3.one * (radius*.85f*(1-Pow(1-u,3)));
                wave.color = blackInk ? new Color(0,0,0,1-u*u) : new Color(1,1,1,1-u*u);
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
                pos.y -= radius*.38f*u*u;
                part.transform.SetPositionAndRotation(pos, star ? Quaternion.identity : axis);
                float size = Min(1,radius)*Sin(PI*Pow(u,.6f));
                part.transform.localScale = star ? Vector3.one*size :
                    new Vector3(.55f*size, size*(2.1f-1.6f*u),1);
                part.color = blackInk || (inkDrops && !star) ? Color.black :
                    star || i%4==1 ? Color.white : i%2==0 ? FairyWing : Coral;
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
            dim.color = new Color(.12f,.012f,.065f,.98f*Clamp01(scale*1.6f));
            halo.enabled = true;
            halo.transform.position = pos;
            halo.transform.localScale = Vector3.one*scale;
            halo.transform.rotation = Quaternion.Euler(0,0,Floor((t*62+75*(1-Exp(-7*t)))/3)*3);
        }

        public void Prepare(char symbol, WeaponBase weapon)
        {
            glyph.text = margin.text = symbol.ToString();
            title.text = weapon.Label.Split('/')[0].Trim();
            foreach (var part in prize) part.enabled = false;
            displayAngle = weapon is DriveWeapon or BaseballBatWeapon ? 48 : 0;
            void Part(int i, Sprite sprite, float size, float x = 0, float y = 0, bool flip = false)
            {
                var part = prize[i];
                part.sprite = sprite;
                part.color = weapon is GiantHandWeapon ? GiantHandWeapon.PalmTint : Color.white;
                part.enabled = true;
                part.flipY = flip;
                float scale = size / Max(sprite.bounds.size.x,sprite.bounds.size.y);
                var center = sprite.bounds.center;
                if (flip) center.y *= -1;
                part.transform.localScale = Vector3.one*scale;
                part.transform.localPosition = new Vector3(x,y)-center*scale;
            }
            if (weapon is SuitWeapon suit)
            {
                Part(0, suit.PrizeSprite,.62f,.22f);
                for (int i=0;i<2;i++)
                {
                    float side = i == 0 ? 1 : -1;
                    Part(1+i, suit.Thruster,.56f,-.21f,side*.2f,i==1);
                    Part(3+i, suit.Fin,.58f,.05f,side*.42f,i==1);
                }
            }
            else if (weapon is CloneWeapon)
            {
                Part(0,weapon.PrizeSprite,.88f,-.26f,.06f);
                Part(1,weapon.PrizeSprite,.88f,.26f,-.06f);
            }
            else Part(0,weapon.PrizeSprite,1.15f * (weapon is GiantHandWeapon ? GiantHandWeapon.VisualScale : 1f));
        }

        public TMP_Text PrintInMargin(TMP_Text line)
        {
            margin.enabled = true;
            margin.color = line.color;
            margin.fontSize = line.fontSize;
            margin.transform.SetPositionAndRotation(line.transform.TransformPoint(
                new Vector3(line.rectTransform.rect.xMin-.55f,0)),line.transform.rotation);
            margin.ForceMeshUpdate();
            return margin;
        }

        public void Magic(Vector3 center, Vector3 left, Vector3 right, float charge, float intensity, float elapsed)
        {
            ink.SetColor("_FaceColor", Color.Lerp(Color.black,Scarlet,charge*2));
            // Two curved trails from the palms, followed by three staggered waves of stars.
            for (int i=0;i<twinkles.Length;i++)
            {
                var star = twinkles[i];
                float side = i%2 == 0 ? -1 : 1;
                float t = elapsed < 0 ? (elapsed+.61f-(i/2)*.023f)/.43f
                    : (elapsed-(i%3)*.115f-(i/3)*.018f)/.54f;
                star.enabled = t > 0 && t < 1;
                if (!star.enabled) continue;
                float size;
                Vector3 pos;
                if (elapsed < 0)
                {
                    float arc = Sin(PI*t);
                    pos = Vector3.Lerp(side < 0 ? left : right,center,t)
                        + new Vector3(side*.60f*arc, .32f*arc-.21f*Sin(2*PI*t));
                    size = (.71f-.053f*(i/2))*Sin(PI*Pow(t,.72f));
                }
                else
                {
                    float angle = i*137.51f*Deg2Rad + side*t*.42f;
                    float distance = (.81f+(i%5)*.17f)*(1-Pow(1-t,4));
                    pos = center + new Vector3(Cos(angle)*distance,Sin(angle)*distance*.74f+.35f*t);
                    size = (.49f+.17f*(i%4))*Sin(PI*Pow(t,.68f));
                }
                star.transform.SetPositionAndRotation(pos,Quaternion.Euler(0,0,side*(t-.5f)*55));
                star.transform.localScale = Vector3.one*size;
            }
            seal.enabled = charge > 0 && elapsed < .28f;
            seal.transform.SetPositionAndRotation(center, Quaternion.Euler(0,0,elapsed*180));
            seal.transform.localScale = Vector3.one*(.8f+.34f*charge+.7f*Max(0,elapsed));
            seal.color = new Color(1,1,1,Clamp01(charge*4)*(1-SmoothStep(0,1,elapsed/.28f)));
            flash.enabled = intensity > .015f;
            flash.transform.SetPositionAndRotation(center,Quaternion.Euler(0,0,elapsed*135));
            flash.transform.localScale = Vector3.one*(.08f*charge+intensity*1.6f);
            flash.color = new Color(1,1,1,Clamp01(intensity*4));
        }

        public void ShowWeapon(Vector3 center, float scale, float elapsed)
        {
            glyph.enabled = false;
            display.gameObject.SetActive(true);
            display.SetPositionAndRotation(center,Quaternion.Euler(0,0,displayAngle-28*Exp(-elapsed*8)));
            display.localScale = Vector3.one*scale;
            title.enabled = elapsed > .1f && elapsed < .9f;
            title.transform.position = center+Vector3.down*1.65f;
            title.transform.localScale = Vector3.one*SmoothStep(0,1,(elapsed-.1f)/.12f);
        }

        public void Clear()
        {
            BreakInk();
            ClearFocus();
            pressTime = -1;
            key.color = Color.black;
            keyFill.enabled = check.enabled = false;
            foreach (var part in flecks) part.enabled = false;
            display.gameObject.SetActive(false);
            title.enabled = margin.enabled = flash.enabled = seal.enabled = false;
            prompt.enabled = key.enabled = hint.enabled = false;
            expansion = dodge = 0;
            glyph.enabled = bubble.enabled = space.enabled = bar.enabled = needle.enabled = halo.enabled = dim.enabled = false;
            foreach (var p in pips) p.enabled = false;
            wave.enabled = false;
            foreach (var spark in sparks) spark.enabled = false;
            foreach (var star in twinkles) star.enabled = false;
            ink.SetColor("_FaceColor",Color.black);
        }

        public void Dispose()
        {
            Object.Destroy(root.gameObject);
            foreach (var asset in assets) Object.Destroy(asset);
        }
    }
}
