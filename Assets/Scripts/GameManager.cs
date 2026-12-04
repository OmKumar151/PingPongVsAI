using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Runs a match. Every mode uses the same rule: a side that lets in
// `limit` goals is out, and the last side left wins.
//   1 Player  - you vs CPU, first to "points to win" (Settings)
//   2 Players - two people, same rule
//   2 vs 2    - doubles: each team has a top and a bottom paddle
//   4 Players - square arena, everyone has `lives`
public class GameManager : MonoBehaviour
{
    public enum Mode { OnePlayer, TwoPlayers, TwoVsTwo, FourPlayers }

    public static GameManager Instance { get; private set; }

    [Header("Rules")]
    public int lives = 3;
    public float serveDelay = 1f;

    [Header("Scene")]
    public Ball ball;
    public CameraFit cameraFit;
    public GameObject versusArena;
    public Goal[] versusGoals;
    [Tooltip("One paddle per side: 1 Player and 2 Players")]
    public Paddle[] singlesPaddles;
    [Tooltip("Top + bottom paddle per side: 2 vs 2")]
    public Paddle[] doublesPaddles;
    [Tooltip("The paddle the computer plays in 1 Player mode")]
    public Paddle cpuPaddle;
    public GameObject fourPlayerArena;
    public Goal[] fourPlayerGoals;

    [Header("Camera: area that must stay on screen")]
    public Vector2 versusView = new Vector2(18f, 10.4f);
    public Vector2 fourPlayerView = new Vector2(12f, 11.4f);

    [Header("CPU difficulty (Easy, Normal, Hard)")]
    [Tooltip("How fast the CPU paddle moves")]
    public float[] cpuSpeed = { 3.5f, 5.5f, 8f };
    [Tooltip("Seconds between CPU decisions")]
    public float[] cpuReaction = { 0.35f, 0.2f, 0.1f };
    [Tooltip("Aim error per shot. Above about 1.2 the CPU sometimes misses completely")]
    public float[] cpuError = { 1.7f, 1.3f, 0.6f };

    [Header("Coins earned per match")]
    [Tooltip("Beating the CPU on Easy, Normal, Hard")]
    public int[] winCoins = { 25, 50, 100 };
    public int loseCoins = 10;
    [Tooltip("Any 2 Players, 2 vs 2 or 4 Players match")]
    public int multiplayerCoins = 20;

    [Header("Abilities mode (power-ups)")]
    public Abilities abilities;

    [Header("Skins & themes")]
    public CosmeticApplier cosmetics;

    [Header("UI")]
    public string menuScene = "MainMenu";
    public GameObject hudPanel;
    public GameObject pausePanel;
    public GameObject gameOverPanel;
    public TMP_Text winnerText;
    public TMP_Text rewardText;
    [Tooltip("Counts up the coins won, on the game-over screen")]
    public CoinCounter rewardCoins;

    [Header("Audio")]
    public AudioSource sfx;
    public AudioClip clickSound;
    public AudioClip serveSound;
    public AudioClip goalSound;
    public AudioClip winSound;

    Mode mode;
    Goal[] goals = new Goal[0];
    int limit;
    bool playing;
    Coroutine serveRoutine;
    Color playerOneColor;
    int rally, bestRally;
    bool reachedTopSpeed;

    void Awake()
    {
        Instance = this;
        playerOneColor = singlesPaddles[0].color;
    }

    // The mode was picked in the MainMenu scene (1 Player if Game is played directly)
    void Start() => StartMode((int)MainMenu.SelectedMode);

    // ================================================================ buttons

    public void StartMode(int modeIndex)
    {
        mode = (Mode)modeIndex;

        bool four = mode == Mode.FourPlayers;
        versusArena.SetActive(!four);
        fourPlayerArena.SetActive(four);
        goals = four ? fourPlayerGoals : versusGoals;
        limit = four ? lives : Settings.PointsToWin;
        cameraFit.view = four ? fourPlayerView : versusView;

        cpuPaddle.isCpu = mode == Mode.OnePlayer;
        int d = Settings.Difficulty;
        cpuPaddle.cpuSpeed = cpuSpeed[d];
        cpuPaddle.cpuReaction = cpuReaction[d];
        cpuPaddle.cpuError = cpuError[d];

        // Your skin colours your paddle when you play the CPU
        bool skinned = mode == Mode.OnePlayer && cosmetics != null;
        singlesPaddles[0].SetColor(skinned ? cosmetics.CurrentSkin.paddleColor : playerOneColor);

        Restart();
    }

    void Restart()
    {
        foreach (Goal g in goals)
        {
            g.conceded = 0;
            if (g.barrier != null) g.barrier.SetActive(false);
        }

        if (mode == Mode.FourPlayers)
        {
            foreach (Goal g in goals)
                foreach (Paddle p in g.paddles) ResetPaddle(p, true);
        }
        else
        {
            bool doubles = mode == Mode.TwoVsTwo;
            foreach (Paddle p in singlesPaddles) ResetPaddle(p, !doubles);
            foreach (Paddle p in doublesPaddles) ResetPaddle(p, doubles);
        }

        ShowOnly(hudPanel);
        Time.timeScale = 1f;
        playing = true;
        bestRally = 0;
        reachedTopSpeed = false;
        if (abilities != null)
        {
            abilities.Stop();
            if (Settings.Abilities) abilities.Begin(goals, mode == Mode.FourPlayers);
        }
        UpdateLabels();
        Serve();
    }

    public void Pause()
    {
        if (!playing) return;
        Play(clickSound);
        Time.timeScale = 0f;
        pausePanel.SetActive(true);
    }

