using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Runs a match. Every mode uses the same rule: a side that lets in
// `limit` goals is out, and the last side left wins.
//   1 Player  - you vs CPU, first to "points to win" (Settings)
//   2 Players - two people, same rule
//   2 vs 2    - doubles: each team has a top and a bottom paddle
//   4 Players - square arena, everyone has `lives`
public class GameManager : MonoBehaviour
{
    public enum Mode { OnePlayer, TwoPlayers, TwoVsTwo, FourPlayers, Tournament }

    // One CPU opponent in the tournament ladder (edit them on the GameManager)
    [System.Serializable]
    public class CpuRival
    {
        public string name = "RIVAL";
        public Color color = Color.white;
        [Tooltip("How fast the paddle moves")]
        public float speed = 5f;
        [Tooltip("Seconds between decisions (lower = sharper)")]
        public float reaction = 0.2f;
        [Tooltip("Aim error (above about 1.2 it can miss)")]
        public float error = 1f;
        [Tooltip("0 = plays it straight, 0.8 = always goes for steep edge shots")]
        [Range(0f, 0.8f)] public float edgeAim;
        [Tooltip("How much faster the ball gets per hit (normal is 0.4)")]
        public float ballSpeedUp = 0.4f;
    }

    // Which tournament round is being played (0 = first). Set by the main menu.
    public static int TournamentRound;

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
    public Vector2 versusView = new Vector2(18f, 11.4f);
    public Vector2 fourPlayerView = new Vector2(12f, 11.4f);

    [Header("CPU difficulty (Easy, Normal, Hard)")]
    [Tooltip("How fast the CPU paddle moves")]
    public float[] cpuSpeed = { 3.5f, 5.5f, 8f };
    [Tooltip("Seconds between CPU decisions")]
    public float[] cpuReaction = { 0.35f, 0.2f, 0.1f };
    [Tooltip("Aim error per shot. Above about 1.2 the CPU sometimes misses completely")]
    public float[] cpuError = { 1.7f, 1.3f, 0.6f };

    [Header("Tournament")]
    [Tooltip("The CPU rivals, in order. Beat them all in a row to become champion")]
    public CpuRival[] rivals;
    [Tooltip("Points to win each tournament match")]
    public int tournamentPoints = 5;
    [Tooltip("Coins for winning each round (the last one is for winning the tournament)")]
    public int[] tournamentCoins = { 40, 60, 80, 120, 300 };
    [Tooltip("Label of the game-over PLAY AGAIN button (says NEXT ROUND in the tournament)")]
    public TMP_Text playAgainLabel;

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
    [Tooltip("Loading canvas: covers the scene while it opens and while the menu loads")]
    public MainMenu.LoadingScreen loading;
    public GameObject hudPanel;
    public GameObject pausePanel;
    public GameObject gameOverPanel;
    public TMP_Text winnerText;
    public TMP_Text rewardText;
    [Tooltip("Counts up the coins won, on the game-over screen")]
    public CoinCounter rewardCoins;

    [Header("Coach (game-over tips)")]
    [Tooltip("Tip strip on the game-over screen. Hidden when there is nothing to say")]
    public GameObject coachTip;
    public TMP_Text coachText;
    [Tooltip("Pop-up over the game-over screen that suggests a settings change and takes the player to Settings")]
    public GameObject coachPopup;
    public TMP_Text coachPopupTitle;
    public TMP_Text coachPopupText;
    [Tooltip("Seconds after the game-over screen before the coach pop-up shows")]
    public float coachPopupDelay = 1.2f;
    [Tooltip("Losses in a row (vs the CPU) before the coach suggests an easier difficulty")]
    public int lossesBeforeEasier = 2;
    [Tooltip("Wins in a row before the coach suggests a harder difficulty")]
    public int winsBeforeHarder = 2;
    [Tooltip("Gameplay advice, shown one at a time after losses on the easiest setting")]
    [TextArea] public string[] playTips =
    {
        "Hit the ball with the <color=#FAC233>EDGE</color> of your paddle to send it at a steep angle.",
        "Drift back to the <color=#FAC233>MIDDLE</color> after each hit, so every shot is in reach.",
        "Watch the ball, not your paddle. Move early, then make small corrections.",
        "Long rallies speed the ball up. Angle shots away from the CPU to end them sooner.",
    };

