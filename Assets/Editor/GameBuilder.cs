using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// One-time setup tool: menu "Tools > Paddle Clash > Build Game".
// It creates the prefabs (Paddle, Ball, Wall, Goal) and the Game scene with
// every object placed, wired and coloured. After that, everything is plain
// objects you edit in the Inspector — this file is not used by the game and
// can be deleted once you are happy with the scene.
public static partial class GameBuilder
{
    const string SpriteDir = "Assets/Art/Sprites/";
    const string ArtDir = "Assets/Art/";
    const string PrefabDir = "Assets/Prefabs/";
    const string ScenePath = "Assets/Scenes/Game.unity";
    const string MenuScenePath = "Assets/Scenes/MainMenu.unity";
    const string UnlitMatPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
    const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

    // Palette: solid, sporty colours (no neon)
    static readonly Color Blue = new Color(0.2f, 0.55f, 0.95f);
    static readonly Color Pink = new Color(0.93f, 0.3f, 0.5f);
    static readonly Color Green = new Color(0.27f, 0.72f, 0.4f);
    static readonly Color Orange = new Color(0.98f, 0.55f, 0.18f);
    static readonly Color SkyBlue = new Color(0.35f, 0.72f, 0.95f);
    static readonly Color Coral = new Color(0.95f, 0.45f, 0.4f);
    static readonly Color WallColor = new Color(0.93f, 0.94f, 0.96f);
    static readonly Color BarrierColor = new Color(0.55f, 0.58f, 0.65f);
    static readonly Color Gold = new Color(0.98f, 0.76f, 0.2f);
    static readonly Color GoodColor = new Color(0.27f, 0.72f, 0.4f);
    static readonly Color BadColor = new Color(0.9f, 0.3f, 0.3f);
    static readonly Color ShieldColor = new Color(0.27f, 0.72f, 0.4f, 0.95f);
    // UI
    static readonly Color Neutral = new Color(0.4f, 0.45f, 0.54f);       // Back / Quit / No buttons
    static readonly Color PanelColor = new Color(0.13f, 0.16f, 0.22f);   // pop-up windows (solid)
    static readonly Color ScreenColor = new Color(0.09f, 0.11f, 0.15f);  // full-screen pages (solid)
    static readonly Color Dim = new Color(0.03f, 0.04f, 0.07f, 0.82f);   // behind pop-ups
    static readonly Color DarkText = new Color(0.1f, 0.12f, 0.17f);

    // Sorting orders (back to front)
    const int OrderBackground = -100, OrderDecor = -40, OrderLabel = -30, OrderWall = 2,
              OrderPaddleGlow = 4, OrderPaddle = 5, OrderPowerUp = 6, OrderBallGlow = 8, OrderTrail = 9, OrderBall = 10, OrderSparks = 20;

    static Material unlit;
    static TMP_FontAsset font;
    static readonly List<GameObject> instances = new List<GameObject>();
    // Recoloured by the equipped theme
    static readonly List<SpriteRenderer> themeWalls = new List<SpriteRenderer>();
    static readonly List<SpriteRenderer> themeDecor = new List<SpriteRenderer>();
    static readonly List<SpriteRenderer> themeGlows = new List<SpriteRenderer>();

    // Sprites
    static Sprite sPaddle, sPaddleGlow, sBall, sGlow, sWall, sDash, sRing, sGoalGlow, sSpark, sBackground,
                  sButton, sPanel, sPanelOutline, sPause, sPowerUp, sCoin, sArrow;

    [MenuItem("Tools/Paddle Clash/Build Game")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        instances.Clear();
        themeWalls.Clear();
        themeDecor.Clear();
        themeGlows.Clear();
        unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitMatPath);
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

        ImportSprites();
        EnsureFolder("Assets", "Prefabs");
        EnsureFolder("Assets", "Scenes");
        CosmeticCatalog catalog = CreateCatalog();

        // ---------- prefabs
        GameObject paddlePrefab = BuildPaddlePrefab();
        GameObject ballPrefab = BuildBallPrefab();
        GameObject wallPrefab = BuildWallPrefab();
        GameObject goalPrefab = BuildGoalPrefab();
        PowerUp[] powerUpPrefabs = BuildPowerUpPrefabs();

        // ---------- scene
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Camera cam = BuildCamera();
        Volume postFx = BuildPostFX();

        SpriteRenderer bg = MakeSprite("Background", null, sBackground, Color.white, OrderBackground);
        bg.transform.position = Vector3.zero;

        Ball ball = Spawn(ballPrefab, null, "Ball", Vector2.zero, 0f).GetComponent<Ball>();

        GameManager gm = new GameObject("GameManager").AddComponent<GameManager>();
        gm.ball = ball;
        gm.cameraFit = cam.GetComponent<CameraFit>();
        gm.sfx = gm.gameObject.AddComponent<AudioSource>();
        gm.sfx.playOnAwake = false;
        gm.clickSound = Sound("click");
        gm.serveSound = Sound("serve");
        gm.goalSound = Sound("goal");
        gm.winSound = Sound("win");
        gm.music = MusicPlayer(gm.transform, "game_music");
        gm.rivals = new[]
        {
            Rival("ROOKIE REX", new Color(0.55f, 0.78f, 0.35f), 3.8f, 0.32f, 1.5f, 0f, 0.35f),   // slow, forgiving
            Rival("STEADY SAM", new Color(0.35f, 0.7f, 0.95f), 5.5f, 0.2f, 1.2f, 0f, 0.4f),      // solid all-rounder
            Rival("SPIN QUEEN", new Color(0.78f, 0.45f, 0.95f), 6f, 0.18f, 0.9f, 0.6f, 0.4f),    // steep edge shots
            Rival("BLITZ", new Color(0.98f, 0.55f, 0.18f), 7.5f, 0.12f, 1f, 0.2f, 0.65f),        // fast, rallies speed up quickly
            Rival("THE WALL", new Color(0.93f, 0.3f, 0.35f), 8.5f, 0.08f, 0.5f, 0.35f, 0.5f),    // the final boss
        };

        // Arrow that shows where the next serve goes
        SpriteRenderer arrow = MakeSprite("Serve Arrow", null, sArrow, new Color(1f, 1f, 1f, 0.9f), OrderBall - 1);
        arrow.transform.localScale = Vector3.one * 0.7f;
        arrow.gameObject.SetActive(false);
        gm.serveArrow = arrow;

        // Abilities mode: drops the power-up prefabs on the table
        Abilities abilities = new GameObject("Abilities (power-ups)").AddComponent<Abilities>();
        abilities.powerUps = powerUpPrefabs;
        abilities.sfx = gm.sfx;
        abilities.goodSound = Sound("powerup_good");
        abilities.badSound = Sound("powerup_bad");
        gm.abilities = abilities;

        BuildVersusArena(gm, paddlePrefab, wallPrefab, goalPrefab);
        BuildFourPlayerArena(gm, paddlePrefab, wallPrefab, goalPrefab);
        BuildUI(gm);
        gm.loading = BuildLoadingScreen();

        // Equipped skin + theme
        CosmeticApplier looks = gm.gameObject.AddComponent<CosmeticApplier>();
        looks.catalog = catalog;
        looks.cam = cam;
        looks.background = bg;
        looks.walls = themeWalls.ToArray();
        looks.decor = themeDecor.ToArray();
        themeGlows.Add(ball.glow);
        looks.glows = themeGlows.ToArray();
        looks.postFx = postFx;
        looks.ball = ball;
        gm.cosmetics = looks;

        // Make sure edits on prefab instances are saved as overrides
        foreach (GameObject go in instances)
            foreach (Component c in go.GetComponentsInChildren<Component>(true))
                PrefabUtility.RecordPrefabInstancePropertyModifications(c);

        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
        SetBuildScenes();

        SetLandscape();

