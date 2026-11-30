using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// One-time setup tool: menu "Tools > Neon Pong > Build Game".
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

    // Palette
    static readonly Color Blue = new Color(0f, 0.9f, 1f);
    static readonly Color Pink = new Color(1f, 0.25f, 0.75f);
    static readonly Color Green = new Color(0.45f, 1f, 0.35f);
    static readonly Color Orange = new Color(1f, 0.6f, 0.15f);
    static readonly Color SkyBlue = new Color(0.4f, 0.55f, 1f);
    static readonly Color Coral = new Color(1f, 0.45f, 0.45f);
    static readonly Color WallColor = new Color(0.6f, 0.4f, 1f);
    static readonly Color BarrierColor = new Color(0.55f, 0.55f, 0.65f);
    static readonly Color Gold = new Color(1f, 0.8f, 0.2f);

    // Sorting orders (back to front)
    const int OrderBackground = -100, OrderDecor = -40, OrderLabel = -30, OrderWall = 2,
              OrderPaddleGlow = 4, OrderPaddle = 5, OrderBallGlow = 8, OrderTrail = 9, OrderBall = 10, OrderSparks = 20;

    static Material unlit;
    static TMP_FontAsset font;
    static readonly List<GameObject> instances = new List<GameObject>();
    // Recoloured by the equipped theme
    static readonly List<SpriteRenderer> themeWalls = new List<SpriteRenderer>();
    static readonly List<SpriteRenderer> themeDecor = new List<SpriteRenderer>();
    static readonly List<SpriteRenderer> themeGlows = new List<SpriteRenderer>();

    // Sprites
    static Sprite sPaddle, sPaddleGlow, sBall, sGlow, sWall, sDash, sRing, sGoalGlow, sSpark, sBackground,
                  sButton, sPanel, sPause;

    [MenuItem("Tools/Neon Pong/Build Game")]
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

        BuildVersusArena(gm, paddlePrefab, wallPrefab, goalPrefab);
        BuildFourPlayerArena(gm, paddlePrefab, wallPrefab, goalPrefab);
        BuildUI(gm);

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

        // Mobile: landscape only
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;

        AssetDatabase.SaveAssets();
        Debug.Log("Neon Pong: built prefabs in " + PrefabDir + " and scene " + ScenePath + ". Press Play!");
    }

    // ==================================================================== arenas

    // Builds the Game scene, then the MainMenu scene.
    [MenuItem("Tools/Neon Pong/Build Everything")]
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
        SpriteRenderer dash = MakeSprite("Centre Line", arena, sDash, WithAlpha(WallColor, 0.35f), OrderDecor);
        dash.drawMode = SpriteDrawMode.Tiled;
        dash.size = new Vector2(0.2f, halfH * 2f);
        SpriteRenderer ring = MakeSprite("Centre Ring", arena, sRing, WithAlpha(WallColor, 0.25f), OrderDecor);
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
        TMP_Text leftLabel = WorldLabel(arena, "Left Score", new Vector2(-1.4f, 3.5f), 0f, WithAlpha(Blue, 0.45f), 12f);
        TMP_Text rightLabel = WorldLabel(arena, "Right Score", new Vector2(1.4f, 3.5f), 0f, WithAlpha(Pink, 0.45f), 12f);

        // Goals (behind each end)
        Goal left = MakeGoal(goalPrefab, arena, "Goal Left (Blue team)", new Vector2(-halfW - 0.8f, 0f), new Vector2(1f, 14f),
                             "BLUE", Blue, new[] { p1, d1, d2 }, leftLabel, null);
        Goal right = MakeGoal(goalPrefab, arena, "Goal Right (Pink team)", new Vector2(halfW + 0.8f, 0f), new Vector2(1f, 14f),
                              "PINK", Pink, new[] { p2, d3, d4 }, rightLabel, null);
        gm.versusGoals = new[] { left, right };
    }

    // Square arena, one player per side.
    static void BuildFourPlayerArena(GameManager gm, GameObject paddlePrefab, GameObject wallPrefab, GameObject goalPrefab)
    {
        const float half = 4.5f, corner = 1.2f, lane = 4f;
        Transform arena = new GameObject("Arena 4 Players").transform;
        gm.fourPlayerArena = arena.gameObject;

        SpriteRenderer ring = MakeSprite("Centre Ring", arena, sRing, WithAlpha(WallColor, 0.25f), OrderDecor);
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

            TMP_Text label = WorldLabel(side, "Lives", s.outward * 2.5f, s.rot, WithAlpha(s.color, 0.45f), 9f);

            Vector2 goalSize = vertical ? new Vector2(0.6f, 12f) : new Vector2(12f, 0.6f);
            goals.Add(MakeGoal(goalPrefab, side, "Goal", s.outward * (half + 0.8f), goalSize,
                               s.name, s.color, new[] { p }, label, barrier));
        }
        gm.fourPlayerGoals = goals.ToArray();

        arena.gameObject.SetActive(false);
    }

    // ==================================================================== UI

    static void BuildUI(GameManager gm)
    {
        Transform canvas = BuildCanvas();

        // ---- In-game HUD (pause button)
        RectTransform hud = Panel("HUD", canvas, Color.clear);
        hud.GetComponent<Image>().raycastTarget = false;
        hud.gameObject.AddComponent<SafeArea>();
        gm.hudPanel = hud.gameObject;
        Button pause = MakeButton(hud, "Pause Button", "", Color.white, new Vector2(0f, 0f), new Vector2(130f, 130f));
        RectTransform pr = (RectTransform)pause.transform;
        pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 1f);
        pr.anchoredPosition = new Vector2(0f, -85f);
        Image icon = new GameObject("Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        icon.transform.SetParent(pause.transform, false);
        icon.sprite = sPause;
        icon.raycastTarget = false;
        ((RectTransform)icon.transform).sizeDelta = new Vector2(70f, 70f);
        UnityEventTools.AddPersistentListener(pause.onClick, gm.Pause);

        // ---- Pause
        RectTransform pausePanel = Panel("Pause", canvas, new Color(0f, 0f, 0f, 0.6f));
        gm.pausePanel = pausePanel.gameObject;
        RectTransform pBox = Box(pausePanel, new Vector2(760f, 700f), Blue);
        MakeText(pBox, "Header", "PAUSED", 100, Blue, new Vector2(0f, 230f), new Vector2(700f, 140f));
        UnityEventTools.AddPersistentListener(MakeButton(pBox, "Resume", "RESUME", Blue, new Vector2(0f, 60f), new Vector2(520f, 130f)).onClick, gm.Resume);
        UnityEventTools.AddPersistentListener(MakeButton(pBox, "Restart", "RESTART", Green, new Vector2(0f, -100f), new Vector2(520f, 130f)).onClick, gm.RestartButton);
        UnityEventTools.AddPersistentListener(MakeButton(pBox, "Menu", "MENU", Pink, new Vector2(0f, -260f), new Vector2(520f, 130f)).onClick, gm.ShowMenu);

        // ---- Game over
        RectTransform over = Panel("Game Over", canvas, new Color(0f, 0f, 0f, 0.6f));
        gm.gameOverPanel = over.gameObject;
        RectTransform oBox = Box(over, new Vector2(900f, 800f), Pink);
        gm.winnerText = MakeText(oBox, "Winner", "BLUE WINS!", 110, Blue, new Vector2(0f, 260f), new Vector2(860f, 160f));
        gm.rewardText = MakeText(oBox, "Rewards", "+50 COINS", 46, Gold, new Vector2(0f, 95f), new Vector2(820f, 170f));
        gm.rewardText.textWrappingMode = TextWrappingModes.Normal;
        UnityEventTools.AddPersistentListener(MakeButton(oBox, "Play Again", "PLAY AGAIN", Green, new Vector2(0f, -110f), new Vector2(560f, 130f)).onClick, gm.RestartButton);
        UnityEventTools.AddPersistentListener(MakeButton(oBox, "Menu", "MENU", Pink, new Vector2(0f, -270f), new Vector2(560f, 130f)).onClick, gm.ShowMenu);

        hud.gameObject.SetActive(false);
        pausePanel.gameObject.SetActive(false);
        over.gameObject.SetActive(false);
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

    static void ModeButton(MainMenu menu, Transform parent, string title, string sub, int mode, Color color, Vector2 pos)
    {
        string label = title + "\n<size=55%><alpha=#AA>" + sub;
        Button b = MakeButton(parent, title, label, color, pos, new Vector2(640f, 180f));
        UnityEventTools.AddIntPersistentListener(b.onClick, menu.PlayMode, mode);
    }

    static SettingsPanel BuildSettingsPanel(Transform canvas, AudioClip click, AudioSource sfx)
    {
        RectTransform panel = Panel("Settings", canvas, new Color(0f, 0f, 0f, 0.7f));
        SettingsPanel s = panel.gameObject.AddComponent<SettingsPanel>();
        s.sfx = sfx;
        s.clickSound = click;

        RectTransform box = Box(panel, new Vector2(1000f, 900f), SkyBlue);
        MakeText(box, "Header", "SETTINGS", 90, SkyBlue, new Vector2(0f, 340f), new Vector2(900f, 120f));

        Vector2 size = new Vector2(820f, 110f);
        Button sound = MakeButton(box, "Sound", "SOUND", Blue, new Vector2(0f, 190f), size);
        Button cpu = MakeButton(box, "CPU Difficulty", "CPU", Pink, new Vector2(0f, 60f), size);
        Button points = MakeButton(box, "Points To Win", "POINTS", Green, new Vector2(0f, -70f), size);
        Button vibration = MakeButton(box, "Vibration", "VIBRATION", Orange, new Vector2(0f, -200f), size);
        Button back = SmallButton(box, "Back", "BACK", WallColor, new Vector2(0f, -345f));

        s.soundLabel = RowLabel(sound);
        s.difficultyLabel = RowLabel(cpu);
        s.pointsLabel = RowLabel(points);
        s.vibrationLabel = RowLabel(vibration);

        UnityEventTools.AddPersistentListener(sound.onClick, s.CycleSound);
        UnityEventTools.AddPersistentListener(cpu.onClick, s.CycleDifficulty);
        UnityEventTools.AddPersistentListener(points.onClick, s.CyclePoints);
        UnityEventTools.AddPersistentListener(vibration.onClick, s.ToggleVibration);
        UnityEventTools.AddPersistentListener(back.onClick, s.Close);

        panel.gameObject.SetActive(false);
        return s;
    }

    static TMP_Text RowLabel(Button b)
    {
        TMP_Text t = b.GetComponentInChildren<TMP_Text>();
        t.fontSize = 50;
        return t;
    }

    static Button SmallButton(Transform parent, string name, string label, Color color, Vector2 pos)
    {
        Button b = MakeButton(parent, name, label, color, pos, new Vector2(360f, 110f));
        b.GetComponentInChildren<TMP_Text>().fontSize = 50;
        return b;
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
        Image img = rt.GetComponent<Image>();
        img.sprite = sPanel;
        img.type = Image.Type.Sliced;
        img.color = rim;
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
        cb.pressedColor = new Color(0.6f, 0.6f, 0.6f);
        cb.fadeDuration = 0.05f;
        b.colors = cb;

        if (!string.IsNullOrEmpty(label))
        {
            TMP_Text t = MakeText(rt, "Label", label, 64, color, Vector2.zero, size);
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

        Paddle p = go.AddComponent<Paddle>();
        p.body = body;
        p.glow = glow;
        p.color = Blue;

        return SavePrefab(go, "Paddle");
    }

    static GameObject BuildBallPrefab()
    {
        GameObject go = new GameObject("Ball");
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sBall;
        sr.sharedMaterial = unlit;
        sr.sortingOrder = OrderBall;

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
        return p;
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
        go.transform.position = new Vector3(0f, 0f, -10f);
        Camera cam = go.GetComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5.2f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.02f, 0.01f, 0.05f);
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
        bloom.threshold.Override(0.75f);
        bloom.intensity.Override(1.4f);
        bloom.scatter.Override(0.7f);
        Vignette vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.3f);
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

    static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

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
        sPause = SpriteAsset("icon_pause", 100f, Vector4.zero);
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
