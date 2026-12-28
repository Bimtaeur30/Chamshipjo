using System;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public enum SettingsUIKey
{
    ScreenMode, Resolution, FrameLimit, VSync, Brightness,
    MasterVolume, MusicVolume, EffectsVolume, Mute
}

/// <summary>
/// 설정 값을 저장하고 불러와 게임에 적용한다. 고르는 항목은 몇 번째인지, 조절하는 항목은 0~10으로 담는다.
/// 소리와 밝기는 바꾸는 즉시, 화면과 프레임은 저장할 때 적용된다.
/// </summary>
public static class SettingsUIData
{
    public const int Levels = 10;

    const string PrefsPrefix = "Settings.";
    const int On = 0;

    // 전체 화면, 1920x1080, 120, 수직 동기화 켜기, 밝기 70%, 전체 80%, 배경음 60%, 효과음 90%, 음소거 끄기
    static readonly int[] Defaults = { 0, 2, 1, 0, 7, 8, 6, 9, 1 };

    static readonly FullScreenMode[] ScreenModes =
    {
        FullScreenMode.ExclusiveFullScreen, FullScreenMode.Windowed, FullScreenMode.FullScreenWindow
    };
    static readonly Vector2Int[] Resolutions =
    {
        new Vector2Int(1280, 720), new Vector2Int(1600, 900), new Vector2Int(1920, 1080), new Vector2Int(2560, 1440)
    };
    static readonly int[] FrameLimits = { 60, 120, 144, -1 };

    // 이 밝기에서는 화면에 아무것도 덮지 않는다. 낮추면 검은색, 높이면 옅은 흰색을 덮는다.
    const int NeutralBrightness = 7;
    const float DarkenStep = 0.09f;
    const float BrightenStep = 0.04f;
    const int TopSortingOrder = 32767;

    static readonly int[] values = (int[])Defaults.Clone();
    static readonly int[] saved = (int[])Defaults.Clone();
    static Image brightnessCover;

    /// <summary>배경음의 크기 (0~1). 전체 음량과 음소거는 AudioListener에 따로 걸려 있다.</summary>
    public static float MusicVolume => (float)Get(SettingsUIKey.MusicVolume) / Levels;

    /// <summary>효과음의 크기 (0~1).</summary>
    public static float EffectsVolume => (float)Get(SettingsUIKey.EffectsVolume) / Levels;

    /// <summary>소리나 밝기가 바뀔 때마다 불린다.</summary>
    public static event Action Changed;

    public static int Get(SettingsUIKey key) => values[(int)key];

    public static int GetDefault(SettingsUIKey key) => Defaults[(int)key];

    public static void Set(SettingsUIKey key, int value)
    {
        values[(int)key] = value;
        ApplyNow();
    }

    // 어느 씬에서 시작하든 게임이 켜질 때 한 번 저장해 둔 설정을 불러온다. 저장한 적이 없으면 화면 설정은 건드리지 않는다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Load()
    {
        bool everSaved = false;
        for (int i = 0; i < values.Length; i++)
        {
            string name = PrefsPrefix + (SettingsUIKey)i;
            everSaved |= PlayerPrefs.HasKey(name);
            values[i] = saved[i] = PlayerPrefs.GetInt(name, Defaults[i]);
        }
        ApplyNow();
        if (everSaved) ApplyScreen();
    }

    public static void Save()
    {
        for (int i = 0; i < values.Length; i++)
        {
            saved[i] = values[i];
            PlayerPrefs.SetInt(PrefsPrefix + (SettingsUIKey)i, values[i]);
        }
        PlayerPrefs.Save();
        ApplyScreen();
    }

    /// <summary>저장하지 않은 변경을 버린다.</summary>
    public static void Revert()
    {
        saved.CopyTo(values, 0);
        ApplyNow();
    }

    static void ApplyNow()
    {
        bool muted = Get(SettingsUIKey.Mute) == On;
        AudioListener.volume = muted ? 0f : (float)Get(SettingsUIKey.MasterVolume) / Levels;
        ApplyBrightness();
        Changed?.Invoke();
    }

    static void ApplyScreen()
    {
        Vector2Int size = Resolutions[Get(SettingsUIKey.Resolution)];
        Screen.SetResolution(size.x, size.y, ScreenModes[Get(SettingsUIKey.ScreenMode)]);
        // 수직 동기화가 켜져 있으면 Unity가 프레임 제한을 무시한다.
        QualitySettings.vSyncCount = Get(SettingsUIKey.VSync) == On ? 1 : 0;
        Application.targetFrameRate = FrameLimits[Get(SettingsUIKey.FrameLimit)];
    }

    static void ApplyBrightness()
    {
        int difference = Get(SettingsUIKey.Brightness) - NeutralBrightness;
        if (brightnessCover == null)
        {
            if (difference == 0) return;
            brightnessCover = CreateBrightnessCover();
        }
        brightnessCover.color = difference < 0
            ? new Color(0f, 0f, 0f, -difference * DarkenStep)
            : new Color(1f, 1f, 1f, difference * BrightenStep);
    }

    // 씬이 바뀌어도 남아서 모든 화면 위에 덮인다. 클릭은 막지 않는다.
    static Image CreateBrightnessCover()
    {
        GameObject cover = new GameObject("Brightness Cover", typeof(Canvas), typeof(Image));
        Object.DontDestroyOnLoad(cover);
        Canvas canvas = cover.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = TopSortingOrder;
        Image image = cover.GetComponent<Image>();
        image.raycastTarget = false;
        return image;
    }
}
