// The 10 achievements. Each one unlocks a skin or theme
// (set on the Cosmetic asset's "Achievement Id"). Checked in GameManager.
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
    };

    public static Info Get(string id)
    {
        foreach (Info a in All)
            if (a.id == id) return a;
        return new Info(id, id, id);
    }
}
