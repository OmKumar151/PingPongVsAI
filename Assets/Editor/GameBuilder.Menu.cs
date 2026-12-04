using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

// Part of the one-time setup tool: the MainMenu scene, the Skins & Themes
// shop and the 50 cosmetic assets.
public static partial class GameBuilder
{
    const string CosmeticsDir = "Assets/Cosmetics/";

    // ==================================================================== main menu scene

    [MenuItem("Tools/Paddle Clash/Build Main Menu")]
    public static void BuildMainMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitMatPath);
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        ImportSprites();
        EnsureFolder("Assets", "Scenes");
        EnsureFolder("Assets", "Prefabs");
        CosmeticCatalog catalog = CreateCatalog();
        ShopCard cardPrefab = BuildShopCardPrefab();

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Camera cam = BuildCamera();
        themeGlows.Clear();
        Volume postFx = BuildPostFX(reuseExisting: true);

        // ---- Backdrop: a frozen rally behind the menu, in the equipped theme + skin
        SpriteRenderer bg = MakeSprite("Background", null, sBackground, Color.white, OrderBackground);
        Transform deco = new GameObject("Decoration").transform;
        SpriteRenderer ring = MakeSprite("Centre Ring", deco, sRing, WithAlpha(WallColor, 0.5f), OrderDecor);
        ring.transform.localScale = Vector3.one * 1.1f;
        SpriteRenderer dash = MakeSprite("Centre Line", deco, sDash, WithAlpha(WallColor, 0.6f), OrderDecor);
        dash.drawMode = SpriteDrawMode.Tiled;
        dash.size = new Vector2(0.2f, 9f);
        SpriteRenderer wallTop = DecoWall(deco, "Wall Top", 4.75f);
        SpriteRenderer wallBottom = DecoWall(deco, "Wall Bottom", -4.75f);
        GoalGlow(deco, "Left Glow", Blue, new Vector2(-7.25f, 0f), 0f, new Vector2(1.5f, 4.5f));
        GoalGlow(deco, "Right Glow", Pink, new Vector2(7.25f, 0f), 180f, new Vector2(1.5f, 4.5f));
        DecoPaddle(deco, "Paddle (your skin)", Blue, new Vector2(-7.3f, 1.4f), out SpriteRenderer paddleBody, out SpriteRenderer paddleGlow);
        DecoPaddle(deco, "Paddle Pink", Pink, new Vector2(7.3f, -2f), out _, out SpriteRenderer pinkGlow);
        SpriteRenderer ball = MakeSprite("Ball", deco, sBall, Color.white, OrderBall);
        ball.transform.position = new Vector2(5.2f, 3.6f);
        SpriteRenderer ballGlow = MakeSprite("Glow", ball.transform, sGlow, new Color(1f, 1f, 1f, 0.5f), OrderBallGlow);
        ballGlow.transform.localScale = Vector3.one * 0.6f;

        CosmeticApplier looks = new GameObject("Cosmetics").AddComponent<CosmeticApplier>();
        looks.catalog = catalog;
        looks.cam = cam;
        looks.background = bg;
        looks.walls = new[] { wallTop, wallBottom };
        looks.decor = new[] { ring, dash };
        themeGlows.AddRange(new[] { ballGlow, paddleGlow, pinkGlow });
        looks.glows = themeGlows.ToArray();
        looks.postFx = postFx;
        looks.ballSprite = ball;
        looks.ballGlow = ballGlow;
        looks.paddleBody = paddleBody;
        looks.paddleGlow = paddleGlow;

        // ---- Menu logic + sound
        MainMenu menu = new GameObject("Main Menu").AddComponent<MainMenu>();
        menu.sfx = menu.gameObject.AddComponent<AudioSource>();
        menu.sfx.playOnAwake = false;
        menu.clickSound = Sound("click");

        Transform canvas = BuildCanvas();

        // ---- Home screen: classic stacked buttons
        RectTransform home = Panel("Home", canvas, new Color(0.03f, 0.04f, 0.07f, 0.55f));
        RectTransform homeSafe = SafeRect(home);
        MakeText(homeSafe, "Title", "PADDLE CLASH", 150, Color.white, new Vector2(0f, 330f), new Vector2(1400f, 210f));
        MakeText(homeSafe, "Subtitle", "ARCADE TABLE TENNIS", 40, Gold, new Vector2(0f, 210f), new Vector2(1400f, 60f));
        Button play = MenuButton(homeSafe, "Play", "PLAY", Blue, new Vector2(0f, 75f));
        Button skins = MenuButton(homeSafe, "Skins & Themes", "SKINS & THEMES", Pink, new Vector2(0f, -65f));
        Button settingsButton = MenuButton(homeSafe, "Settings", "SETTINGS", SkyBlue, new Vector2(0f, -205f));
        Button quit = MenuButton(homeSafe, "Quit", "QUIT", Neutral, new Vector2(0f, -345f));

        // ---- Mode select screen
        RectTransform modes = Panel("Select Mode", canvas, new Color(0.03f, 0.04f, 0.07f, 0.55f));
        RectTransform modesSafe = SafeRect(modes);
        MakeText(modesSafe, "Header", "SELECT MODE", 100, Color.white, new Vector2(0f, 330f), new Vector2(1400f, 140f));
        ModeButton(menu, modesSafe, "1 PLAYER", "vs CPU", 0, Blue, new Vector2(-340f, 100f));
        ModeButton(menu, modesSafe, "2 PLAYERS", "1 vs 1", 1, Pink, new Vector2(340f, 100f));
        ModeButton(menu, modesSafe, "2 VS 2", "doubles: top + bottom", 2, Green, new Vector2(-340f, -110f));
        ModeButton(menu, modesSafe, "4 PLAYERS", "last one standing", 3, Orange, new Vector2(340f, -110f));
        Button back = SmallButton(modesSafe, "Back", "BACK", Neutral, new Vector2(-370f, -335f));
        Button abilities = MakeButton(modesSafe, "Abilities Switch", "ABILITIES: OFF", Gold, new Vector2(230f, -335f), new Vector2(640f, 130f));
        menu.abilitiesLabel = abilities.GetComponentInChildren<TMP_Text>();
        menu.abilitiesLabel.fontSize = 50;
        UnityEventTools.AddPersistentListener(abilities.onClick, menu.ToggleAbilities);
        modes.gameObject.SetActive(false);

        // ---- Coins, top right
        RectTransform topBar = SafeRect(canvas);
        topBar.name = "Top Bar";
        CoinCounter menuCoins = CoinCounter(topBar, "Coins", new Vector2(-40f, -30f), false, menu.sfx);
        RectTransform mc = (RectTransform)menuCoins.transform;
        mc.anchorMin = mc.anchorMax = mc.pivot = Vector2.one;

        // ---- Pop-up windows
        SettingsPanel settings = BuildSettingsPanel(canvas, menu.clickSound, menu.sfx);
        ShopPanel shop = BuildShopPanel(canvas, catalog, looks, cardPrefab, menu);

        menu.homePanel = home.gameObject;
        menu.modesPanel = modes.gameObject;
        menu.shop = shop;
        menu.settings = settings;
        UnityEventTools.AddPersistentListener(play.onClick, menu.ShowModes);
        UnityEventTools.AddPersistentListener(skins.onClick, shop.Open);
        UnityEventTools.AddPersistentListener(settingsButton.onClick, settings.Open);
        UnityEventTools.AddPersistentListener(quit.onClick, menu.Quit);
        UnityEventTools.AddPersistentListener(back.onClick, menu.ShowHome);

        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), MenuScenePath);
        SetBuildScenes();
        AssetDatabase.SaveAssets();
        Debug.Log("Paddle Clash: built main menu scene " + MenuScenePath + ". Press Play!");
    }

    static Button MenuButton(Transform parent, string name, string label, Color color, Vector2 pos)
    {
        Button b = MakeButton(parent, name, label, color, pos, new Vector2(640f, 115f));
        b.GetComponentInChildren<TMP_Text>().fontSize = 56;
        return b;
    }


    static Image UIImage(string name, Transform parent, Sprite sprite, bool sliced, Vector2 pos, Vector2 size)
    {
        Image img = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        img.transform.SetParent(parent, false);
        img.sprite = sprite;
        img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
        img.raycastTarget = false;
        img.rectTransform.anchoredPosition = pos;
        img.rectTransform.sizeDelta = size;
        return img;
    }

    static SpriteRenderer DecoWall(Transform parent, string name, float y)
    {
        SpriteRenderer sr = MakeSprite(name, parent, sWall, WallColor, OrderWall);
        sr.drawMode = SpriteDrawMode.Sliced;
        sr.size = new Vector2(17.4f, 0.5f);
        sr.transform.localPosition = new Vector2(0f, y);
        return sr;
    }

    // Decorative paddle (sprites only, no game logic)
    static void DecoPaddle(Transform parent, string name, Color color, Vector2 pos, out SpriteRenderer body, out SpriteRenderer glow)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.position = pos;
        t.rotation = Quaternion.Euler(0f, 0f, 90f);
        glow = MakeSprite("Glow", t, sPaddleGlow, WithAlpha(color, 0.45f), OrderPaddleGlow);
        glow.drawMode = SpriteDrawMode.Sliced;
        glow.size = new Vector2(2.8f, 1.2f);
        body = MakeSprite("Body", t, sPaddle, color, OrderPaddle);
        body.drawMode = SpriteDrawMode.Sliced;
        body.size = new Vector2(2f, 0.4f);
    }

    // ==================================================================== shop

    static ShopPanel BuildShopPanel(Transform canvas, CosmeticCatalog catalog, CosmeticApplier looks, ShopCard cardPrefab, MainMenu menu)
    {
        RectTransform panel = Panel("Skins & Themes", canvas, ScreenColor);
        ShopPanel shop = panel.gameObject.AddComponent<ShopPanel>();
        shop.catalog = catalog;
        shop.applier = looks;
        shop.cardPrefab = cardPrefab;
        shop.sfx = menu.sfx;
        shop.clickSound = menu.clickSound;
        shop.buySound = Sound("buy");
        shop.errorSound = Sound("error");

        RectTransform safe = SafeRect(panel);
        MakeText(safe, "Header", "SKINS & THEMES", 80, Pink, new Vector2(0f, 455f), new Vector2(1000f, 110f));

        shop.achievementsLabel = MakeText(safe, "Achievements", "ACHIEVEMENTS 0 / 10", 34, Color.white, Vector2.zero, new Vector2(700f, 90f));
        RectTransform ach = shop.achievementsLabel.rectTransform;
        ach.anchorMin = ach.anchorMax = ach.pivot = new Vector2(0f, 1f);
        ach.anchoredPosition = new Vector2(40f, -30f);
        shop.achievementsLabel.alignment = TextAlignmentOptions.Left;
        CoinCounter shopCoins = CoinCounter(safe, "Coins", new Vector2(-40f, -30f), false, menu.sfx);
        RectTransform sc = (RectTransform)shopCoins.transform;
        sc.anchorMin = sc.anchorMax = sc.pivot = Vector2.one;

        // Tabs
        Button skinsTab = MakeButton(safe, "Paddles Tab", "PADDLES", Blue, new Vector2(-330f, 345f), new Vector2(300f, 90f));
        Button ballsTab = MakeButton(safe, "Balls Tab", "BALLS", Green, new Vector2(0f, 345f), new Vector2(300f, 90f));
        Button themesTab = MakeButton(safe, "Themes Tab", "THEMES", Orange, new Vector2(330f, 345f), new Vector2(300f, 90f));
        skinsTab.GetComponentInChildren<TMP_Text>().fontSize = 46;
        ballsTab.GetComponentInChildren<TMP_Text>().fontSize = 46;
        themesTab.GetComponentInChildren<TMP_Text>().fontSize = 46;
        shop.skinsTab = skinsTab.image;
        shop.ballsTab = ballsTab.image;
        shop.themesTab = themesTab.image;
        UnityEventTools.AddPersistentListener(skinsTab.onClick, shop.ShowSkins);
        UnityEventTools.AddPersistentListener(ballsTab.onClick, shop.ShowBalls);
        UnityEventTools.AddPersistentListener(themesTab.onClick, shop.ShowThemes);

        // Scrolling grid of cards (5 per row)
        RectTransform scrollRt = new GameObject("Scroll View", typeof(RectTransform), typeof(Image), typeof(ScrollRect)).GetComponent<RectTransform>();
        scrollRt.SetParent(safe, false);
        scrollRt.sizeDelta = new Vector2(1560f, 610f);
        scrollRt.anchoredPosition = new Vector2(0f, -20f);
        scrollRt.GetComponent<Image>().color = new Color(0.06f, 0.075f, 0.1f);

        RectTransform viewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
        viewport.SetParent(scrollRt, false);
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = viewport.offsetMax = Vector2.zero;

        RectTransform content = new GameObject("Cards", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter)).GetComponent<RectTransform>();
        content.SetParent(viewport, false);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = Vector2.one;
        content.pivot = new Vector2(0.5f, 1f);
        content.sizeDelta = Vector2.zero;
        GridLayoutGroup grid = content.GetComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(280f, 330f);
        grid.spacing = new Vector2(25f, 25f);
        grid.padding = new RectOffset(10, 10, 15, 15);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 5;
        grid.childAlignment = TextAnchor.UpperCenter;
        content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect scroll = scrollRt.GetComponent<ScrollRect>();
        scroll.content = content;
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;
        shop.scroll = scroll;
        shop.grid = content;

        shop.messageLabel = MakeText(safe, "Message", "", 36, Gold, new Vector2(0f, -365f), new Vector2(1500f, 60f));
        Button back = SmallButton(safe, "Back", "BACK", Neutral, new Vector2(0f, -455f));
        UnityEventTools.AddPersistentListener(back.onClick, shop.Close);

        // Purchase confirmation
        RectTransform confirm = Panel("Confirm Purchase", panel, Dim);
        RectTransform box = Box(confirm, new Vector2(900f, 440f), Pink);
        shop.confirmText = MakeText(box, "Question", "BUY?", 50, Color.white, new Vector2(0f, 85f), new Vector2(820f, 180f));
        shop.confirmText.textWrappingMode = TextWrappingModes.Normal;
        Button yes = SmallButton(box, "Yes", "YES", Green, new Vector2(-200f, -115f));
        Button no = SmallButton(box, "No", "NO", Neutral, new Vector2(200f, -115f));
        UnityEventTools.AddPersistentListener(yes.onClick, shop.ConfirmYes);
        UnityEventTools.AddPersistentListener(no.onClick, shop.ConfirmNo);
        shop.confirmPanel = confirm.gameObject;
        confirm.gameObject.SetActive(false);

        panel.gameObject.SetActive(false);
        return shop;
    }

    static ShopCard BuildShopCardPrefab()
    {
        GameObject go = new GameObject("ShopCard", typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(280f, 330f);

        Image frame = go.GetComponent<Image>();
        frame.sprite = sPanel;
        frame.type = Image.Type.Sliced;

        Button button = go.GetComponent<Button>();
        ColorBlock cb = button.colors;
        cb.normalColor = cb.highlightedColor = cb.selectedColor = Color.white;
        cb.pressedColor = new Color(0.78f, 0.78f, 0.78f);
        cb.fadeDuration = 0.05f;
        button.colors = cb;

        Image preview = UIImage("Preview", rt, sPanel, true, new Vector2(0f, 62f), new Vector2(236f, 160f));
        Image dot = UIImage("Ball", preview.rectTransform, sBall, false, new Vector2(0f, 25f), new Vector2(52f, 52f));
        Image bar = UIImage("Paddle", preview.rectTransform, sPaddle, true, new Vector2(0f, -40f), new Vector2(150f, 28f));

        TMP_Text nameLabel = MakeText(rt, "Name", "NAME", 30, Color.white, new Vector2(0f, -48f), new Vector2(256f, 44f));
        nameLabel.enableAutoSizing = true;
        nameLabel.fontSizeMin = 16;
        nameLabel.fontSizeMax = 30;
        TMP_Text status = MakeText(rt, "Status", "", 26, Color.white, new Vector2(0f, -117f), new Vector2(256f, 84f));
        status.textWrappingMode = TextWrappingModes.Normal;
        status.enableAutoSizing = true;
        status.fontSizeMin = 14;
        status.fontSizeMax = 26;
        nameLabel.raycastTarget = status.raycastTarget = false;

        ShopCard card = go.AddComponent<ShopCard>();
        card.frame = frame;
        card.preview = preview;
        card.bar = bar;
        card.dot = dot;
        card.nameLabel = nameLabel;
        card.statusLabel = status;
        card.button = button;

        return SavePrefab(go, "ShopCard").GetComponent<ShopCard>();
    }

    // ==================================================================== the 50 skins & themes

    // name, hue (-1 = default look), how to unlock, and the achievement id / coin price / real price
    static readonly (string name, float hue, Cosmetic.UnlockType unlock, string value)[] SkinTable =
    {
        ("Classic", -1f, Cosmetic.UnlockType.Free, ""),
        ("Ember", 0.04f, Cosmetic.UnlockType.Achievement, "first_win"),
        ("Frostbite", 0.53f, Cosmetic.UnlockType.Achievement, "rally_10"),
        ("Golden Ace", 0.13f, Cosmetic.UnlockType.Achievement, "hard_win"),
        ("Phantom", 0.76f, Cosmetic.UnlockType.Achievement, "flawless"),
        ("Supernova", 0.95f, Cosmetic.UnlockType.Achievement, "max_speed"),
        ("Mint", 0.42f, Cosmetic.UnlockType.Coins, "150"),
        ("Lava", 0.02f, Cosmetic.UnlockType.Coins, "200"),
        ("Bubblegum", 0.9f, Cosmetic.UnlockType.Coins, "250"),
        ("Lime", 0.25f, Cosmetic.UnlockType.Coins, "300"),
        ("Ocean", 0.58f, Cosmetic.UnlockType.Coins, "400"),
        ("Sunset", 0.07f, Cosmetic.UnlockType.Coins, "500"),
        ("Grape", 0.78f, Cosmetic.UnlockType.Coins, "650"),
        ("Cherry", 0.97f, Cosmetic.UnlockType.Coins, "800"),
        ("Arctic", 0.5f, Cosmetic.UnlockType.Coins, "1000"),
        ("Toxic", 0.3f, Cosmetic.UnlockType.Coins, "1250"),
        ("Diamond", 0.55f, Cosmetic.UnlockType.RealMoney, "$0.99"),
        ("Inferno", 0.03f, Cosmetic.UnlockType.RealMoney, "$0.99"),
        ("Galaxy", 0.72f, Cosmetic.UnlockType.RealMoney, "$0.99"),
        ("Aurora", 0.38f, Cosmetic.UnlockType.RealMoney, "$0.99"),
        ("Royal", 0.68f, Cosmetic.UnlockType.RealMoney, "$1.99"),
        ("Venom", 0.28f, Cosmetic.UnlockType.RealMoney, "$1.99"),
        ("Solar Flare", 0.1f, Cosmetic.UnlockType.RealMoney, "$1.99"),
        ("Midnight", 0.64f, Cosmetic.UnlockType.RealMoney, "$1.99"),
        ("Prism", 0.83f, Cosmetic.UnlockType.RealMoney, "$2.99"),
        ("Plasma", 0.88f, Cosmetic.UnlockType.RealMoney, "$2.99"),
    };

    static readonly (string name, float hue, Cosmetic.UnlockType unlock, string value)[] ThemeTable =
    {
        ("Classic Table", -1f, Cosmetic.UnlockType.Free, ""),
        ("Night Court", -1f, Cosmetic.UnlockType.Free, ""),
        ("Retro Arcade", 0.12f, Cosmetic.UnlockType.Achievement, "rally_25"),
        ("Deep Sea", 0.58f, Cosmetic.UnlockType.Achievement, "teamwork"),
        ("Volcano", 0.03f, Cosmetic.UnlockType.Achievement, "party"),
        ("Synthwave", 0.85f, Cosmetic.UnlockType.Achievement, "veteran"),
        ("Matrix", 0.33f, Cosmetic.UnlockType.Achievement, "rich"),
        ("Forest", 0.3f, Cosmetic.UnlockType.Coins, "150"),
        ("Desert", 0.1f, Cosmetic.UnlockType.Coins, "200"),
        ("Ice Rink", 0.52f, Cosmetic.UnlockType.Coins, "250"),
        ("Candy", 0.92f, Cosmetic.UnlockType.Coins, "300"),
        ("Storm", 0.65f, Cosmetic.UnlockType.Coins, "400"),
        ("Sakura", 0.95f, Cosmetic.UnlockType.Coins, "500"),
        ("Twilight", 0.75f, Cosmetic.UnlockType.Coins, "650"),
        ("Rust", 0.06f, Cosmetic.UnlockType.Coins, "800"),
        ("Jade", 0.45f, Cosmetic.UnlockType.Coins, "1250"),
        ("Cyber City", 0.5f, Cosmetic.UnlockType.RealMoney, "$0.99"),
        ("Nebula", 0.8f, Cosmetic.UnlockType.RealMoney, "$0.99"),
        ("Gold Rush", 0.13f, Cosmetic.UnlockType.RealMoney, "$0.99"),
        ("Abyss", 0.6f, Cosmetic.UnlockType.RealMoney, "$0.99"),
        ("Blood Moon", 0f, Cosmetic.UnlockType.RealMoney, "$1.99"),
        ("Crystal", 0.55f, Cosmetic.UnlockType.RealMoney, "$1.99"),
        ("Hologram", 0.47f, Cosmetic.UnlockType.RealMoney, "$1.99"),
        ("Eclipse", 0.7f, Cosmetic.UnlockType.RealMoney, "$1.99"),
        ("Vaporwave", 0.88f, Cosmetic.UnlockType.RealMoney, "$2.99"),
        ("Starlight", 0.15f, Cosmetic.UnlockType.RealMoney, "$2.99"),
    };

    // Ball skins: name, hue (-1 = plain white), unlock, value, shape sprite ("" = round)
    static readonly (string name, float hue, Cosmetic.UnlockType unlock, string value, string shape)[] BallTable =
    {
        ("Classic", -1f, Cosmetic.UnlockType.Free, "", ""),
        ("Comet", 0.08f, Cosmetic.UnlockType.Achievement, "rally_25", ""),
        ("Lucky Star", 0.14f, Cosmetic.UnlockType.Achievement, "flawless", "ball_star"),
        ("Hex Nut", 0.6f, Cosmetic.UnlockType.Achievement, "party", "ball_hex"),
        ("Pixel", 0.33f, Cosmetic.UnlockType.Coins, "150", "ball_square"),
        ("Ruby", 0.98f, Cosmetic.UnlockType.Coins, "200", "ball_diamond"),
        ("Donut", 0.9f, Cosmetic.UnlockType.Coins, "250", "ball_ring"),
        ("Tennis", 0.2f, Cosmetic.UnlockType.Coins, "300", ""),
        ("Pearl", 0.55f, Cosmetic.UnlockType.Coins, "400", ""),
        ("Ember Cube", 0.05f, Cosmetic.UnlockType.Coins, "500", "ball_square"),
        ("Amethyst", 0.78f, Cosmetic.UnlockType.Coins, "700", "ball_diamond"),
        ("Halo", 0.15f, Cosmetic.UnlockType.Coins, "900", "ball_ring"),
        ("Supernova", 0.95f, Cosmetic.UnlockType.RealMoney, "$0.99", "ball_star"),
        ("Plasma Core", 0.85f, Cosmetic.UnlockType.RealMoney, "$0.99", ""),
        ("Frost Gem", 0.52f, Cosmetic.UnlockType.RealMoney, "$0.99", "ball_diamond"),
        ("Toxic Hex", 0.3f, Cosmetic.UnlockType.RealMoney, "$0.99", "ball_hex"),
        ("Galaxy Ring", 0.72f, Cosmetic.UnlockType.RealMoney, "$1.99", "ball_ring"),
        ("Gold Star", 0.13f, Cosmetic.UnlockType.RealMoney, "$1.99", "ball_star"),
        ("Ice Cube", 0.5f, Cosmetic.UnlockType.RealMoney, "$1.99", "ball_square"),
        ("Black Hole", 0.75f, Cosmetic.UnlockType.RealMoney, "$2.99", "ball_hex"),
    };

    // Bump this when the tables above change: an older catalog is rebuilt once.
    const int CatalogVersion = 4;

    // Creates the cosmetic assets the first time only, so Inspector edits are kept.
    static CosmeticCatalog CreateCatalog()
    {
        string path = CosmeticsDir + "Catalog.asset";
        CosmeticCatalog existing = AssetDatabase.LoadAssetAtPath<CosmeticCatalog>(path);
        if (existing != null && existing.version >= CatalogVersion) return existing;
        if (existing != null) AssetDatabase.DeleteAsset("Assets/Cosmetics");

        EnsureFolder("Assets", "Cosmetics");
        EnsureFolder("Assets/Cosmetics", "Paddle Skins");
        EnsureFolder("Assets/Cosmetics", "Ball Skins");
        EnsureFolder("Assets/Cosmetics", "Themes");

        CosmeticCatalog catalog = ScriptableObject.CreateInstance<CosmeticCatalog>();
        catalog.skins = MakeCosmetics(Cosmetic.Kind.Skin, SkinTable);
        catalog.themes = MakeCosmetics(Cosmetic.Kind.Theme, ThemeTable);

        var ballRows = new (string name, float hue, Cosmetic.UnlockType unlock, string value)[BallTable.Length];
        for (int i = 0; i < BallTable.Length; i++)
            ballRows[i] = (BallTable[i].name, BallTable[i].hue, BallTable[i].unlock, BallTable[i].value);
        catalog.balls = MakeCosmetics(Cosmetic.Kind.Ball, ballRows);
        for (int i = 0; i < BallTable.Length; i++)
        {
            if (BallTable[i].shape == "") continue;
            catalog.balls[i].ballSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + BallTable[i].shape + ".png");
            EditorUtility.SetDirty(catalog.balls[i]);
        }
        catalog.version = CatalogVersion;
        AssetDatabase.CreateAsset(catalog, path);
        return catalog;
    }

    static Cosmetic[] MakeCosmetics(Cosmetic.Kind kind, (string name, float hue, Cosmetic.UnlockType unlock, string value)[] table)
    {
        var list = new List<Cosmetic>();
        string folder = kind == Cosmetic.Kind.Skin ? "Paddle Skins/" : kind == Cosmetic.Kind.Ball ? "Ball Skins/" : "Themes/";

        for (int i = 0; i < table.Length; i++)
        {
            var row = table[i];
            Cosmetic c = ScriptableObject.CreateInstance<Cosmetic>();
            c.kind = kind;
            c.displayName = row.name;
            c.id = kind.ToString().ToLower() + "_" + row.name.ToLower().Replace(' ', '_');
            c.unlock = row.unlock;
            if (row.unlock == Cosmetic.UnlockType.Achievement) c.achievementId = row.value;
            if (row.unlock == Cosmetic.UnlockType.Coins) c.coinPrice = int.Parse(row.value);
            if (row.unlock == Cosmetic.UnlockType.RealMoney)
            {
                c.realPrice = row.value;
                c.productId = "paddleclash." + c.id;
            }

            // Paid items get a second colour, so they look a bit fancier
            bool fancy = row.unlock == Cosmetic.UnlockType.RealMoney;
            // Every theme is a flat, solid-coloured table: no glow, no bloom
            c.backgroundTint = Color.clear;           // hides the old grid picture
            c.glow = 0f;
            c.bloom = 0f;
            if (row.name == "Classic Table")
            {
                // The default: a plain blue table with white lines, no glow
                c.cameraColor = new Color(0.09f, 0.22f, 0.4f);
                c.wallColor = new Color(0.93f, 0.94f, 0.96f);
                c.decorColor = Color.white;
            }
            else if (row.name == "Night Court")
            {
                // Second free table: dark slate with white lines
                c.cameraColor = new Color(0.1f, 0.12f, 0.16f);
                c.wallColor = new Color(0.85f, 0.87f, 0.9f);
                c.decorColor = Color.white;
            }
            else if (row.hue >= 0f)
            {
                float h = row.hue, h2 = Mathf.Repeat(row.hue + (fancy ? 0.14f : 0f), 1f);
                c.ballColor = Color.HSVToRGB(h, 0.3f, 1f);
                c.trailColor = Color.HSVToRGB(h2, 0.6f, 1f);
                c.paddleColor = Color.HSVToRGB(h, 0.65f, 0.95f);   // rich but not glowing
                if (kind == Cosmetic.Kind.Ball) c.ballColor = Color.HSVToRGB(h, 0.6f, 1f);
                if (kind == Cosmetic.Kind.Theme)
                {
                    // A coloured table with light walls and lines
                    c.cameraColor = Color.HSVToRGB(h, 0.55f, 0.32f);
                    c.wallColor = Color.HSVToRGB(h, 0.15f, 0.95f);
                    c.decorColor = Color.HSVToRGB(h2, 0.15f, 1f);
                }
            }
            else
            {
                // Classic skin / ball: the default look
                c.paddleColor = Blue;
                c.wallColor = c.decorColor = WallColor;
            }

            AssetDatabase.CreateAsset(c, CosmeticsDir + folder + (i + 1).ToString("00") + " " + row.name + ".asset");
            list.Add(c);
        }
        return list.ToArray();
    }
}