    // Android Back button (Escape on a keyboard): pause, resume, or leave the results
    void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
        if (pausePanel.activeSelf) Resume();
        else if (gameOverPanel.activeSelf) ShowMenu();
        else Pause();
    }

    // The app went to the background (call, home button...): pause the match
    void OnApplicationPause(bool paused)
    {
        if (paused && !pausePanel.activeSelf) Pause();
    }

    public void Resume()
    {
        Play(clickSound);
        pausePanel.SetActive(false);
        Time.timeScale = 1f;
    }

    public void RestartButton()
    {
        Play(clickSound);
        Restart();
    }

    public void ShowMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(menuScene);
    }

    // ================================================================ scoring

    public void OnPaddleHit(bool atTopSpeed)
    {
        if (!playing) return;
        rally++;
        bestRally = Mathf.Max(bestRally, rally);
        if (atTopSpeed) reachedTopSpeed = true;
    }

    public void OnGoal(Goal goal)
    {
        if (!playing) return;

        goal.conceded++;
        Play(goalSound);
        Settings.Vibrate();

        if (goal.conceded >= limit)
        {
            // Out: close the goal with a wall and remove the paddles
            if (goal.barrier != null) goal.barrier.SetActive(true);
            if (goals.Length > 2)
                foreach (Paddle p in goal.paddles) p.gameObject.SetActive(false);
        }

        UpdateLabels();

        Goal winner = null;
        int alive = 0;
        foreach (Goal g in goals)
            if (g.conceded < limit) { alive++; winner = g; }

        if (alive <= 1) GameOver(winner);
        else Serve();
    }

    void UpdateLabels()
    {
        for (int i = 0; i < goals.Length; i++)
        {
            Goal g = goals[i];
            if (g.label == null) continue;

            // 2 sides: show points scored (= goals the other side let in).
            // 4 sides: show lives left.
            g.label.text = goals.Length == 2
                ? goals[1 - i].conceded.ToString()
                : Mathf.Max(0, limit - g.conceded).ToString();
        }
    }

    void GameOver(Goal winner)
    {
        playing = false;
        StopServe();
        if (abilities != null) abilities.Stop();
        ball.ResetBall();
        Play(winSound);

        if (mode == Mode.OnePlayer)
            winnerText.text = winner == versusGoals[0] ? "YOU WIN!" : "CPU WINS";
        else
            winnerText.text = winner.sideName + " WINS!";
        winnerText.color = winner.color;
        int coinsBefore = Progress.Coins;
        rewardText.text = GiveRewards(winner);

        gameOverPanel.SetActive(true);
        if (rewardCoins != null) rewardCoins.CountFrom(coinsBefore);
    }

    // Coins + achievements at the end of a match. Returns the text to show.
    string GiveRewards(Goal winner)
    {
        bool solo = mode == Mode.OnePlayer;
        bool soloWin = solo && winner == versusGoals[0];
        int coins = solo ? (soloWin ? winCoins[Settings.Difficulty] : loseCoins) : multiplayerCoins;
        Progress.AddCoins(coins);
        Progress.RecordMatch();

        var unlocked = new System.Collections.Generic.List<string>();
        void Check(bool earned, string id)
        {
            if (earned && Progress.UnlockAchievement(id))
                unlocked.Add(Achievements.Get(id).title.ToUpper());
        }

        Check(soloWin, "first_win");
        Check(soloWin && Settings.Difficulty == 2, "hard_win");
        Check(soloWin && versusGoals[0].conceded == 0, "flawless");
        Check(bestRally >= 10, "rally_10");
        Check(bestRally >= 25, "rally_25");
        Check(reachedTopSpeed, "max_speed");
        Check(mode == Mode.TwoVsTwo, "teamwork");
        Check(mode == Mode.FourPlayers, "party");
        Check(Progress.MatchesPlayed >= 25, "veteran");
        Check(Progress.TotalEarned >= 1000, "rich");

        // A small faded header, then one achievement per line
        if (unlocked.Count == 0) return "";
        string header = unlocked.Count == 1 ? "NEW ACHIEVEMENT" : "NEW ACHIEVEMENTS";
        return "<size=70%><alpha=#99>" + header + "</size><alpha=#FF>\n" + string.Join("\n", unlocked);
    }

    // ================================================================ serving

    void Serve()
    {
        StopServe();
        serveRoutine = StartCoroutine(ServeAfterDelay());
    }

    void StopServe()
    {
        if (serveRoutine != null) StopCoroutine(serveRoutine);
        serveRoutine = null;
    }

    IEnumerator ServeAfterDelay()
    {
        ball.ResetBall();
        rally = 0;
        yield return new WaitForSeconds(serveDelay);

        // Serve towards a random side that is still in, slightly angled
        Goal target;
        do target = goals[Random.Range(0, goals.Length)];
        while (target.conceded >= limit);

        Vector2 dir = target.transform.position - ball.transform.position;
        dir = Quaternion.Euler(0f, 0f, Random.Range(-25f, 25f)) * dir;
        ball.Serve(dir);
        Play(serveSound);
        serveRoutine = null;
    }

    // ================================================================ helpers

    static void ResetPaddle(Paddle p, bool active)
    {
        p.gameObject.SetActive(active);
        if (active) p.ResetPaddle();
    }

    void ShowOnly(GameObject panel)
    {
        hudPanel.SetActive(panel == hudPanel);
        pausePanel.SetActive(false);
        gameOverPanel.SetActive(false);
    }

    void Play(AudioClip clip)
    {
        if (sfx != null && clip != null) sfx.PlayOneShot(clip);
    }
}
