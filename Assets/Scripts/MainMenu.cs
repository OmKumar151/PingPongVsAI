using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Main menu scene: the home screen (Play, Best Scores, Skins & Themes, Settings, Quit)
// and the mode select screen (with the Abilities on/off switch). Mode buttons call PlayMode with
// 0 = 1 Player, 1 = 2 Players, 2 = 2 vs 2, 3 = 4 Players.
public class MainMenu : MonoBehaviour
{
    // Read by GameManager when the Game scene starts
    public static GameManager.Mode SelectedMode = GameManager.Mode.OnePlayer;

    public string gameScene = "Game";
    public GameObject homePanel;
    public GameObject modesPanel;
    public TMP_Text abilitiesLabel;

    [Tooltip("Pop-ups closed by the Android Back button")]
    public ShopPanel shop;
    public SettingsPanel settings;

    [Header("Best scores")]
    public GameObject bestPanel;
    [Tooltip("Shows the difficulty and points to win of the board on screen")]
    public TMP_Text bestHeader;
    [Tooltip("EASY, NORMAL, HARD tab buttons")]
    public Image[] bestTabs;
    public ScrollRect bestScroll;
    [Tooltip("One object per place on the board. Each has Rank, Name, Score and Time texts, in that order")]
    public GameObject[] bestRows;
    [Tooltip("Shown when a board has no scores yet")]
    public TMP_Text bestEmpty;

    [Header("Daily reward")]
    [Tooltip("Pops up when the menu opens, once a day")]
    public GameObject dailyPanel;
    public TMP_Text dailyInfo;
    [Tooltip("Day 1 to Day 7 tiles. Each has an Image and two texts: DAY n, then the coins")]
    public Image[] dailyDays;
    public TMP_Text dailyButtonLabel;
    public AudioClip coinSound;

    [Header("Stats")]
    public GameObject statsPanel;
    [Tooltip("One value text per row, in the order of Progress.StatNames")]
    public TMP_Text[] statValues;
    public ScrollRect statsScroll;

    [Header("Audio")]
    public AudioSource music;
    public AudioSource sfx;
    public AudioClip clickSound;

    static readonly Color[] MedalColors =
    {
        new Color(0.98f, 0.76f, 0.2f),   // 1st: gold
        new Color(0.82f, 0.85f, 0.9f),   // 2nd: silver
        new Color(0.85f, 0.55f, 0.3f),   // 3rd: bronze
    };

    void Start()
    {
        homePanel.SetActive(true);
        modesPanel.SetActive(false);
        RefreshAbilities();
        if (music != null)
        {
            music.volume = Settings.MusicVolume;
            if (!music.isPlaying) music.Play();
        }
        if (dailyPanel != null && Progress.DailyAvailable) ShowDaily();
    }

