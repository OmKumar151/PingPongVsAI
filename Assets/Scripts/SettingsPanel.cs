using TMPro;
using UnityEngine;

// The settings window. Each row is one button: tap it to change the value.
public class SettingsPanel : MonoBehaviour
{
    public TMP_Text soundLabel;
    public TMP_Text musicLabel;
    public TMP_Text difficultyLabel;
    public TMP_Text pointsLabel;
    public TMP_Text vibrationLabel;

    [Tooltip("The menu's music player: its volume follows the MUSIC setting")]
    public AudioSource music;
    public AudioSource sfx;
    public AudioClip clickSound;

    void OnEnable() => Refresh();

    public void Open()
    {
        gameObject.SetActive(true);
        Click();
    }

    public void Close()
    {
        Click();
        gameObject.SetActive(false);
    }

    public void CycleSound()
    {
        Settings.VolumeIndex = (Settings.VolumeIndex + 1) % Settings.Volumes.Length;
        Changed();
    }

    public void CycleMusic()
    {
        Settings.MusicIndex = (Settings.MusicIndex + 1) % Settings.Volumes.Length;
        if (music != null) music.volume = Settings.MusicVolume;
        Changed();
    }

    public void CycleDifficulty()
    {
        Settings.Difficulty = (Settings.Difficulty + 1) % Settings.DifficultyNames.Length;
        Changed();
    }

    public void CyclePoints()
    {
        Settings.PointsIndex = (Settings.PointsIndex + 1) % Settings.PointOptions.Length;
        Changed();
    }

    public void ToggleVibration()
    {
        Settings.Vibration = !Settings.Vibration;
        Changed();
        Settings.Vibrate();
    }

    void Changed()
    {
        Click();
        Refresh();
    }

    void Refresh()
    {
        float volume = Settings.Volumes[Settings.VolumeIndex];
        soundLabel.text = "SOUND:  " + (volume == 0f ? "OFF" : Mathf.RoundToInt(volume * 100f) + "%");
        if (musicLabel != null)
            musicLabel.text = "MUSIC:  " + (Settings.MusicVolume == 0f ? "OFF" : Mathf.RoundToInt(Settings.MusicVolume * 100f) + "%");
        difficultyLabel.text = "CPU:  " + Settings.DifficultyNames[Settings.Difficulty];
        pointsLabel.text = "POINTS TO WIN:  " + Settings.PointsToWin;
        vibrationLabel.text = "VIBRATION:  " + (Settings.Vibration ? "ON" : "OFF");
    }

    void Click()
    {
        if (sfx != null && clickSound != null) sfx.PlayOneShot(clickSound);
    }
}
