using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 별 모양 구멍이 탄력 있게 닫히며 화면을 덮는 전환.
/// TransitionsPlus의 Shape 셰이더를 여러 겹 쌓아 그리며, 편집 화면에서도 그대로 보인다.
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
public class StarTransitionMotion : MonoBehaviour
{
    [Serializable]
    class Layer
    {
        public RawImage image;
        public Color color = Color.black;
        [Tooltip("회전할 때 별 끝이 휘는 정도.")]
        public float twist;
        [Tooltip("화면 중심에서 벗어난 거리. 화면 크기에 대한 비율.")]
        public Vector2 center;
        [Tooltip("가로축: 진행도(0~1). 세로축: 별 구멍의 크기. 1이면 화면 높이와 같고, 0이면 완전히 닫힌다.")]
        public AnimationCurve starSize = AnimationCurve.EaseInOut(0f, 5f, 1f, 0f);
        [Tooltip("가로축: 진행도(0~1). 세로축: 회전 각도(도).")]
        public AnimationCurve spin = AnimationCurve.Linear(0f, 0f, 1f, 0f);
        [NonSerialized] public Material material;
    }

    // 이보다 큰 별 구멍은 화면 밖에 있어 보이지 않는다.
    const float MaxStarSize = 8f;
    // 로딩 직후처럼 프레임이 크게 끊겨도 움직임이 통째로 건너뛰지 않게 한다.
    const float MaxFrameTime = 0.05f;
    const float LoopPause = 0.6f;

    static readonly int ProgressId = Shader.PropertyToID("_T");
    static readonly int ColorId = Shader.PropertyToID("_Color");
    static readonly int StarTextureId = Shader.PropertyToID("_MaskTex");
    static readonly int RotationId = Shader.PropertyToID("_Rotation");
    static readonly int TwistId = Shader.PropertyToID("_Distortion");
    static readonly int CenterId = Shader.PropertyToID("_Center");
    static readonly int SplitsId = Shader.PropertyToID("_Splits");

    [Tooltip("움직여 보면 편집 화면에서 바로 확인할 수 있다. 재생하면 0부터 시작한다.")]
    [SerializeField, Range(0f, 1f)] float progress;

    [Header("재생")]
    [SerializeField] bool playOnStart = true;
    [SerializeField, Min(0f)] float startDelay;
    [SerializeField, Min(0.01f)] float duration = 1.3f;
    [SerializeField] bool useUnscaledTime;
    [Tooltip("확인용. 닫힌 뒤 처음부터 계속 반복한다.")]
    [SerializeField] bool loop;

    [Header("화면이 다 덮인 뒤")]
    [Tooltip("비워 두면 씬을 넘기지 않는다.")]
    [SerializeField] string sceneToLoad;
    [SerializeField] UnityEvent onCovered;

    [Header("구성")]
    [SerializeField] Canvas canvas;
    [SerializeField] Shader shapeShader;
    [SerializeField] Texture2D starTexture;
    [Tooltip("아래쪽 겹부터 순서대로.")]
    [SerializeField] Layer[] layers = Array.Empty<Layer>();

    public float Progress => progress;
    public float Duration => duration;

    void OnEnable()
    {
        foreach (Layer layer in layers)
        {
            if (layer.image == null) continue;
            layer.material = new Material(shapeShader) { hideFlags = HideFlags.HideAndDontSave };
            layer.image.material = layer.material;
        }

        if (!Application.isPlaying)
        {
            Apply();
            return;
        }

        SetProgress(0f);
        if (playOnStart) Play();
    }

    void OnDisable()
    {
        foreach (Layer layer in layers)
        {
            if (layer.image != null) layer.image.material = null;
            if (layer.material == null) continue;
            if (Application.isPlaying) Destroy(layer.material);
            else DestroyImmediate(layer.material);
        }
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        // OnValidate 안에서는 Canvas를 켜고 끌 수 없어 다음 틱으로 미룬다.
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this == null || !isActiveAndEnabled) return;
            Apply();
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        };
    }
#endif

    public void Play()
    {
        StopAllCoroutines();
        StartCoroutine(Run());
    }

    public void SetProgress(float value)
    {
        progress = Mathf.Clamp01(value);
        Apply();
    }

    IEnumerator Run()
    {
        do
        {
            SetProgress(0f);
            for (float time = 0f; time < startDelay; time += FrameTime()) yield return null;

            for (float time = 0f; time < duration; time += FrameTime())
            {
                SetProgress(time / duration);
                yield return null;
            }

            SetProgress(1f);
            onCovered.Invoke();
            if (!string.IsNullOrEmpty(sceneToLoad)) SceneManager.LoadScene(sceneToLoad);

            for (float time = 0f; loop && time < LoopPause; time += FrameTime()) yield return null;
        }
        while (loop);
    }

    float FrameTime()
    {
        return Mathf.Min(useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime, MaxFrameTime);
    }

    void Apply()
    {
        if (canvas != null) canvas.enabled = progress > 0f;

        foreach (Layer layer in layers)
        {
            if (layer.material == null) continue;

            float size = progress < 1f ? layer.starSize.Evaluate(progress) : 0f;
            layer.material.SetFloat(ProgressId, SizeToShaderProgress(size, starTexture.width));
            layer.material.SetFloat(RotationId, layer.spin.Evaluate(progress) * Mathf.Deg2Rad);
            layer.material.SetFloat(TwistId, layer.twist);
            layer.material.SetVector(CenterId, layer.center);
            layer.material.SetColor(ColorId, layer.color);
            layer.material.SetTexture(StarTextureId, starTexture);
            layer.material.SetInt(SplitsId, 1);
        }
    }

    // Shape.shader의 크기 계산을 거꾸로 풀어, 원하는 크기가 나오는 진행도를 구한다.
    static float SizeToShaderProgress(float size, int textureWidth)
    {
        if (size <= 0f) return 1f;
        if (size >= 1f) return 0.5f / Mathf.Min(size, MaxStarSize);

        float shrink = 1f - 1f / textureWidth;
        return Mathf.Min(1f, (1f + shrink) / (2f * (size + shrink)));
    }
}
