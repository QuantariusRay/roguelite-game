using UnityEngine;

public static class GameSettings
{
    const string VolumeKey = "undead.volume";
    const string SensitivityKey = "undead.sensitivity";
    const string InvertYKey = "undead.invertY";

    public static float MasterVolume { get; private set; } = 0.8f;
    public static float MouseSensitivity { get; private set; } = 0.12f;
    public static bool InvertY { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void LoadOnBoot()
    {
        Load();
        Apply();
    }

    public static void Load()
    {
        MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 0.8f));
        MouseSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey, 0.12f), 0.04f, 0.3f);
        InvertY = PlayerPrefs.GetInt(InvertYKey, 0) == 1;
    }

    public static void SetMasterVolume(float value)
    {
        MasterVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(VolumeKey, MasterVolume);
        PlayerPrefs.Save();
        Apply();
    }

    public static void SetMouseSensitivity(float value)
    {
        MouseSensitivity = Mathf.Clamp(value, 0.04f, 0.3f);
        PlayerPrefs.SetFloat(SensitivityKey, MouseSensitivity);
        PlayerPrefs.Save();
    }

    public static void SetInvertY(bool value)
    {
        InvertY = value;
        PlayerPrefs.SetInt(InvertYKey, value ? 1 : 0);
        PlayerPrefs.Save();
    }

    public static void Apply()
    {
        AudioListener.volume = MasterVolume;
    }
}
