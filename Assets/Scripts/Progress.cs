using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

#if UNITY_ANDROID
using GooglePlayGames;
using GooglePlayGames.BasicApi;
using GooglePlayGames.BasicApi.SavedGame;
using GooglePlayGames.OurUtils;
#endif

// The player's saved progress: coins, owned/equipped skins and themes,
// achievements, stats and best scores. Stored on the device (PlayerPrefs),
// and in the player's Google Play Games account once signed in (see the
// "account + cloud save" section at the bottom). Every write goes through
// SetI / SetS / SetF so the cloud copy knows something changed.
public static class Progress
{
    public static int Coins
    {
        get => PlayerPrefs.GetInt("coins", 0);
        private set => SetI("coins", value);
    }

    public static int TotalEarned
    {
        get => PlayerPrefs.GetInt("coins_total", 0);
        private set => SetI("coins_total", value);
    }

    public static int MatchesPlayed
    {
        get => PlayerPrefs.GetInt("matches", 0);
        private set => SetI("matches", value);
    }

    public static void AddCoins(int amount)
    {
        Coins += amount;
        TotalEarned += amount;
        PlayerPrefs.Save();
    }

    public static bool SpendCoins(int amount)
    {
        if (Coins < amount) return false;
        Coins -= amount;
        PlayerPrefs.Save();
        return true;
    }

    public static void RecordMatch() => MatchesPlayed++;

    // ---------------------------------------------------------------- items

    public static bool Owns(Cosmetic c)
    {
        switch (c.unlock)
        {
            case Cosmetic.UnlockType.Free: return true;
            case Cosmetic.UnlockType.Achievement: return HasAchievement(c.achievementId);
            default: return PlayerPrefs.GetInt("own_" + c.id, 0) == 1;
        }
    }

    public static void Give(Cosmetic c)
    {
        SetI("own_" + c.id, 1);
        // Also listed by id, so the cloud save can carry purchases.
        string owned = PlayerPrefs.GetString("own_list", "");
        if (("," + owned + ",").IndexOf("," + c.id + ",") < 0)
            SetS("own_list", owned == "" ? c.id : owned + "," + c.id);
        PlayerPrefs.Save();
    }

    public static string GetEquipped(Cosmetic.Kind kind) => PlayerPrefs.GetString("equip_" + kind, "");

    public static void Equip(Cosmetic c)
    {
        SetS("equip_" + c.kind, c.id);
        PlayerPrefs.Save();
    }

    // ---------------------------------------------------------------- achievements

    public static bool HasAchievement(string id) => PlayerPrefs.GetInt("ach_" + id, 0) == 1;

    public static int AchievementCount()
    {
        int n = 0;
        foreach (Achievements.Info a in Achievements.All)
            if (HasAchievement(a.id)) n++;
        return n;
    }

    // Returns true the first time only
    public static bool UnlockAchievement(string id)
    {
        if (HasAchievement(id)) return false;
        SetI("ach_" + id, 1);
        PlayerPrefs.Save();
        return true;
    }

    // ---------------------------------------------------------------- stats

    static int GetInt(string key) => PlayerPrefs.GetInt(key, 0);
    static void AddInt(string key, int amount = 1) => SetI(key, GetInt(key) + amount);
    static void MaxInt(string key, int value) { if (value > GetInt(key)) SetI(key, value); }

    public static int CpuWins => GetInt("wins_cpu");
    public static int CpuWinsOn(int difficulty) => GetInt("wins_d" + difficulty);
    public static int PowerUps => GetInt("powerups");
    public static int BestRally => GetInt("best_rally");

    // A finished match against the CPU (1 Player, or Tournament with difficulty -1)
    public static void RecordCpuMatch(bool won, int difficulty, float seconds, int goalsFor, int goalsAgainst)
    {
        if (won)
        {
            AddInt("wins_cpu");
            if (difficulty >= 0) AddInt("wins_d" + difficulty); // -1 = tournament (its own rivals)
            float best = PlayerPrefs.GetFloat("fastest_win", 0f);
            if (best <= 0f || seconds < best) SetF("fastest_win", seconds);
        }
        else AddInt("losses_cpu");
        AddInt("goals_for", goalsFor);
        AddInt("goals_against", goalsAgainst);
        PlayerPrefs.Save();
    }

