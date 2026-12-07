using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Main menu scene: the home screen (Play, Best Scores, Skins & Themes, Settings, Quit),
// the Profile window (Google Play account + avatar) and the mode select screen (with the Abilities on/off switch). Mode buttons call PlayMode with
// 0 = 1 Player, 1 = 2 Players, 2 = 2 vs 2, 3 = 4 Players.
public class MainMenu : MonoBehaviour
{
    // Read by GameManager when the Game scene starts
    public static GameManager.Mode SelectedMode = GameManager.Mode.OnePlayer;

    // Coach: a game-over tip can send the player here to change a setting
    public enum Guide { None, Difficulty, Points }
    public static Guide PendingGuide;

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

    [Header("Profile")]
    public GameObject profilePanel;
    [Tooltip("Avatar on the home screen's profile button")]
    public AvatarView profileButtonAvatar;
    [Tooltip("Large avatar in the Profile window")]
    public AvatarView profileBigAvatar;
    public TMP_Text profileName;
    public TMP_Text profileStatus;
    public Button signInButton;
    [Tooltip("Avatar tiles. Each has a \"Selected\" ring child and a \"Face\" child " +
             "(an AvatarView look: Face image, Icon image, optional Mask/Photo)")]
    public Button[] avatarTiles;
    [Tooltip("Per tile: a badge id, or \"google\" for the Google Play profile picture")]
    public string[] avatarIds;

    // A round avatar: a coloured face with an icon, or a profile picture.
    [System.Serializable]
    public class AvatarView
    {
        public Image face;
        public Image icon;
        [Tooltip("Optional: the profile picture, inside a round mask")]
        public RawImage photo;

        public void ShowBadge(Image fromFace, Image fromIcon)
        {
            SetPhoto(null);
            if (face != null && fromFace != null) face.color = fromFace.color;
            if (icon != null && fromIcon != null)
            {
                icon.sprite = fromIcon.sprite;
                icon.color = fromIcon.color;
            }
        }

        public void ShowPhoto(Texture texture) => SetPhoto(texture);

        void SetPhoto(Texture texture)
        {
            bool show = texture != null && photo != null;
            if (photo != null)
            {
                photo.texture = texture;
                photo.transform.parent.gameObject.SetActive(show);
            }
            if (icon != null) icon.enabled = !show;
        }
    }

    [Header("Audio")]
    [Header("Device guide (mode select)")]
    [Tooltip("Line under SELECT MODE saying which modes suit this device")]
    public TMP_Text deviceLabel;
    [Tooltip("Pop-up when a big-screen mode (2 vs 2, 4 Players) is picked on a phone")]
    public GameObject deviceTipPanel;
    public TMP_Text deviceTipText;
    [Tooltip("Screens at least this many inches across count as a tablet")]
    public float tabletInches = 7f;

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
        StartCoroutine(Reveal(loading));
        homePanel.SetActive(true);
        modesPanel.SetActive(false);
        RefreshAbilities();
        if (music != null)
        {
            music.volume = Settings.MusicVolume;
            if (!music.isPlaying) music.Play();
        }
        if (dailyPanel != null && Progress.DailyAvailable) ShowDaily();

        // Account: sign in once per launch; show the avatar; take a newer
        // cloud save (it reloads the menu so everything shows it)
        Progress.StartAccount();
        Progress.AccountChanged += RefreshProfile;
        Progress.AvatarChanged += RefreshProfile;
        Progress.CloudSaveArrived += TakeCloudSave;
        if (profilePanel != null) profilePanel.SetActive(false);
        for (int i = 0; i < avatarTiles.Length && i < avatarIds.Length; i++)
        {
            string id = avatarIds[i];
            avatarTiles[i].onClick.AddListener(() => { Click(); Progress.Avatar = id; });
        }
        RefreshProfile();
        TakeCloudSave();

        if (deviceTipPanel != null) deviceTipPanel.SetActive(false);
        if (deviceLabel != null)
            deviceLabel.text = IsTablet
                ? "This screen: <color=#FAC233>TABLET</color>  ·  great for every mode, even 4 PLAYERS"
                : "This screen: <color=#FAC233>PHONE</color>  ·  best for 1 PLAYER, 2 PLAYERS and TOURNAMENT";

