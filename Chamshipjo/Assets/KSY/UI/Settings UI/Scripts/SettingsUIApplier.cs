using UnityEngine;

/// <summary>설정 값을 게임에 적용한다. 소리와 밝기는 바꾸는 즉시, 화면과 프레임은 저장할 때 적용한다.</summary>
public static class SettingsUIApplier
{
    // 켜고 끄는 항목에서 '켜기'의 순서
    const int On = 0;

    // 아래 값의 순서는 설정 화면에서 고르는 순서와 같아야 한다.
    static readonly FullScreenMode[] ScreenModes =
    {
        FullScreenMode.ExclusiveFullScreen, FullScreenMode.Windowed, FullScreenMode.FullScreenWindow
    };
    static readonly Vector2Int[] Resolutions =
    {
        new Vector2Int(1280, 720), new Vector2Int(1600, 900), new Vector2Int(1920, 1080), new Vector2Int(2560, 1440)
    };
    static readonly int[] FrameLimits = { 60, 120, 144, -1 };

    // 어느 씬에서 시작하든 게임이 켜질 때 한 번 저장해 둔 설정을 적용한다. 저장한 적이 없으면 화면 설정은 건드리지 않는다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Begin()
    {
        // 에디터 설정에 따라 이전 재생에서 연결한 것이 남아 있을 수 있어 먼저 끊는다.
        SettingsUIData.Changed -= ApplyNow;
        SettingsUIData.Saved -= ApplyScreen;
        SettingsUIData.Changed += ApplyNow;
        SettingsUIData.Saved += ApplyScreen;
        if (SettingsUIData.Load()) ApplyScreen();
    }

    static void ApplyNow()
    {
        bool muted = SettingsUIData.Get(SettingsUIKey.Mute) == On;
        AudioListener.volume = muted ? 0f : SettingsUIData.GetLevel(SettingsUIKey.MasterVolume);
        SettingsUIBrightness.Apply(SettingsUIData.Get(SettingsUIKey.Brightness));
    }

    static void ApplyScreen()
    {
        Vector2Int size = Resolutions[SettingsUIData.Get(SettingsUIKey.Resolution)];
        Screen.SetResolution(size.x, size.y, ScreenModes[SettingsUIData.Get(SettingsUIKey.ScreenMode)]);
        // 수직 동기화가 켜져 있으면 Unity가 프레임 제한을 무시한다.
        QualitySettings.vSyncCount = SettingsUIData.Get(SettingsUIKey.VSync) == On ? 1 : 0;
        Application.targetFrameRate = FrameLimits[SettingsUIData.Get(SettingsUIKey.FrameLimit)];
    }
}
