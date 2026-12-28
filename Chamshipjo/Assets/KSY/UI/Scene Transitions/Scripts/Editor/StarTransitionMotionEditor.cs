using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

/// <summary>Play를 누르지 않고도 전환 전체를 재생해 보는 버튼을 인스펙터에 더한다.</summary>
[CustomEditor(typeof(StarTransitionMotion))]
public class StarTransitionMotionEditor : Editor
{
    const float HoldTime = 0.5f;

    StarTransitionMotion transition;
    bool previewing;
    double previewStart;
    float progressBeforePreview;

    void OnEnable()
    {
        transition = (StarTransitionMotion)target;
    }

    void OnDisable()
    {
        StopPreview();
    }

    public override void OnInspectorGUI()
    {
        bool canPreview = !Application.isPlaying && !EditorUtility.IsPersistent(target);
        using (new EditorGUI.DisabledScope(!canPreview))
        {
            if (GUILayout.Button(previewing ? "■ 미리보기 멈추기" : "▶ 미리보기", GUILayout.Height(30f)))
            {
                if (previewing) StopPreview();
                else StartPreview();
            }
        }

        if (!canPreview && !Application.isPlaying)
            EditorGUILayout.HelpBox("씬에 놓거나 프리팹을 열면 미리보기를 쓸 수 있습니다.", MessageType.Info);

        EditorGUILayout.Space();
        DrawDefaultInspector();
    }

    void StartPreview()
    {
        previewing = true;
        progressBeforePreview = transition.Progress;
        previewStart = EditorApplication.timeSinceStartup;
        EditorApplication.update += UpdatePreview;
    }

    void StopPreview()
    {
        if (!previewing) return;
        previewing = false;
        EditorApplication.update -= UpdatePreview;
        if (transition != null) Show(progressBeforePreview);
    }

    void UpdatePreview()
    {
        if (transition == null || Application.isPlaying)
        {
            StopPreview();
            return;
        }

        float time = (float)(EditorApplication.timeSinceStartup - previewStart);
        if (time > transition.Duration + HoldTime) StopPreview();
        else Show(time / transition.Duration);
    }

    void Show(float progress)
    {
        transition.SetProgress(progress);
        EditorApplication.QueuePlayerLoopUpdate();
        InternalEditorUtility.RepaintAllViews();
    }
}
