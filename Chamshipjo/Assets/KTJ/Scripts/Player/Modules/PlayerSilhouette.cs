using UnityEngine;

namespace KTJ
{
    [DisallowMultipleComponent]
    public sealed class PlayerSilhouette : MonoBehaviour
    {
        [SerializeField] SpriteRenderer[] parts;
        [SerializeField] SpriteRenderer direction;
        public bool enableSilhouette = true;
        [ColorUsage(false)] public Color silhouetteColor = Color.black;
        [Range(0, 1)] public float silhouetteOpacity = .7f;
        [Range(.01f, 1)] public float alphaThreshold = .1f;

        internal static PlayerSilhouette Active { get; private set; }
        static readonly int Role = Shader.PropertyToID("_SilhouetteRole");
        MaterialPropertyBlock properties;

        void OnEnable()
        {
            properties ??= new MaterialPropertyBlock();
            Active = this;
            foreach (var part in parts) Mark(part, 1);
            Ignore(direction);
        }

        void OnDisable()
        {
            if (Active == this) Active = null;
            foreach (var part in parts) Mark(part, 0);
            Mark(direction, 0);
        }

        internal void Ignore(SpriteRenderer sprite) => Mark(sprite, -1);

        void Mark(SpriteRenderer sprite, float role)
        {
            if (!sprite) return;
            sprite.GetPropertyBlock(properties);
            properties.SetFloat(Role, role);
            sprite.SetPropertyBlock(properties);
        }
    }
}