        // Sent here by the coach after a match: open Settings pointing at the row to change
        if (PendingGuide != Guide.None && settings != null)
        {
            settings.OpenGuided(PendingGuide);
            PendingGuide = Guide.None;
        }
    }

    // Tablet-sized screen? Uses the physical size when the device reports its dpi,
    // otherwise the shape (tablets are squarer than phones).
    bool IsTablet
    {
        get
        {
            float w = Screen.width, h = Screen.height;
            if (Screen.dpi > 0f)
                return Mathf.Sqrt(w * w + h * h) / Screen.dpi >= tabletInches;
            return Mathf.Max(w, h) / Mathf.Max(1f, Mathf.Min(w, h)) < 1.7f;
        }
    }

    // 2 vs 2 and 4 Players put 4 hands on the screen
    static bool NeedsBigScreen(int mode) =>
        mode == (int)GameManager.Mode.TwoVsTwo || mode == (int)GameManager.Mode.FourPlayers;

    int pendingMode = -1;

    void OnDestroy()
    {
        Progress.AccountChanged -= RefreshProfile;
        Progress.AvatarChanged -= RefreshProfile;
        Progress.CloudSaveArrived -= TakeCloudSave;
    }

    // Uploads changed progress when the phone leaves the game
    void OnApplicationPause(bool paused)
    {
        if (paused) Progress.UploadIfDirty();
    }

    void TakeCloudSave()
    {
        if (Progress.ApplyCloudSave())
            StartCoroutine(LoadScene(loading, SceneManager.GetActiveScene().name));
    }

    // Android Back button (Escape on a keyboard): close the top screen, or quit from home
    void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
        if (dailyPanel != null && dailyPanel.activeSelf) ClaimDaily();
        else if (deviceTipPanel != null && deviceTipPanel.activeSelf) DeviceTipBack();
        else if (profilePanel != null && profilePanel.activeSelf) CloseProfile();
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
        // On a phone, explain once per mode that it's cramped for four players
        if (NeedsBigScreen(mode) && !IsTablet && deviceTipPanel != null &&
            PlayerPrefs.GetInt("device_tip_" + mode, 0) == 0)
        {
            Click();
            pendingMode = mode;
            string name = mode == (int)GameManager.Mode.FourPlayers ? "4 PLAYERS" : "2 VS 2";
            deviceTipText.text = "<color=#FAC233>" + name + "</color> puts four players' hands on one screen, so it plays best on a "
                               + "<color=#FAC233>TABLET</color>.\n\nOn this phone it may feel cramped. For two people, try <color=#FAC233>2 PLAYERS</color>.";
            deviceTipPanel.SetActive(true);
            return;
        }
        Launch(mode);
    }

    // PLAY ANYWAY on the device pop-up (it won't ask again for this mode)
    public void DevicePlayAnyway()
    {
        if (pendingMode < 0) return;
        PlayerPrefs.SetInt("device_tip_" + pendingMode, 1);
        deviceTipPanel.SetActive(false);
        Launch(pendingMode);
    }

    public void DeviceTipBack()
    {
        Click();
        pendingMode = -1;
        deviceTipPanel.SetActive(false);
    }

    void Launch(int mode)
    {
        Click();
        SelectedMode = (GameManager.Mode)mode;
        if (SelectedMode == GameManager.Mode.Tournament) GameManager.TournamentRound = 0; // a fresh run
        StartCoroutine(LoadScene(loading, gameScene));
    }

    // ---------------------------------------------------------------- loading screen

    // The "Loading" canvas in each scene: a mini table with a ball rallying
    // between two paddles over a progress bar. It is saved showing, so a
    // scene opens covered and Reveal fades it away once everything is set up.
    [System.Serializable]
    public class LoadingScreen
    {
        public CanvasGroup group;
        [Tooltip("Filled image that shows the load progress")]
        public Image bar;
        [Tooltip("Ball that rallies left and right across the mini table")]
        public RectTransform ball;
        [Tooltip("How far the ball travels each way from the middle")]
        public float rallyWidth = 250f;
        public float rallySpeed = 1.6f;
    }

    [Header("Loading")]
    public LoadingScreen loading;

    static bool launched;

    // Fades the scene's loading screen away. The first time the game opens
    // the bar fills up first, so the launch reads as loading too.
    public static System.Collections.IEnumerator Reveal(LoadingScreen ls)
    {
        if (ls == null || ls.group == null) yield break;
        ls.group.gameObject.SetActive(true);
        ls.group.alpha = 1f;
        ls.group.blocksRaycasts = true;

        float fill = launched ? 0.15f : 0.9f;
        launched = true;
        for (float t = 0f; t < fill; t += Time.unscaledDeltaTime)
        {
            Animate(ls, Mathf.Max(ls.bar != null ? ls.bar.fillAmount : 0f, t / fill));
            yield return null;
        }
        Animate(ls, 1f);

        for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime)
        {
            ls.group.alpha = 1f - t / 0.3f;
            Animate(ls, 1f);
            yield return null;
        }
        ls.group.alpha = 0f;
        ls.group.blocksRaycasts = false;
        ls.group.gameObject.SetActive(false);
    }

    // Covers the screen, loads the scene in the background, then switches.
    // The new scene's own loading screen takes over from there.
    public static System.Collections.IEnumerator LoadScene(LoadingScreen ls, string scene)
    {
        Time.timeScale = 1f;
        if (ls == null || ls.group == null)
        {
            SceneManager.LoadScene(scene);
            yield break;
        }

        ls.group.gameObject.SetActive(true);
        ls.group.blocksRaycasts = true;
        for (float t = ls.group.alpha; t < 1f; t += Time.unscaledDeltaTime / 0.2f)
        {
            ls.group.alpha = t;
            Animate(ls, 0f);
            yield return null;
        }
        ls.group.alpha = 1f;

        float start = Time.unscaledTime;
        AsyncOperation op = SceneManager.LoadSceneAsync(scene);
        op.allowSceneActivation = false;
        // Unity stops at 0.9 until the scene may switch on
        while (op.progress < 0.9f || Time.unscaledTime - start < 0.5f)
        {
            float real = Mathf.Clamp01(op.progress / 0.9f);
            float timed = Mathf.Clamp01((Time.unscaledTime - start) / 0.5f);
            Animate(ls, Mathf.Min(real, timed) * 0.9f);
            yield return null;
        }
        op.allowSceneActivation = true;
    }

    static void Animate(LoadingScreen ls, float progress)
    {
        if (ls.bar != null) ls.bar.fillAmount = progress;
        if (ls.ball == null) return;
        // Straight across, with a small arc, bouncing off each paddle
        float u = Mathf.PingPong(Time.unscaledTime * ls.rallySpeed, 1f);
        float x = Mathf.Lerp(-ls.rallyWidth, ls.rallyWidth, u);
        float y = Mathf.Sin(u * Mathf.PI) * 40f - 20f;
        ls.ball.anchoredPosition = new Vector2(x, y);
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

    // ---------------------------------------------------------------- profile

    public void OpenProfile()
    {
        Click();
        RefreshProfile();
        profilePanel.SetActive(true);
    }

    public void CloseProfile()
    {
        Click();
        profilePanel.SetActive(false);
    }

    public void SignIn()
    {
        Click();
        Progress.SignIn();
    }

    void RefreshProfile()
    {
        bool signedIn = Progress.IsSignedIn;
        Texture photo = signedIn ? Progress.Photo : null;

        // Which tile is chosen: the Google picture needs a sign-in; an unknown
        // id falls back to the first badge
        string chosen = Progress.Avatar;
        int shown = -1;
        for (int i = 0; i < avatarIds.Length; i++)
        {
            bool google = avatarIds[i] == Progress.GoogleAvatar;
            if (avatarIds[i] == chosen && (!google || photo != null)) shown = i;
        }
        if (shown < 0)
            for (int i = 0; i < avatarIds.Length && shown < 0; i++)
                if (avatarIds[i] != Progress.GoogleAvatar) shown = i;

        for (int i = 0; i < avatarTiles.Length && i < avatarIds.Length; i++)
        {
            Transform tile = avatarTiles[i].transform;
            bool google = avatarIds[i] == Progress.GoogleAvatar;
            if (google)
            {
                // Only offered once the profile picture has arrived
                tile.gameObject.SetActive(photo != null);
                RawImage tilePhoto = tile.GetComponentInChildren<RawImage>(true);
                if (tilePhoto != null) tilePhoto.texture = photo;
            }
            Transform ring = tile.Find("Selected");
            if (ring != null) ring.gameObject.SetActive(i == shown);
        }

        if (shown >= 0)
        {
            if (avatarIds[shown] == Progress.GoogleAvatar)
            {
                profileButtonAvatar?.ShowPhoto(photo);
                profileBigAvatar?.ShowPhoto(photo);
            }
            else
            {
                Transform face = avatarTiles[shown].transform.Find("Face");
                Image faceImg = face != null ? face.GetComponent<Image>() : null;
                Transform iconT = face != null ? face.Find("Icon") : null;
                Image iconImg = iconT != null ? iconT.GetComponent<Image>() : null;
                profileButtonAvatar?.ShowBadge(faceImg, iconImg);
                profileBigAvatar?.ShowBadge(faceImg, iconImg);
            }
        }

        if (profileName != null)
            profileName.text = signedIn && Progress.AccountName != "" ? Progress.AccountName.ToUpper() : "GUEST";
        if (profileStatus != null)
            profileStatus.text = signedIn
                ? "SIGNED IN WITH GOOGLE PLAY\n<size=80%><alpha=#AA>Your progress is saved to your account"
                : Progress.AccountsAvailable
                    ? "PLAYING AS GUEST\n<size=80%><alpha=#AA>Sign in to keep your progress on every phone"
                    : "PLAYING AS GUEST\n<size=80%><alpha=#AA>Progress is saved on this phone";
        if (signInButton != null) signInButton.gameObject.SetActive(!signedIn && Progress.AccountsAvailable);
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
