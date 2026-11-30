using UnityEngine;

// Player settings, saved on the device (PlayerPrefs).
public static class Settings
{
    public static readonly float[] Volumes = { 0f, 0.25f, 0.5f, 0.75f, 1f };
    public static readonly int[] PointOptions = { 3, 5, 7, 11 };
    public static readonly string[] DifficultyNames = { "EASY", "NORMAL", "HARD" };

    public static int VolumeIndex
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt("volume", Volumes.Length - 1), 0, Volumes.Length - 1);
        set { PlayerPrefs.SetInt("volume", value); ApplyVolume(); }
    }

    public static int Difficulty
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt("difficulty", 1), 0, DifficultyNames.Length - 1);
        set => PlayerPrefs.SetInt("difficulty", value);
    }

    public static int PointsIndex
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt("points", 1), 0, PointOptions.Length - 1);
        set => PlayerPrefs.SetInt("points", value);
    }

    public static bool Vibration
    {
        get => PlayerPrefs.GetInt("vibration", 1) == 1;
        set => PlayerPrefs.SetInt("vibration", value ? 1 : 0);
    }

    public static int PointsToWin => PointOptions[PointsIndex];

    [RuntimeInitializeOnLoadMethod]
    static void ApplyVolume() => AudioListener.volume = Volumes[VolumeIndex];

    public static void Vibrate()
    {
#if UNITY_ANDROID || UNITY_IOS
        if (Vibration) Handheld.Vibrate();
#endif
    }
}
