using UnityEngine;
using UnityEngine.UI;

namespace KTJ
{
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(RawImage))]
    public sealed class TitleIconControls : MonoBehaviour, IMaterialModifier
    {
        [Tooltip("0이면 정지, 1이면 기본 속도, 음수이면 반대 방향")]
        [SerializeField, Range(-5f, 5f)] float speedMultiplier = 1f;
        [SerializeField, Range(8f, 96f)] float iconSize = 32f;

        Material instance;

        public Material GetModifiedMaterial(Material baseMaterial)
        {
            if (!isActiveAndEnabled || !baseMaterial || !baseMaterial.HasProperty("_Speed"))
                return baseMaterial;

            if (!instance)
                instance = new Material(baseMaterial) { hideFlags = HideFlags.HideAndDontSave };
            else
                instance.CopyPropertiesFromMaterial(baseMaterial);

            instance.SetVector("_Speed", baseMaterial.GetVector("_Speed") * speedMultiplier);
            instance.SetFloat("_Size", iconSize);
            return instance;
        }

        void OnEnable() => GetComponent<RawImage>().SetMaterialDirty();

        void OnValidate()
        {
            if (TryGetComponent(out RawImage image))
                image.SetMaterialDirty();
        }

        void OnDisable()
        {
            if (TryGetComponent(out RawImage image))
                image.SetMaterialDirty();
            if (Application.isPlaying)
                Destroy(instance);
            else
                DestroyImmediate(instance);
            instance = null;
        }
    }
}