    public static void RecordMultiplayerMatch() => AddInt("matches_mp");
    public static void RecordRally(int hits) => MaxInt("best_rally", hits);
    public static void RecordPowerUp() => AddInt("powerups");

    public static void RecordTournament(int roundsWon, bool champion)
    {
        SetI("tourn_played", 1);
        MaxInt("tourn_best", roundsWon);
        if (champion) AddInt("tourn_wins");
        PlayerPrefs.Save();
    }

    // Shown on the Stats screen, one row each (names here, values below, same order)
    public static readonly string[] StatNames =
    {
        "Matches played", "Wins vs CPU", "Losses vs CPU", "Win rate vs CPU",
        "Wins on Easy", "Wins on Normal", "Wins on Hard",
        "Fastest win", "Your goals vs CPU", "CPU goals against you",
        "Longest rally", "Power-ups collected", "Multiplayer matches",
        "Tournaments won", "Best tournament run", "Coins earned",
        "Best daily streak", "Achievements",
    };

    public static string StatValue(int index)
    {
        int wins = CpuWins, losses = GetInt("losses_cpu");
        switch (index)
        {
            case 0: return MatchesPlayed.ToString("N0");
            case 1: return wins.ToString("N0");
            case 2: return losses.ToString("N0");
            case 3: return wins + losses == 0 ? "-" : Mathf.RoundToInt(100f * wins / (wins + losses)) + "%";
            case 4: return CpuWinsOn(0).ToString("N0");
            case 5: return CpuWinsOn(1).ToString("N0");
            case 6: return CpuWinsOn(2).ToString("N0");
            case 7: float f = PlayerPrefs.GetFloat("fastest_win", 0f); return f > 0f ? FormatTime(f) : "-";
            case 8: return GetInt("goals_for").ToString("N0");
            case 9: return GetInt("goals_against").ToString("N0");
            case 10: return BestRally + " hits";
            case 11: return PowerUps.ToString("N0");
            case 12: return GetInt("matches_mp").ToString("N0");
            case 13: return GetInt("tourn_wins").ToString("N0");
            case 14:
                if (GetInt("tourn_wins") > 0) return "Champion";
                return GetInt("tourn_played") == 0 ? "-" : "Reached round " + (GetInt("tourn_best") + 1);
            case 15: return TotalEarned.ToString("N0");
            case 16: return GetInt("daily_best") + " days";
            case 17: return AchievementCount() + " / " + Achievements.All.Length;
        }
        return "-";
    }

    // ---------------------------------------------------------------- daily reward
    // Once per calendar day. Coming back on consecutive days climbs the 7-day
    // ladder; missing a day starts again at day 1. After day 7 it stays at day 7.

    public static readonly int[] DailyRewards = { 20, 30, 40, 50, 75, 100, 150 };

    static string Today => System.DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    static string Yesterday => System.DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static bool DailyAvailable => PlayerPrefs.GetString("daily_last", "") != Today;

    // The streak day (1-7) that today's claim would be
    public static int DailyDay
    {
        get
        {
            bool continues = PlayerPrefs.GetString("daily_last", "") == Yesterday;
            int streak = continues ? GetInt("daily_streak") + 1 : 1;
            return Mathf.Min(streak, DailyRewards.Length);
        }
    }

    // Claims today's reward; returns the coins given (0 if already claimed)
    public static int ClaimDaily()
    {
        if (!DailyAvailable) return 0;
        bool continues = PlayerPrefs.GetString("daily_last", "") == Yesterday;
        int streak = continues ? GetInt("daily_streak") + 1 : 1;
        SetI("daily_streak", streak);
        MaxInt("daily_best", streak);
        SetS("daily_last", Today);

        int coins = DailyRewards[Mathf.Min(streak, DailyRewards.Length) - 1];
        AddCoins(coins); // also saves
        return coins;
    }

