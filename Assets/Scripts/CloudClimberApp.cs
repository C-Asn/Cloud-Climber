using System;
using UnityEngine;
using CloudClimber;

// All art and sound are generated locally. No downloaded assets or scene wiring required.
public sealed partial class CloudClimberApp : MonoBehaviour
{
    enum Page { Home, Characters, Settings, Levels, Game, Pause, Result, NewGame, Help, Wardrobe }
    Page page;
    Progress progress;
    ClimbGame game;
    Texture2D circle, white, gradient;
    GUIStyle text, button;
    Font font;
    AudioSource music, effects;
    float accumulator, uiTime;
    bool settled;
    int gradientTheme = -1;
    string toast = "";
    float toastUntil;
    bool phoneControls;
    readonly Rect leftControl = new Rect(22, 835, 90, 70);
    readonly Rect rightControl = new Rect(126, 835, 90, 70);
    readonly Rect jumpControl = new Rect(382, 835, 136, 70);
    bool leftHeld, rightHeld, jumpHeld;
    readonly string[] names = { "Mochi", "Peaches", "Minty", "Luna", "Sunny", "Cosmo", "Biscuit", "Pico", "Nimbo", "Clover", "Cloudlet", "Puddle", "Pixel", "Taffy", "Boo", "Honey", "Pippa", "Stella" };
    readonly string[] bios = { "A tiny dreamer with a very big sky.", "Sweet, rosy, and ready for adventure.", "A little leaf. A lot of courage.", "The moon's most curious companion.", "A pocketful of golden sunshine.", "Made of stardust and good wishes.", "A soft square with a brave heart.", "A tiny triangle reaching for the stars.", "A floppy-eared puppy made of mist.", "A curious kitten with marshmallow paws.", "A sky-blue puppy with ribbon-soft ears.", "A round little frog with giant dreams.", "A pocket robot with a square smile.", "A triangle fox with a candy-soft heart.", "A shy ghost who is afraid of heights.", "A square bear with honey-gold paws.", "A rosy bunny with a spring in her step.", "A celestial princess with starlit wings." };
    readonly Color[] skins = { Hex("FFF1DF"), Hex("FFB9C6"), Hex("A5E7CD"), Hex("CBB9F4"), Hex("FFDA76"), Hex("89D4EF"), Hex("EAC69A"), Hex("F4BEA0"), Hex("E8F4FF"), Hex("C4DFBE"), Hex("CEEAF7"), Hex("ABD67C"), Hex("A5BEE5"), Hex("F6B684"), Hex("F2EDFF"), Hex("DDB578"), Hex("F6D7E8"), Hex("E9D5FA") };
    readonly string[] themes = { "Daydream Meadows", "The Fading Sun", "Whispering Hollow", "Stormveil Abyss", "The Last Ascent" };
    readonly string[] subtitles = { "A small step. A sky full of possibility.", "Follow the clouds into the golden hour.", "Some dreams only bloom after dark.", "Let a little wild wind carry your courage.", "Where the sky keeps its brightest wishes." };
    readonly string[] tops = { "A7DCEB", "946B84", "292B48", "152D39", "120E20" };
    readonly string[] bottoms = { "F9EBD3", "E4B19A", "716780", "50666F", "622E48" };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (FindFirstObjectByType<Camera>() == null)
        {
            var camera = new GameObject("Sky camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Hex("182638");
        }
        if (FindFirstObjectByType<AudioListener>() == null)
            FindFirstObjectByType<Camera>().gameObject.AddComponent<AudioListener>();
        if (FindFirstObjectByType<CloudClimberApp>() == null)
            new GameObject("Cloud Climber").AddComponent<CloudClimberApp>();
    }
    static Color Hex(string value) { Color c; ColorUtility.TryParseHtmlString("#" + value, out c); return c; }
    void Awake()
    {
        Application.targetFrameRate = 60;
        try { progress = JsonUtility.FromJson<Progress>(PlayerPrefs.GetString("CloudClimber.Save.v1", "")); }
        catch { progress = null; }
        if (progress == null) progress = new Progress(); progress.Repair();
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        white = Texture2D.whiteTexture;
        circle = new Texture2D(128, 128, TextureFormat.RGBA32, false);
        for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++)
        {
            float a = Mathf.Clamp01((63 - Vector2.Distance(new Vector2(x, y), new Vector2(63.5f, 63.5f))) / 1.2f);
            circle.SetPixel(x, y, new Color(1, 1, 1, a));
        }
        circle.Apply();
        CreateSymbols();
        InitSurvivalArt();
        gradient = new Texture2D(1, 256); gradient.wrapMode = TextureWrapMode.Clamp;
        music = gameObject.AddComponent<AudioSource>(); music.loop = true; music.volume = .18f;
        music.clip = MakeMusic(); music.Play(); effects = gameObject.AddComponent<AudioSource>();
        InitWindAudio();
        ApplySettings();
    }
    void Save() { PlayerPrefs.SetString("CloudClimber.Save.v1", JsonUtility.ToJson(progress)); PlayerPrefs.Save(); }
    void OnApplicationPause(bool paused) { if (paused && page == Page.Game) page = Page.Pause; Save(); }
    void OnApplicationFocus(bool focus) { if (!focus && page == Page.Game) page = Page.Pause; }
    void OnApplicationQuit() { Bank(); Save(); }
    void OnDestroy()
    {
        if (circle != null) Destroy(circle); if (gradient != null) Destroy(gradient);
        if (heartSymbol != null) Destroy(heartSymbol); if (boltSymbol != null) Destroy(boltSymbol); if (triangleSymbol != null) Destroy(triangleSymbol);
        if (darknessMask != null) Destroy(darknessMask);
        if (batSilhouette != null) Destroy(batSilhouette);
        if (windAudio != null && windAudio.clip != null) Destroy(windAudio.clip);
    }
    void ApplySettings()
    {
        QualitySettings.SetQualityLevel(progress.quality, true);
        Application.targetFrameRate = progress.quality == 0 ? 30 : 60;
        music.mute = !progress.music; Save();
        phoneControls = progress.controlMode == 2 || (progress.controlMode == 0 && Application.isMobilePlatform);
    }
    void StartLevel(int level)
    {
        Bank(); game = new ClimbGame(level); settled = false; accumulator = 0;
        game.OnEvent = message => { if (progress.sound) Tone(message == "spring" ? 1250 : message == "jump" ? 640 : 920); };
        page = Page.Game;
    }
    void Bank()
    {
        if (game == null || settled) return;
        progress.coins += game.earned;
        if (game.won) progress.highestLevel = Mathf.Max(progress.highestLevel, Mathf.Min(30, game.level + 1));
        settled = true; Save();
    }
    void Update()
    {
        uiTime += Time.unscaledDeltaTime;
        UpdateWindAudio();
        if (!Application.isMobilePlatform && Input.GetKeyDown(KeyCode.F11)) Screen.fullScreen = !Screen.fullScreen;
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (page == Page.Game) page = Page.Pause;
            else if (page == Page.Pause) page = Page.Game;
            else if (page != Page.Result) page = Page.Home;
            return;
        }
        if (page != Page.Game || game == null) return;
        leftHeld = false; rightHeld = false; jumpHeld = false;
        bool jumpPressed = Input.GetKeyDown(KeyCode.Space);
        if (phoneControls)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled) continue;
                Vector2 point = ScreenToCanvas(touch.position);
                leftHeld |= leftControl.Contains(point); rightHeld |= rightControl.Contains(point);
                jumpHeld |= jumpControl.Contains(point);
                jumpPressed |= jumpControl.Contains(point) && touch.phase == TouchPhase.Began;
            }
            // Mouse support lets the phone controls be tested on a computer.
            if (Input.touchCount == 0 && Input.GetMouseButton(0))
            {
                Vector2 point = ScreenToCanvas(Input.mousePosition);
                leftHeld = leftControl.Contains(point); rightHeld = rightControl.Contains(point);
                jumpHeld = jumpControl.Contains(point);
                jumpPressed |= jumpHeld && Input.GetMouseButtonDown(0);
            }
        }
        bool leftKey = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
        bool rightKey = Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
        game.moveInput = ((rightKey || rightHeld) ? 1 : 0) - ((leftKey || leftHeld) ? 1 : 0);
        if (jumpPressed) game.QueueJump();
        accumulator += Mathf.Min(Time.unscaledDeltaTime, .1f);
        while (accumulator >= 1f / 120f) { game.Step(1f / 120f); accumulator -= 1f / 120f; }
        if (game.won || game.lost) { Bank(); page = Page.Result; }
    }
    Vector2 ScreenToCanvas(Vector2 point)
    {
        float scale = Mathf.Min(Screen.width / 540f, Screen.height / 960f);
        return new Vector2((point.x - (Screen.width - 540 * scale) / 2) / scale,
            (Screen.height - point.y - (Screen.height - 960 * scale) / 2) / scale);
    }
    void OnGUI()
    {
        if (progress == null || circle == null) return;
        GUI.depth = 0;
        GUI.color = Hex("182638"); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), white); GUI.color = Color.white;
        float scale = Mathf.Min(Screen.width / 540f, Screen.height / 960f);
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 540 * scale) / 2, (Screen.height - 960 * scale) / 2, 0), Quaternion.identity, new Vector3(scale, scale, 1));
        text = new GUIStyle(GUI.skin.label) { font = font, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        button = new GUIStyle(GUI.skin.button) { normal = { background = Texture2D.whiteTexture, textColor = Hex("254451") },
            hover = { background = Texture2D.whiteTexture, textColor = Hex("254451") }, active = { background = Texture2D.whiteTexture, textColor = Hex("254451") }, font = font, fontSize = 20, fontStyle = FontStyle.Bold, border = new RectOffset(0,0,0,0) };
        int theme = game != null && (page == Page.Game || page == Page.Pause || page == Page.Result) ? (game.level - 1) / 6 : 0;
        GUI.BeginGroup(new Rect(0, 0, 540, 960));
        Background(theme);
        switch (page)
        {
            case Page.Home: Home(); break;
            case Page.Characters: Characters(); break;
            case Page.Settings: Settings(); break;
            case Page.Levels: Levels(); break;
            case Page.Game: World(); break;
            case Page.Pause: World(); Modal(false); break;
            case Page.Result: World(); Modal(true); break;
            case Page.NewGame: Home(); ResetDialog(); break;
            case Page.Help: Help(); break;
            case Page.Wardrobe: Wardrobe(); break;
        }
        if (uiTime < toastUntil) { Panel(new Rect(45, 870, 450, 48), Hex("254451")); Label(toast, new Rect(50, 870, 440, 48), 16, Color.white); }
        GUI.EndGroup(); GUI.matrix = Matrix4x4.identity;
    }
    void Background(int theme)
    {
        if (gradientTheme != theme)
        {
            for (int i = 0; i < 256; i++) gradient.SetPixel(0, i, Color.Lerp(Hex(bottoms[theme]), Hex(tops[theme]), i / 255f));
            gradient.Apply(); gradientTheme = theme;
        }
        GUI.DrawTexture(new Rect(0, 0, 540, 960), gradient);
        Disc(422, 157, 96, new Color(1, .98f, .85f, .4f)); Disc(422, 157, 70, new Color(1, .98f, .85f, .8f));
        if (theme >= 2) for (int i = 0; i < 24; i++) Disc((i * 97 + 17) % 530, (i * 151 + 20) % 740, i % 3 + 2, new Color(1,1,1,.55f));
        int count = progress.quality == 0 ? 5 : 10;
        for (int i = 0; i < count; i++)
        {
            float drift = progress.reducedMotion ? 0 : uiTime * (3 + i % 3);
            float x = (i * 173 + drift) % 760 - 110;
            DrawCloud(x, 200 + (i * 137) % 700, 100 + i % 3 * 40, new Color(1,1,1,.18f));
        }
        DrawCloud(85, 930, 270, new Color(1,1,1,.35f)); DrawCloud(420, 965, 350, new Color(1,1,1,.5f));
        if (theme >= 2) DarkSky(theme);
    }
    void Home()
    {
        Label("A LITTLE COURAGE. A LOT OF SKY.", new Rect(30, 64, 480, 30), 13, Hex("426E7C"));
        Label("Cloud\nClimber", new Rect(30, 103, 480, 172), 68, Hex("254451"), true);
        Label("30 LEVELS OF ADVENTURE", new Rect(30, 283, 480, 30), 15, Hex("426E7C"));
        float bob = progress.reducedMotion ? 0 : Mathf.Sin(uiTime * 2) * 7;
        DrawCloud(270, 480, 250, new Color(1,1,1,.95f)); Character(270, 419 + bob, 1.75f, progress.equipped, false);
        Label("Your next little adventure starts here.", new Rect(30, 526, 480, 30), 17, Hex("426E7C"));
        if (Button("Play game  >", 90, 586, 360, 62, Hex("FFD780"))) StartLevel(progress.highestLevel);
        if (Button("Characters", 90, 664, 174, 55, Color.white)) page = Page.Characters;
        if (Button("Settings", 276, 664, 174, 55, Color.white)) page = Page.Settings;
        if (Button("Choose a level", 90, 735, 360, 50, new Color(1,1,1,.6f))) page = Page.Levels;
        if (Button("New Game", 90, 800, 174, 44, Hex("FFE3D8"))) page = Page.NewGame;
        if (Button("Help / How to play", 276, 800, 174, 44, Color.white)) page = Page.Help;
        if (Button("Quit", 434, 20, 80, 36, Color.white))
        {
            Bank(); Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
        Label(phoneControls ? "Auto-walk. < / > changes direction. JUMP to leap." : "Auto-walk. A/D or arrows change direction. SPACE jumps.", new Rect(40, 854, 460, 34), 14, Hex("426E7C"));
        Coin(221, 923, 11); Label(progress.coins + " coins saved", new Rect(242, 904, 220, 36), 15, Hex("254451"), false, TextAnchor.MiddleLeft);
    }
    void ResetDialog()
    {
        Box(new Rect(0, 0, 540, 960), new Color(.08f,.16f,.23f,.65f));
        Panel(new Rect(40, 280, 460, 350), Hex("FFF8E9"));
        Label("Start a new adventure?", new Rect(65, 305, 410, 55), 27, Hex("254451"), true);
        Label("This resets coins to 0, returns to level 1, and locks all companions except Mochi. Your settings stay the same.", new Rect(75, 375, 390, 90), 18, Hex("426E7C"));
        if (Button("Reset & start", 80, 495, 380, 50, Hex("FFD780")))
        {
            // Discard the old run before saving so it cannot bank coins after reset.
            game = null; settled = true; toastUntil = 0; progress.ResetAdventure(); Save(); StartLevel(1);
        }
        if (Button("Cancel", 80, 560, 380, 44, Hex("E4EDEA"))) page = Page.Home;
    }
    void Header(string title, string subtitle)
    {
        if (Button("<", 24, 25, 50, 44, Color.white)) page = Page.Home;
        Label(title, new Rect(85, 25, 360, 45), 27, Hex("254451"), true);
        Label(subtitle, new Rect(30, 84, 480, 42), 15, Hex("426E7C"));
    }
    void Characters()
    {
        Header("Your sky companions", progress.coins + " coins  /  Unlock a friend. Keep them forever.");
        for (int slot = 0; slot < 6; slot++)
        {
            int i = shopPage * 6 + slot; if (i >= names.Length) break;
            float x = 25 + slot % 2 * 258, y = 147 + slot / 2 * 249;
            Panel(new Rect(x, y, 232, 231), new Color(1,1,1,.78f));
            Character(x + 116, y + 48, .85f, i, false);
            Label(names[i], new Rect(x + 8, y + 87, 216, 26), 21, Hex("254451"), true);
            Label(bios[i], new Rect(x + 15, y + 113, 202, 34), 11, Hex("426E7C"));
            string caption = progress.equipped == i ? "Equipped" : progress.owned[i] ? "Equip" : "Unlock / " + Progress.Prices[i] + " coins";
            if (Button(caption, x + 14, y + 153, 204, 35, progress.equipped == i ? Hex("B5E5D3") : Hex("FFE3A8")))
            {
                if (progress.EquipOrBuy(i)) { Save(); Toast(names[i] + " is ready to climb!"); }
                else Toast("Collect " + (Progress.Prices[i] - progress.coins) + " more coins to unlock " + names[i] + ".");
            }
            if (progress.owned[i])
            {
                if (Button("Dress up", x + 14, y + 195, 204, 29, Color.white)) { wardrobeCharacter = i; accessoryPreview = new AccessoryPreview(i); page = Page.Wardrobe; }
            }
            else Label("Unlock this friend to dress up", new Rect(x+12,y+195,208,27),11,Hex("687E87"));
        }
        if (Button("< Previous", 30, 898, 165, 40, Color.white)) shopPage = Mathf.Max(0,shopPage-1);
        Label((shopPage + 1) + " / " + ((names.Length+5)/6), new Rect(200, 898, 140, 40), 18, Hex("254451"));
        if (Button("Next >", 345, 898, 165, 40, Color.white)) shopPage = Mathf.Min((names.Length-1)/6,shopPage+1);
    }
    void Settings()
    {
        Header("Make yourself at home", "A few little things, just the way you like them.");
        Panel(new Rect(30, 156, 480, 590), new Color(1,1,1,.8f));
        Label("Visual quality", new Rect(54, 180, 400, 38), 23, Hex("254451"), true, TextAnchor.MiddleLeft);
        for (int i = 0; i < 3; i++) if (Button(new[] { "Low", "Medium", "High" }[i], 54 + i * 148, 236, 136, 48, progress.quality == i ? Hex("B5E5D3") : Hex("E9F0EF"))) { progress.quality = i; ApplySettings(); }
        Toggle("Music", "A soft little melody in the lobby and sky.", 320, ref progress.music);
        Toggle("Sound effects", "Jump and collection chimes.", 438, ref progress.sound);
        Toggle("Reduced motion", "Still menu characters and background clouds.", 556, ref progress.reducedMotion);
        Label("Controls / preview mode", new Rect(40, 765, 460, 32), 22, Hex("254451"), true);
        for (int i = 0; i < 3; i++)
            if (Button(new[] { "Auto", "Computer", "Phone" }[i], 35 + i * 160, 808, 150, 45, progress.controlMode == i ? Hex("B5E5D3") : Color.white))
            { progress.controlMode = i; ApplySettings(); }
        Label("A/D or Left/Right: change walking direction. Space: jump.\nPhone mode adds left, right and jump buttons.\nEsc: pause. F11: toggle full screen on computer.", new Rect(40, 869, 460, 70), 14, Hex("426E7C"));
    }
    void Toggle(string title, string hint, float y, ref bool value)
    {
        Label(title, new Rect(54, y, 270, 32), 22, Hex("254451"), true, TextAnchor.MiddleLeft);
        Label(hint, new Rect(54, y + 38, 300, 44), 13, Hex("426E7C"), false, TextAnchor.MiddleLeft);
        if (Button(value ? "ON" : "OFF", 382, y + 3, 95, 44, value ? Hex("B5E5D3") : Hex("E4E9EA"))) { value = !value; ApplySettings(); }
    }
    void Levels()
    {
        Header("A sky full of adventures", "30 summits. Five worlds. One brave little dreamer.");
        for (int t = 0; t < 5; t++)
        {
            float y = 151 + t * 143;
            Label(themes[t], new Rect(30, y, 480, 32), 21, Hex("254451"), true, TextAnchor.MiddleLeft);
            for (int j = 0; j < 6; j++)
            {
                int n = t * 6 + j + 1; bool unlocked = n <= progress.highestLevel;
                GUI.enabled = unlocked;
                if (Button(unlocked ? n.ToString("00") : "-", 30 + j * 82, y + 47, 70, 59, n == progress.highestLevel ? Hex("FFD780") : Color.white)) StartLevel(n);
                GUI.enabled = true;
            }
        }
        Label("New cloud tricks appear as you climb.\nEvery sixth summit opens a new sky.", new Rect(35, 882, 470, 56), 15, Hex("426E7C"));
    }
    float WorldY(float y) { return (phoneControls ? 800 : 900) - (y - game.cameraY); }
    void World()
    {
        DrawWindZones();
        foreach (var c in game.clouds)
        {
            float sy = WorldY(c.y); if (!c.active || sy < -90 || sy > 1000) continue;
            Color color = c.kind == CloudKind.Spring ? Hex("BCE8AC") : c.kind == CloudKind.Ice ? Hex("BFE9F9") : c.kind == CloudKind.Ember ? Hex("E9999D") : c.kind == CloudKind.Thunder ? Hex("65718B") : Color.white;
            DrawCloud(c.x, sy + 15, c.width, color);
            PlatformDetails(c,sy);
            float popAge = game.time - c.replacedAt;
            if (popAge >= 0 && popAge < .35f)
                for (int puff = 0; puff < 6; puff++)
                {
                    float angle = puff * Mathf.PI / 3;
                    Disc(c.x + Mathf.Cos(angle) * (30 + popAge * 110), sy + 8 + Mathf.Sin(angle) * (16 + popAge * 70), 8 * (1 - popAge / .35f), new Color(1,1,1,1-popAge/.35f));
                }
            string mark = c.kind == CloudKind.Ember ? "HOT" : c.kind == CloudKind.Thunder ? (game.Charged(c) ? "ZAP!" : "Z z") : "";
            Label(mark, new Rect(c.x - 50, sy + 4, 100, 28), 13, c.kind == CloudKind.Thunder ? Hex("FFE38D") : Hex("766884"), true);
            if (c == game.clouds[game.clouds.Count - 1])
            {
                Box(new Rect(c.x - 2, sy - 84, 4, 73), Hex("426E7C")); Panel(new Rect(c.x + 2, sy - 84, 65, 31), Hex("FFD780"));
                Label("GOAL", new Rect(c.x + 2, sy - 84, 65, 31), 13, Hex("254451"), true);
            }
        }
        foreach (var p in game.pickups)
        {
            if (p.taken) continue; float sy = WorldY(p.y); if (sy < -30 || sy > 980) continue;
            if (p.kind == PickupKind.Coin) Coin(p.x, sy, 12);
            else
            {
                if (p.kind == PickupKind.Boost)
                { Disc(p.x, sy, 19, Hex("FFE49A")); Symbol(boltSymbol, new Rect(p.x-12,sy-16,24,32), Hex("946523")); }
                else
                {
                    float pulse=progress.reducedMotion?0:Mathf.Sin(game.time*3+p.x)*2;
                    Disc(p.x,sy,27+pulse,new Color(1,.84f,.45f,.2f));
                    Disc(p.x,sy,20,Hex("F4CB74")); Disc(p.x,sy,17,Hex("7E527E"));
                    Symbol(heartSymbol,new Rect(p.x-13,sy-13,26,26),Hex("F3A6CB"));
                    Box(new Rect(p.x-2,sy-8,4,16),Color.white); Box(new Rect(p.x-8,sy-2,16,4),Color.white);
                    for(int star=0;star<3;star++)
                    {
                        float angle=star*Mathf.PI*2/3+(progress.reducedMotion?0:game.time*.6f);
                        float sx=p.x+Mathf.Cos(angle)*30, syStar=sy+Mathf.Sin(angle)*26;
                        Box(new Rect(sx-3,syStar-1,6,2),Hex("FFF2B8")); Box(new Rect(sx-1,syStar-3,2,6),Hex("FFF2B8"));
                    }
                }
            }
        }
        DrawWindLabels();
        DrawEnemiesAndLava();
        if (game.time < game.shieldUntil) Disc(game.x, WorldY(game.y), 37, new Color(.7f, 1, 1, .35f));
        Character(game.x, WorldY(game.y), .82f, progress.equipped, !game.grounded, game.vy < -180 || game.time < game.scaredUntil || game.lost);
        DrawDarkness();
        DrawWindWarnings();
        Panel(new Rect(18, 17, 504, 94), new Color(1,1,1,.95f));
        for (int h = 0; h < 3; h++)
        {
            Symbol(heartSymbol, new Rect(32+h*31,30,25,25), h < game.lives ? Hex("EC7385") : Hex("A7B2BF"));
            if (h >= game.lives) Symbol(heartSymbol,new Rect(36+h*31,33,17,17),Color.white);
        }
        Label("LEVEL " + game.level.ToString("00") + " / 30", new Rect(143, 26, 180, 28), 17, Hex("254451"), true);
        Label(themes[(game.level - 1) / 6], new Rect(32, 73, 240, 25), 13, Hex("426E7C"), false, TextAnchor.MiddleLeft);
        Label("Coins " + game.earned, new Rect(330, 26, 110, 29), 14, Hex("254451"));
        Box(new Rect(290, 82, 140, 5), Hex("DCE9EA")); Box(new Rect(290, 82, 140 * Mathf.Clamp01(game.y / game.goalY), 5), Hex("E9B75C"));
        if (Button("II", 451, 32, 54, 49, Hex("E6F0ED")) && page == Page.Game) page = Page.Pause;
        if (game.time < game.noticeUntil) { Panel(new Rect(35, 127, 470, 50), new Color(1,1,1,.93f)); Label(game.notice, new Rect(45, 127, 450, 50), 15, Hex("254451"), true); }
        if (!game.hasSteered && page == Page.Game)
        {
            Panel(new Rect(35, 190, 470, 82), Hex("254451"));
            Label(phoneControls ? "AUTO-WALK IS ON\nTap < or > to change direction. JUMP to leap." : "AUTO-WALK IS ON\nA/D or arrows change direction. SPACE jumps.", new Rect(50, 196, 440, 70), 17, Color.white, true);
        }
        string tip = game.level >= 26 ? "The Last Ascent: watch the storms. Keep your nerve." : game.level >= 21 ? "Red clouds heat up! Jump again within 0.65 seconds." : game.level >= 16 ? "The wind changes your pace. Stay alert." : game.level >= 11 ? "Breaking clouds return after 3 seconds. Keep climbing!" : game.level >= 3 ? "Green springs launch you. Blue ice makes turns slippery." : "Collect + for a rescue heart. Lightning powers one jump.";
        Panel(new Rect(20, 920, 500, 30), new Color(1,1,1,.72f)); Label(tip, new Rect(25, 919, 490, 32), 12, Hex("254451"));
        if (game.boostCharges > 0) { Panel(new Rect(275, 55, 160, 20), Hex("FFE49A")); Label("LIGHTNING READY x1", new Rect(275, 55, 160, 20), 11, Hex("254451"), true); }
        if (phoneControls && page == Page.Game)
        {
            DrawControl(leftControl, "<", leftHeld); DrawControl(rightControl, ">", rightHeld); DrawControl(jumpControl, "JUMP", jumpHeld);
        }
        SurvivalStatus();
    }
    void DrawControl(Rect rect, string caption, bool held)
    {
        Panel(rect, held ? Hex("FFD780") : new Color(1,1,1,.93f));
        Label(caption, rect, 27, Hex("254451"), true);
    }
    void Modal(bool result)
    {
        Box(new Rect(0, 0, 540, 960), new Color(.08f,.16f,.23f,.6f));
        Panel(new Rect(45, 240, 450, 493), Hex("FFF8E9"));
        Character(270, 291, 1.15f, progress.equipped, false, result && game.lost);
        string title = !result ? "A little breather" : game.won ? (game.level == 30 ? "The sky is yours!" : "Summit reached!") : "One more little leap?";
        Label(title, new Rect(65, 356, 410, 50), 29, Hex("254451"), true);
        Label(!result ? "Your adventure will be right here." : game.won ? subtitles[(game.level - 1) / 6] : "Every great climber starts with another try.", new Rect(74, 415, 392, 55), 16, Hex("426E7C"));
        if (result) Label("+ " + game.earned + " coins saved   /   Wallet " + progress.coins, new Rect(75, 478, 390, 32), 17, Hex("426E7C"), true);
        string main = !result ? "Continue" : game.won && game.level < 30 ? "Next level  >" : "Try again";
        if (Button(main, 90, 539, 360, 55, Hex("FFD780")))
        {
            if (!result) page = Page.Game;
            else StartLevel(game.won && game.level < 30 ? game.level + 1 : game.level);
        }
        if (!result && Button("Restart level", 90, 606, 174, 49, Hex("E4EDEA"))) StartLevel(game.level);
        if (Button("Main menu", !result ? 276 : 90, 606, !result ? 174 : 360, 49, Hex("E4EDEA"))) { Bank(); page = Page.Home; }
        Label(!result ? "Collected coins are kept when you leave." : "Your progress has been saved on this device.", new Rect(65, 674, 410, 29), 12, Hex("426E7C"));
    }
    void Character(float x, float y, float scale, int skin, bool airborne, bool scared = false)
    {
        Color dark = Hex("344456"), body = skins[skin];
        var outfit = progress.OutfitFor(skin);
        var renderSlots = outfit == null ? null : page == Page.Wardrobe && accessoryPreview != null && accessoryPreview.character == skin ? accessoryPreview.RenderSlots(progress) : outfit.slots;
        int shoes = renderSlots == null ? 0 : renderSlots[1];
        float walk = page == Page.Game && !airborne ? Mathf.Sin(uiTime * 13) * 3 * scale : 0;
        Color feet = shoes == 0 ? dark : shoes == 1 ? Hex("E57898") : Hex("D7AA44");
        Disc(x - 21 * scale, y + 26 * scale + walk, 10 * scale, feet); Disc(x + 21 * scale, y + 26 * scale - walk, 10 * scale, feet);
        Disc(x - 34 * scale, y + (airborne ? -9 : 10) * scale, 9 * scale, body); Disc(x + 34 * scale, y + (airborne ? -9 : 10) * scale, 9 * scale, body);
        CharacterDetails(x,y,scale,skin,true);
        if (skin == 6 || skin == 12 || skin == 15 || skin == 16) Panel(new Rect(x-32*scale,y-32*scale,64*scale,64*scale), body);
        else if (skin == 7 || skin == 13) Symbol(triangleSymbol, new Rect(x-40*scale,y-43*scale,80*scale,78*scale), body);
        else Disc(x, y, 35 * scale, body);
        if (skin == 8) { Oval(new Rect(x-56*scale,y-22*scale,25*scale,58*scale), body); Oval(new Rect(x+31*scale,y-22*scale,25*scale,58*scale), body); }
        if (skin == 9) { Symbol(triangleSymbol, new Rect(x-32*scale,y-48*scale,25*scale,32*scale), body); Symbol(triangleSymbol,new Rect(x+7*scale,y-48*scale,25*scale,32*scale),body); }
        Disc(x - 10 * scale, y - 16 * scale, 13 * scale, new Color(1,1,1,.2f));
        bool blink = !progress.reducedMotion && Mathf.Sin(uiTime * 1.5f) > .992f;
        for (int i = -1; i <= 1; i += 2)
        {
            if (scared) { Disc(x+i*12*scale,y-5*scale,6*scale,Color.white); Disc(x+i*12*scale,y-5*scale,3*scale,dark); Oval(new Rect(x+i*16*scale-2*scale,y+3*scale,4*scale,12*scale),Hex("80CAE4")); }
            else if (blink) Box(new Rect(x + i * 12 * scale - 4 * scale, y - 5 * scale, 8 * scale, 2 * scale), dark);
            else { Disc(x + i * 12 * scale, y - 5 * scale, 4 * scale, dark); Disc(x + i * 12 * scale + scale, y - 7 * scale, 1.2f * scale, Color.white); }
            Disc(x + i * 22 * scale, y + 7 * scale, 5 * scale, new Color(1,.48f,.55f,.46f));
        }
        Label(scared ? "O" : airborne ? "o" : "w", new Rect(x - 11 * scale, y + 2 * scale, 22 * scale, 22 * scale), Mathf.RoundToInt(17 * scale), dark, true);
        if (skin == 2) { Disc(x + 3 * scale, y - 37 * scale, 7 * scale, Hex("65AC88")); Disc(x + 12 * scale, y - 40 * scale, 8 * scale, Hex("8CCDA4")); }
        if (skin == 3 || skin == 5) Label(skin == 3 ? "+" : "*", new Rect(x - 13 * scale, y - 35 * scale, 26 * scale, 22 * scale), Mathf.RoundToInt(21 * scale), Hex("FFF5BE"), true);
        if (skin == 4) for (int i = -1; i <= 1; i++) Disc(x + i * 17 * scale, y - 36 * scale, 5 * scale, Hex("F2BD56"));
        CharacterDetails(x,y,scale,skin,false);
        Accessories(x, y, scale, body, skin, renderSlots);
    }
    void DrawCloud(float x, float y, float width, Color color)
    {
        Box(new Rect(x - width * .37f, y - 7, width * .74f, 22), color);
        Disc(x - width * .36f, y + 1, 18, color); Disc(x + width * .36f, y + 1, 18, color);
        Disc(x - width * .19f, y - 10, 26, color); Disc(x + width * .08f, y - 15, 31, color); Disc(x + width * .29f, y - 5, 21, color);
    }
    void Coin(float x, float y, float radius)
    {
        Disc(x, y + 2, radius, Hex("CF9D41")); Disc(x, y, radius, Hex("FFDA78"));
        Disc(x, y, radius * .69f, Hex("F1B84D")); Box(new Rect(x - 1, y - radius * .43f, 2, radius * .86f), Hex("FFE6A4"));
    }
    void Toast(string message) { toast = message; toastUntil = uiTime + 3; }
    void Box(Rect rect, Color color) { GUI.color = color; GUI.DrawTexture(rect, white); GUI.color = Color.white; }
    void Disc(float x, float y, float radius, Color color) { GUI.color = color; GUI.DrawTexture(new Rect(x-radius,y-radius,radius*2,radius*2), circle); GUI.color = Color.white; }
    void Panel(Rect rect, Color color)
    {
        float r = Mathf.Min(14, rect.height / 2);
        Box(new Rect(rect.x + r, rect.y, rect.width - r*2, rect.height), color);
        Box(new Rect(rect.x, rect.y + r, rect.width, rect.height - r*2), color);
        Disc(rect.x+r,rect.y+r,r,color); Disc(rect.xMax-r,rect.y+r,r,color); Disc(rect.x+r,rect.yMax-r,r,color); Disc(rect.xMax-r,rect.yMax-r,r,color);
    }
    bool Button(string caption, float x, float y, float width, float height, Color color)
    {
        if (page == Page.NewGame && y >= 580) return false;
        bool hovered = GUI.enabled && new Rect(x,y,width,height).Contains(Event.current.mousePosition);
        if (hovered) color = Color.Lerp(color, Hex("7DC6C3"), .5f);
        Panel(new Rect(x,y+3,width,height), new Color(.2f,.35f,.4f,.12f)); Panel(new Rect(x,y,width,height), color);
        button.fontSize = 20;
        float captionWidth = button.CalcSize(new GUIContent(caption)).x;
        button.fontSize = Mathf.Clamp(Mathf.FloorToInt(20 * (width - 20) / Mathf.Max(1, captionWidth)), 12, 20);
        button.fontSize = Mathf.Min(button.fontSize,Mathf.Max(12,Mathf.FloorToInt(height-14)));
        Color old = GUI.backgroundColor; GUI.backgroundColor = Color.clear;
        bool clicked = GUI.Button(new Rect(x,y,width,height), caption, button); GUI.backgroundColor = old;
        return clicked;
    }
    void Label(string value, Rect rect, int size, Color color, bool bold = false, TextAnchor align = TextAnchor.MiddleCenter)
    {
        text.fontSize = size; text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        text.normal.textColor = color; text.hover.textColor = color; text.active.textColor = color; text.focused.textColor = color;
        text.onNormal.textColor = color; text.onHover.textColor = color; text.onActive.textColor = color; text.onFocused.textColor = color;
        text.alignment = align; GUI.Label(rect, value, text);
    }
    AudioClip MakeMusic()
    {
        const int rate = 22050; float[] data = new float[rate * 16];
        int[] notes = { 60, 64, 67, 72, 69, 67, 64, 62, 60, 64, 69, 72, 74, 71, 67, 64, 57, 60, 64, 69, 67, 64, 62, 60, 55, 59, 62, 67, 64, 62, 59, 55 };
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)rate; int n = (int)(t * 2) % notes.Length; float beat = t % .5f;
            float hz = 440 * Mathf.Pow(2, (notes[n] - 69) / 12f);
            float envelope = Mathf.Min(1, beat * 50) * Mathf.Exp(-beat * 6);
            data[i] = (Mathf.Sin(2 * Mathf.PI * hz * t) + .2f * Mathf.Sin(4 * Mathf.PI * hz * t)) * envelope * .22f;
        }
        AudioClip clip = AudioClip.Create("Cloud lullaby", data.Length, 1, rate, false); clip.SetData(data, 0); return clip;
    }
    void Tone(float hz)
    {
        const int rate = 22050; float[] data = new float[2205];
        for (int i = 0; i < data.Length; i++) data[i] = Mathf.Sin(2 * Mathf.PI * hz * i / rate) * (1 - i / (float)data.Length) * .12f;
        AudioClip clip = AudioClip.Create("Sky chime", data.Length, 1, rate, false); clip.SetData(data, 0);
        effects.PlayOneShot(clip); Destroy(clip, .3f);
    }
}
