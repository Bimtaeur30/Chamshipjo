using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 빨간 색연필로 흘려 쓴 X표(또는 ?). 게임과 같은 18 PPU 도트를 직접 찍어 가며 긋는다.
    /// 획은 일부러 대칭이 아니고, 그을 때마다 조금씩 다르다.
    /// </summary>
    public class CrossMark : MonoBehaviour
    {
        const float PixelsPerUnit = 18f;
        const int Steps = 240;        // 한 획을 나누는 수

        static readonly Color32 Red = new(214, 40, 40, 255), Dark = new(160, 22, 30, 255), Light = new(236, 108, 92, 255);

        Texture2D texture;
        Sprite sprite;
        Color32[] pixels;
        float[][] nearest;            // 획마다, 도트에서 획 가운데까지 가장 가까웠던 거리
        Vector2[][] strokes;
        Vector2[] windows;            // 획마다 긋는 구간 (전체 진행도 기준). 구간 사이는 손을 옮긴다
        int[] drawn;
        bool question, mirrored;
        int size, half, seed;

        /// <param name="halfSize">그림의 절반 크기 (월드)</param>
        /// <param name="question">X 대신 ? 를 그린다.</param>
        public static CrossMark Create(Vector3 center, float halfSize, Material material, int order, bool question = false, bool mirrored = false)
        {
            var view = new GameObject(question ? "Question" : "Cross").AddComponent<SpriteRenderer>();
            view.transform.position = center;
            view.sortingOrder = order;
            if (material) view.sharedMaterial = material;
            var mark = view.gameObject.AddComponent<CrossMark>();
            mark.question = question;
            mark.mirrored = mirrored;
            mark.Setup(view, halfSize);
            return mark;
        }

        void Setup(SpriteRenderer view, float halfSize)
        {
            half = Mathf.Max(6, Mathf.RoundToInt(halfSize * PixelsPerUnit));
            size = half * 3 + 6;
            seed = Random.Range(0, 100000);
            pixels = new Color32[size * size];
            texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply(false);
            sprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f, PixelsPerUnit, 0, SpriteMeshType.FullRect);
            view.sprite = sprite;
            // 위가 +y.
            Vector2 P(float x, float y) => new Vector2(x + Random.Range(-0.12f, 0.12f), y + Random.Range(-0.12f, 0.12f));
            if (question)
            {
                // 갈고리 윗부분, 아래로 내려오는 꼬리, 점
                Vector2 joint = P(0.65f, 0.55f), dot = P(0f, -0.92f);
                strokes = new[]
                {
                    new[] { P(-0.62f, 0.55f), P(-0.66f, 1.35f), P(0.75f, 1.35f), joint },
                    new[] { joint, P(0.55f, 0.05f), P(-0.02f, 0.15f), P(0f, -0.4f) },
                    new[] { dot, dot + new Vector2(0.02f, -0.03f), dot + new Vector2(0.04f, -0.06f), dot + new Vector2(0.05f, -0.09f) },
                };
                windows = new[] { new Vector2(0f, 0.45f), new Vector2(0.45f, 0.75f), new Vector2(0.9f, 1f) };
            }
            else
            {
                // 첫 획은 왼쪽 위에서, 둘째 획은 더 높은 오른쪽 위에서 시작해 다르게 휜다.
                strokes = new[]
                {
                    new[] { P(-0.95f, 0.85f), P(-0.45f, 0.68f), P(0.15f, -0.35f), P(1.1f, -1f) },
                    new[] { P(0.85f, 1.15f), P(0.5f, 0.25f), P(-0.2f, -0.6f), P(-0.95f, -0.85f) },
                };
                windows = new[] { new Vector2(0f, 0.4f), new Vector2(0.6f, 1f) };
                // 좌우를 뒤집으면 첫 획이 오른쪽 위에서 시작한다.
                if (mirrored)
                    foreach (var stroke in strokes)
                        for (int i = 0; i < stroke.Length; i++) stroke[i].x = -stroke[i].x;
            }

            drawn = new int[strokes.Length];
            nearest = new float[strokes.Length][];
            for (int k = 0; k < strokes.Length; k++)
            {
                drawn[k] = -1;
                nearest[k] = new float[size * size];
                System.Array.Fill(nearest[k], float.MaxValue);
            }
        }

        /// <summary>progress(0~1)만큼 긋고, 색연필 끝의 위치(월드)를 돌려준다.</summary>
        public Vector2 Draw(float progress)
        {
            bool changed = false;
            var pen = strokes[0][0];
            for (int k = 0; k < strokes.Length; k++)
            {
                var window = windows[k];
                if (progress < window.x)
                {
                    // 다음 획 시작점으로 옮기는 중
                    // 앞 획을 다 긋기 전에는 손을 옮기지 않는다.
                    if (k > 0 && progress > windows[k - 1].y)
                        pen = Vector2.Lerp(strokes[k - 1][3], strokes[k][0], Mathf.InverseLerp(windows[k - 1].y, window.x, progress));
                    break;
                }
                float t = Mathf.InverseLerp(window.x, window.y, progress);
                changed |= Paint(k, t);
                pen = Bezier(strokes[k], t);
            }
            if (changed)
            {
                texture.SetPixels32(pixels);
                texture.Apply(false);
            }
            return World(pen);
        }

        /// <summary>색연필 가루를 터뜨릴 자리.</summary>
        public Vector2 Center => transform.position;

        Vector2 World(Vector2 point) => (Vector2)transform.position + point * (half / PixelsPerUnit);

        bool Paint(int k, float t)
        {
            int until = Mathf.RoundToInt(t * Steps);
            if (until <= drawn[k]) return false;
            for (int n = drawn[k] + 1; n <= until; n++)
            {
                float s = (float)n / Steps;
                var at = Bezier(strokes[k], s) * half + Vector2.one * (size * 0.5f);
                // 눌러 시작해서 끝은 가늘게 빠진다.
                float width = question ? (k == 2 ? 2.3f : 1.8f)
                    : 1.15f + 0.75f * Mathf.Sin(Mathf.Min(1f, s * 1.5f) * Mathf.PI * 0.75f) - Mathf.Max(0f, s - 0.7f) / 0.3f;
                Stamp(k, at, Mathf.Max(0.7f, width));
            }
            drawn[k] = until;
            return true;
        }

        void Stamp(int k, Vector2 at, float radius)
        {
            for (int y = Mathf.Max(0, (int)(at.y - 3f)); y < Mathf.Min(size, (int)(at.y + 4f)); y++)
                for (int x = Mathf.Max(0, (int)(at.x - 3f)); x < Mathf.Min(size, (int)(at.x + 4f)); x++)
                {
                    float dx = x + 0.5f - at.x, dy = y + 0.5f - at.y;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    int i = y * size + x;
                    if (distance > radius || distance >= nearest[k][i]) continue;
                    nearest[k][i] = distance;

                    // 아래쪽 가장자리는 눌려 진하고, 안쪽에 옅은 결이 드문드문 비친다. 돌기는 만들지 않는다.
                    float side = -dy + dx * (k == 0 ? 0.6f : -0.6f);
                    float grain = Mathf.Repeat(Mathf.Sin(x * 12.9898f + y * 78.233f + k * 37.7f + seed) * 43758.5453f, 1f);
                    bool vein = (x * (k == 0 ? 1 : -1) - y * 3 + size * 4) % 5 == 0;
                    pixels[i] = side > 0.35f && grain < 0.8f ? Dark : vein && grain < 0.18f ? Light : Red;
                }
        }

        static Vector2 Bezier(Vector2[] p, float t)
        {
            float u = 1f - t;
            return u * u * u * p[0] + 3f * u * u * t * p[1] + 3f * u * t * t * p[2] + t * t * t * p[3];
        }

        void OnDestroy()
        {
            Destroy(sprite);
            Destroy(texture);
        }
    }
}
