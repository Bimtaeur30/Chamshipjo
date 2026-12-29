using UnityEngine;

namespace Chamshipjo.Game
{
    /// <summary>
    /// 요정이 손에 눌려 꼼짝 못 하는 상태. 공격 버튼을 연타하면 게이지가 찬다.
    /// 이 오브젝트가 지워지면(패턴이 끊겨도) 요정은 다시 움직일 수 있다.
    /// </summary>
    public class PinHold : MonoBehaviour
    {
        KTJ.Player player;
        KTJ.PlayerInputReader input;
        Transform fill;
        float perPress, decay, amount;

        /// <summary>0~1. 다 차면 빠져나온다.</summary>
        public float Amount => amount;
        /// <summary>이번 프레임에 버튼을 눌렀는지.</summary>
        public bool Pressed { get; private set; }

        public static PinHold Create(Transform fairy, int pressesNeeded, float decayPerSecond)
        {
            var hold = new GameObject("PinHold").AddComponent<PinHold>();
            hold.player = fairy.GetComponentInParent<KTJ.Player>();
            hold.input = fairy.GetComponentInParent<KTJ.PlayerInputReader>();
            hold.perPress = 1f / Mathf.Max(1, pressesNeeded);
            hold.decay = decayPerSecond;
            if (hold.player)
            {
                hold.player.SetMovementEnabled(false);
                hold.player.SetAttackEnabled(false);
            }

            hold.transform.position = (Vector2)fairy.position + Vector2.down * 1.4f;
            hold.Bar("Back", new Color32(25, 20, 22, 255), new Vector2(3f, 0.34f), 41);
            hold.fill = hold.Bar("Fill", new Color32(255, 224, 110, 255), new Vector2(0f, 0.22f), 42);
            return hold;
        }

        Transform Bar(string name, Color color, Vector2 size, int order)
        {
            var view = new GameObject(name).AddComponent<SpriteRenderer>();
            view.transform.SetParent(transform, false);
            var white = Texture2D.whiteTexture;
            view.sprite = Sprite.Create(white, new Rect(0, 0, white.width, white.height), Vector2.one * 0.5f, white.width);
            view.color = color;
            view.sortingOrder = order;
            view.transform.localScale = new Vector3(size.x, size.y, 1f);
            return view.transform;
        }

        void Update()
        {
            // 점프(Space)와 공격 버튼 둘 다 연타로 친다.
            Pressed = input && (input.Attack || input.Grab);
            amount = Mathf.Clamp01(amount + (Pressed ? perPress : -decay * Time.deltaTime));
            const float width = 2.86f;
            fill.localScale = new Vector3(width * amount, 0.22f, 1f);
            fill.localPosition = new Vector3((amount - 1f) * width * 0.5f, 0f, 0f);
        }

        void OnDestroy()
        {
            foreach (var view in GetComponentsInChildren<SpriteRenderer>())
                if (view.sprite) Destroy(view.sprite);
            if (!player) return;
            player.SetMovementEnabled(true);
            player.SetAttackEnabled(true);
        }
    }
}