    [Header("Best scores (beating the CPU)")]
    [Tooltip("Match clock on the HUD, 1 Player only")]
    public TMP_Text timerLabel;
    [Tooltip("Pops up after a win that makes the board, to ask for the player's name")]
    public GameObject bestTimePanel;
    public TMP_Text bestTimeText;
    public TMP_InputField nameInput;

    [Header("Game feel")]
    [Tooltip("Full-screen flash when a goal is scored")]
    public Image goalFlash;
    [Tooltip("Seconds the action freezes on a top-speed hit / on a goal")]
    public float hitStopSmash = 0.04f;
    public float hitStopGoal = 0.08f;
    [Tooltip("Camera shake strength (world units) on a top-speed hit / on a goal")]
    public float shakeSmash = 0.12f;
    public float shakeGoal = 0.3f;

    [Header("Serve")]
    [Tooltip("3, 2, 1, GO! before the first serve of a match")]
    public TMP_Text countdownLabel;
    [Tooltip("Shows where the next serve is going")]
    public SpriteRenderer serveArrow;

    [Header("Music")]
    public AudioSource music;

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
    float matchTime;     // seconds played this match (pauses don't count)
    float flash;         // goal flash strength, fades to 0
    float countdownPop;  // countdown number "pop", fades to 0
    const float HitStopScale = 0.05f;
    int maxDeficit;              // furthest behind the CPU this match (for Comeback Kid)
    bool nextRound;              // tournament: PLAY AGAIN moves on to the next rival
    Color cpuColor;
    float normalSpeedUp;
    MainMenu.Guide coachGuide;   // which Settings row the coach pop-up leads to
    Coroutine coachRoutine;

    // Playing against the computer: 1 Player or a tournament match
    bool VsCpu => mode == Mode.OnePlayer || mode == Mode.Tournament;
    CpuRival Rival => rivals[Mathf.Clamp(TournamentRound, 0, rivals.Length - 1)];
    bool LastRound => TournamentRound >= rivals.Length - 1;

    void Awake()
    {
        Instance = this;
        playerOneColor = singlesPaddles[0].color;
        cpuColor = cpuPaddle.color;
        normalSpeedUp = ball.speedUpPerHit;
    }

    // The mode was picked in the MainMenu scene (1 Player if Game is played directly)
    void Start()
    {
        StartCoroutine(MainMenu.Reveal(loading));
        Progress.StartAccount();
        if (music != null)
        {
            music.volume = Settings.MusicVolume;
            if (!music.isPlaying) music.Play();
        }
        StartMode((int)MainMenu.SelectedMode);
    }

    // ================================================================ buttons

    public void StartMode(int modeIndex)
    {
        mode = (Mode)modeIndex;

        bool four = mode == Mode.FourPlayers;
        versusArena.SetActive(!four);
        fourPlayerArena.SetActive(four);
        goals = four ? fourPlayerGoals : versusGoals;
        bool tournament = mode == Mode.Tournament && rivals != null && rivals.Length > 0;
        if (mode == Mode.Tournament && !tournament) mode = Mode.OnePlayer; // no rivals set up
        limit = four ? lives : tournament ? tournamentPoints : Settings.PointsToWin;
        cameraFit.view = four ? fourPlayerView : versusView;

        cpuPaddle.isCpu = VsCpu;
        if (tournament)
        {
            // This round's rival: their own speed, accuracy, style and colour
            CpuRival r = Rival;
            cpuPaddle.cpuSpeed = r.speed;
            cpuPaddle.cpuReaction = r.reaction;
            cpuPaddle.cpuError = r.error;
            cpuPaddle.cpuEdgeAim = r.edgeAim;
            ball.speedUpPerHit = r.ballSpeedUp;
            cpuPaddle.SetColor(r.color);
        }
        else
        {
            int d = Settings.Difficulty;
            cpuPaddle.cpuSpeed = cpuSpeed[d];
            cpuPaddle.cpuReaction = cpuReaction[d];
            cpuPaddle.cpuError = cpuError[d];
            cpuPaddle.cpuEdgeAim = 0f;
            ball.speedUpPerHit = normalSpeedUp;
            cpuPaddle.SetColor(cpuColor);
        }

        // Your skin colours your paddle when you play the CPU
        bool skinned = VsCpu && cosmetics != null;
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
        matchTime = 0f;
        maxDeficit = 0;
        if (timerLabel != null)
        {
            timerLabel.gameObject.SetActive(VsCpu);
            timerLabel.text = Progress.FormatTime(0f);
        }
        ShowTouchHints();
        if (abilities != null)
        {
            abilities.Stop();
            if (Settings.Abilities) abilities.Begin(goals, mode == Mode.FourPlayers);
        }
        UpdateLabels();
        Serve(countdown: true);
    }

