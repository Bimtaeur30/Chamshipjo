using UnityEngine;

namespace KTJ
{
    [DefaultExecutionOrder(-10)]
    public sealed class PlayerVisual : MonoBehaviour
    {
        [SerializeField] SpriteRenderer body;
        [SerializeField] Sprite effectCircle;
        [SerializeField] Sprite[] walkFrames;
        [SerializeField] Sprite[] stepDustFrames;
        StepDust dust;
        const float EchoSpacing = .5f, EchoLifetime = .16f;
        readonly (SpriteRenderer image, Vector3 position, float start)[] echoes = new (SpriteRenderer, Vector3, float)[6];
        float nextEchoDistance;
        int nextEcho;
        SpriteRenderer dashTrack, dashFill;
        public Sprite EffectCircle => effectCircle;
        public int WalkFrameIndex => facing * FramesPerRow + frame;
        // Each half of the eight-frame cycle has the same timing.
        static readonly float[] FrameSeconds = { .11f, .08f, .11f, .07f };
        const int FramesPerRow = 8;
        int facing, frame;
        float elapsed;
        [SerializeField] SpriteRenderer direction;
        [SerializeField] Transform leftHand, rightHand;
        SpriteRenderer leftImage, rightImage;
        Sprite bareLeft, bareRight;
        public Transform LeftHand => leftHand;
        public Transform RightHand => rightHand;
        public Vector3 LeftRest { get; private set; }
        public Vector3 RightRest { get; private set; }
        public SpriteRenderer Body => body;
        public SpriteRenderer Direction => direction;
        Color normal;
        void Awake()
        {
            normal = body.color;
            LeftRest = leftHand.localPosition;
            RightRest = rightHand.localPosition;
            leftImage = leftHand.GetComponent<SpriteRenderer>();
            rightImage = rightHand.GetComponent<SpriteRenderer>();
            bareLeft = leftImage.sprite;
            bareRight = rightImage.sprite;
            if (stepDustFrames != null && stepDustFrames.Length >= 12)
                dust = new StepDust(body, stepDustFrames);
            for (int i = 0; i < echoes.Length; i++)
            {
                var image = new GameObject("Dash Echo").AddComponent<SpriteRenderer>();
                image.transform.SetParent(body.transform.parent, false);
                image.sharedMaterial = body.sharedMaterial;
                image.sortingLayerID = body.sortingLayerID;
                image.sortingOrder = body.sortingOrder - 1;
                image.enabled = false;
                echoes[i].image = image;
            }
        }

        internal void ShowDash(float progress)
        {
            if (progress >= 1)
            {
                if (dashTrack) dashTrack.enabled = dashFill.enabled = false;
                return;
            }
            if (!dashTrack)
            {
                dashTrack = Bar("Dash track", new Color32(32,22,31,215), 0);
                dashFill = Bar("Dash ready", Color.white, 1);
            }
            const float pixel = .04f;
            int filled = Mathf.RoundToInt(progress * 18);
            dashTrack.enabled = true;
            dashFill.enabled = filled > 0;
            dashTrack.transform.localPosition = new Vector3(0,-.68f);
            dashTrack.transform.localScale = new Vector3(20,4,1) * pixel;
            dashFill.transform.localPosition = new Vector3((filled-18)*pixel*.5f,-.68f);
            dashFill.transform.localScale = new Vector3(filled,2,1) * pixel;
        }

        SpriteRenderer Bar(string label, Color color, int layer)
        {
            var image = new GameObject(label).AddComponent<SpriteRenderer>();
            image.transform.SetParent(transform, false);
            image.sprite = direction.sprite;
            image.color = color;
            image.sortingLayerID = body.sortingLayerID;
            image.sortingOrder = body.sortingOrder + 12 + layer;
            if (TryGetComponent<PlayerSilhouette>(out var silhouette)) silhouette.Ignore(image);
            return image;
        }

