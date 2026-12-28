using UnityEngine;

namespace Chamshipjo.Boss
{
    /// <summary>
    /// 맞았을 때 스프라이트를 잠깐 번쩍이게 한다. SpriteFlash 셰이더를 쓰는 머티리얼이 필요하다.
    /// 아무 오브젝트에나 붙이고 target 과 material 만 넣은 뒤 Flash() 를 부르면 된다.
    /// </summary>
    public class SpriteFlash : MonoBehaviour
    {
        static readonly int Amount = Shader.PropertyToID("_FlashAmount");
        static readonly int ColorId = Shader.PropertyToID("_FlashColor");

        [SerializeField] SpriteRenderer target;
        [SerializeField] Material material;
        [SerializeField, Tooltip("흰 시험지 위라서 흰색은 잘 안 보인다")] Color color = new(1f, 0.25f, 0.2f);
        [SerializeField, Min(0.01f)] float duration = 0.15f;

        MaterialPropertyBlock block;
        float remaining;

        void Awake()
        {
            block = new MaterialPropertyBlock();
            if (target && material) target.sharedMaterial = material;
        }

        public void Flash()
        {
            remaining = duration;
            Apply(1f);
        }

        void Update()
        {
            if (remaining <= 0f) return;
            remaining -= Time.deltaTime;
            Apply(Mathf.Clamp01(remaining / duration));
        }

        void OnDisable()
        {
            remaining = 0f;
            if (block != null) Apply(0f);
        }

        // 머티리얼을 복제하지 않고 이 렌더러에만 값을 준다.
        void Apply(float amount)
        {
            if (!target) return;
            target.GetPropertyBlock(block);
            block.SetColor(ColorId, color);
            block.SetFloat(Amount, amount);
            target.SetPropertyBlock(block);
        }
    }
}
