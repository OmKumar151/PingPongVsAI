using UnityEngine;

// The player's saved progress: coins, owned/equipped skins and themes,
// achievements and stats. Stored on the device (PlayerPrefs).
public static class Progress
{
    public static int Coins
    {
        get => PlayerPrefs.GetInt("coins", 0);
        private set => PlayerPrefs.SetInt("coins", value);
    }

    public static int TotalEarned
    {
        get => PlayerPrefs.GetInt("coins_total", 0);
        private set => PlayerPrefs.SetInt("coins_total", value);
    }

    public static int MatchesPlayed
    {
        get => PlayerPrefs.GetInt("matches", 0);
        private set => PlayerPrefs.SetInt("matches", value);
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
        PlayerPrefs.SetInt("own_" + c.id, 1);
        PlayerPrefs.Save();
    }

    public static string GetEquipped(Cosmetic.Kind kind) => PlayerPrefs.GetString("equip_" + kind, "");

    public static void Equip(Cosmetic c)
    {
        PlayerPrefs.SetString("equip_" + c.kind, c.id);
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
        PlayerPrefs.SetInt("ach_" + id, 1);
        PlayerPrefs.Save();
        return true;
    }
}
