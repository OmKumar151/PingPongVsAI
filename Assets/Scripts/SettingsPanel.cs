using TMPro;
using UnityEngine;
using UnityEngine.Events;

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

    [Header("Coach guide (opened from a game-over tip)")]
    public RectTransform difficultyRow;
    public RectTransform pointsRow;
    [Tooltip("Pointer that sits beside the row to change: an arrow and a short note")]
    public RectTransform guideCallout;
    public TMP_Text guideText;
    [Tooltip("Runs when the guided player closes Settings (the menu opens the mode select)")]
    public UnityEvent onGuideDone;

    MainMenu.Guide guiding;
    RectTransform guidedRow;
    bool guideChanged;
    float calloutX;

    void OnEnable() => Refresh();

    void OnDisable() => StopGuide();

    // Opens Settings pointing at one row, e.g. the CPU difficulty after a few losses
    public void OpenGuided(MainMenu.Guide guide)
    {
        gameObject.SetActive(true);
        guiding = guide;
        guideChanged = false;
        guidedRow = guide == MainMenu.Guide.Points ? pointsRow : difficultyRow;
        if (guideCallout == null || guidedRow == null) return;
        calloutX = guideCallout.anchoredPosition.x;
        guideCallout.anchoredPosition = new Vector2(calloutX, guidedRow.anchoredPosition.y);
        guideCallout.gameObject.SetActive(true);
        guideText.text = guide == MainMenu.Guide.Points
            ? "TAP HERE to pick fewer points"
            : "TAP HERE to change the CPU difficulty";
    }

    void Update()
    {
        if (guidedRow == null) return;
        // The row breathes and the pointer nudges toward it
        float t = Time.unscaledTime;
        guidedRow.localScale = Vector3.one * (guideChanged ? 1f : 1f + 0.035f * Mathf.Sin(t * 6f));
        if (guideCallout != null)
            guideCallout.anchoredPosition = new Vector2(calloutX + 10f * Mathf.Sin(t * 8f), guideCallout.anchoredPosition.y);
    }

    void GuideStep(MainMenu.Guide row)
    {
        if (guiding != row || guideText == null) return;
        guideChanged = true;
        guideText.text = row == MainMenu.Guide.Points
            ? "Now first to " + Settings.PointsToWin + ". Tap BACK to play!"
            : "CPU is now " + Settings.DifficultyNames[Settings.Difficulty] + ". Tap BACK to play!";
    }

    void StopGuide()
    {
        guiding = MainMenu.Guide.None;
        if (guidedRow == null) return;
        guidedRow.localScale = Vector3.one;
        if (guideCallout != null)
        {
            guideCallout.anchoredPosition = new Vector2(calloutX, guideCallout.anchoredPosition.y);
            guideCallout.gameObject.SetActive(false);
        }
        guidedRow = null;
        guiding = MainMenu.Guide.None;
    }

    public void Open()
    {
        gameObject.SetActive(true);
        Click();
    }

    public void Close()
    {
        Click();
        bool guided = guiding != MainMenu.Guide.None;
        gameObject.SetActive(false); // also ends the guide
        if (guided) onGuideDone?.Invoke();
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
        GuideStep(MainMenu.Guide.Difficulty);
    }

    public void CyclePoints()
    {
        Settings.PointsIndex = (Settings.PointsIndex + 1) % Settings.PointOptions.Length;
        Changed();
        GuideStep(MainMenu.Guide.Points);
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
