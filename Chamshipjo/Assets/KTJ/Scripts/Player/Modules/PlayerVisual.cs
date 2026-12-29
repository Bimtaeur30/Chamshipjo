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
        }

        void LateUpdate() => dust?.Tick();
        void OnDisable() => dust?.Clear();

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
            dust?.Clear();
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
                elapsed += dt;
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