        void Trail(Vector2 offset)
        {
            // MovePosition takes effect after this physics step. Sample the path from its start.
            float distance = offset.magnitude;
            while (nextEchoDistance < distance)
            {
                var image = echoes[nextEcho].image;
                image.sprite = body.sprite;
                image.flipX = body.flipX;
                image.flipY = body.flipY;
                image.transform.localScale = body.transform.localScale;
                image.transform.rotation = body.transform.rotation;
                image.enabled = true;
                var position = body.transform.position + (Vector3)(offset * (nextEchoDistance / distance));
                echoes[nextEcho] = (image, position, Time.time);
                nextEcho = (nextEcho + 1) % echoes.Length;
                nextEchoDistance += EchoSpacing;
            }
            nextEchoDistance -= distance;
        }

        void LateUpdate()
        {
            dust?.Tick();
            foreach (var echo in echoes)
            {
                if (!echo.image.enabled) continue;
                float fade = Mathf.Clamp01(1 - (Time.time - echo.start) / EchoLifetime);
                echo.image.enabled = fade > 0;
                echo.image.transform.position = echo.position;
                echo.image.color = new Color(1, 1, 1, .55f * fade * fade);
            }
        }

        void OnDisable() => ClearEffects();

        void ClearEffects()
        {
            ShowDash(1);
            dust?.Clear();
            nextEchoDistance = 0;
            foreach (var echo in echoes)
                if (echo.image) echo.image.enabled = false;
        }

        public void EquipHands(Sprite sprite, Color tint)
        {
            leftImage.sprite = rightImage.sprite = sprite;
            leftImage.color = rightImage.color = tint;
            rightImage.flipY = true;
        }

        public void ResetHands()
        {
            leftImage.sprite = bareLeft;
            rightImage.sprite = bareRight;
            leftImage.color = rightImage.color = Color.white;
            rightImage.flipY = false;
            leftHand.localPosition = LeftRest;
            rightHand.localPosition = RightRest;
            leftHand.localRotation = rightHand.localRotation = Quaternion.identity;
            leftHand.localScale = rightHand.localScale = Vector3.one;
        }

        public void ResetWalk()
        {
            ClearEffects();
            facing = 0;
            StepWalk(PlayerState.Idle, Vector2.zero, 0);
        }

        public void StepWalk(PlayerState state, Vector2 offset, float dt)
        {
            // Sheet rows run S, SE, E, NE, N, NW, W, SW.
            if (offset != Vector2.zero)
            {
                float angle = Mathf.Atan2(offset.x, -offset.y) * Mathf.Rad2Deg;
                facing = (Mathf.RoundToInt(angle / 45f) + 8) % 8;
            }
            if (state == PlayerState.Move)
            {
                elapsed += dt * 2f;
                while (elapsed >= FrameSeconds[frame % FrameSeconds.Length])
                {
                    elapsed -= FrameSeconds[frame % FrameSeconds.Length];
                    frame = (frame + 1) % FramesPerRow;
                    if (frame % 2 == 0 && offset != Vector2.zero)
                    {
                        Vector2 feet = (Vector2)transform.position + Vector2.down * .4f;
                        dust?.Emit(feet, offset.normalized, frame % 4 == 2);
                    }
                }
            }
            else
            {
                elapsed = 0;
                frame = 0;
            }
            body.sprite = walkFrames[WalkFrameIndex];
            if (state == PlayerState.Dash) Trail(offset);
            else nextEchoDistance = 0;
        }

        public void Show(PlayerState state, bool immune)
        {
            body.color = state switch
            {
                PlayerState.Dead => Color.gray,
                PlayerState.Hit => Color.red,
                PlayerState.Dash => Color.white,
                _ => immune && Mathf.Repeat(Time.time, .16f) < .08f
                    ? new Color(normal.r, normal.g, normal.b, .35f) : normal
            };
        }
    }
}
