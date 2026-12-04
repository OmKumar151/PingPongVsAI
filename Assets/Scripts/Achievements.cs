// The 25 achievements. Some unlock a skin or theme (set on the Cosmetic asset's
// "Achievement Id"). Checked in GameManager, and the daily streak in MainMenu.
public static class Achievements
{
    public class Info
    {
        public readonly string id, title, description;
        public Info(string id, string title, string description)
        {
            this.id = id;
            this.title = title;
            this.description = description;
        }
    }

    public static readonly Info[] All =
    {
        new Info("first_win", "First Victory", "Beat the CPU"),
        new Info("rally_10", "Rally Rookie", "Hit a 10-shot rally"),
        new Info("hard_win", "Giant Slayer", "Beat the CPU on Hard"),
        new Info("flawless", "Flawless", "Beat the CPU without letting in a goal"),
        new Info("max_speed", "Speed Demon", "Hit the ball at top speed"),
        new Info("rally_25", "Rally Master", "Hit a 25-shot rally"),
        new Info("teamwork", "Teamwork", "Finish a 2 vs 2 match"),
        new Info("party", "Party Time", "Finish a 4 player match"),
        new Info("veteran", "Veteran", "Play 25 matches"),
        new Info("rich", "Big Earner", "Earn 1000 coins in total"),

        new Info("wins_25", "Seasoned", "Beat the CPU 25 times"),
        new Info("wins_100", "Centurion", "Beat the CPU 100 times"),
        new Info("hard_10", "Hard Hitter", "Beat the CPU on Hard 10 times"),
        new Info("flawless_hard", "Untouchable", "Beat the CPU on Hard without letting in a goal"),
        new Info("speed_60", "Speed Run", "Beat the CPU in under 1 minute"),
        new Info("speed_hard", "Lightning", "Beat the CPU on Hard in under 2 minutes"),
        new Info("comeback", "Comeback Kid", "Beat the CPU after being 2 points behind"),
        new Info("long_game", "Long Game", "Beat the CPU in a first-to-11 match"),
        new Info("rally_50", "Marathon", "Hit a 50-shot rally"),
        new Info("powerups_25", "Power Hungry", "Collect 25 power-ups"),
        new Info("clean_sweep", "Clean Sweep", "Win a 4 player match without losing a life"),
        new Info("matches_100", "Regular", "Play 100 matches"),
        new Info("tycoon", "Tycoon", "Earn 5000 coins in total"),
        new Info("streak_7", "Dedicated", "Collect the daily reward 7 days in a row"),
        new Info("champion", "Champion", "Win the tournament"),
    };

    public static Info Get(string id)
    {
        foreach (Info a in All)
            if (a.id == id) return a;
        return new Info(id, id, id);
    }
}
