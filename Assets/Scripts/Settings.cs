using UnityEngine;

// Player settings, saved on the device (PlayerPrefs).
public static class Settings
{
    public static readonly float[] Volumes = { 0f, 0.25f, 0.5f, 0.75f, 1f };
    public static readonly int[] PointOptions = { 3, 5, 7, 11 };
    public static readonly string[] DifficultyNames = { "EASY", "NORMAL", "HARD" };

    // Overall sound (effects and music)
    public static int VolumeIndex
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt("volume", Volumes.Length - 1), 0, Volumes.Length - 1);
        set { PlayerPrefs.SetInt("volume", value); ApplyVolume(); }
    }

    // Music on its own, on top of the overall sound
    public static int MusicIndex
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt("music", 2), 0, Volumes.Length - 1);
        set => PlayerPrefs.SetInt("music", value);
    }

    public static float MusicVolume => Volumes[MusicIndex];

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

    // Abilities mode: power-ups appear on the table
    public static bool Abilities
    {
        get => PlayerPrefs.GetInt("abilities", 0) == 1;
        set => PlayerPrefs.SetInt("abilities", value ? 1 : 0);
    }

    public static int PointsToWin => PointOptions[PointsIndex];

    [RuntimeInitializeOnLoadMethod]
    static void ApplyVolume() => AudioListener.volume = Volumes[VolumeIndex];

    // Phones: run at 60 fps (Android defaults to 30) and keep the screen on while playing
    [RuntimeInitializeOnLoadMethod]
    static void SetupDevice()
    {
        Application.targetFrameRate = 60;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
    }

    // ---------------------------------------------------------------- vibration

    // Light = a short tap (paddle hits). Strong = a firm buzz (goals).
    public enum Haptic { Light, Strong }

    public static void Vibrate(Haptic kind = Haptic.Strong)
    {
        if (!Vibration) return;
#if UNITY_ANDROID && !UNITY_EDITOR
        if (kind == Haptic.Light ? AndroidVibrate(12, 80) : AndroidVibrate(45, 255)) return;
#endif
#if UNITY_ANDROID || UNITY_IOS
        // Fallback: the phone's default buzz, only for strong ones (too long for every hit)
        if (kind == Haptic.Strong) Handheld.Vibrate();
#endif
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    static AndroidJavaObject vibrator;
    static int androidSdk;

    // Short, adjustable vibration (amplitude 1-255) using Android's Vibrator service
    static bool AndroidVibrate(long milliseconds, int amplitude)
    {
        try
        {
            if (vibrator == null)
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                    vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                    androidSdk = version.GetStatic<int>("SDK_INT");
            }
            if (vibrator == null) return false;

            if (androidSdk >= 26)
            {
                using (var effect = new AndroidJavaClass("android.os.VibrationEffect"))
                using (var oneShot = effect.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, amplitude))
                    vibrator.Call("vibrate", oneShot);
            }
            else vibrator.Call("vibrate", milliseconds);
            return true;
        }
        catch (System.Exception)
        {
            return false;
        }
    }
#endif
}