    // Android Back button (Escape on a keyboard): close the top screen, or quit from home
    void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
        if (dailyPanel != null && dailyPanel.activeSelf) ClaimDaily();
        else if (statsPanel != null && statsPanel.activeSelf) CloseStats();
        else if (bestPanel != null && bestPanel.activeSelf) CloseBestTimes();
        else if (shop != null && shop.gameObject.activeSelf) shop.Close();
        else if (settings != null && settings.gameObject.activeSelf) settings.Close();
        else if (modesPanel.activeSelf) ShowHome();
        else Quit();
    }

    public void ShowModes()
    {
        Click();
        homePanel.SetActive(false);
        modesPanel.SetActive(true);
    }

    public void ShowHome()
    {
        Click();
        modesPanel.SetActive(false);
        homePanel.SetActive(true);
    }

    public void PlayMode(int mode)
    {
        Click();
        SelectedMode = (GameManager.Mode)mode;
        if (SelectedMode == GameManager.Mode.Tournament) GameManager.TournamentRound = 0; // a fresh run
        SceneManager.LoadScene(gameScene);
    }

    // ---------------------------------------------------------------- daily reward

    bool dailyClaimed;

    void ShowDaily()
    {
        dailyClaimed = false;
        int today = Progress.DailyDay; // 1-7
        Color gold = new Color(0.98f, 0.76f, 0.2f);
        for (int i = 0; i < dailyDays.Length; i++)
        {
            int day = i + 1;
            TMP_Text[] texts = dailyDays[i].GetComponentsInChildren<TMP_Text>(true);
            texts[0].text = "DAY " + day;
            texts[1].text = Progress.DailyRewards[i].ToString();

            // Earlier days in the streak: done. Today: gold. Later: waiting.
            if (day < today) dailyDays[i].color = new Color(0.18f, 0.42f, 0.27f);
            else if (day == today) dailyDays[i].color = gold;
            else dailyDays[i].color = new Color(0.2f, 0.24f, 0.31f);
            Color text = day == today ? new Color(0.1f, 0.12f, 0.17f) : Color.white;
            texts[0].color = texts[1].color = text;
        }
        dailyInfo.text = "DAY " + today + " OF 7: COME BACK EVERY DAY FOR BIGGER REWARDS";
        dailyButtonLabel.text = "CLAIM " + Progress.DailyRewards[today - 1] + " COINS";
        dailyPanel.SetActive(true);
    }

    // CLAIM button: gives today's coins, then the same button closes the window
    public void ClaimDaily()
    {
        if (dailyClaimed)
        {
            Click();
            dailyPanel.SetActive(false);
            return;
        }

        int coins = Progress.ClaimDaily();
        dailyClaimed = true;
        if (sfx != null && coinSound != null) sfx.PlayOneShot(coinSound);

        string info = "+" + coins + " COINS!   STREAK: " + Progress.DailyStreak + (Progress.DailyStreak == 1 ? " DAY" : " DAYS");
        if (Progress.DailyStreak >= 7 && Progress.UnlockAchievement("streak_7"))
            info += "\n<color=#F9C233>NEW ACHIEVEMENT: DEDICATED</color>";
        dailyInfo.text = info;
        dailyButtonLabel.text = "CLOSE";
    }

    // ---------------------------------------------------------------- stats

    public void OpenStats()
    {
        Click();
        for (int i = 0; i < statValues.Length; i++) statValues[i].text = Progress.StatValue(i);
        statsPanel.SetActive(true);
        if (statsScroll != null) statsScroll.verticalNormalizedPosition = 1f;
    }

    public void CloseStats()
    {
        Click();
        statsPanel.SetActive(false);
    }

    // ---------------------------------------------------------------- best scores

    Color[] bestTabColors; // each tab's own colour, read once

    // BEST SCORES button: opens on the difficulty currently set in Settings
    public void ShowBestTimes()
    {
        Click();
        bestPanel.SetActive(true);
        ShowBestBoard(Settings.Difficulty);
    }

    // Tab buttons: 0 = Easy, 1 = Normal, 2 = Hard
    public void BestTimesTab(int difficulty)
    {
        Click();
        ShowBestBoard(difficulty);
    }

    public void CloseBestTimes()
    {
        Click();
        bestPanel.SetActive(false);
    }

    void ShowBestBoard(int difficulty)
    {
        if (bestTabColors == null)
        {
            bestTabColors = new Color[bestTabs.Length];
            for (int i = 0; i < bestTabs.Length; i++) bestTabColors[i] = bestTabs[i].color;
        }
        for (int i = 0; i < bestTabs.Length; i++)
            bestTabs[i].color = i == difficulty ? bestTabColors[i]
                                                : Color.Lerp(bestTabColors[i], new Color(0.1f, 0.12f, 0.16f), 0.65f);

        int points = Settings.PointsToWin;
        string level = Settings.DifficultyNames[difficulty];
        bestHeader.text = "VS CPU  ·  " + level + "  ·  FIRST TO " + points;

        // One row object per place; rows past the last score are hidden
        var scores = Progress.GetBestScores(difficulty, points);
        for (int i = 0; i < bestRows.Length; i++)
        {
            bool used = i < scores.Count;
            bestRows[i].SetActive(used);
            if (!used) continue;

            TMP_Text[] cells = bestRows[i].GetComponentsInChildren<TMP_Text>(true);
            cells[0].text = (i + 1).ToString();
            cells[0].color = i < MedalColors.Length ? MedalColors[i] : Color.white;
            cells[1].text = scores[i].name;
            cells[2].text = points + " - " + scores[i].cpuPoints;
            cells[3].text = Progress.FormatTime(scores[i].seconds);
        }

        if (bestEmpty != null)
        {
            bestEmpty.gameObject.SetActive(scores.Count == 0);
            bestEmpty.text = "<color=#F9C233>No scores yet</color>\n<size=75%>Beat the CPU on " + level
                           + " (first to " + points + ") to get on the board!</size>";
        }
        if (bestScroll != null) bestScroll.verticalNormalizedPosition = 1f; // back to the top
    }

    public void ToggleAbilities()
    {
        Click();
        Settings.Abilities = !Settings.Abilities;
        RefreshAbilities();
    }

    void RefreshAbilities()
    {
        if (abilitiesLabel == null) return;
        abilitiesLabel.text = "ABILITIES: " + (Settings.Abilities ? "ON" : "OFF")
                            + "\n<size=55%><alpha=#AA>power-ups on the table";
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void Click()
    {
        if (sfx != null && clickSound != null) sfx.PlayOneShot(clickSound);
    }
}
