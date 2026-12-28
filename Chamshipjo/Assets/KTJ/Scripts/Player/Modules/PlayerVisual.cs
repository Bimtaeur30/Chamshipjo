using UnityEngine;

namespace KTJ
{
    public sealed class PlayerVisual : MonoBehaviour
    {
        [SerializeField] SpriteRenderer body;
        [SerializeField] SpriteRenderer direction;
        public SpriteRenderer Body => body;
        public SpriteRenderer Direction => direction;
        Color normal;
        void Awake() => normal = body.color;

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
