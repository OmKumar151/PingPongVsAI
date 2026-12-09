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

        // ---- Backdrop: only the theme's colour here. The menu used to show a frozen
        // rally (walls, centre line, paddles, ball), but those sat under the title and
        // buttons on many screens. The menu's own art is UI (MenuBackdrop) instead.
        SpriteRenderer bg = MakeSprite("Background", null, sBackground, Color.white, OrderBackground);

        CosmeticApplier looks = new GameObject("Cosmetics").AddComponent<CosmeticApplier>();
        looks.catalog = catalog;
        looks.cam = cam;
        looks.background = bg;
        looks.walls = new SpriteRenderer[0];
        looks.decor = new SpriteRenderer[0];
        looks.glows = themeGlows.ToArray();
        looks.postFx = postFx;

        // ---- Menu logic + sound
        MainMenu menu = new GameObject("Main Menu").AddComponent<MainMenu>();
        menu.sfx = menu.gameObject.AddComponent<AudioSource>();
        menu.sfx.playOnAwake = false;
        menu.clickSound = Sound("click");
        menu.music = MusicPlayer(menu.transform, "menu_music");

        Transform canvas = BuildCanvas();
        MenuBackdrop(canvas);

        // ---- Home screen: classic stacked buttons
        RectTransform home = Panel("Home", canvas, new Color(0.03f, 0.04f, 0.07f, 0.55f));
        RectTransform homeSafe = SafeRect(home);
        MakeText(homeSafe, "Title", "PADDLE CLASH", 150, Color.white, new Vector2(0f, 330f), new Vector2(1400f, 210f));
        MakeText(homeSafe, "Subtitle", "ARCADE TABLE TENNIS", 40, Gold, new Vector2(0f, 210f), new Vector2(1400f, 60f));
        Button play = MenuButton(homeSafe, "Play", "PLAY", Blue, new Vector2(HomeColumnX, 95f));
        Button bestButton = MenuButton(homeSafe, "Best Scores", "BEST SCORES", Gold, new Vector2(HomeColumnX, -30f));
        Button skins = MenuButton(homeSafe, "Skins & Themes", "SKINS & THEMES", Pink, new Vector2(HomeColumnX, -155f));
        Button settingsButton = MenuButton(homeSafe, "Settings", "SETTINGS", SkyBlue, new Vector2(HomeColumnX, -280f));
        Button quit = MenuButton(homeSafe, "Quit", "QUIT", Neutral, new Vector2(HomeColumnX, -405f));
        Button statsButton = MakeButton(homeSafe, "Stats", "STATS", SkyBlue, Vector2.zero, new Vector2(260f, 95f));
        RectTransform sb = (RectTransform)statsButton.transform;
        sb.anchorMin = sb.anchorMax = sb.pivot = new Vector2(0f, 1f);
        sb.anchoredPosition = new Vector2(170f, -30f);
        statsButton.GetComponentInChildren<TMP_Text>().fontSize = 46;
        LogoBadge(homeSafe);

        // Profile: the player's avatar, top left, beside Stats
        RectTransform profileRt = new GameObject("Profile", typeof(RectTransform)).GetComponent<RectTransform>();
        profileRt.SetParent(homeSafe, false);
        profileRt.anchorMin = profileRt.anchorMax = profileRt.pivot = new Vector2(0f, 1f);
        profileRt.anchoredPosition = new Vector2(40f, -22f);
        profileRt.sizeDelta = new Vector2(110f, 110f);
        menu.profileButtonAvatar = AvatarFace(profileRt, 110f, AvatarBadges[0].color, AvatarBadges[0].icon, AvatarBadges[0].iconColor, false);
        Button profileButton = profileRt.gameObject.AddComponent<Button>();
        profileButton.targetGraphic = menu.profileButtonAvatar.face;

        // ---- Mode select screen
        RectTransform modes = Panel("Select Mode", canvas, new Color(0.03f, 0.04f, 0.07f, 0.55f));
        RectTransform modesSafe = SafeRect(modes);
        MakeText(modesSafe, "Header", "SELECT MODE", 90, Color.white, new Vector2(0f, 420f), new Vector2(1400f, 120f));
        // Which modes suit this screen (MainMenu fills it in from the device size)
        menu.deviceLabel = MakeText(modesSafe, "Device Hint", "This screen: PHONE", 32, new Color(0.75f, 0.79f, 0.86f), new Vector2(0f, 342f), new Vector2(1400f, 46f));
        menu.deviceLabel.fontStyle = FontStyles.Normal;
        menu.deviceLabel.raycastTarget = false;
        // Each mode carries a tag saying which screens it suits
        ModeButton(menu, modesSafe, "1 PLAYER", "vs CPU", 0, Blue, new Vector2(-340f, 205f), "ANY SCREEN", false);
        ModeButton(menu, modesSafe, "2 PLAYERS", "1 vs 1", 1, Pink, new Vector2(340f, 205f), "PHONE OR TABLET", false);
        ModeButton(menu, modesSafe, "2 VS 2", "doubles: top + bottom", 2, Green, new Vector2(-340f, 0f), "BEST ON TABLET", true);
        ModeButton(menu, modesSafe, "4 PLAYERS", "last one standing", 3, Orange, new Vector2(340f, 0f), "BEST ON TABLET", true);
        Button tournament = MakeButton(modesSafe, "TOURNAMENT", "TOURNAMENT\n<size=55%><alpha=#AA>beat 5 CPU rivals in a row",
                                       Coral, new Vector2(0f, -178f), new Vector2(1320f, 130f));
        UnityEventTools.AddIntPersistentListener(tournament.onClick, menu.PlayMode, (int)GameManager.Mode.Tournament);
        Button back = SmallButton(modesSafe, "Back", "BACK", Neutral, new Vector2(-370f, -370f));
        Button abilities = MakeButton(modesSafe, "Abilities Switch", "ABILITIES: OFF", Gold, new Vector2(230f, -370f), new Vector2(640f, 130f));
        menu.abilitiesLabel = abilities.GetComponentInChildren<TMP_Text>();
        menu.abilitiesLabel.fontSize = 50;
        UnityEventTools.AddPersistentListener(abilities.onClick, menu.ToggleAbilities);
        modes.gameObject.SetActive(false);
        SpreadVertically(homeSafe);
        SpreadVertically(modesSafe);

        // ---- Coins, top right
        RectTransform topBar = SafeRect(canvas);
        topBar.name = "Top Bar";
        CoinCounter menuCoins = CoinCounter(topBar, "Coins", new Vector2(-40f, -30f), false, menu.sfx);
        RectTransform mc = (RectTransform)menuCoins.transform;
        mc.anchorMin = mc.anchorMax = mc.pivot = Vector2.one;

        // ---- Pop-up windows
        SettingsPanel settings = BuildSettingsPanel(canvas, menu.clickSound, menu.sfx, menu.music);
        ShopPanel shop = BuildShopPanel(canvas, catalog, looks, cardPrefab, menu);
        BuildBestTimesPanel(canvas, menu);
        BuildStatsPanel(canvas, menu);
        BuildDailyPanel(canvas, menu);
        BuildProfilePanel(canvas, menu);
        BuildDeviceTipPanel(canvas, menu);
        UnityEventTools.AddPersistentListener(settings.onGuideDone, menu.ShowModes);
        UnityEventTools.AddPersistentListener(profileButton.onClick, menu.OpenProfile);
        menu.coinSound = Sound("coin");

        menu.homePanel = home.gameObject;
        menu.modesPanel = modes.gameObject;
        menu.shop = shop;
        menu.settings = settings;
        UnityEventTools.AddPersistentListener(play.onClick, menu.ShowModes);
        UnityEventTools.AddPersistentListener(bestButton.onClick, menu.ShowBestTimes);
        UnityEventTools.AddPersistentListener(statsButton.onClick, menu.OpenStats);
        UnityEventTools.AddPersistentListener(skins.onClick, shop.Open);
        UnityEventTools.AddPersistentListener(settingsButton.onClick, settings.Open);
        UnityEventTools.AddPersistentListener(quit.onClick, menu.Quit);
        UnityEventTools.AddPersistentListener(back.onClick, menu.ShowHome);

        menu.loading = BuildLoadingScreen();

        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), MenuScenePath);
        SetBuildScenes();
        AssetDatabase.SaveAssets();
        Debug.Log("Paddle Clash: built main menu scene " + MenuScenePath + ". Press Play!");
    }

    // "Best on a tablet" pop-up, shown once per mode when 2 vs 2 / 4 Players is picked on a phone
    static void BuildDeviceTipPanel(Transform canvas, MainMenu menu)
    {
        RectTransform panel = Panel("Device Tip", canvas, Dim);
        menu.deviceTipPanel = panel.gameObject;
        RectTransform box = Box(panel, new Vector2(1000f, 640f), Orange);
        MakeText(box, "Title", "BIGGER SCREEN?", 80, Orange, new Vector2(0f, 220f), new Vector2(920f, 110f));
        menu.deviceTipText = MakeText(box, "Message", "This mode plays best on a TABLET.", 38, Color.white, new Vector2(0f, 15f), new Vector2(860f, 260f));
        menu.deviceTipText.textWrappingMode = TextWrappingModes.Normal;
        menu.deviceTipText.fontStyle = FontStyles.Normal;
        menu.deviceTipText.enableAutoSizing = true;
        menu.deviceTipText.fontSizeMin = 26f;
        menu.deviceTipText.fontSizeMax = 38f;
        menu.deviceTipText.lineSpacing = 6f;
        Button play = MakeButton(box, "Play Anyway", "PLAY ANYWAY", Green, new Vector2(-190f, -225f), new Vector2(480f, 120f));
        Button back = MakeButton(box, "Back", "BACK", Neutral, new Vector2(260f, -225f), new Vector2(340f, 120f));
        play.GetComponentInChildren<TMP_Text>().fontSize = 50;
        back.GetComponentInChildren<TMP_Text>().fontSize = 50;
        UnityEventTools.AddPersistentListener(play.onClick, menu.DevicePlayAnyway);
        UnityEventTools.AddPersistentListener(back.onClick, menu.DeviceTipBack);
        panel.gameObject.SetActive(false);
    }

    static Button MenuButton(Transform parent, string name, string label, Color color, Vector2 pos)
    {
        Button b = MakeButton(parent, name, label, color, pos, new Vector2(640f, 105f));
        b.GetComponentInChildren<TMP_Text>().fontSize = 52;
        return b;
    }

    // Best Scores window: wins against the CPU, one tab per difficulty. Every place on
    // the board is its own row object (Rank, Name, Score, Time) in a scrolling list.
    static void BuildBestTimesPanel(Transform canvas, MainMenu menu)
    {
        RectTransform panel = Panel("Best Scores", canvas, Dim);
        RectTransform box = Box(panel, new Vector2(1100f, 1000f), Gold);
        MakeText(box, "Header", "BEST SCORES", 86, Gold, new Vector2(0f, 405f), new Vector2(1000f, 110f));
        menu.bestHeader = MakeText(box, "Board", "", 34, Color.white, new Vector2(0f, 330f), new Vector2(1040f, 50f));

        var tabs = new List<Image>();
        string[] names = { "EASY", "NORMAL", "HARD" };
        Color[] colors = { Green, Blue, Pink };
        for (int i = 0; i < 3; i++)
        {
            Button tab = MakeButton(box, names[i] + " Tab", names[i], colors[i], new Vector2(-330f + 330f * i, 245f), new Vector2(300f, 90f));
            tab.GetComponentInChildren<TMP_Text>().fontSize = 44;
            UnityEventTools.AddIntPersistentListener(tab.onClick, menu.BestTimesTab, i);
            tabs.Add(tab.image);
        }
        menu.bestTabs = tabs.ToArray();

        // Column titles, lined up with the row cells below
        RectTransform columns = new GameObject("Column Titles", typeof(RectTransform)).GetComponent<RectTransform>();
        columns.SetParent(box, false);
        columns.anchoredPosition = new Vector2(0f, 162f);
        columns.sizeDelta = new Vector2(RowWidth, 50f);
        Color dim = new Color(0.68f, 0.71f, 0.77f);
        RowCells(columns, "#", "NAME", "SCORE", "TIME", 30, dim);

        // Scrolling list
        RectTransform scrollRt = new GameObject("Scores List", typeof(RectTransform), typeof(Image), typeof(ScrollRect)).GetComponent<RectTransform>();
        scrollRt.SetParent(box, false);
        scrollRt.anchoredPosition = new Vector2(0f, -95f);
        scrollRt.sizeDelta = new Vector2(RowWidth + 40f, 470f);
        Image listBg = scrollRt.GetComponent<Image>();
        listBg.sprite = sPanel;
        listBg.type = Image.Type.Sliced;
        listBg.color = new Color(0.09f, 0.11f, 0.15f);

        RectTransform viewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
        viewport.SetParent(scrollRt, false);
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = new Vector2(20f, 12f);
        viewport.offsetMax = new Vector2(-20f, -12f);

        RectTransform content = new GameObject("Rows", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter)).GetComponent<RectTransform>();
        content.SetParent(viewport, false);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = Vector2.one;
        content.pivot = new Vector2(0.5f, 1f);
        content.sizeDelta = Vector2.zero;
        VerticalLayoutGroup layout = content.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 8f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = layout.childControlHeight = false;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var rows = new List<GameObject>();
        for (int i = 0; i < Progress.BestScoresKept; i++)
        {
            RectTransform row = new GameObject("Row " + (i + 1), typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            row.SetParent(content, false);
            row.sizeDelta = new Vector2(RowWidth, 74f);
            Image bg = row.GetComponent<Image>();
            bg.sprite = sPanel;
            bg.type = Image.Type.Sliced;
            bg.color = i % 2 == 0 ? new Color(0.19f, 0.23f, 0.31f) : new Color(0.16f, 0.19f, 0.26f);
            bg.raycastTarget = true; // lets a finger drag the list
            RowCells(row, (i + 1).ToString(), "NAME", "3 - 0", "00:00.0", 38, Color.white);
            rows.Add(row.gameObject);
        }
        menu.bestRows = rows.ToArray();

        ScrollRect scroll = scrollRt.GetComponent<ScrollRect>();
        scroll.content = content;
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Elastic;
        scroll.scrollSensitivity = 40f;
        menu.bestScroll = scroll;

        menu.bestEmpty = MakeText(scrollRt, "No Scores Yet", "", 40, Color.white, Vector2.zero, new Vector2(RowWidth - 40f, 200f));
        menu.bestEmpty.textWrappingMode = TextWrappingModes.Normal;
        menu.bestEmpty.raycastTarget = false;

        Button back = SmallButton(box, "Back", "BACK", Neutral, new Vector2(0f, -415f));
        UnityEventTools.AddPersistentListener(back.onClick, menu.CloseBestTimes);

        menu.bestPanel = panel.gameObject;
        panel.gameObject.SetActive(false);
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

    // The home screen's buttons and the logo badge are centred as one group:
    // 640 px of buttons, a 100 px gap, then the 440 px badge. The title stays
    // centred above both.
    const float HomeColumnX = -270f, BadgeX = 370f;

    // Big "Paddle Clash" badge on the home screen, right of the button column:
    // crossed team paddles and a ball on a gold-rimmed disc, with a ribbon.
    // Anchored to the centre like the buttons, so the pair stays balanced on any width.
    static void LogoBadge(Transform homeSafe)
    {
        RectTransform badge = new GameObject("Logo Badge", typeof(RectTransform)).GetComponent<RectTransform>();
        badge.SetParent(homeSafe, false);
        badge.anchorMin = badge.anchorMax = badge.pivot = new Vector2(0.5f, 0.5f);
        badge.sizeDelta = new Vector2(440f, 440f);
        badge.anchoredPosition = new Vector2(BadgeX, -40f);

        UIImage("Shadow", badge, sBall, false, new Vector2(8f, -12f), new Vector2(390f, 390f)).color = new Color(0f, 0f, 0f, 0.35f);
        UIImage("Disc", badge, sBall, false, Vector2.zero, new Vector2(380f, 380f)).color = PanelColor;
        UIImage("Rim", badge, sRing, false, Vector2.zero, new Vector2(384f, 384f)).color = Gold;
        UIImage("Inner Ring", badge, sRing, false, Vector2.zero, new Vector2(318f, 318f)).color = WithAlpha(WallColor, 0.25f);

        Image blue = UIImage("Paddle Blue", badge, sPaddle, true, new Vector2(0f, 5f), new Vector2(250f, 54f));
        blue.color = Blue;
        blue.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 50f);
        Image pink = UIImage("Paddle Pink", badge, sPaddle, true, new Vector2(0f, 5f), new Vector2(250f, 54f));
        pink.color = Pink;
        pink.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -50f);
        UIImage("Ball", badge, sBall, false, new Vector2(0f, 105f), new Vector2(64f, 64f)).color = Color.white;

        Image ribbon = UIImage("Ribbon", badge, sButton, true, new Vector2(0f, -150f), new Vector2(440f, 92f));
        ribbon.color = Gold;
        MakeText(ribbon.rectTransform, "Label", "PADDLE CLASH", 44, DarkText, new Vector2(0f, 2f), new Vector2(420f, 80f)).raycastTarget = false;
    }

    // Menu-only art behind every menu screen: a blue team stripe in the bottom-left
    // corner and a pink one in the top-right. Anchored to the corners, so on any
    // screen shape they stay clear of the centred title and buttons.
    static void MenuBackdrop(Transform canvas)
    {
        RectTransform root = new GameObject("Menu Backdrop", typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(canvas, false);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = root.offsetMax = Vector2.zero;

        CornerStripes(root, "Blue Stripes", Blue, Vector2.zero, 35f);
        CornerStripes(root, "Pink Stripes", Pink, Vector2.one, 35f);
    }

    // One wide band plus a thin one beside it, centred on a screen corner
    static void CornerStripes(RectTransform parent, string name, Color color, Vector2 corner, float angle)
    {
        RectTransform group = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        group.SetParent(parent, false);
        group.anchorMin = group.anchorMax = corner;
        group.anchoredPosition = Vector2.zero;
        group.sizeDelta = Vector2.zero;
        group.localRotation = Quaternion.Euler(0f, 0f, angle);

        // The thin band sits on the side facing the middle of the screen
        float inward = corner.y < 0.5f ? 1f : -1f;
        Stripe(group, "Band", WithAlpha(color, 0.75f), new Vector2(0f, 0f), new Vector2(900f, 170f));
        Stripe(group, "Line", WithAlpha(color, 0.75f), new Vector2(0f, inward * 150f), new Vector2(900f, 34f));
    }

    static void Stripe(RectTransform parent, string name, Color color, Vector2 pos, Vector2 size)
    {
        Image img = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        img.transform.SetParent(parent, false);
        img.color = color;
        img.raycastTarget = false;
        img.rectTransform.anchoredPosition = pos;
        img.rectTransform.sizeDelta = size;
    }

    const float RowWidth = 940f;

    // The four cells of a board row (Rank, Name, Score, Time), in that order
    static void RowCells(Transform row, string rank, string name, string score, string time, float size, Color color)
    {
        TMP_Text r = MakeText(row, "Rank", rank, size, color, new Vector2(-415f, 0f), new Vector2(90f, 70f));
        TMP_Text n = MakeText(row, "Name", name, size, color, new Vector2(-120f, 0f), new Vector2(420f, 70f));
        n.alignment = TextAlignmentOptions.Left;
        TMP_Text s = MakeText(row, "Score", score, size, color, new Vector2(185f, 0f), new Vector2(170f, 70f));
        TMP_Text t = MakeText(row, "Time", time, size, color, new Vector2(375f, 0f), new Vector2(190f, 70f));
        foreach (TMP_Text cell in new[] { r, n, s, t }) cell.raycastTarget = false;
    }

    // ==================================================================== profile

    // Avatar badges: a solid team colour with a ball shape (or coin / power-up)
    static readonly (string id, Color color, string icon, Color iconColor)[] AvatarBadges =
    {
        ("blue", new Color(0.2f, 0.55f, 0.95f), "ball", Color.white),
        ("pink", new Color(0.93f, 0.3f, 0.5f), "ball_star", Color.white),
        ("green", new Color(0.27f, 0.72f, 0.4f), "ball_diamond", Color.white),
        ("orange", new Color(0.98f, 0.55f, 0.18f), "ball_hex", Color.white),
        ("gold", new Color(0.98f, 0.76f, 0.2f), "ball_star", new Color(0.1f, 0.12f, 0.17f)),
        ("sky", new Color(0.35f, 0.72f, 0.95f), "ball_ring", Color.white),
        ("coral", new Color(0.95f, 0.45f, 0.4f), "ball_square", Color.white),
        ("coin", new Color(0.25f, 0.29f, 0.37f), "coin", Color.white),
        ("power", new Color(0.55f, 0.4f, 0.9f), "powerup", Color.white),
    };

    static Sprite ArtSprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/" + name + ".png");

    // A round face (solid colour) with an icon, and a hidden round photo on top
    static MainMenu.AvatarView AvatarFace(RectTransform parent, float size, Color color, string icon, Color iconColor, bool photoShown)
    {
        var view = new MainMenu.AvatarView();
        view.face = UIImage("Face", parent, sBall, false, Vector2.zero, new Vector2(size, size));
        view.face.color = color;
        view.face.raycastTarget = true;

        view.icon = UIImage("Icon", view.face.transform, ArtSprite(icon), false, Vector2.zero, new Vector2(size * 0.56f, size * 0.56f));
        view.icon.color = iconColor;
        view.icon.preserveAspect = true;
        view.icon.enabled = !photoShown;

        Image mask = UIImage("Mask", view.face.transform, sBall, false, Vector2.zero, new Vector2(size, size));
        mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        view.photo = new GameObject("Photo", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        view.photo.transform.SetParent(mask.transform, false);
        view.photo.rectTransform.anchorMin = Vector2.zero;
        view.photo.rectTransform.anchorMax = Vector2.one;
        view.photo.rectTransform.offsetMin = view.photo.rectTransform.offsetMax = Vector2.zero;
        view.photo.raycastTarget = false;
        mask.gameObject.SetActive(photoShown);
        return view;
    }

    // Profile window: big avatar, Google Play name + sign in, and the avatar row
    // (the Google profile picture first, shown once it has downloaded)
    static void BuildProfilePanel(Transform canvas, MainMenu menu)
    {
        RectTransform panel = Panel("Profile", canvas, Dim);
        RectTransform box = Box(panel, new Vector2(1300f, 880f), SkyBlue);
        MakeText(box, "Header", "PROFILE", 86, SkyBlue, new Vector2(0f, 345f), new Vector2(1200f, 110f));

        RectTransform big = new GameObject("Big Avatar", typeof(RectTransform)).GetComponent<RectTransform>();
        big.SetParent(box, false);
        big.anchoredPosition = new Vector2(-400f, 110f);
        big.sizeDelta = new Vector2(230f, 230f);
        menu.profileBigAvatar = AvatarFace(big, 230f, AvatarBadges[0].color, AvatarBadges[0].icon, AvatarBadges[0].iconColor, false);
        menu.profileBigAvatar.face.raycastTarget = false;

        menu.profileName = MakeText(box, "Name", "GUEST", 64, Color.white, new Vector2(180f, 185f), new Vector2(760f, 90f));
        menu.profileName.alignment = TextAlignmentOptions.Left;
        menu.profileName.overflowMode = TextOverflowModes.Ellipsis;
        menu.profileStatus = MakeText(box, "Status", "PLAYING AS GUEST", 36, new Color(0.78f, 0.81f, 0.87f), new Vector2(180f, 95f), new Vector2(760f, 100f));
        menu.profileStatus.alignment = TextAlignmentOptions.Left;
        menu.profileStatus.raycastTarget = menu.profileName.raycastTarget = false;

        menu.signInButton = MakeButton(box, "Sign In", "SIGN IN WITH GOOGLE PLAY", Green, new Vector2(130f, -5f), new Vector2(660f, 100f));
        menu.signInButton.GetComponentInChildren<TMP_Text>().fontSize = 34;
        UnityEventTools.AddPersistentListener(menu.signInButton.onClick, menu.SignIn);

        MakeText(box, "Choose", "CHOOSE AVATAR", 34, new Color(0.68f, 0.71f, 0.77f), new Vector2(0f, -115f), new Vector2(1200f, 50f)).raycastTarget = false;

        RectTransform row = new GameObject("Avatars", typeof(RectTransform), typeof(HorizontalLayoutGroup)).GetComponent<RectTransform>();
        row.SetParent(box, false);
        row.anchoredPosition = new Vector2(0f, -215f);
        row.sizeDelta = new Vector2(1240f, 100f);
        HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 16f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = layout.childControlHeight = false;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;

        var tiles = new List<Button>();
        var ids = new List<string>();
        tiles.Add(AvatarTile(row, "Google Photo", new Color(0.25f, 0.29f, 0.37f), "ball", Color.white, true));
        ids.Add(Progress.GoogleAvatar);
        foreach (var badge in AvatarBadges)
        {
            tiles.Add(AvatarTile(row, "Avatar " + badge.id, badge.color, badge.icon, badge.iconColor, false));
            ids.Add(badge.id);
        }
        menu.avatarTiles = tiles.ToArray();
        menu.avatarIds = ids.ToArray();

        Button back = SmallButton(box, "Back", "BACK", Neutral, new Vector2(0f, -360f));
        UnityEventTools.AddPersistentListener(back.onClick, menu.CloseProfile);

        menu.profilePanel = panel.gameObject;
        panel.gameObject.SetActive(false);
    }

    // One avatar choice: a gold "Selected" ring behind the round face
    static Button AvatarTile(RectTransform row, string name, Color color, string icon, Color iconColor, bool photo)
    {
        RectTransform tile = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        tile.SetParent(row, false);
        tile.sizeDelta = new Vector2(100f, 100f);

        Image ring = UIImage("Selected", tile, sBall, false, Vector2.zero, new Vector2(100f, 100f));
        ring.color = Gold;
        ring.gameObject.SetActive(false);

        MainMenu.AvatarView face = AvatarFace(tile, 84f, color, icon, iconColor, photo);
        Button b = tile.gameObject.AddComponent<Button>();
        b.targetGraphic = face.face;
        return b;
    }

    // Daily reward: Day 1-7 tiles (today's in gold) and a CLAIM button
    static void BuildDailyPanel(Transform canvas, MainMenu menu)
    {
        RectTransform panel = Panel("Daily Reward", canvas, Dim);
        RectTransform box = Box(panel, new Vector2(1300f, 640f), Gold);
        MakeText(box, "Header", "DAILY REWARD", 86, Gold, new Vector2(0f, 230f), new Vector2(1200f, 110f));

        var days = new List<Image>();
        for (int i = 0; i < 7; i++)
        {
            Image tile = UIImage("Day " + (i + 1), box, sPanel, true, new Vector2(-516f + 172f * i, 40f), new Vector2(156f, 200f));
            tile.color = PanelColor;
            MakeText(tile.rectTransform, "Day", "DAY " + (i + 1), 30, Color.white, new Vector2(0f, 68f), new Vector2(150f, 44f)).raycastTarget = false;
            UIImage("Coin", tile.rectTransform, sCoin, false, new Vector2(0f, 6f), new Vector2(64f, 64f)).preserveAspect = true;
            MakeText(tile.rectTransform, "Amount", Progress.DailyRewards[i].ToString(), 40, Color.white, new Vector2(0f, -60f), new Vector2(150f, 54f)).raycastTarget = false;
            days.Add(tile);
        }
        menu.dailyDays = days.ToArray();

        menu.dailyInfo = MakeText(box, "Info", "", 32, Color.white, new Vector2(0f, -120f), new Vector2(1220f, 100f));
        menu.dailyInfo.textWrappingMode = TextWrappingModes.Normal;
        Button claim = MakeButton(box, "Claim", "CLAIM", Green, new Vector2(0f, -235f), new Vector2(520f, 110f));
        menu.dailyButtonLabel = claim.GetComponentInChildren<TMP_Text>();
        menu.dailyButtonLabel.fontSize = 48;
        UnityEventTools.AddPersistentListener(claim.onClick, menu.ClaimDaily);

        menu.dailyPanel = panel.gameObject;
        panel.gameObject.SetActive(false);
    }

    // Stats: one row object per stat (name on the left, value on the right), scrolling
    static void BuildStatsPanel(Transform canvas, MainMenu menu)
    {
        RectTransform panel = Panel("Stats", canvas, Dim);
        RectTransform box = Box(panel, new Vector2(1100f, 1000f), SkyBlue);
        MakeText(box, "Header", "STATS", 86, SkyBlue, new Vector2(0f, 405f), new Vector2(1000f, 110f));

        RectTransform scrollRt = new GameObject("Stats List", typeof(RectTransform), typeof(Image), typeof(ScrollRect)).GetComponent<RectTransform>();
        scrollRt.SetParent(box, false);
        scrollRt.anchoredPosition = new Vector2(0f, 10f);
        scrollRt.sizeDelta = new Vector2(RowWidth + 40f, 700f);
        Image listBg = scrollRt.GetComponent<Image>();
        listBg.sprite = sPanel;
        listBg.type = Image.Type.Sliced;
        listBg.color = new Color(0.09f, 0.11f, 0.15f);

        RectTransform viewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
        viewport.SetParent(scrollRt, false);
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = new Vector2(20f, 12f);
        viewport.offsetMax = new Vector2(-20f, -12f);

        RectTransform content = new GameObject("Rows", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter)).GetComponent<RectTransform>();
        content.SetParent(viewport, false);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = Vector2.one;
        content.pivot = new Vector2(0.5f, 1f);
        content.sizeDelta = Vector2.zero;
        VerticalLayoutGroup layout = content.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 8f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = layout.childControlHeight = false;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var values = new List<TMP_Text>();
        for (int i = 0; i < Progress.StatNames.Length; i++)
        {
            RectTransform row = new GameObject(Progress.StatNames[i], typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            row.SetParent(content, false);
            row.sizeDelta = new Vector2(RowWidth, 72f);
            Image bg = row.GetComponent<Image>();
            bg.sprite = sPanel;
            bg.type = Image.Type.Sliced;
            bg.color = i % 2 == 0 ? new Color(0.19f, 0.23f, 0.31f) : new Color(0.16f, 0.19f, 0.26f);

            TMP_Text name = MakeText(row, "Name", Progress.StatNames[i].ToUpper(), 34, new Color(0.78f, 0.81f, 0.87f), new Vector2(-170f, 0f), new Vector2(560f, 70f));
            name.alignment = TextAlignmentOptions.Left;
            TMP_Text value = MakeText(row, "Value", "-", 36, Color.white, new Vector2(270f, 0f), new Vector2(340f, 70f));
            value.alignment = TextAlignmentOptions.Right;
            name.raycastTarget = value.raycastTarget = false;
            values.Add(value);
        }
        menu.statValues = values.ToArray();

        ScrollRect scroll = scrollRt.GetComponent<ScrollRect>();
        scroll.content = content;
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Elastic;
        scroll.scrollSensitivity = 40f;
        menu.statsScroll = scroll;

        Button back = SmallButton(box, "Back", "BACK", Neutral, new Vector2(0f, -415f));
        UnityEventTools.AddPersistentListener(back.onClick, menu.CloseStats);

        menu.statsPanel = panel.gameObject;
        panel.gameObject.SetActive(false);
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

        // Spread the header, tabs, message and Back over the screen height, and
        // let the card list fill the space between tabs and message, so a taller
        // screen shows more cards instead of empty bands.
        float listTop = -20f + 305f, listBottom = -20f - 305f;
        scrollRt.anchorMin = new Vector2(0.5f, 0.5f + listBottom / DesignHeight);
        scrollRt.anchorMax = new Vector2(0.5f, 0.5f + listTop / DesignHeight);
        scrollRt.sizeDelta = new Vector2(1560f, 0f);
        scrollRt.anchoredPosition = Vector2.zero;
        SpreadVertically(safe);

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
