using System;
using UnityEngine;

/// <summary>
/// 설정 값을 담아 두고 저장하고 불러온다. 고르는 항목은 몇 번째인지, 조절하는 항목은 0~10으로 담는다.
/// 게임에 적용하는 일은 SettingsUIApplier가 한다.
/// </summary>
public static class SettingsUIData
{
    public const int Levels = 10;

    const string PrefsPrefix = "Settings.";

    // 전체 화면, 1920x1080, 120, 수직 동기화 켜기, 밝기 70%, 전체 80%, 배경음 60%, 효과음 90%, 음소거 끄기
    static readonly int[] Defaults = { 0, 2, 1, 0, 7, 8, 6, 9, 1 };

    static readonly int[] values = (int[])Defaults.Clone();
    static readonly int[] saved = (int[])Defaults.Clone();

    /// <summary>배경음의 크기 (0~1). 전체 음량과 음소거는 AudioListener에 따로 걸려 있다.</summary>
    public static float MusicVolume => GetLevel(SettingsUIKey.MusicVolume);

    /// <summary>효과음의 크기 (0~1).</summary>
    public static float EffectsVolume => GetLevel(SettingsUIKey.EffectsVolume);

    /// <summary>값이 바뀔 때마다 불린다.</summary>
    public static event Action Changed;

    /// <summary>값을 저장했을 때 불린다.</summary>
    public static event Action Saved;

    public static int Get(SettingsUIKey key) => values[(int)key];

    /// <summary>조절하는 항목의 값을 0~1로 돌려준다.</summary>
    public static float GetLevel(SettingsUIKey key) => (float)Get(key) / Levels;

    public static int GetDefault(SettingsUIKey key) => Defaults[(int)key];

    public static void Set(SettingsUIKey key, int value)
    {
        values[(int)key] = value;
        Changed?.Invoke();
    }

    /// <summary>저장해 둔 값을 불러온다. 저장한 적이 있으면 참을 돌려준다.</summary>
    public static bool Load()
    {
        bool everSaved = false;
        for (int i = 0; i < values.Length; i++)
        {
            string name = PrefsPrefix + (SettingsUIKey)i;
            everSaved |= PlayerPrefs.HasKey(name);
            values[i] = saved[i] = PlayerPrefs.GetInt(name, Defaults[i]);
        }
        Changed?.Invoke();
        return everSaved;
    }

    public static void Save()
    {
        for (int i = 0; i < values.Length; i++)
        {
            saved[i] = values[i];
            PlayerPrefs.SetInt(PrefsPrefix + (SettingsUIKey)i, values[i]);
        }
        PlayerPrefs.Save();
        Saved?.Invoke();
    }

    /// <summary>저장하지 않은 변경을 버린다.</summary>
    public static void Revert()
    {
        saved.CopyTo(values, 0);
        Changed?.Invoke();
    }
}
