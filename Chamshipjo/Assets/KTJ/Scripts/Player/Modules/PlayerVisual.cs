using UnityEngine;

namespace KTJ
{
    [DefaultExecutionOrder(-10)]
    public sealed class PlayerVisual : MonoBehaviour
    {
        [SerializeField] SpriteRenderer body;
        [SerializeField] Sprite effectCircle;
        [SerializeField] Sprite[] walkFrames;
        public Sprite EffectCircle => effectCircle;
        // Each half of the eight-frame cycle has the same timing.
        static readonly float[] FrameSeconds = { .11f, .08f, .11f, .07f };
        const int FramesPerRow = 8;
        int facing, frame;
        float elapsed;
        [SerializeField] SpriteRenderer direction;
        [SerializeField] Transform leftHand, rightHand;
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
        }

        public void ResetHands()
        {
            leftHand.localPosition = LeftRest;
            rightHand.localPosition = RightRest;
            leftHand.localRotation = rightHand.localRotation = Quaternion.identity;
            leftHand.localScale = rightHand.localScale = Vector3.one;
        }

        public void ResetWalk()
        {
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
                }
            }
            else
            {
                elapsed = 0;
                frame = 0;
            }
            body.sprite = walkFrames[facing * FramesPerRow + frame];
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