    public static int DailyStreak => GetInt("daily_streak");

    // ---------------------------------------------------------------- best scores (vs CPU)
    // Wins against the CPU, with the player's name, the score and the time taken.
    // Ranked by the biggest winning margin first (3-0 beats 3-1), then the fastest time.
    // One board per difficulty + "points to win", kept on this device only.

    public const int BestScoresKept = 20;
    public const int MaxNameLength = 12;

    public struct BestScore
    {
        public string name;
        public int cpuPoints;   // goals the CPU scored (the player always reached "points to win")
        public float seconds;
    }

    static string BestKey(int difficulty, int points) => "score_" + difficulty + "_" + points;

    // True if a beats b: fewer CPU points (bigger margin), then faster
    public static bool Beats(int cpuA, float secondsA, BestScore b) =>
        cpuA < b.cpuPoints || (cpuA == b.cpuPoints && secondsA < b.seconds);

    public static List<BestScore> GetBestScores(int difficulty, int points)
    {
        var list = new List<BestScore>();
        foreach (string line in PlayerPrefs.GetString(BestKey(difficulty, points), "").Split('\n'))
        {
            string[] f = line.Split('\t');
            if (f.Length != 3) continue;
            if (int.TryParse(f[1], out int cpu) &&
                float.TryParse(f[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float s))
                list.Add(new BestScore { name = f[0], cpuPoints = cpu, seconds = s });
        }
        return list;
    }

    // Would this win make the board?
    public static bool IsBestScore(int difficulty, int points, int cpuPoints, float seconds)
    {
        List<BestScore> list = GetBestScores(difficulty, points);
        return list.Count < BestScoresKept || Beats(cpuPoints, seconds, list[list.Count - 1]);
    }

    // Adds the win; returns its place (1 = best), or 0 if it didn't make the board
    public static int AddBestScore(int difficulty, int points, string name, int cpuPoints, float seconds)
    {
        name = CleanName(name);
        if (name == "") name = "PLAYER";

        List<BestScore> list = GetBestScores(difficulty, points);
        int place = list.FindIndex(b => Beats(cpuPoints, seconds, b));
        if (place < 0) place = list.Count;
        if (place >= BestScoresKept) return 0;

        list.Insert(place, new BestScore { name = name, cpuPoints = cpuPoints, seconds = seconds });
        if (list.Count > BestScoresKept) list.RemoveRange(BestScoresKept, list.Count - BestScoresKept);

        var lines = new List<string>();
        foreach (BestScore b in list)
            lines.Add(b.name + "\t" + b.cpuPoints + "\t" + b.seconds.ToString("0.00", CultureInfo.InvariantCulture));
        SetS(BestKey(difficulty, points), string.Join("\n", lines));
        PlayerPrefs.Save();
        return place + 1;
    }

    // The last name typed, offered again next time
    public static string PlayerName
    {
        get => PlayerPrefs.GetString("player_name", "");
        set { SetS("player_name", CleanName(value)); PlayerPrefs.Save(); }
    }

    // One line, no text-formatting tags, at most 12 characters
    public static string CleanName(string name)
    {
        if (string.IsNullOrEmpty(name)) return "";
        var clean = new StringBuilder();
        foreach (char ch in name)
            if (!char.IsControl(ch) && ch != '<' && ch != '>') clean.Append(ch);
        string s = clean.ToString().Trim();
        return s.Length > MaxNameLength ? s.Substring(0, MaxNameLength) : s;
    }

    // 83.4 seconds -> "01:23.4"
    public static string FormatTime(float seconds)
    {
        int tenths = Mathf.FloorToInt(Mathf.Max(0f, seconds) * 10f);
        return (tenths / 600).ToString("00") + ":" + (tenths % 600 / 10).ToString("00") + "." + (tenths % 10);
    }

    // ---------------------------------------------------------------- write helpers

    static void SetI(string key, int value) { PlayerPrefs.SetInt(key, value); Touch(); }
    static void SetS(string key, string value) { PlayerPrefs.SetString(key, value); Touch(); }
    static void SetF(string key, float value) { PlayerPrefs.SetFloat(key, value); Touch(); }

    // ---------------------------------------------------------------- profile

    // Avatar id meaning "use the Google Play profile picture"
    public const string GoogleAvatar = "google";

    public static event System.Action AvatarChanged;

    // The chosen avatar: a badge id (see the Profile window) or GoogleAvatar.
    // Empty = the first badge.
    public static string Avatar
    {
        get => PlayerPrefs.GetString("profile_avatar", "");
        set
        {
            if (value == Avatar) return;
            SetS("profile_avatar", value ?? "");
            PlayerPrefs.Save();
            AvatarChanged?.Invoke();
        }
    }

    // ---------------------------------------------------------------- account + cloud save
    // Signs in with Google Play Games when the game starts (Android, once the
    // game is set up in Window > Google Play Games > Setup). Progress is kept
    // in Play Games "Saved Games", so it follows the Google account to a new
    // phone or a reinstall. Without a sign-in the game plays as a guest.
    // Settings (volume, difficulty...) stay on the phone.

    public static event System.Action AccountChanged;
    // A newer save arrived from the cloud; the main menu applies it
    // (ApplyCloudSave) and reloads, so a match is never interrupted.
    public static event System.Action CloudSaveArrived;

    public static bool IsSignedIn { get; private set; }
    public static string AccountName { get; private set; } = "";
    // Google Play profile picture; null until it has downloaded
    public static Texture2D Photo { get; private set; }

    // Set by CosmeticApplier, so every shop item's "owned" flag can be saved
    public static CosmeticCatalog Catalog;

    const string SaveName = "paddleclash_progress";
    const string ModifiedKey = "save_modified";
    // Not uploaded: whether THIS phone has synced with the cloud at least once
    const string SyncedOnceKey = "cloud_synced_once";

    static bool started, cloudBusy, dirty;
    static string pendingImport;

    static void Touch()
    {
        PlayerPrefs.SetString(ModifiedKey, System.DateTime.UtcNow.Ticks.ToString());
        dirty = true;
    }

    public static long LastModified =>
        long.TryParse(PlayerPrefs.GetString(ModifiedKey, "0"), out long v) ? v : 0;

    // True on an Android phone once Play Games is set up for this game
    public static bool AccountsAvailable
    {
        get
        {
#if UNITY_ANDROID
            if (Application.platform != RuntimePlatform.Android) return false;
            PlayGamesSettings settings = PlayGamesSettings.LoadInstance();
            return settings != null && !string.IsNullOrEmpty(settings.AppId);
#else
            return false;
#endif
        }
    }

    // Called by the MainMenu and GameManager when their scene starts; only
    // the first call does anything.
    public static void StartAccount()
    {
        if (started) return;
        started = true;
        SceneManager.sceneLoaded += (scene, mode) => UploadIfDirty();
        if (!AccountsAvailable) return;
#if UNITY_ANDROID
        PlayGamesHelperObject.CreateObject();
        PlayGamesHelperObject.AddPauseCallback(paused => { if (paused) UploadIfDirty(); });
        PlayGamesPlatform.Activate();
        PlayGamesPlatform.Instance.Authenticate(OnAuthenticated);
#endif
    }

    // SIGN IN button: after the automatic sign-in failed or was cancelled
    public static void SignIn()
    {
        if (IsSignedIn || !AccountsAvailable) return;
#if UNITY_ANDROID
        PlayGamesPlatform.Instance.ManuallyAuthenticate(OnAuthenticated);
#endif
    }

    // Replaces this phone's progress with the newer cloud copy, if one is
    // waiting. Returns true when it did (the caller reloads its scene).
    public static bool ApplyCloudSave()
    {
        if (pendingImport == null) return false;
        string json = pendingImport;
        pendingImport = null;
        if (!Import(json)) return false;
        dirty = false;
        return true;
    }

    public static void UploadIfDirty()
    {
        if (dirty && IsSignedIn && PlayerPrefs.GetInt(SyncedOnceKey, 0) == 1) Upload();
    }

    static void MarkSynced()
    {
        PlayerPrefs.SetInt(SyncedOnceKey, 1);
        PlayerPrefs.Save();
    }

    // ---- what is saved

    static readonly string[] FixedIntKeys =
    {
        "coins", "coins_total", "matches", "wins_cpu", "wins_d0", "wins_d1", "wins_d2", "losses_cpu",
        "goals_for", "goals_against", "matches_mp", "best_rally", "powerups",
        "tourn_played", "tourn_best", "tourn_wins", "daily_streak", "daily_best",
    };

    static List<string> IntKeys()
    {
        var keys = new List<string>(FixedIntKeys);
        foreach (Achievements.Info a in Achievements.All) keys.Add("ach_" + a.id);

        var owned = new HashSet<string>(PlayerPrefs.GetString("own_list", "")
            .Split(new[] { ',' }, System.StringSplitOptions.RemoveEmptyEntries));
        if (Catalog != null)
            foreach (Cosmetic.Kind kind in System.Enum.GetValues(typeof(Cosmetic.Kind)))
                foreach (Cosmetic c in Catalog.All(kind))
                    if (c != null) owned.Add(c.id);
        foreach (string id in owned) keys.Add("own_" + id);
        return keys;
    }

    static List<string> StringKeys()
    {
        var keys = new List<string> { "daily_last", "player_name", "profile_avatar", "own_list" };
        foreach (Cosmetic.Kind kind in System.Enum.GetValues(typeof(Cosmetic.Kind))) keys.Add("equip_" + kind);
        for (int d = 0; d < Settings.DifficultyNames.Length; d++)
            foreach (int points in Settings.PointOptions) keys.Add(BestKey(d, points));
        return keys;
    }

    [System.Serializable]
    class CloudData
    {
        public long modified;
        public List<string> intKeys = new List<string>();
        public List<int> intValues = new List<int>();
        public List<string> stringKeys = new List<string>();
        public List<string> stringValues = new List<string>();
        public float fastestWin;
    }

    // Everything saved (only keys that were ever written), as JSON
    public static string Export()
    {
        var data = new CloudData { modified = LastModified, fastestWin = PlayerPrefs.GetFloat("fastest_win", 0f) };
        foreach (string key in IntKeys())
            if (PlayerPrefs.HasKey(key)) { data.intKeys.Add(key); data.intValues.Add(PlayerPrefs.GetInt(key)); }
        foreach (string key in StringKeys())
            if (PlayerPrefs.HasKey(key)) { data.stringKeys.Add(key); data.stringValues.Add(PlayerPrefs.GetString(key)); }
        return JsonUtility.ToJson(data);
    }

    static CloudData Parse(string json)
    {
        if (string.IsNullOrEmpty(json)) return null;
        try { return JsonUtility.FromJson<CloudData>(json); }
        catch (System.Exception) { return null; }
    }

    public static bool Import(string json)
    {
        CloudData data = Parse(json);
        if (data == null || data.intKeys == null || data.intValues == null) return false;

        // Only our own progress keys are accepted
        var ints = new HashSet<string>(IntKeys());
        var strings = new HashSet<string>(StringKeys());
        for (int i = 0; i < data.intKeys.Count && i < data.intValues.Count; i++)
            if (ints.Contains(data.intKeys[i]) || data.intKeys[i].StartsWith("own_"))
                PlayerPrefs.SetInt(data.intKeys[i], data.intValues[i]);
        if (data.stringKeys != null && data.stringValues != null)
            for (int i = 0; i < data.stringKeys.Count && i < data.stringValues.Count; i++)
                if (strings.Contains(data.stringKeys[i]))
                    PlayerPrefs.SetString(data.stringKeys[i], data.stringValues[i] ?? "");
        if (data.fastestWin > 0f) PlayerPrefs.SetFloat("fastest_win", data.fastestWin);

        PlayerPrefs.SetString(ModifiedKey, data.modified.ToString());
        PlayerPrefs.Save();
        AvatarChanged?.Invoke();
        return true;
    }

#if UNITY_ANDROID
    static void OnAuthenticated(SignInStatus status)
    {
        IsSignedIn = status == SignInStatus.Success;
        if (IsSignedIn)
        {
            AccountName = PlayGamesPlatform.Instance.GetUserDisplayName() ?? "";
            PlayGamesHelperObject.RunCoroutine(LoadPhoto());
            Download();
        }
        AccountChanged?.Invoke();
    }

    // The profile picture downloads after sign-in; wait for it (up to 20 s)
    static IEnumerator LoadPhoto()
    {
        for (float t = 0f; t < 20f; t += Time.unscaledDeltaTime)
        {
            Texture2D image = PlayGamesPlatform.Instance.localUser.image;
            if (image != null)
            {
                // A black texture means the download failed
                if (image != Texture2D.blackTexture)
                {
                    Photo = image;
                    AccountChanged?.Invoke();
                }
                yield break;
            }
            yield return null;
        }
    }

    static ISavedGameClient Client => PlayGamesPlatform.Instance.SavedGame;

    static void OpenSave(System.Action<ISavedGameMetadata> onOpened)
    {
        if (cloudBusy) return;
        cloudBusy = true;
        Client.OpenWithAutomaticConflictResolution(SaveName, DataSource.ReadNetworkOnly,
            ConflictResolutionStrategy.UseMostRecentlySaved, (status, metadata) =>
            {
                if (status != SavedGameRequestStatus.Success)
                {
                    cloudBusy = false;
                    Debug.LogWarning("Progress: opening the cloud save failed: " + status);
                    return;
                }
                onOpened(metadata);
            });
    }

    static void Download()
    {
        OpenSave(metadata => Client.ReadBinaryData(metadata, (status, data) =>
        {
            cloudBusy = false;
            if (status != SavedGameRequestStatus.Success)
            {
                Debug.LogWarning("Progress: reading the cloud save failed: " + status);
                return;
            }
            OnCloudDataRead(data);
        }));
    }

    static void OnCloudDataRead(byte[] data)
    {
        bool syncedBefore = PlayerPrefs.GetInt(SyncedOnceKey, 0) == 1;

        // Nothing in the cloud yet: this phone's progress becomes the cloud save
        if (data == null || data.Length == 0)
        {
            MarkSynced();
            Upload();
            return;
        }

        string json = Encoding.UTF8.GetString(data);
        CloudData cloud = Parse(json);
        long cloudTime = cloud != null ? cloud.modified : 0;

        // First sync on this phone (e.g. a reinstall): the cloud always wins.
        // After that, whichever copy changed last wins.
        bool useCloud = !syncedBefore || cloudTime > LastModified;
        MarkSynced();

        if (!useCloud)
        {
            if (LastModified > cloudTime) Upload();
            return;
        }

        pendingImport = json;
        CloudSaveArrived?.Invoke();
    }

    static void Upload()
    {
        // Another cloud request is running: stay dirty, retry on the next pause or scene change
        if (cloudBusy) return;
        dirty = false;
        byte[] data = Encoding.UTF8.GetBytes(Export());

        OpenSave(metadata =>
        {
            SavedGameMetadataUpdate update = new SavedGameMetadataUpdate.Builder()
                .WithUpdatedDescription("Paddle Clash progress")
                .Build();
            Client.CommitUpdate(metadata, update, data, (status, _) =>
            {
                cloudBusy = false;
                if (status != SavedGameRequestStatus.Success)
                {
                    dirty = true;
                    Debug.LogWarning("Progress: uploading the cloud save failed: " + status);
                }
            });
        });
    }
#else
    static void Upload() { dirty = false; }
#endif
}