    // First match of each mode: show every human player where to drag
    void ShowTouchHints()
    {
        string key = "hint_" + mode;
        bool first = PlayerPrefs.GetInt(key, 0) == 0;
        if (first) { PlayerPrefs.SetInt(key, 1); PlayerPrefs.Save(); }

        foreach (Goal g in goals)
            foreach (Paddle p in g.paddles)
                if (p.gameObject.activeSelf) p.ShowHint(first, upright: VsCpu);
    }

    public void Pause()
    {
        if (!playing) return;
        Play(clickSound);
        Time.timeScale = 0f;
        pausePanel.SetActive(true);
    }

    void Update()
    {
        // Match clock (Time.deltaTime is 0 while paused)
        if (playing)
        {
            matchTime += Time.deltaTime;
            if (timerLabel != null && VsCpu) timerLabel.text = Progress.FormatTime(matchTime);
        }

        // Goal flash fades out (real time, so it fades even during a hit-stop)
        if (goalFlash != null && flash > 0f)
        {
            flash = Mathf.MoveTowards(flash, 0f, Time.unscaledDeltaTime * 3f);
            goalFlash.color = new Color(goalFlash.color.r, goalFlash.color.g, goalFlash.color.b, flash * 0.35f);
            goalFlash.enabled = flash > 0f;
        }

        // Countdown numbers pop in, serve arrow pulses
        if (countdownLabel != null && countdownLabel.gameObject.activeSelf)
        {
            countdownPop = Mathf.MoveTowards(countdownPop, 0f, Time.deltaTime * 2.5f);
            countdownLabel.transform.localScale = Vector3.one * (1f + 0.6f * countdownPop * countdownPop);
        }
        if (serveArrow != null && serveArrow.gameObject.activeSelf)
            serveArrow.transform.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(Time.time * 10f));

        // Android Back button (Escape on a keyboard): close the top window, pause or resume
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
        if (bestTimePanel != null && bestTimePanel.activeSelf) SkipBestTime();
        else if (coachPopup != null && coachPopup.activeSelf) CoachNotNow();
        else if (pausePanel.activeSelf) Resume();
        else if (gameOverPanel.activeSelf) ShowMenu();
        else Pause();
    }

    // The app went to the background (call, home button...): pause the match
    void OnApplicationPause(bool paused)
    {
        if (paused) Progress.UploadIfDirty();
        if (paused && !pausePanel.activeSelf) Pause();
    }

#if !UNITY_EDITOR
    // Phone gestures that don't close the app still take its focus: the
    // notification shade, the app-switch swipe, a system dialog. Pause then too.
    void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus && !pausePanel.activeSelf) Pause();
    }
