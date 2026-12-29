using UnityEngine;

namespace Chamshipjo.Game
{
    /// <summary>껌에 붙은 동안 이동과 공격을 막고, 이동 입력 방향으로 몸과 껌만 늘린다.</summary>
    [RequireComponent(typeof(KTJ.Player))]
    public class GummedFairy : MonoBehaviour
    {
        const float Size = 0.75f;
        const float PeelTime = 0.2f;
        const float PullPeriod = 0.32f;  // 키를 누르고 있을 때 한 번 버둥거리는 시간

        KTJ.Player player;
        KTJ.PlayerInputReader input;
        KTJ.WeaponFeedback feedback;
        SpriteRenderer gum;
        GumSpray spray;
        Vector2 pull, lastDirection;
        float left, pullTime;

        public static void Stick(FairyHitReceiver fairy, Sprite sprite, float seconds)
        {
            if (seconds <= 0f) return;
            if (!fairy.TryGetComponent(out GummedFairy gummed)) gummed = fairy.gameObject.AddComponent<GummedFairy>();
            gummed.Begin(sprite, seconds);
        }

        void Begin(Sprite sprite, float seconds)
        {
            if (!player)
            {
                player = GetComponent<KTJ.Player>();
                input = GetComponent<KTJ.PlayerInputReader>();
                feedback = GetComponent<KTJ.PlayerWeaponController>().Feedback;
            }
            if (player.State == KTJ.PlayerState.Dead) return;
            if (!gum)
            {
                gum = new GameObject("GumOnFairy").AddComponent<SpriteRenderer>();
                gum.transform.SetParent(transform, false);
                gum.sortingOrder = 29;
            }
            gum.sprite = sprite;
            gum.enabled = true;
            left = seconds;
            pull = lastDirection = Vector2.zero;
            pullTime = 0f;
            player.SetMovementEnabled(false);
            player.SetAttackEnabled(false);
            ShowPull();
        }

        void Update()
        {
            spray?.Tick();
            if (left <= 0f) return;
            left -= Time.deltaTime;
            if (left <= 0f || player.State == KTJ.PlayerState.Dead)
            {
                Peel();
                return;
            }

            // 처음 누르거나 방향을 바꿀 때, 그리고 다시 힘을 줄 때마다 껌이 튄다.
            Vector2 move = input.Move;
            Vector2 direction = move.normalized;
            if (direction == Vector2.zero)
            {
                lastDirection = Vector2.zero;
                pullTime = 0f;
            }
            else if (Time.deltaTime > 0f)
            {
                pullTime += Time.deltaTime;
                bool turned = Vector2.Dot(direction, lastDirection) < 0.85f;
                if (turned || pullTime >= PullPeriod)
                {
                    pullTime = turned ? 0f : pullTime % PullPeriod;
                    lastDirection = direction;
                    spray ??= new GumSpray(GetComponent<KTJ.PlayerVisual>().Body);
                    spray.Burst(transform.position, direction);
                }
            }
            float effort = 0.65f + 0.35f * Mathf.Cos(pullTime * (2f * Mathf.PI / PullPeriod));
            pull = Vector2.MoveTowards(pull, move * effort, 16f * Time.deltaTime);
            ShowPull();
        }

        void ShowPull()
        {
            float peel = Mathf.Clamp01(left / PeelTime);
            Vector2 strain = pull * peel;
            float x = Mathf.Abs(strain.x), y = Mathf.Abs(strain.y);
            // 입력 축은 늘리고 반대 축은 눌러 준다. 그림만 기울여 좌우와 상하를 구분한다.
            var scale = new Vector3(1f + 0.26f * x - 0.12f * y, 1f + 0.26f * y - 0.12f * x, 1f);
            feedback.SetBodyPose(strain * 0.15f, scale);

            float wobble = Mathf.Sin(left * 18f) * 0.1f * (1f - strain.magnitude);
            gum.transform.localPosition = strain * 0.08f;
            gum.transform.localScale = new Vector3(scale.x + wobble, scale.y - wobble, 1f) * (Size * peel);
        }

        void Peel()
        {
            left = 0f;
            if (gum) gum.enabled = false;
            if (feedback) feedback.SetBodyPose(Vector2.zero, Vector3.one);
            if (!player) return;
            player.SetMovementEnabled(true);
            player.SetAttackEnabled(true);
        }

        void OnDisable()
        {
            if (left > 0f) Peel();
            spray?.Clear();
        }

        void OnDestroy() => spray?.Dispose();
    }
}