        AssetDatabase.SaveAssets();
        Debug.Log("Paddle Clash: built prefabs in " + PrefabDir + " and scene " + ScenePath + ". Press Play!");
    }

    // ==================================================================== arenas

    // Builds the Game scene, then the MainMenu scene.
    [MenuItem("Tools/Paddle Clash/Build Everything")]
    public static void BuildAll()
    {
        Build();
        BuildMainMenu();
    }

    // Left/right court used by 1 Player, 2 Players and 2 vs 2.
    static void BuildVersusArena(GameManager gm, GameObject paddlePrefab, GameObject wallPrefab, GameObject goalPrefab)
    {
        const float halfW = 8f, halfH = 4.5f;
        Transform arena = new GameObject("Arena 1v1 + 2v2").transform;
        gm.versusArena = arena.gameObject;

        // Decoration
        SpriteRenderer dash = MakeSprite("Centre Line", arena, sDash, WithAlpha(WallColor, 0.6f), OrderDecor);
        dash.drawMode = SpriteDrawMode.Tiled;
        dash.size = new Vector2(0.2f, halfH * 2f);
        SpriteRenderer ring = MakeSprite("Centre Ring", arena, sRing, WithAlpha(WallColor, 0.5f), OrderDecor);
        ring.transform.localScale = Vector3.one * 0.6f;
        themeDecor.Add(dash);
        themeDecor.Add(ring);
        GoalGlow(arena, "Left Glow", Blue, new Vector2(-halfW + 0.75f, 0f), 0f, new Vector2(1.5f, halfH));
        GoalGlow(arena, "Right Glow", Pink, new Vector2(halfW - 0.75f, 0f), 180f, new Vector2(1.5f, halfH));

        // Walls
        Wall(wallPrefab, arena, "Wall Top", new Vector2(0f, halfH + 0.25f), new Vector2(halfW * 2f + 1.4f, 0.5f), WallColor);
        Wall(wallPrefab, arena, "Wall Bottom", new Vector2(0f, -halfH - 0.25f), new Vector2(halfW * 2f + 1.4f, 0.5f), WallColor);

        // Singles (1 Player, 2 Players): one paddle per side, full height
        Transform singles = new GameObject("Singles Paddles").transform;
        singles.SetParent(arena, false);
        float range = halfH - 1f;
        Paddle p1 = MakePaddle(paddlePrefab, singles, "P1 Blue", new Vector2(-7.3f, 0f), -90f, Blue, range, 3f, 1.2f);
        Paddle p2 = MakePaddle(paddlePrefab, singles, "P2 Pink", new Vector2(7.3f, 0f), 90f, Pink, range, 3f, 1.2f);
        gm.singlesPaddles = new[] { p1, p2 };
        gm.cpuPaddle = p2;

        // Doubles (2 vs 2): each team splits its goal line into a top half and a
        // bottom half, one player each - four thumbs, four screen corners.
        Transform doubles = new GameObject("Doubles Paddles (2 vs 2)").transform;
        doubles.SetParent(arena, false);
        float laneCentre = halfH * 0.5f;            // 2.25: middle of each half
        float halfRange = laneCentre - 1f;          // paddle half length is 1
        Paddle d1 = MakePaddle(paddlePrefab, doubles, "Blue Top", new Vector2(-7.3f, laneCentre), -90f, Blue, halfRange, 3f, 1.2f);
        Paddle d2 = MakePaddle(paddlePrefab, doubles, "Blue Bottom", new Vector2(-7.3f, -laneCentre), -90f, SkyBlue, halfRange, 3f, 1.2f);
        Paddle d3 = MakePaddle(paddlePrefab, doubles, "Pink Top", new Vector2(7.3f, laneCentre), 90f, Pink, halfRange, 3f, 1.2f);
        Paddle d4 = MakePaddle(paddlePrefab, doubles, "Pink Bottom", new Vector2(7.3f, -laneCentre), 90f, Coral, halfRange, 3f, 1.2f);
        gm.doublesPaddles = new[] { d1, d2, d3, d4 };
        foreach (Paddle d in gm.doublesPaddles) d.gameObject.SetActive(false);

        // Score labels (small, near the top)
        TMP_Text leftLabel = WorldLabel(arena, "Left Score", new Vector2(-1.4f, 3.5f), 0f, WithAlpha(Blue, 0.85f), 12f);
        TMP_Text rightLabel = WorldLabel(arena, "Right Score", new Vector2(1.4f, 3.5f), 0f, WithAlpha(Pink, 0.85f), 12f);

        // Goals (behind each end)
        Goal left = MakeGoal(goalPrefab, arena, "Goal Left (Blue team)", new Vector2(-halfW - 0.8f, 0f), new Vector2(1f, 14f),
                             "BLUE", Blue, new[] { p1, d1, d2 }, leftLabel, null);
        Goal right = MakeGoal(goalPrefab, arena, "Goal Right (Pink team)", new Vector2(halfW + 0.8f, 0f), new Vector2(1f, 14f),
                              "PINK", Pink, new[] { p2, d3, d4 }, rightLabel, null);
        left.shield = Shield(wallPrefab, arena, new Vector2(-7.95f, 0f), new Vector2(0.25f, halfH * 2f));
        right.shield = Shield(wallPrefab, arena, new Vector2(7.95f, 0f), new Vector2(0.25f, halfH * 2f));
        gm.versusGoals = new[] { left, right };
    }

    // Square arena, one player per side.
    static void BuildFourPlayerArena(GameManager gm, GameObject paddlePrefab, GameObject wallPrefab, GameObject goalPrefab)
    {
        const float half = 4.5f, corner = 1.2f, lane = 4f;
        Transform arena = new GameObject("Arena 4 Players").transform;
        gm.fourPlayerArena = arena.gameObject;

        SpriteRenderer ring = MakeSprite("Centre Ring", arena, sRing, WithAlpha(WallColor, 0.5f), OrderDecor);
        ring.transform.localScale = Vector3.one * 0.75f;
        themeDecor.Add(ring);

        // Corner blocks
        for (int i = 0; i < 4; i++)
        {
            Vector2 pos = new Vector2(i % 2 == 0 ? -half : half, i < 2 ? -half : half);
            Wall(wallPrefab, arena, "Corner", pos, Vector2.one * corner, WallColor);
        }

        float inner = half - corner * 0.5f;           // 3.9: where the corner blocks start
        float range = inner - 1f;                     // paddle half length is 1

        // name, colour, facing rotation, direction from centre to this side
        var sides = new (string name, Color color, float rot, Vector2 outward)[]
        {
            ("BLUE", Blue, -90f, Vector2.left),
            ("PINK", Pink, 90f, Vector2.right),
            ("GREEN", Green, 180f, Vector2.up),
            ("ORANGE", Orange, 0f, Vector2.down),
        };

        var goals = new List<Goal>();
        foreach (var s in sides)
        {
            Transform side = new GameObject("Side " + s.name).transform;
            side.SetParent(arena, false);

            bool vertical = s.outward.x != 0f;
            Vector2 along = vertical ? new Vector2(0.6f, inner * 2f) : new Vector2(inner * 2f, 0.6f);

            GoalGlow(side, "Glow", s.color, s.outward * (half - 0.6f), s.rot + 90f, new Vector2(1.2f, inner));

            Paddle p = MakePaddle(paddlePrefab, side, "Paddle " + s.name, s.outward * lane, s.rot, s.color, range, 2.5f, 1f);

            GameObject barrier = Wall(wallPrefab, side, "Barrier (closes goal when out)", s.outward * (half + 0.15f),
                                      vertical ? new Vector2(0.3f, inner * 2f) : new Vector2(inner * 2f, 0.3f), BarrierColor);
            barrier.SetActive(false);

            TMP_Text label = WorldLabel(side, "Lives", s.outward * 2.5f, s.rot, WithAlpha(s.color, 0.85f), 9f);

            Vector2 goalSize = vertical ? new Vector2(0.6f, 12f) : new Vector2(12f, 0.6f);
            Goal goal = MakeGoal(goalPrefab, side, "Goal", s.outward * (half + 0.8f), goalSize,
                                 s.name, s.color, new[] { p }, label, barrier);
            goal.shield = Shield(wallPrefab, side, s.outward * half,
                                 vertical ? new Vector2(0.25f, inner * 2f) : new Vector2(inner * 2f, 0.25f));
            goals.Add(goal);
        }
        gm.fourPlayerGoals = goals.ToArray();

        arena.gameObject.SetActive(false);
    }

    // ==================================================================== UI

    static void BuildUI(GameManager gm)
    {
        Transform canvas = BuildCanvas();

        // ---- Goal flash: full screen, behind every window, off until a goal
        Image goalFlash = Panel("Goal Flash", canvas, new Color(1f, 1f, 1f, 0f)).GetComponent<Image>();
        goalFlash.raycastTarget = false;
        goalFlash.enabled = false;
        gm.goalFlash = goalFlash;

        // ---- In-game HUD (pause button)
        RectTransform hud = Panel("HUD", canvas, Color.clear);
        hud.GetComponent<Image>().raycastTarget = false;
        hud.gameObject.AddComponent<SafeArea>();
        gm.hudPanel = hud.gameObject;
        Button pause = MakeButton(hud, "Pause Button", "", Color.white, new Vector2(0f, 0f), new Vector2(96f, 96f));
        RectTransform pr = (RectTransform)pause.transform;
        pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 1f);
        pr.anchoredPosition = new Vector2(0f, -58f);
        Image icon = new GameObject("Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        icon.transform.SetParent(pause.transform, false);
        icon.sprite = sPause;
        icon.color = DarkText;
        icon.raycastTarget = false;
        ((RectTransform)icon.transform).sizeDelta = new Vector2(52f, 52f);
        UnityEventTools.AddPersistentListener(pause.onClick, gm.Pause);
        if (gm.abilities != null)
        {
            gm.abilities.messageLabel = MakeText(hud, "Power-up Message", "", 54, Color.white, new Vector2(0f, 250f), new Vector2(1400f, 80f));
            gm.abilities.messageLabel.raycastTarget = false;
        }

        // Serve countdown: 3, 2, 1, GO! in the middle of the screen
        gm.countdownLabel = MakeText(hud, "Countdown", "3", 200, Color.white, new Vector2(0f, 40f), new Vector2(700f, 280f));
        gm.countdownLabel.raycastTarget = false;
        gm.countdownLabel.gameObject.SetActive(false);

        // Match clock, top left (1 Player only: wins go on the Best Scores board)
        gm.timerLabel = MakeText(hud, "Match Timer", "00:00.0", 40, Color.white, Vector2.zero, new Vector2(280f, 60f));
        RectTransform tr = gm.timerLabel.rectTransform;
        tr.anchorMin = tr.anchorMax = tr.pivot = new Vector2(0f, 1f);
        tr.anchoredPosition = new Vector2(40f, -28f);
        gm.timerLabel.alignment = TextAlignmentOptions.Left;
        gm.timerLabel.raycastTarget = false;

        // ---- Pause
        RectTransform pausePanel = Panel("Pause", canvas, Dim);
        gm.pausePanel = pausePanel.gameObject;
        RectTransform pBox = Box(pausePanel, new Vector2(760f, 700f), Blue);
        MakeText(pBox, "Header", "PAUSED", 100, Blue, new Vector2(0f, 230f), new Vector2(700f, 140f));
        UnityEventTools.AddPersistentListener(MakeButton(pBox, "Resume", "RESUME", Blue, new Vector2(0f, 60f), new Vector2(520f, 130f)).onClick, gm.Resume);
        UnityEventTools.AddPersistentListener(MakeButton(pBox, "Restart", "RESTART", Green, new Vector2(0f, -100f), new Vector2(520f, 130f)).onClick, gm.RestartButton);
        UnityEventTools.AddPersistentListener(MakeButton(pBox, "Menu", "MENU", Pink, new Vector2(0f, -260f), new Vector2(520f, 130f)).onClick, gm.ShowMenu);

        // ---- Game over
        RectTransform over = Panel("Game Over", canvas, Dim);
        gm.gameOverPanel = over.gameObject;
        // Top to bottom: winner, coins won, achievements, the coach tip, then the
        // two buttons side by side, with clear gaps so nothing touches.
        RectTransform oBox = Box(over, new Vector2(900f, 960f), Pink);
        gm.winnerText = MakeText(oBox, "Winner", "BLUE WINS!", 100, Blue, new Vector2(0f, 350f), new Vector2(840f, 140f));
        gm.rewardCoins = CoinCounter(oBox, "Coins Won", new Vector2(0f, 220f), true, gm.sfx);
        gm.rewardText = MakeText(oBox, "Achievements", "", 34, Gold, new Vector2(0f, 85f), new Vector2(780f, 150f));
        gm.rewardText.textWrappingMode = TextWrappingModes.Normal;
        gm.rewardText.enableAutoSizing = true; // several achievements shrink to fit
        gm.rewardText.fontSizeMin = 22f;
        gm.rewardText.fontSizeMax = 34f;
        gm.rewardText.lineSpacing = 8f;
        gm.rewardText.overflowMode = TextOverflowModes.Ellipsis;
        BuildCoachTip(gm, oBox);
        Button again = MakeButton(oBox, "Play Again", "PLAY AGAIN", Green, new Vector2(-205f, -350f), new Vector2(380f, 120f));
        Button toMenu = MakeButton(oBox, "Menu", "MENU", Pink, new Vector2(205f, -350f), new Vector2(380f, 120f));
        again.GetComponentInChildren<TMP_Text>().fontSize = 52;
        gm.playAgainLabel = again.GetComponentInChildren<TMP_Text>();
        toMenu.GetComponentInChildren<TMP_Text>().fontSize = 52;
        UnityEventTools.AddPersistentListener(again.onClick, gm.RestartButton);
        UnityEventTools.AddPersistentListener(toMenu.onClick, gm.ShowMenu);

        // ---- New best score: asks for a name, on top of the game-over window
        RectTransform best = Panel("New Best Time", canvas, Dim);
        gm.bestTimePanel = best.gameObject;
        RectTransform bBox = Box(best, new Vector2(900f, 640f), Gold);
        gm.bestTimeText = MakeText(bBox, "Time", "NEW BEST SCORE!", 64, Gold, new Vector2(0f, 175f), new Vector2(840f, 240f));
        gm.bestTimeText.lineSpacing = -8f;
        gm.nameInput = NameField(bBox, new Vector2(0f, -45f), new Vector2(680f, 110f));
        Button save = MakeButton(bBox, "Save", "SAVE", Green, new Vector2(-190f, -220f), new Vector2(340f, 110f));
        Button skip = MakeButton(bBox, "Skip", "SKIP", Neutral, new Vector2(190f, -220f), new Vector2(340f, 110f));
        save.GetComponentInChildren<TMP_Text>().fontSize = 50;
        skip.GetComponentInChildren<TMP_Text>().fontSize = 50;
        UnityEventTools.AddPersistentListener(save.onClick, gm.SaveBestTime);
        BuildCoachPopup(gm, canvas);
        UnityEventTools.AddPersistentListener(skip.onClick, gm.SkipBestTime);

        hud.gameObject.SetActive(false);
        pausePanel.gameObject.SetActive(false);
        over.gameObject.SetActive(false);
        best.gameObject.SetActive(false);
    }

    static Transform BuildCanvas()
    {
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        GameObject canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        // Expand: the whole 1920x1080 layout always fits, on any screen shape
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        return canvasGo.transform;
    }

    // Loading screen (both scenes): solid dark page with the title, a mini
    // table where a ball rallies between a blue and a pink paddle, and a
    // progress bar. Saved hidden so it doesn't cover the scene while editing;
    // MainMenu.Reveal / LoadScene show it when the game runs.
    static MainMenu.LoadingScreen BuildLoadingScreen()
    {
        GameObject canvasGo = new GameObject("Loading", typeof(Canvas), typeof(CanvasScaler),
                                             typeof(GraphicRaycaster), typeof(CanvasGroup));
        Canvas c = canvasGo.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 100; // above every other canvas
        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        Transform screen = canvasGo.transform;

        Panel("Background", screen, ScreenColor);
        MakeText(screen, "Title", "PADDLE CLASH", 130, Color.white, new Vector2(0f, 310f), new Vector2(1400f, 180f));
        MakeText(screen, "Subtitle", "ARCADE TABLE TENNIS", 36, Gold, new Vector2(0f, 205f), new Vector2(1400f, 56f));

        // Mini table
        RectTransform table = Box(screen, new Vector2(760f, 300f), WallColor);
        table.name = "Table";
        table.anchoredPosition = new Vector2(0f, -20f);
        table.GetComponent<Image>().color = new Color(0.16f, 0.42f, 0.74f);
        Image line = new GameObject("Centre Line", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        line.transform.SetParent(table, false);
        line.rectTransform.sizeDelta = new Vector2(6f, 260f);
        line.color = WallColor;

        Image LoadingSprite(string name, Sprite sprite, Color color, Vector2 pos, Vector2 size)
        {
            Image img = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img.transform.SetParent(table, false);
            img.sprite = sprite;
            img.color = color;
            img.rectTransform.anchoredPosition = pos;
            img.rectTransform.sizeDelta = size;
            img.raycastTarget = false;
            return img;
        }
        LoadingSprite("Blue Paddle", sPaddle, Blue, new Vector2(-325f, 0f), new Vector2(28f, 116f));
        LoadingSprite("Pink Paddle", sPaddle, Pink, new Vector2(325f, 0f), new Vector2(28f, 116f));
        Image ball = LoadingSprite("Ball", sBall, Color.white, Vector2.zero, new Vector2(36f, 36f));

        // Progress bar
        RectTransform track = new GameObject("Progress Bar", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        track.SetParent(screen, false);
        track.anchoredPosition = new Vector2(0f, -235f);
        track.sizeDelta = new Vector2(760f, 34f);
        Image trackImg = track.GetComponent<Image>();
        trackImg.sprite = sPanel;
        trackImg.type = Image.Type.Sliced;
        trackImg.color = new Color(0.2f, 0.24f, 0.31f);
        Image fill = new GameObject("Fill", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        fill.transform.SetParent(track, false);
        fill.rectTransform.anchorMin = Vector2.zero;
        fill.rectTransform.anchorMax = Vector2.one;
        fill.rectTransform.offsetMin = new Vector2(5f, 5f);
        fill.rectTransform.offsetMax = new Vector2(-5f, -5f);
        fill.sprite = sPanel;
        fill.color = Gold;
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillAmount = 0f;

        MakeText(screen, "Label", "LOADING", 44, Color.white, new Vector2(0f, -305f), new Vector2(700f, 70f));

        canvasGo.SetActive(false);
        return new MainMenu.LoadingScreen
        {
            group = canvasGo.GetComponent<CanvasGroup>(),
            bar = fill,
            ball = ball.rectTransform,
            rallyWidth = 290f,
        };
    }

    static void ModeButton(MainMenu menu, Transform parent, string title, string sub, int mode, Color color, Vector2 pos,
                           string screenTag, bool bigScreen)
    {
        string label = title + "\n<size=55%><alpha=#AA>" + sub;
        Button b = MakeButton(parent, title, label, color, pos, new Vector2(640f, 170f));
        UnityEventTools.AddIntPersistentListener(b.onClick, menu.PlayMode, mode);

        // Screen tag on the button's top edge, right side: gold for big-screen modes
        Image tag = new GameObject("Screen Tag", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        tag.transform.SetParent(b.transform, false);
        tag.sprite = sButton;
        tag.type = Image.Type.Sliced;
        tag.color = bigScreen ? Gold : PanelColor;
        tag.raycastTarget = false;
        tag.rectTransform.anchorMin = tag.rectTransform.anchorMax = new Vector2(1f, 1f);
        tag.rectTransform.anchoredPosition = new Vector2(-165f, 0f);
        tag.rectTransform.sizeDelta = new Vector2(270f, 46f);
        TMP_Text t = MakeText(tag.rectTransform, "Label", screenTag, 24, bigScreen ? DarkText : Color.white, new Vector2(0f, 2f), new Vector2(260f, 46f));
        t.raycastTarget = false;
    }

    static SettingsPanel BuildSettingsPanel(Transform canvas, AudioClip click, AudioSource sfx, AudioSource music)
    {
        RectTransform panel = Panel("Settings", canvas, Dim);
        SettingsPanel s = panel.gameObject.AddComponent<SettingsPanel>();
        s.sfx = sfx;
        s.music = music;
        s.clickSound = click;

        RectTransform box = Box(panel, new Vector2(1000f, 1000f), SkyBlue);
        MakeText(box, "Header", "SETTINGS", 90, SkyBlue, new Vector2(0f, 400f), new Vector2(900f, 120f));

        Vector2 size = new Vector2(820f, 105f);
        Button sound = MakeButton(box, "Sound", "SOUND", Blue, new Vector2(0f, 262f), size);
        Button musicRow = MakeButton(box, "Music", "MUSIC", SkyBlue, new Vector2(0f, 137f), size);
        Button cpu = MakeButton(box, "CPU Difficulty", "CPU", Pink, new Vector2(0f, 12f), size);
        Button points = MakeButton(box, "Points To Win", "POINTS", Green, new Vector2(0f, -113f), size);
        Button vibration = MakeButton(box, "Vibration", "VIBRATION", Orange, new Vector2(0f, -238f), size);
        Button back = SmallButton(box, "Back", "BACK", Neutral, new Vector2(0f, -395f));

        s.soundLabel = RowLabel(sound);
        s.musicLabel = RowLabel(musicRow);
        UnityEventTools.AddPersistentListener(musicRow.onClick, s.CycleMusic);
        s.difficultyLabel = RowLabel(cpu);
        s.pointsLabel = RowLabel(points);
        s.vibrationLabel = RowLabel(vibration);

        UnityEventTools.AddPersistentListener(sound.onClick, s.CycleSound);
        UnityEventTools.AddPersistentListener(cpu.onClick, s.CycleDifficulty);
        UnityEventTools.AddPersistentListener(points.onClick, s.CyclePoints);
        UnityEventTools.AddPersistentListener(vibration.onClick, s.ToggleVibration);
        UnityEventTools.AddPersistentListener(back.onClick, s.Close);

        // Coach pointer: sits right of the row it points at (SettingsPanel.OpenGuided moves it)
        s.difficultyRow = (RectTransform)cpu.transform;
        s.pointsRow = (RectTransform)points.transform;
        RectTransform callout = new GameObject("Guide Pointer", typeof(RectTransform)).GetComponent<RectTransform>();
        callout.SetParent(box, false);
        callout.anchoredPosition = new Vector2(425f, 12f);
        callout.sizeDelta = new Vector2(460f, 130f);
        callout.pivot = new Vector2(0f, 0.5f);
        Image arrow = new GameObject("Arrow", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        arrow.transform.SetParent(callout, false);
        arrow.sprite = sArrow;
        arrow.preserveAspect = true;
        arrow.color = Gold;
        arrow.raycastTarget = false;
        arrow.rectTransform.anchorMin = arrow.rectTransform.anchorMax = arrow.rectTransform.pivot = new Vector2(0f, 0.5f);
        arrow.rectTransform.sizeDelta = new Vector2(70f, 70f);
        arrow.rectTransform.anchoredPosition = new Vector2(70f, 0f);
        arrow.rectTransform.localEulerAngles = new Vector3(0f, 0f, 180f); // the sprite points right; this points left
        Image bubble = new GameObject("Bubble", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        bubble.transform.SetParent(callout, false);
        bubble.sprite = sPanel;
        bubble.type = Image.Type.Sliced;
        bubble.color = Gold;
        bubble.raycastTarget = false;
        bubble.rectTransform.anchorMin = bubble.rectTransform.anchorMax = bubble.rectTransform.pivot = new Vector2(0f, 0.5f);
        bubble.rectTransform.anchoredPosition = new Vector2(80f, 0f);
        bubble.rectTransform.sizeDelta = new Vector2(380f, 130f);
        s.guideText = MakeText(bubble.rectTransform, "Text", "TAP HERE to change the CPU difficulty", 32, DarkText, Vector2.zero, new Vector2(340f, 116f));
        s.guideText.textWrappingMode = TextWrappingModes.Normal;
        s.guideText.enableAutoSizing = true;
        s.guideText.fontSizeMin = 22f;
        s.guideText.fontSizeMax = 32f;
        s.guideText.raycastTarget = false;
        s.guideCallout = callout;
        callout.gameObject.SetActive(false);
        if (s.onGuideDone == null) s.onGuideDone = new UnityEngine.Events.UnityEvent();

        panel.gameObject.SetActive(false);
        return s;
    }

    // Coin counter: styled like the game's other windows (solid slate panel with
    // a coloured border), the coin inside on the left, then the amount.
    // showChange adds a "+50" that fades out.
    static CoinCounter CoinCounter(Transform parent, string name, Vector2 pos, bool showChange, AudioSource sfx)
    {
        RectTransform plate = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        plate.SetParent(parent, false);
        plate.anchoredPosition = pos;
        plate.sizeDelta = new Vector2(160f, 92f); // CoinCounter resizes it to the number at runtime
        Image fill = plate.GetComponent<Image>();
        fill.sprite = sPanel;
        fill.type = Image.Type.Sliced;
        fill.color = PanelColor;
        fill.raycastTarget = false;

        Image border = new GameObject("Border", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        border.transform.SetParent(plate, false);
        border.rectTransform.anchorMin = Vector2.zero;
        border.rectTransform.anchorMax = Vector2.one;
        border.rectTransform.offsetMin = border.rectTransform.offsetMax = Vector2.zero;
        border.sprite = sPanelOutline;
        border.type = Image.Type.Sliced;
        border.color = Gold;
        border.raycastTarget = false;

        // The coin sits inside the panel, left of the number
        Image coin = new GameObject("Coin", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        coin.transform.SetParent(plate, false);
        coin.rectTransform.anchorMin = coin.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        coin.rectTransform.anchoredPosition = new Vector2(50f, 0f);
        coin.rectTransform.sizeDelta = new Vector2(60f, 60f);
        coin.sprite = sCoin;
        coin.preserveAspect = true;
        coin.raycastTarget = false;

        // The number starts just right of the coin; CoinCounter sizes its box
        // and the plate to fit, so the plate is only as long as the number
        TMP_Text amount = MakeText(plate, "Amount", "0", 54, Color.white, Vector2.zero, new Vector2(60f, 80f));
        amount.rectTransform.anchorMin = amount.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        amount.rectTransform.pivot = new Vector2(0f, 0.5f);
        amount.rectTransform.anchoredPosition = new Vector2(92f, 0f);
        amount.alignment = TextAlignmentOptions.Left;
        amount.raycastTarget = false;

        CoinCounter counter = plate.gameObject.AddComponent<CoinCounter>();
        counter.amount = amount;
        counter.coin = coin.rectTransform;
        counter.sfx = sfx;
        counter.tickSound = Sound("coin");

        if (showChange)
        {
            // "+50" sits just past the plate's right end and moves with it
            TMP_Text change = MakeText(plate, "Change", "", 50, Gold, Vector2.zero, new Vector2(200f, 80f));
            change.rectTransform.anchorMin = change.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            change.rectTransform.pivot = new Vector2(0f, 0.5f);
            change.rectTransform.anchoredPosition = new Vector2(18f, 0f);
            change.alignment = TextAlignmentOptions.Left;
            change.raycastTarget = false;
            counter.change = change;
        }
        return counter;
    }

    // A text box for the player's name. Tapping it opens the phone's keyboard.
    static TMP_InputField NameField(Transform parent, Vector2 pos, Vector2 size)
    {
        RectTransform rt = new GameObject("Name Input", typeof(RectTransform), typeof(Image), typeof(TMP_InputField)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Image bg = rt.GetComponent<Image>();
        bg.sprite = sPanel;
        bg.type = Image.Type.Sliced;
        bg.color = WallColor;

        RectTransform area = new GameObject("Text Area", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
        area.SetParent(rt, false);
        area.anchorMin = Vector2.zero;
        area.anchorMax = Vector2.one;
        area.offsetMin = new Vector2(28f, 8f);
        area.offsetMax = new Vector2(-28f, -8f);

        TMP_Text placeholder = MakeText(area, "Placeholder", "YOUR NAME", 50, WithAlpha(DarkText, 0.4f), Vector2.zero, Vector2.zero);
        TMP_Text text = MakeText(area, "Text", "", 50, DarkText, Vector2.zero, Vector2.zero);
        foreach (TMP_Text t in new[] { placeholder, text })
        {
            t.rectTransform.anchorMin = Vector2.zero;
            t.rectTransform.anchorMax = Vector2.one;
            t.rectTransform.offsetMin = t.rectTransform.offsetMax = Vector2.zero;
            t.raycastTarget = false;
        }

        TMP_InputField field = rt.GetComponent<TMP_InputField>();
        field.targetGraphic = bg;
        field.textViewport = area;
        field.textComponent = text;
        field.placeholder = placeholder;
        field.fontAsset = font;
        field.pointSize = 50;
        field.characterLimit = Progress.MaxNameLength;
        field.lineType = TMP_InputField.LineType.SingleLine;
        return field;
    }

    static GameManager.CpuRival Rival(string name, Color color, float speed, float reaction, float error, float edgeAim, float ballSpeedUp)
    {
        return new GameManager.CpuRival
        {
            name = name, color = color, speed = speed, reaction = reaction,
            error = error, edgeAim = edgeAim, ballSpeedUp = ballSpeedUp,
        };
    }

    static TMP_Text RowLabel(Button b)
    {
        TMP_Text t = b.GetComponentInChildren<TMP_Text>();
        t.fontSize = 50;
        return t;
    }

    // Game-over "Coach" strip: one line of advice. GameManager.Coach fills it in.
    static void BuildCoachTip(GameManager gm, RectTransform oBox)
    {
        RectTransform strip = new GameObject("Coach Tip", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        strip.SetParent(oBox, false);
        strip.anchoredPosition = new Vector2(0f, -110f);
        strip.sizeDelta = new Vector2(820f, 180f);
        Image bg = strip.GetComponent<Image>();
        bg.sprite = sPanel;
        bg.type = Image.Type.Sliced;
        bg.color = ScreenColor;
        bg.raycastTarget = false;
        gm.coachTip = strip.gameObject;

        Image rim = new GameObject("Border", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        rim.transform.SetParent(strip, false);
        rim.rectTransform.anchorMin = Vector2.zero;
        rim.rectTransform.anchorMax = Vector2.one;
        rim.rectTransform.offsetMin = rim.rectTransform.offsetMax = Vector2.zero;
        rim.sprite = sPanelOutline;
        rim.type = Image.Type.Sliced;
        rim.color = Gold;
        rim.raycastTarget = false;

        TMP_Text title = MakeText(strip, "Title", "COACH", 26, Gold, Vector2.zero, new Vector2(200f, 36f));
        title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0f, 1f);
        title.rectTransform.pivot = new Vector2(0f, 1f);
        title.rectTransform.anchoredPosition = new Vector2(24f, -12f);
        title.alignment = TextAlignmentOptions.Left;
        title.raycastTarget = false;

        // Text fills the strip under the title
        gm.coachText = MakeText(strip, "Tip", "TIP: Drift back to the MIDDLE after each hit.", 30, Color.white, Vector2.zero, Vector2.zero);
        RectTransform tr = gm.coachText.rectTransform;
        tr.anchorMin = Vector2.zero;
        tr.anchorMax = Vector2.one;
        tr.offsetMin = new Vector2(24f, 12f);
        tr.offsetMax = new Vector2(-24f, -46f);
        gm.coachText.alignment = TextAlignmentOptions.MidlineLeft;
        gm.coachText.textWrappingMode = TextWrappingModes.Normal;
        gm.coachText.enableAutoSizing = true;
        gm.coachText.fontSizeMin = 20f;
        gm.coachText.fontSizeMax = 30f;
        gm.coachText.fontStyle = FontStyles.Normal;
        gm.coachText.raycastTarget = false;

        strip.gameObject.SetActive(false);
    }

    // Coach pop-up over the game-over window: suggests a settings change and
    // GO TO SETTINGS takes the player to the menu with that row pointed out.
    static void BuildCoachPopup(GameManager gm, Transform canvas)
    {
        RectTransform panel = Panel("Coach Popup", canvas, Dim);
        gm.coachPopup = panel.gameObject;
        RectTransform box = Box(panel, new Vector2(1000f, 660f), Gold);
        gm.coachPopupTitle = MakeText(box, "Title", "NEED A HAND?", 80, Gold, new Vector2(0f, 230f), new Vector2(920f, 110f));
        gm.coachPopupText = MakeText(box, "Message", "Go to SETTINGS and set the CPU to EASY.", 38, Color.white, new Vector2(0f, 20f), new Vector2(860f, 270f));
        gm.coachPopupText.textWrappingMode = TextWrappingModes.Normal;
        gm.coachPopupText.fontStyle = FontStyles.Normal;
        gm.coachPopupText.enableAutoSizing = true;
        gm.coachPopupText.fontSizeMin = 26f;
        gm.coachPopupText.fontSizeMax = 38f;
        gm.coachPopupText.lineSpacing = 6f;
        Button go = MakeButton(box, "Go To Settings", "GO TO SETTINGS", Blue, new Vector2(-170f, -235f), new Vector2(560f, 120f));
        Button notNow = MakeButton(box, "Not Now", "NOT NOW", Neutral, new Vector2(300f, -235f), new Vector2(300f, 120f));
        go.GetComponentInChildren<TMP_Text>().fontSize = 50;
        notNow.GetComponentInChildren<TMP_Text>().fontSize = 46;
        UnityEventTools.AddPersistentListener(go.onClick, gm.CoachGoToSettings);
        UnityEventTools.AddPersistentListener(notNow.onClick, gm.CoachNotNow);
        panel.gameObject.SetActive(false);
    }

    static Button SmallButton(Transform parent, string name, string label, Color color, Vector2 pos)
    {
        Button b = MakeButton(parent, name, label, color, pos, new Vector2(360f, 110f));
        b.GetComponentInChildren<TMP_Text>().fontSize = 50;
        return b;
    }

    const float DesignHeight = 1080f;

    // Re-anchors every centre-anchored child of a screen so it sits at the same
    // share of the height as on the 1920x1080 design. On taller screens
    // (tablets) the layout then spreads out evenly instead of bunching in the
    // middle. Sizes and x positions are kept; corner-anchored items are left alone.
    static void SpreadVertically(RectTransform screen)
    {
        foreach (Transform child in screen)
        {
            if (!(child is RectTransform rt)) continue;
            if (rt.anchorMin != rt.anchorMax || rt.anchorMin != new Vector2(0.5f, 0.5f)) continue;
            float y = rt.anchoredPosition.y + (0.5f - rt.pivot.y) * rt.sizeDelta.y; // centre
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f + y / DesignHeight);
            rt.pivot = new Vector2(rt.pivot.x, 0.5f);
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, 0f);
        }
    }

    // Full-size child rect that follows the screen's safe area
    static RectTransform SafeRect(Transform parent)
    {
        RectTransform rt = new GameObject("Safe Area", typeof(RectTransform), typeof(SafeArea)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }


    static void SetBuildScenes()
    {
        var scenes = new List<EditorBuildSettingsScene>();
        if (System.IO.File.Exists(MenuScenePath)) scenes.Add(new EditorBuildSettingsScene(MenuScenePath, true));
        if (System.IO.File.Exists(ScenePath)) scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    static RectTransform Panel(string name, Transform parent, Color color)
    {
        RectTransform rt = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        rt.GetComponent<Image>().color = color;
        return rt;
    }

    static RectTransform Box(Transform parent, Vector2 size, Color rim)
    {
        RectTransform rt = new GameObject("Box", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.sizeDelta = size;
        // Shrinks the window evenly if the screen is ever too small for it
        // (split-screen, unusual shapes); never squashes or enlarges it.
        rt.gameObject.AddComponent<FitInParent>();
        Image img = rt.GetComponent<Image>();
        img.sprite = sPanel;
        img.type = Image.Type.Sliced;
        img.color = PanelColor;

        Image border = new GameObject("Border", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        border.transform.SetParent(rt, false);
        border.rectTransform.anchorMin = Vector2.zero;
        border.rectTransform.anchorMax = Vector2.one;
        border.rectTransform.offsetMin = border.rectTransform.offsetMax = Vector2.zero;
        border.sprite = sPanelOutline;
        border.type = Image.Type.Sliced;
        border.color = rim;
        border.raycastTarget = false;
        return rt;
    }

    static Button MakeButton(Transform parent, string name, string label, Color color, Vector2 pos, Vector2 size)
    {
        RectTransform rt = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Image img = rt.GetComponent<Image>();
        img.sprite = sButton;
        img.type = Image.Type.Sliced;
        img.color = color;

        Button b = rt.GetComponent<Button>();
        ColorBlock cb = b.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = Color.white;
        cb.selectedColor = Color.white;
        cb.pressedColor = new Color(0.78f, 0.78f, 0.78f);
        cb.fadeDuration = 0.05f;
        b.colors = cb;

        if (!string.IsNullOrEmpty(label))
        {
            // Light buttons get dark text, the rest white. Nudged up to sit on the face, above the lip.
            TMP_Text t = MakeText(rt, "Label", label, 64, LabelColor(color), new Vector2(0f, 5f), size);
            t.raycastTarget = false;
        }
        return b;
    }

    static TMP_Text MakeText(Transform parent, string name, string text, float size, Color color, Vector2 pos, Vector2 box)
    {
        TextMeshProUGUI t = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        t.transform.SetParent(parent, false);
        t.rectTransform.anchoredPosition = pos;
        t.rectTransform.sizeDelta = box;
        t.font = font;
        t.text = text;
        t.fontSize = size;
        t.fontStyle = FontStyles.Bold;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        return t;
    }

    // ==================================================================== prefabs

    static GameObject BuildPaddlePrefab()
    {
        const float length = 2f, thickness = 0.4f;
        GameObject go = new GameObject("Paddle");

        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2(length, thickness);
        box.usedByEffector = true;

        // One-way: the ball only bounces off the front (local up), so it can
        // never get stuck behind a paddle.
        PlatformEffector2D eff = go.AddComponent<PlatformEffector2D>();
        eff.useOneWay = true;
        eff.surfaceArc = 180f;
        eff.useColliderMask = false;

        SpriteRenderer glow = MakeSprite("Glow", go.transform, sPaddleGlow, WithAlpha(Blue, 0.45f), OrderPaddleGlow);
        glow.drawMode = SpriteDrawMode.Sliced;
        glow.size = new Vector2(length + 0.8f, thickness + 0.8f);

        SpriteRenderer body = MakeSprite("Body", go.transform, sPaddle, Blue, OrderPaddle);
        body.drawMode = SpriteDrawMode.Sliced;
        body.size = new Vector2(length, thickness);

        // Touch hint: the lane a finger can grab, plus a DRAG label. Shown on the
        // first match of each mode; Paddle sizes and places it for its lane.
        GameObject hint = new GameObject("Touch Hint");
        hint.transform.SetParent(go.transform, false);
        SpriteRenderer zone = MakeSprite("Drag Zone", hint.transform, sWall, WithAlpha(Blue, 0.25f), OrderDecor + 1);
        zone.drawMode = SpriteDrawMode.Sliced;
        zone.size = new Vector2(4f, 4f);
        TextMeshPro drag = new GameObject("Drag Label").AddComponent<TextMeshPro>();
        drag.transform.SetParent(hint.transform, false);
        drag.rectTransform.sizeDelta = new Vector2(4f, 1f);
        drag.font = font;
        drag.text = "< DRAG >";
        drag.fontSize = 4f;
        drag.fontStyle = FontStyles.Bold;
        drag.color = Color.white;
        drag.alignment = TextAlignmentOptions.Center;
        drag.textWrappingMode = TextWrappingModes.NoWrap;
        drag.sortingOrder = OrderLabel + 1;
        hint.SetActive(false);

        SpriteRenderer marker = MakeSprite("Marker", go.transform, sBall, new Color(0.08f, 0.1f, 0.15f, 0.8f), OrderPaddle + 1);
        marker.transform.localScale = Vector3.one * 0.62f;

        Paddle p = go.AddComponent<Paddle>();
        p.body = body;
        p.glow = glow;
        p.color = Blue;
        p.marker = marker;
        p.touchHint = hint;
        p.hintZone = zone;
        p.hintText = drag;

        return SavePrefab(go, "Paddle");
    }

    static GameObject BuildBallPrefab()
    {
        GameObject go = new GameObject("Ball");
        // The picture is its own child, so it can squash on impact without touching the collider
        SpriteRenderer sr = MakeSprite("Body", go.transform, sBall, Color.white, OrderBall);

        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.radius = 0.2f;

        PhysicsMaterial2D bounce = new PhysicsMaterial2D("Ball Bounce") { friction = 0f, bounciness = 1f };
        AssetDatabase.DeleteAsset(ArtDir + "BallBounce.physicsMaterial2D");
        AssetDatabase.CreateAsset(bounce, ArtDir + "BallBounce.physicsMaterial2D");

        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.sharedMaterial = bounce;

        AudioSource audio = go.AddComponent<AudioSource>();
        audio.playOnAwake = false;

        TrailRenderer trail = go.AddComponent<TrailRenderer>();
        trail.sharedMaterial = unlit;
        trail.time = 0.15f;
        trail.startWidth = 0.36f;
        trail.endWidth = 0f;
        trail.minVertexDistance = 0.05f;
        trail.numCapVertices = 4;
        trail.sortingOrder = OrderTrail;
        trail.startColor = new Color(1f, 1f, 1f, 0.7f);
        trail.endColor = new Color(1f, 1f, 1f, 0f);

        SpriteRenderer glow = MakeSprite("Glow", go.transform, sGlow, new Color(1f, 1f, 1f, 0.5f), OrderBallGlow);
        glow.transform.localScale = Vector3.one * 0.6f;

        Ball ball = go.AddComponent<Ball>();
        ball.body = sr;
        ball.glow = glow;
        ball.trail = trail;
        ball.sparks = BuildSparks(go.transform);
        ball.paddleSound = Sound("paddle");
        ball.wallSound = Sound("wall");

        return SavePrefab(go, "Ball");
    }

    static ParticleSystem BuildSparks(Transform parent)
    {
        GameObject go = new GameObject("Sparks");
        go.transform.SetParent(parent, false);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.45f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 7f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 300;

        var emission = ps.emission;
        emission.rateOverTime = 0f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.05f;

        var drag = ps.limitVelocityOverLifetime;
        drag.enabled = true;
        drag.limit = 0.5f;
        drag.dampen = 0.08f;

        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        fade.color = g;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        Material mat = new Material(unlit);
        mat.SetTexture("_MainTex", sSpark.texture);
        AssetDatabase.DeleteAsset(ArtDir + "Spark.mat");
        AssetDatabase.CreateAsset(mat, ArtDir + "Spark.mat");

        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.sortingOrder = OrderSparks;
        return ps;
    }

    static GameObject BuildWallPrefab()
    {
        GameObject go = new GameObject("Wall");
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sWall;
        sr.sharedMaterial = unlit;
        sr.drawMode = SpriteDrawMode.Sliced;
        sr.size = Vector2.one;
        sr.color = WallColor;
        sr.sortingOrder = OrderWall;
        go.AddComponent<BoxCollider2D>().size = Vector2.one;
        return SavePrefab(go, "Wall");
    }

    static GameObject BuildGoalPrefab()
    {
        GameObject go = new GameObject("Goal");
        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        go.AddComponent<Goal>();
        return SavePrefab(go, "Goal");
    }

    static GameObject SavePrefab(GameObject go, string name)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + name + ".prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    // ==================================================================== scene pieces

    static GameObject Spawn(GameObject prefab, Transform parent, string name, Vector2 pos, float rot)
    {
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = name;
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, 0f, rot);
        instances.Add(go);
        return go;
    }

    static GameObject Wall(GameObject prefab, Transform parent, string name, Vector2 pos, Vector2 size, Color color)
    {
        GameObject go = Spawn(prefab, parent, name, pos, 0f);
        SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
        sr.size = size;
        sr.color = color;
        go.GetComponent<BoxCollider2D>().size = size;
        if (color == WallColor) themeWalls.Add(sr);
        return go;
    }

    static Paddle MakePaddle(GameObject prefab, Transform parent, string name, Vector2 pos, float rot, Color color,
                             float range, float grabBehind, float grabFront)
    {
        Paddle p = Spawn(prefab, parent, name, pos, rot).GetComponent<Paddle>();
        p.color = color;
        p.range = range;
        p.grabBehind = grabBehind;
        p.grabFront = grabFront;
        p.body.color = color;
        p.glow.color = WithAlpha(color, 0.45f);
        if (p.marker != null) p.marker.sprite = MarkerFor(color);
        return p;
    }

    // Colour-blind marker per team: Blue = circle, Pink = star, Green = square, Orange = diamond
    static Sprite MarkerFor(Color team)
    {
        string shape = team == Pink || team == Coral ? "ball_star"
                     : team == Green ? "ball_square"
                     : team == Orange ? "ball_diamond"
                     : "ball";
        return AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + shape + ".png");
    }

    static Goal MakeGoal(GameObject prefab, Transform parent, string name, Vector2 pos, Vector2 size,
                         string sideName, Color color, Paddle[] paddles, TMP_Text label, GameObject barrier)
    {
        Goal g = Spawn(prefab, parent, name, pos, 0f).GetComponent<Goal>();
        g.GetComponent<BoxCollider2D>().size = size;
        g.sideName = sideName;
        g.color = color;
        g.paddles = paddles;
        g.label = label;
        g.barrier = barrier;
        return g;
    }

    // Green wall in front of a goal, raised by the Shield power-up
    static GameObject Shield(GameObject wallPrefab, Transform parent, Vector2 pos, Vector2 size)
    {
        GameObject go = Wall(wallPrefab, parent, "Shield (power-up)", pos, size, ShieldColor);
        go.SetActive(false);
        return go;
    }

    // One prefab per power-up, in Assets/Prefabs/PowerUps. Green helps you, red hurts you.
    static PowerUp[] BuildPowerUpPrefabs()
    {
        EnsureFolder("Assets/Prefabs", "PowerUps");
        var defs = new (PowerUp.Effect effect, string title, string icon, float seconds)[]
        {
            (PowerUp.Effect.BigPaddle, "BIG PADDLE", "BIG", 8f),
            (PowerUp.Effect.Shield, "SHIELD", "WALL", 6f),
            (PowerUp.Effect.FreezeRivals, "FREEZE RIVALS", "ICE", 2.5f),
            (PowerUp.Effect.TinyPaddle, "TINY PADDLE", "TINY", 7f),
            (PowerUp.Effect.HeavyPaddle, "HEAVY PADDLE", "SLOW", 6f),
            (PowerUp.Effect.Reversed, "REVERSED", "FLIP", 5f),
        };

        var list = new List<PowerUp>();
        foreach (var d in defs)
        {
            GameObject go = new GameObject(d.title);
            CircleCollider2D trigger = go.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 0.45f;

            PowerUp p = go.AddComponent<PowerUp>();
            p.effect = d.effect;
            p.title = d.title;
            p.duration = d.seconds;

            p.token = MakeSprite("Token", go.transform, sPowerUp, p.IsGood ? GoodColor : BadColor, OrderPowerUp);
            p.token.transform.localScale = Vector3.one * 0.9f;

            TextMeshPro icon = new GameObject("Icon").AddComponent<TextMeshPro>();
            icon.transform.SetParent(go.transform, false);
            icon.rectTransform.sizeDelta = new Vector2(0.72f, 0.4f);
            icon.font = font;
            icon.text = d.icon;
            icon.fontStyle = FontStyles.Bold;
            icon.enableAutoSizing = true;
            icon.fontSizeMin = 1f;
            icon.fontSizeMax = 3f;
            icon.color = new Color(0.06f, 0.06f, 0.1f);
            icon.alignment = TextAlignmentOptions.Center;
            icon.textWrappingMode = TextWrappingModes.NoWrap;
            icon.sortingOrder = OrderPowerUp + 1;

            list.Add(SavePrefab(go, "PowerUps/" + d.title).GetComponent<PowerUp>());
        }
        return list.ToArray();
    }

    static SpriteRenderer GoalGlow(Transform parent, string name, Color color, Vector2 pos, float rot, Vector2 scale)
    {
        SpriteRenderer sr = MakeSprite(name, parent, sGoalGlow, WithAlpha(color, 0.18f), OrderDecor);
        sr.transform.localPosition = pos;
        sr.transform.localRotation = Quaternion.Euler(0f, 0f, rot);
        sr.transform.localScale = new Vector3(scale.x, scale.y, 1f); // sprite is 1 x 2 units
        themeGlows.Add(sr);
        return sr;
    }

    static TMP_Text WorldLabel(Transform parent, string name, Vector2 pos, float rot, Color color, float size)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        TextMeshPro t = go.AddComponent<TextMeshPro>();
        t.rectTransform.sizeDelta = new Vector2(4f, 3f);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, 0f, rot);
        t.font = font;
        t.text = "0";
        t.fontSize = size;
        t.fontStyle = FontStyles.Bold;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.sortingOrder = OrderLabel;
        return t;
    }

    static Camera BuildCamera()
    {
        GameObject go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        go.tag = "MainCamera";
        // Raised half a unit: the extra view height all goes above the top wall,
        // leaving a strip for the HUD (timer, pause) clear of the table.
        go.transform.position = new Vector3(0f, 0.5f, -10f);
        Camera cam = go.GetComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5.2f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.09f, 0.22f, 0.4f);
        UniversalAdditionalCameraData data = go.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true;
        go.AddComponent<CameraFit>();
        return cam;
    }

    static Volume BuildPostFX(bool reuseExisting = false)
    {
        const string path = "Assets/Settings/GamePostFX.asset";
        VolumeProfile existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (reuseExisting && existing != null)
        {
            Volume shared = new GameObject("Post FX").AddComponent<Volume>();
            shared.isGlobal = true;
            shared.sharedProfile = existing;
            return shared;
        }
        AssetDatabase.DeleteAsset(path);
        VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, path);

        Bloom bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(0.9f);
        bloom.intensity.Override(0f);       // flat by default; a theme's Bloom value can turn it up
        bloom.scatter.Override(0.7f);
        Vignette vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.2f);
        vignette.smoothness.Override(0.5f);
        foreach (VolumeComponent c in profile.components)
        {
            c.hideFlags = HideFlags.HideInHierarchy | HideFlags.HideInInspector;
            AssetDatabase.AddObjectToAsset(c, profile);
        }
        EditorUtility.SetDirty(profile);

        Volume v = new GameObject("Post FX").AddComponent<Volume>();
        v.isGlobal = true;
        v.sharedProfile = profile;
        return v;
    }

    // ==================================================================== Android builds

    const string IconDir = "Assets/Art/Icon/";
    const string TestApkPath = "Builds/Android/PaddleClash-test.apk";
    const string ReleaseDir = "Builds/Android/Release/";

    // The app's permanent id on Google Play. It can NEVER change after the first upload.
    const string PackageName = "com.odamtechnologies.paddleclash";
    const string CompanyName = "ODAM Technologies";
    // Version shown to players. The version code (a whole number) goes up by
    // itself with every release build, as Google Play requires.
    const string VersionName = "0.1.0";
    // Google Play requires new apps to target Android 16 (API 36) since Aug 2026
    const int TargetApi = 36;

    // Sets everything both Android builds need: name, package, version,
    // IL2CPP + ARM64, Android 16 target, landscape, scenes and the app icon.
    [MenuItem("Tools/Paddle Clash/Android: Set Up Build Settings")]
    public static void SetupAndroidBuild()
    {
        UseNewInputSystemOnly();
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

        NamedBuildTarget android = NamedBuildTarget.Android;
        PlayerSettings.companyName = CompanyName;
        PlayerSettings.productName = "Paddle Clash";
        PlayerSettings.SetApplicationIdentifier(android, PackageName);
        PlayerSettings.bundleVersion = VersionName;
        if (PlayerSettings.Android.bundleVersionCode < 1) PlayerSettings.Android.bundleVersionCode = 1;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;     // Android 7.1+ (Unity 6.4 minimum)
        PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)TargetApi;
        PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;         // what Google Play requires
        PlayerSettings.Android.renderOutsideSafeArea = true;  // SafeArea keeps the UI clear of notches
        PlayerSettings.Android.optimizedFramePacing = true;    // smoother 60 fps
        SetLandscape();
        SetBuildScenes();
        SetAppIcon();

        AssetDatabase.SaveAssets();
        Debug.Log("Paddle Clash: Android build settings ready (" + PackageName + ", v" + VersionName + ", API " + TargetApi + ").");
    }

    // A test .apk to install directly on a phone (development build, free test purchases)
    [MenuItem("Tools/Paddle Clash/Android: Build Test APK")]
    public static void BuildAndroidTestApk()
    {
        if (!ReadyForAndroid("Android: Build Test APK")) return;
        SetupAndroidBuild();
        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.development = true;

        // Test builds are signed with Unity's debug key, so no passwords are needed.
        // (Only release builds for Google Play use your upload key.)
        bool customKey = PlayerSettings.Android.useCustomKeystore;
        PlayerSettings.Android.useCustomKeystore = false;
        try { BuildAndroid(TestApkPath, BuildOptions.Development); }
        finally { PlayerSettings.Android.useCustomKeystore = customKey; }
    }

    // The .aab you upload to Google Play: a signed release build. Each one gets
    // the next version code automatically.
    [MenuItem("Tools/Paddle Clash/Android: Build Release AAB (Google Play)")]
    public static void BuildAndroidReleaseAab()
    {
        if (!ReadyForAndroid("Android: Build Release AAB (Google Play)")) return;
        if (!KeystoreReady()) return;

        SetupAndroidBuild();
        EditorUserBuildSettings.buildAppBundle = true;
        EditorUserBuildSettings.development = false;

        int code = PlayerSettings.Android.bundleVersionCode + 1;
        PlayerSettings.Android.bundleVersionCode = code;
        AssetDatabase.SaveAssets();

        string path = ReleaseDir + "PaddleClash-" + VersionName + "-" + code + ".aab";
        if (!BuildAndroid(path, BuildOptions.None))
        {
            PlayerSettings.Android.bundleVersionCode = code - 1; // failed: don't use up the number
            AssetDatabase.SaveAssets();
        }
    }

    // Input handling and platform must be right before building. Switching platform
    // reloads every script, and building in that same step can freeze the build
    // ("Extracting serialization inputs"), so the first click only switches.
    static bool ReadyForAndroid(string menuName)
    {
        if (!UseNewInputSystemOnly()) return false; // Unity restarts first
        if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android) return true;

        SetupAndroidBuild();
        EditorUtility.DisplayDialog("Paddle Clash",
            "Switched to Android. Wait for Unity to finish loading, then click\n" +
            "Tools > Paddle Clash > " + menuName + " again.", "OK");
        return false;
    }

    // Release builds must be signed with your own upload key. Unity never saves the
    // passwords to disk, so they are typed in again each time Unity is opened.
    static bool KeystoreReady()
    {
        bool hasKey = PlayerSettings.Android.useCustomKeystore
                      && System.IO.File.Exists(KeystorePath())
                      && !string.IsNullOrEmpty(PlayerSettings.Android.keyaliasName);
        bool hasPasswords = !string.IsNullOrEmpty(PlayerSettings.Android.keystorePass)
                            && !string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass);
        if (hasKey && hasPasswords) return true;

        // Key is set up, only the passwords are missing: ask for them right here
        if (hasKey)
        {
            SigningPasswordsWindow.Open();
            return false;
        }

        string how = "Release builds need your upload key (keystore). Create it once:\n\n" +
              "1. Edit > Project Settings > Player > Android tab > Publishing Settings\n" +
              "2. Keystore Manager > Keystore... > Create New > Anywhere\n" +
              "3. Save it OUTSIDE the project, e.g. Documents\\PaddleClash-keys\n" +
              "4. Fill in the passwords and a key alias, then Add Key\n" +
              "5. Back up the file and passwords: without them you can never update the app.";
        EditorUtility.DisplayDialog("Paddle Clash: signing key needed", how, "OK");
        SettingsService.OpenProjectSettings("Project/Player");
        return false;
    }

    // Unity stores a keystore inside the project as "{inproject}: file.keystore"
    static string KeystorePath()
    {
        string path = PlayerSettings.Android.keystoreName ?? "";
        const string InProject = "{inproject}:";
        if (path.StartsWith(InProject)) path = path.Substring(InProject.Length).Trim();
        return path;
    }

    static bool BuildAndroid(string path, BuildOptions options)
    {
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { MenuScenePath, ScenePath },
            locationPathName = path,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = options,
        });

        bool ok = report.summary.result == BuildResult.Succeeded;
        if (ok)
        {
            Debug.Log("Paddle Clash: built " + path + " (" + report.summary.totalSize / (1024 * 1024) + " MB)");
            EditorUtility.RevealInFinder(path);
        }
        else Debug.LogError("Paddle Clash: Android build failed (" + report.summary.totalErrors + " errors), see the Console.");
        if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        return ok;
    }

    // Android only allows one input system. The game uses the Input System package,
    // so "Active Input Handling" must be "Input System Package (New)". Changing it
    // needs a restart: returns false if it had to be changed.
    static bool UseNewInputSystemOnly()
    {
        const int NewInputSystem = 1; // 0 = old Input Manager, 1 = new, 2 = both
        Object playerSettings = Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings");
        if (playerSettings == null) return true;

        SerializedObject settings = new SerializedObject(playerSettings);
        SerializedProperty input = settings.FindProperty("activeInputHandler");
        if (input == null || input.intValue == NewInputSystem) return true;

        input.intValue = NewInputSystem;
        settings.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
        if (EditorUtility.DisplayDialog("Paddle Clash",
                "Active Input Handling is now \"Input System Package (New)\" (Android needs a single input system).\n\n" +
                "Unity must restart for this. After it reopens, click the Tools > Paddle Clash > Android build item again.",
                "Restart now", "Later"))
            EditorApplication.OpenProject(System.IO.Directory.GetCurrentDirectory());
        return false;
    }

    static void SetLandscape()
    {
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
    }

    // icon.png everywhere; on Android 8+ the adaptive icon uses the two layers
    // (icon_background + icon_foreground) so the phone can crop it to its own shape.
    static void SetAppIcon()
    {
        Texture2D full = IconTexture("icon");
        Texture2D back = IconTexture("icon_background");
        Texture2D front = IconTexture("icon_foreground");
        if (full == null) { Debug.LogWarning("Paddle Clash: no icon found in " + IconDir); return; }

        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { full }, IconKind.Any);
        foreach (PlatformIconKind kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android))
        {
            PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            foreach (PlatformIcon icon in icons)
            {
                if (icon.maxLayerCount >= 2 && back != null && front != null) icon.SetTextures(back, front);
                else icon.SetTexture(full);
            }
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
        }
    }

    static Texture2D IconTexture(string name)
    {
        string path = IconDir + name + ".png";
        AssetDatabase.ImportAsset(path);
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return null;
        imp.textureType = TextureImporterType.Default;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.maxTextureSize = 1024;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // ==================================================================== helpers

    static SpriteRenderer MakeSprite(string name, Transform parent, Sprite sprite, Color color, int order)
    {
        GameObject go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sharedMaterial = unlit;
        sr.color = color;
        sr.sortingOrder = order;
        return sr;
    }

    static AudioClip Sound(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/Neon/" + name + ".wav");

    // A looping music player object (child "Music"). The music file streams from
    // storage as compressed audio, so it doesn't sit in memory.
    static AudioSource MusicPlayer(Transform parent, string track)
    {
        string path = "Assets/Sounds/Music/" + track + ".wav";
        AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
        if (importer != null)
        {
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.Streaming;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.6f;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }

        AudioSource source = new GameObject("Music").AddComponent<AudioSource>();
        source.transform.SetParent(parent, false);
        source.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        source.loop = true;
        source.playOnAwake = false; // started by the scene's script with the saved volume
        source.volume = 0.5f;
        return source;
    }

    static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

    // Readable text on a solid button of this colour
    static Color LabelColor(Color button) =>
        0.299f * button.r + 0.587f * button.g + 0.114f * button.b > 0.68f ? DarkText : Color.white;

    static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }

    static void ImportSprites()
    {
        sPaddle = SpriteAsset("paddle", 160f, new Vector4(32, 0, 32, 0));
        sPaddleGlow = SpriteAsset("paddle_glow", 160f, new Vector4(96, 96, 96, 96));
        sBall = SpriteAsset("ball", 320f, Vector4.zero);
        sGlow = SpriteAsset("glow", 128f, Vector4.zero);
        sWall = SpriteAsset("wall", 160f, new Vector4(20, 20, 20, 20));
        sDash = SpriteAsset("center_dash", 160f, Vector4.zero);
        sRing = SpriteAsset("ring", 128f, Vector4.zero);
        sGoalGlow = SpriteAsset("goal_glow", 128f, Vector4.zero);
        sSpark = SpriteAsset("spark", 64f, Vector4.zero);
        sBackground = SpriteAsset("background", 54f, Vector4.zero);
        sButton = SpriteAsset("ui_button", 100f, new Vector4(44, 44, 44, 44));
        sPanel = SpriteAsset("ui_panel", 100f, new Vector4(40, 40, 40, 40));
        sPanelOutline = SpriteAsset("ui_panel_outline", 100f, new Vector4(40, 40, 40, 40));
        sPause = SpriteAsset("icon_pause", 100f, Vector4.zero);
        sPowerUp = SpriteAsset("powerup", 128f, Vector4.zero);
        sArrow = SpriteAsset("arrow", 128f, Vector4.zero);
        sCoin = SpriteAsset("coin", 256f, Vector4.zero);
        // Ball skin shapes, same size as the ball
        foreach (string shape in new[] { "ball_square", "ball_diamond", "ball_hex", "ball_star", "ball_ring" })
            SpriteAsset(shape, 320f, Vector4.zero);
    }

    // Border = left, bottom, right, top (pixels) for 9-slicing
    static Sprite SpriteAsset(string name, float ppu, Vector4 border)
    {
        string path = SpriteDir + name + ".png";
        AssetDatabase.ImportAsset(path);
        TextureImporter imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;

        TextureImporterSettings s = new TextureImporterSettings();
        imp.ReadTextureSettings(s);
        s.spritePixelsPerUnit = ppu;
        s.spriteBorder = border;
        s.spriteMeshType = SpriteMeshType.FullRect;
        s.wrapMode = name == "center_dash" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        imp.SetTextureSettings(s);
        imp.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}

// Asks for the signing passwords before a release build. Unity forgets them
// whenever it closes (on purpose), and they are never written to disk.
class SigningPasswordsWindow : EditorWindow
{
    string keystorePassword = "", keyPassword = "";

    public static void Open()
    {
        var window = GetWindow<SigningPasswordsWindow>(true, "Paddle Clash: signing passwords");
        window.minSize = window.maxSize = new Vector2(460f, 230f);
    }

    void OnGUI()
    {
        GUILayout.Space(8f);
        string keystore = (PlayerSettings.Android.keystoreName ?? "").Replace("{inproject}:", "").Trim();
        EditorGUILayout.LabelField("Keystore", System.IO.Path.GetFileName(keystore));
        EditorGUILayout.LabelField("Key alias", PlayerSettings.Android.keyaliasName);
        GUILayout.Space(6f);
        keystorePassword = EditorGUILayout.PasswordField("Keystore password", keystorePassword);
        keyPassword = EditorGUILayout.PasswordField("Key password", keyPassword);
        EditorGUILayout.HelpBox("The passwords you chose when you created the keystore. " +
                                "If you used one password for both, type it in both boxes.", MessageType.Info);

        GUI.enabled = keystorePassword != "" && keyPassword != "";
        if (GUILayout.Button("Build Release AAB", GUILayout.Height(32f)))
        {
            PlayerSettings.Android.keystorePass = keystorePassword;
            PlayerSettings.Android.keyaliasPass = keyPassword;
            Close();
            EditorApplication.delayCall += GameBuilder.BuildAndroidReleaseAab; // build after this window closes
        }
        GUI.enabled = true;
    }
}