#endif

    public void Resume()
    {
        Play(clickSound);
        pausePanel.SetActive(false);
        Time.timeScale = 1f;
    }

    public void RestartButton()
    {
        Play(clickSound);
        if (mode == Mode.Tournament)
        {
            // Next rival after a win, or back to round 1 after a loss / winning it all
            TournamentRound = nextRound ? TournamentRound + 1 : 0;
            StartMode((int)Mode.Tournament);
            return;
        }
        Restart();
    }

    public void ShowMenu()
    {
        StartCoroutine(MainMenu.LoadScene(loading, menuScene));
    }

    // ================================================================ scoring

    public void OnPaddleHit(Paddle paddle, bool atTopSpeed)
    {
        if (!playing) return;
        rally++;
        bestRally = Mathf.Max(bestRally, rally);
        if (paddle != null && !paddle.isCpu) Settings.Vibrate(Settings.Haptic.Light);
        if (atTopSpeed)
        {
            // A smash at top speed: a tiny freeze and shake
            reachedTopSpeed = true;
            CameraFit.Shake(shakeSmash);
            HitStop(hitStopSmash);
        }
    }

    // Freezes the action for a moment (real-time), so big hits land with weight
    void HitStop(float seconds)
    {
        if (seconds <= 0f || Time.timeScale != 1f) return; // paused or already frozen
        StartCoroutine(HitStopRoutine(seconds));
    }

    IEnumerator HitStopRoutine(float seconds)
    {
        Time.timeScale = HitStopScale;
        yield return new WaitForSecondsRealtime(seconds);
        if (Time.timeScale == HitStopScale) Time.timeScale = 1f; // unless the game was paused meanwhile
    }

    public void OnGoal(Goal goal)
    {
        if (!playing) return;

        goal.conceded++;
        Play(goalSound);
        Settings.Vibrate(Settings.Haptic.Strong);
        CameraFit.Shake(shakeGoal);
        HitStop(hitStopGoal);
        flash = 1f;
        if (goalFlash != null) goalFlash.enabled = true;

        if (goal.conceded >= limit)
        {
            // Out: close the goal with a wall and remove the paddles
            if (goal.barrier != null) goal.barrier.SetActive(true);
            if (goals.Length > 2)
                foreach (Paddle p in goal.paddles) p.gameObject.SetActive(false);
        }

        UpdateLabels();
        if (VsCpu) maxDeficit = Mathf.Max(maxDeficit, versusGoals[0].conceded - versusGoals[1].conceded);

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
            string text = goals.Length == 2
                ? goals[1 - i].conceded.ToString()
                : Mathf.Max(0, limit - g.conceded).ToString();
            if (g.label.text == text) continue;
            g.label.text = text;
            g.PopLabel(); // the number that changed bounces
        }
    }

    void GameOver(Goal winner)
    {
        playing = false;
        StopServe();
        if (abilities != null) abilities.Stop();
        ball.ResetBall();
        Play(winSound);

        bool cpuWin = VsCpu && winner == versusGoals[0];   // the human beat the computer
        nextRound = false;
        string again = "PLAY AGAIN";
        if (mode == Mode.Tournament)
        {
            if (cpuWin && !LastRound) { winnerText.text = "ROUND " + (TournamentRound + 1) + " WON!"; again = "NEXT ROUND"; nextRound = true; }
            else if (cpuWin) winnerText.text = "CHAMPION!";
            else { winnerText.text = "KNOCKED OUT!"; again = "TRY AGAIN"; }
            if (!nextRound) Progress.RecordTournament(cpuWin ? rivals.Length : TournamentRound, cpuWin);
        }
        else if (mode == Mode.OnePlayer)
            winnerText.text = cpuWin ? "YOU WIN!" : "CPU WINS";
        else
            winnerText.text = winner.sideName + " WINS!";
        winnerText.color = winner.color;
        if (playAgainLabel != null) playAgainLabel.text = again;
        int coinsBefore = Progress.Coins;
        rewardText.text = GiveRewards(winner);
        // A good enough win against the CPU goes on the Best Scores board
        bool soloWin = mode == Mode.OnePlayer && winner == versusGoals[0];
        bool newBest = soloWin && bestTimePanel != null &&
                       Progress.IsBestScore(Settings.Difficulty, Settings.PointsToWin, CpuPoints, matchTime);
        Coach(cpuWin, newBest);

        gameOverPanel.SetActive(true);
        if (rewardCoins != null) rewardCoins.CountFrom(coinsBefore);
        if (newBest) AskForName();
    }

    // ================================================================ best scores

    // Goals the CPU scored against the player this match
    int CpuPoints => versusGoals[0].conceded;

    string ScoreLine => Settings.PointsToWin + " - " + CpuPoints + "   " + Progress.FormatTime(matchTime);

    void AskForName()
    {
        bestTimeText.text = "NEW BEST SCORE!\n<color=#FFFFFF>" + ScoreLine + "</color>\n"
                          + "<size=40%><color=#AEB6C4>" + Settings.DifficultyNames[Settings.Difficulty]
                          + "  ·  FIRST TO " + Settings.PointsToWin + "</color>";
        nameInput.characterLimit = Progress.MaxNameLength;
        nameInput.text = Progress.PlayerName;
        bestTimePanel.SetActive(true);
    }

    // SAVE button: puts the name, score and time on the board
    public void SaveBestTime()
    {
        Play(clickSound);
        Progress.PlayerName = nameInput.text;
        int place = Progress.AddBestScore(Settings.Difficulty, Settings.PointsToWin, nameInput.text, CpuPoints, matchTime);
        bestTimePanel.SetActive(false);
        if (place > 0)
        {
            string line = "BEST SCORE #" + place + "  ·  " + ScoreLine;
            rewardText.text = rewardText.text == "" ? line : line + "\n" + rewardText.text;
        }
    }

    // SKIP button: nothing is saved
    public void SkipBestTime()
    {
        Play(clickSound);
        bestTimePanel.SetActive(false);
    }

    // ================================================================ coach

    // Guides the player after a match vs the CPU. Losing a lot -> a pop-up that
    // takes them to Settings to lower the difficulty (or shorten matches);
    // winning easily -> a pop-up to raise it; otherwise a gameplay tip in the
    // game-over window. Multiplayer matches get no tip.
    void Coach(bool won, bool bestScorePending)
    {
        if (coachTip == null) return;
        string tip = null;                 // strip text in the game-over window
        string title = null, popup = null; // pop-up (null = no pop-up)
        coachGuide = MainMenu.Guide.None;

        int d = Settings.Difficulty;
        int myGoals = versusGoals[1].conceded, cpuGoals = versusGoals[0].conceded;

        if (mode == Mode.OnePlayer)
        {
            // Streak: +N = N wins in a row, -N = N losses in a row
            int streak = PlayerPrefs.GetInt("coach_streak", 0);
            streak = won ? Mathf.Max(streak, 0) + 1 : Mathf.Min(streak, 0) - 1;
            PlayerPrefs.SetInt("coach_streak", streak);
            int losses = -streak, wins = streak;
            bool shutOut = !won && myGoals == 0;           // didn't score at all
            bool cruised = won && cpuGoals <= limit / 3;   // won by a mile

            if (!won && d > 0 && (losses >= lossesBeforeEasier || shutOut))
            {
                string easier = Settings.DifficultyNames[d - 1];
                title = "NEED A HAND?";
                popup = (losses >= 2 ? "That's " + losses + " losses in a row." : "The CPU didn't let you score!")
                      + " <color=#FAC233>" + Settings.DifficultyNames[d] + "</color> is tough.\n\n"
                      + "Go to <color=#FAC233>SETTINGS</color> and set the <color=#FAC233>CPU</color> to <color=#FAC233>" + easier + "</color> to practise.";
                tip = "Tip: lower the CPU difficulty in SETTINGS (MENU > SETTINGS > CPU).";
                coachGuide = MainMenu.Guide.Difficulty;
            }
            else if (!won && Settings.PointsIndex > 1 && losses >= lossesBeforeEasier)
            {
                title = "SHORTER GAMES?";
                popup = "Long matches are hard work.\n\nGo to <color=#FAC233>SETTINGS</color> and set <color=#FAC233>POINTS TO WIN</color> to <color=#FAC233>"
                      + Settings.PointOptions[0] + "</color> for quick games while you practise.";
                tip = "Tip: set POINTS TO WIN lower in SETTINGS for quicker games.";
                coachGuide = MainMenu.Guide.Points;
            }
            else if (!won && Settings.Abilities && Random.value < 0.4f)
                tip = "Grab the <color=#45B866>GREEN</color> power-ups and keep away from the <color=#E64D4D>RED</color> ones.";
            else if (!won && playTips != null && playTips.Length > 0)
                tip = "TIP: " + playTips[Mathf.Abs(losses - 1) % playTips.Length];
            else if (won && d < 2 && (wins >= winsBeforeHarder || cruised))
            {
                string harder = Settings.DifficultyNames[d + 1];
                title = "TOO EASY?";
                popup = (wins >= 2 ? wins + " wins in a row!" : "What a win!") + " You're ready for more.\n\n"
                      + "Go to <color=#FAC233>SETTINGS</color> and set the <color=#FAC233>CPU</color> to <color=#FAC233>" + harder + "</color>. Harder wins pay more coins!";
                tip = "Ready for more? Raise the CPU difficulty in SETTINGS.";
                coachGuide = MainMenu.Guide.Difficulty;
            }
            else if (won && d == 2 && wins >= winsBeforeHarder)
                tip = "You've mastered HARD! Take on the <color=#FAC233>TOURNAMENT</color> from the mode screen.";
        }
        else if (mode == Mode.Tournament && !won)
        {
            tip = TournamentRound == 0
                ? "Warm up in <color=#FAC233>1 PLAYER</color> first, then come back for the tournament."
                : "Each rival plays differently. Practise on <color=#FAC233>HARD</color> in 1 PLAYER to get ready for them.";
        }

        coachTip.SetActive(tip != null);
        if (tip != null) coachText.text = tip;

        // The name-entry window comes first after a record win; the strip says it then
        if (popup != null && coachPopup != null && !bestScorePending)
        {
            coachPopupTitle.text = title;
            coachPopupText.text = popup;
            coachRoutine = StartCoroutine(ShowCoachPopup());
        }
    }

    // Lets the result and coins sink in first
    IEnumerator ShowCoachPopup()
    {
        yield return new WaitForSecondsRealtime(coachPopupDelay);
        coachRoutine = null;
        if (gameOverPanel.activeSelf) coachPopup.SetActive(true);
    }

    // GO TO SETTINGS: back to the menu, which opens Settings and points at the row
    public void CoachGoToSettings()
    {
        Play(clickSound);
        MainMenu.PendingGuide = coachGuide;
        PlayerPrefs.SetInt("coach_streak", 0); // a fresh start once they've changed it
        coachPopup.SetActive(false);
        ShowMenu();
    }

    // NOT NOW: close it; it asks again only after another losing (or winning) streak
    public void CoachNotNow()
    {
        Play(clickSound);
        PlayerPrefs.SetInt("coach_streak", 0);
        coachPopup.SetActive(false);
    }

    void HideCoach()
    {
        if (coachRoutine != null) StopCoroutine(coachRoutine);
        coachRoutine = null;
        if (coachPopup != null) coachPopup.SetActive(false);
    }

    // Coins + achievements at the end of a match. Returns the text to show.
    string GiveRewards(Goal winner)
    {
        bool cpuWin = VsCpu && winner == versusGoals[0];
        bool onHard = mode == Mode.OnePlayer && Settings.Difficulty == 2;
        int cpuGoals = versusGoals[0].conceded, myGoals = versusGoals[1].conceded;

        int coins;
        if (mode == Mode.Tournament) coins = cpuWin ? tournamentCoins[Mathf.Min(TournamentRound, tournamentCoins.Length - 1)] : loseCoins;
        else if (mode == Mode.OnePlayer) coins = cpuWin ? winCoins[Settings.Difficulty] : loseCoins;
        else coins = multiplayerCoins;
        Progress.AddCoins(coins);
        Progress.RecordMatch();

        // Lifetime stats (Stats screen)
        if (VsCpu) Progress.RecordCpuMatch(cpuWin, mode == Mode.OnePlayer ? Settings.Difficulty : -1, matchTime, myGoals, cpuGoals);
        else Progress.RecordMultiplayerMatch();
        Progress.RecordRally(bestRally);

        var unlocked = new System.Collections.Generic.List<string>();
        void Check(bool earned, string id)
        {
            if (earned && Progress.UnlockAchievement(id))
                unlocked.Add(Achievements.Get(id).title.ToUpper());
        }

        Check(cpuWin, "first_win");
        Check(cpuWin && onHard, "hard_win");
        Check(cpuWin && cpuGoals == 0, "flawless");
        Check(bestRally >= 10, "rally_10");
        Check(bestRally >= 25, "rally_25");
        Check(reachedTopSpeed, "max_speed");
        Check(mode == Mode.TwoVsTwo, "teamwork");
        Check(mode == Mode.FourPlayers, "party");
        Check(Progress.MatchesPlayed >= 25, "veteran");
        Check(Progress.TotalEarned >= 1000, "rich");
        Check(Progress.CpuWins >= 25, "wins_25");
        Check(Progress.CpuWins >= 100, "wins_100");
        Check(Progress.CpuWinsOn(2) >= 10, "hard_10");
        Check(cpuWin && onHard && cpuGoals == 0, "flawless_hard");
        Check(cpuWin && matchTime < 60f, "speed_60");
        Check(cpuWin && onHard && matchTime < 120f, "speed_hard");
        Check(cpuWin && maxDeficit >= 2, "comeback");
        Check(cpuWin && mode == Mode.OnePlayer && limit >= 11, "long_game");
        Check(bestRally >= 50, "rally_50");
        Check(Progress.PowerUps >= 25, "powerups_25");
        Check(mode == Mode.FourPlayers && winner.conceded == 0, "clean_sweep");
        Check(Progress.MatchesPlayed >= 100, "matches_100");
        Check(Progress.TotalEarned >= 5000, "tycoon");
        Check(mode == Mode.Tournament && cpuWin && LastRound, "champion");

        // A small faded header, then one achievement per line
        if (unlocked.Count == 0) return "";
        string header = unlocked.Count == 1 ? "NEW ACHIEVEMENT" : "NEW ACHIEVEMENTS";
        return "<size=70%><alpha=#99>" + header + "</size><alpha=#FF>\n" + string.Join("\n", unlocked);
    }

    // ================================================================ serving

    // countdown: "3, 2, 1, GO!" first (the start of a match)
    void Serve(bool countdown = false)
    {
        StopServe();
        serveRoutine = StartCoroutine(ServeAfterDelay(countdown));
    }

    void StopServe()
    {
        if (serveRoutine != null) StopCoroutine(serveRoutine);
        serveRoutine = null;
        if (serveArrow != null) serveArrow.gameObject.SetActive(false);
        if (countdownLabel != null) countdownLabel.gameObject.SetActive(false);
    }

    IEnumerator ServeAfterDelay(bool countdown)
    {
        ball.ResetBall();
        rally = 0;

        // Serve towards a random side that is still in, slightly angled
        Goal target;
        do target = goals[Random.Range(0, goals.Length)];
        while (target.conceded >= limit);
        Vector2 dir = target.transform.position - ball.transform.position;
        dir = Quaternion.Euler(0f, 0f, Random.Range(-25f, 25f)) * dir;

        if (countdown && countdownLabel != null)
        {
            if (mode == Mode.Tournament)
            {
                ShowCountdown("<size=30%>ROUND " + (TournamentRound + 1) + " OF " + rivals.Length + "\n</size><size=50%>VS " + Rival.name + "</size>");
                yield return new WaitForSeconds(1.8f);
            }
            for (int n = 3; n >= 1; n--)
            {
                ShowCountdown(n.ToString());
                yield return new WaitForSeconds(0.6f);
            }
            ShowCountdown("GO!");
        }

        // The arrow shows where the ball is about to go
        if (serveArrow != null)
        {
            serveArrow.transform.position = (Vector2)ball.transform.position + dir.normalized * 0.9f;
            serveArrow.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            serveArrow.gameObject.SetActive(true);
        }
        yield return new WaitForSeconds(serveDelay);

        if (serveArrow != null) serveArrow.gameObject.SetActive(false);
        if (countdownLabel != null) countdownLabel.gameObject.SetActive(false);
        ball.Serve(dir);
        Play(serveSound);
        serveRoutine = null;
    }

    void ShowCountdown(string text)
    {
        countdownLabel.text = text;
        countdownLabel.gameObject.SetActive(true);
        countdownPop = 1f;
        Play(clickSound);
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
        if (bestTimePanel != null) bestTimePanel.SetActive(false);
        HideCoach();
    }

    void Play(AudioClip clip)
    {
        if (sfx != null && clip != null) sfx.PlayOneShot(clip);
    }
}
