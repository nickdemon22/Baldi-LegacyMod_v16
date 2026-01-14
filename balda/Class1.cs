using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace balda
{
    // Load into game
    public class Loader
    {
        public static void Init()
        {
            foreach (var obj in GameObject.FindObjectsOfType<GameObject>())
            {
                if (obj.name.Contains("Cheat") || obj.name.Contains("ESP"))
                {
                    UnityEngine.Object.Destroy(obj);
                }
            }

            GameObject cheatObj = new GameObject("BaldiCheat_Final_v16_Theme");
            cheatObj.AddComponent<ModernCheatMenu>();
            UnityEngine.Object.DontDestroyOnLoad(cheatObj);
        }
    }

    // CFG
    [Serializable]
    public class CheatConfig
    {
        // UI
        public float menuWidth, menuHeight;
        public Color themeAccent, themeBackground; // Theme save funciton

        // ESP
        public bool espEnabled, espNotebooks, espItems, espNPCs, espDoors, espExits;
        public bool espDistance, espLines, espBoxes;
        public float espMaxDistance, espTextSize;
        public float espBoxWidth, espBoxHeight;
        public int espLinePosition;

        // FPS
        public bool showFPS;
        public int fpsPosition;

        // Colors (ESP)
        public Color notebookColor, itemColor, baldiColor, playtimeColor, principalColor, bullyColor, artsCraftersColor, firstPrizeColor, gottaSweepColor, doorColor, exitColor;

        // Player & NPCs
        public bool godMode, infiniteStamina, speedHackEnabled, noclip, principalNoDetention, firstPrizeCutWires;
        public float walkSpeedMultiplier, runSpeedMultiplier;

        // Math
        public bool mathAlwaysZero;
        public bool mathUseCustom;
        public string mathCustomAnswerVal;

        // Keys
        public int keyMenu, keyCollect, keyStamina, keySpeed, keyESP, keyGod, keyNoclip, keyBSODA;
    }

    // Main Menu Class
    public class ModernCheatMenu : MonoBehaviour
    {
        private bool showMenu = true;

        // UI & Theme Variables
        private float menuWidth = 450f;
        private float menuHeight = 500f;
        private Rect windowRect;

        // Default Theme
        private Color themeAccent = new Color(0f, 0.7f, 1f, 1f);
        private Color themeBackground = new Color(0.08f, 0.08f, 0.15f, 1f);

        // Button color (automaticly)
        private Color toggleOnColor;
        private Color toggleOffColor;

        // Keys
        private KeyCode kMenu = KeyCode.Insert;
        private KeyCode kCollect = KeyCode.F1;
        private KeyCode kStamina = KeyCode.F2;
        private KeyCode kSpeed = KeyCode.F3;
        private KeyCode kESP = KeyCode.F4;
        private KeyCode kGod = KeyCode.F5;
        private KeyCode kNoclip = KeyCode.F6;
        private KeyCode kBSODA = KeyCode.F7;
        private string keyToRebind = null;

        // FPS
        private bool showFPS = true;
        private int fpsPosition = 0;
        private float deltaTime = 0.0f;

        // Math
        private bool mathAlwaysZero = false;
        private bool mathUseCustom = false;
        private string mathCustomAnswerVal = "777";

        // ESP
        private bool espEnabled = false;
        private bool espNotebooks = true, espItems = true, espNPCs = true, espDoors = true, espExits = true;
        private bool espDistance = true, espLines = false, espBoxes = true;
        private float espMaxDistance = 200f, espTextSize = 1.0f;
        private float espBoxWidth = 1.0f, espBoxHeight = 2.0f;
        private int espLinePosition = 2;

        private Color notebookColor = Color.green, itemColor = Color.yellow, baldiColor = Color.red, playtimeColor = Color.magenta, principalColor = Color.blue, bullyColor = new Color(1f, 0.5f, 0f), artsCraftersColor = new Color(0.5f, 0.2f, 0f), firstPrizeColor = new Color(0.2f, 0.8f, 0.8f), gottaSweepColor = new Color(0.3f, 0.3f, 0.3f), doorColor = Color.gray, exitColor = Color.cyan;
        private enum ESPColorTarget { Notebooks, Items, Baldi, Playtime, Principal, Bully, ArtsCrafters, FirstPrize, GottaSweep, Doors, Exits }
        private ESPColorTarget currentColorTarget = ESPColorTarget.Notebooks;

        // Player
        private bool godMode = false, infiniteStamina = false, speedHackEnabled = false;
        private bool principalNoDetention = false;
        private bool firstPrizeCutWires = false;
        private float walkSpeedMultiplier = 1.0f, runSpeedMultiplier = 1.0f;
        private bool speedOriginalCached = false;
        private float originalWalkSpeed = 16f, originalRunSpeed = 24f;

        // Noclip
        private bool noclip = false;
        private bool noclipWasActive = false;
        private Collider[] noclipCachedColliders;
        private Rigidbody noclipCachedRigidbody;
        private float noclipSpeed = 25f;

        // ESP Cache
        private float cacheUpdateTime = 0.5f;
        private float lastCacheUpdate = 0f;
        private readonly List<ESPObject> espObjects = new List<ESPObject>();

        private class ESPObject { public GameObject gameObject; public string name; public Color color; public ESPType type; public float distance; }
        private enum ESPType { Notebook, Item, NPC, Door, Exit }

        // UI Styles
        private GUIStyle windowStyle, headerStyle, buttonStyle, tabButtonStyle, activeTabStyle, labelStyle, espTextStyle, toggleStyle, watermarkStyle, sliderStyle, sliderThumbStyle, textFieldStyle, fpsStyle;
        private Texture2D borderTex;
        private bool stylesCreated = false;
        private int currentTab = 0;
        private readonly string[] tabNames = { "Player", "Math", "NPC", "ESP", "Misc" };
        private Vector2 playerScrollPos, mathScrollPos, espScrollPos, cfgScrollPos, npcScrollPos;

        // Cache textures to prevent memory leaks
        private readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();

        private string ConfigPath
        {
            get
            {
                string dllPath = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                if (string.IsNullOrEmpty(dllPath)) return Path.Combine(Application.persistentDataPath, "BaldiCheatConfig.json");
                return Path.Combine(dllPath, "BaldiCheatConfig.json");
            }
        }

        // --- STYLES GENERATION ---
        Texture2D MakeTex(int width, int height, Color col)
        {
            // keygen
            string key = $"{width}x{height}_{col.r:F3}_{col.g:F3}_{col.b:F3}_{col.a:F3}";
            if (textures.TryGetValue(key, out var tex))
            {
                if (tex != null) return tex;
            }

            Color[] pix = new Color[width * height];
            for (int i = 0; i < pix.Length; i++) pix[i] = col;
            Texture2D result = new Texture2D(width, height);
            result.SetPixels(pix); result.Apply();

            textures[key] = result;
            return result;
        }

        // old texture clear
        void ApplyTheme()
        {
            foreach (var tex in textures.Values)
            {
                if (tex != null) Destroy(tex);
            }
            textures.Clear();
            stylesCreated = false; // Trigger recreation in OnGUI
        }

        void CreateStyles()
        {
            // Color math depend on base color
            toggleOnColor = themeAccent;
            toggleOffColor = Color.Lerp(themeBackground, themeAccent, 0.2f); // dark accent

            Color btnNormalCol = Color.Lerp(themeBackground, themeAccent, 0.5f);
            Color btnHoverCol = Color.Lerp(themeBackground, themeAccent, 0.7f);
            Color btnActiveCol = Color.Lerp(themeBackground, themeAccent, 0.3f);

            windowStyle = new GUIStyle(GUI.skin.window);
            var windowBg = MakeTex(1, 1, themeBackground);
            windowStyle.normal.background = windowBg; windowStyle.onNormal.background = windowBg;
            windowStyle.normal.textColor = Color.white; windowStyle.fontSize = 16; windowStyle.fontStyle = FontStyle.Bold; windowStyle.alignment = TextAnchor.UpperCenter;

            borderTex = MakeTex(1, 1, themeAccent);

            buttonStyle = new GUIStyle(GUI.skin.button);
            var btnNormal = MakeTex(1, 1, btnNormalCol);
            var btnHover = MakeTex(1, 1, btnHoverCol);
            var btnActive = MakeTex(1, 1, btnActiveCol);
            buttonStyle.normal.background = btnNormal; buttonStyle.hover.background = btnHover; buttonStyle.active.background = btnActive;
            buttonStyle.normal.textColor = Color.white; buttonStyle.fontSize = 12; buttonStyle.fontStyle = FontStyle.Bold;

            tabButtonStyle = new GUIStyle(buttonStyle);
            var tabNormal = MakeTex(1, 1, Color.Lerp(themeBackground, themeAccent, 0.2f));
            tabButtonStyle.normal.background = tabNormal; tabButtonStyle.hover.background = tabNormal;

            activeTabStyle = new GUIStyle(buttonStyle);
            var tabActive = MakeTex(1, 1, Color.Lerp(themeBackground, themeAccent, 0.6f));
            activeTabStyle.normal.background = tabActive; activeTabStyle.hover.background = tabActive; activeTabStyle.active.background = tabActive;

            headerStyle = new GUIStyle(GUI.skin.label) { normal = { textColor = themeAccent }, fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            labelStyle = new GUIStyle(GUI.skin.label) { normal = { textColor = Color.white }, fontSize = 12, wordWrap = true };
            watermarkStyle = new GUIStyle(labelStyle) { normal = { textColor = new Color(1, 1, 1, 0.5f) }, fontSize = 10 };

            fpsStyle = new GUIStyle(labelStyle); fpsStyle.fontSize = 14; fpsStyle.fontStyle = FontStyle.Bold; fpsStyle.normal.textColor = Color.green;

            sliderStyle = new GUIStyle(GUI.skin.horizontalSlider);
            sliderStyle.normal.background = MakeTex(1, 4, Color.Lerp(themeBackground, Color.white, 0.1f));
            sliderThumbStyle = new GUIStyle(GUI.skin.horizontalSliderThumb);
            sliderThumbStyle.normal.background = btnNormal; sliderThumbStyle.hover.background = btnHover; sliderThumbStyle.active.background = btnActive;

            textFieldStyle = new GUIStyle(GUI.skin.textField);
            textFieldStyle.normal.background = MakeTex(1, 1, Color.Lerp(themeBackground, Color.white, 0.1f));
            textFieldStyle.normal.textColor = Color.white;
            textFieldStyle.focused.background = MakeTex(1, 1, Color.Lerp(themeBackground, Color.white, 0.2f));
            textFieldStyle.focused.textColor = Color.white;
            textFieldStyle.alignment = TextAnchor.MiddleCenter;

            GUI.skin.verticalScrollbar.normal.background = MakeTex(1, 1, Color.Lerp(themeBackground, Color.black, 0.3f));
            GUI.skin.verticalScrollbarThumb.normal.background = btnNormal;

            espTextStyle = new GUIStyle() { normal = { textColor = Color.white }, fontSize = 11, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            stylesCreated = true;
        }

        void Start()
        {
            windowRect = new Rect(50, 50, menuWidth, menuHeight);
            LoadConfig();
            ApplyTheme(); // apply theme
            SetPlayerLook(false);
        }

        // --- GUI ---
        void OnGUI()
        {
            if (!stylesCreated) CreateStyles();

            GUI.Label(new Rect(10, 10, 200, 20), "LegacyMod v16", watermarkStyle);
            if (showFPS) DrawFPS();
            if (espEnabled) DrawESP();

            if (keyToRebind != null)
            {
                Event e = Event.current;
                if (e.isKey && e.keyCode != KeyCode.Escape)
                {
                    switch (keyToRebind)
                    {
                        case "Menu": kMenu = e.keyCode; break;
                        case "Collect": kCollect = e.keyCode; break;
                        case "Stamina": kStamina = e.keyCode; break;
                        case "Speed": kSpeed = e.keyCode; break;
                        case "ESP": kESP = e.keyCode; break;
                        case "God": kGod = e.keyCode; break;
                        case "Noclip": kNoclip = e.keyCode; break;
                        case "BSODA": kBSODA = e.keyCode; break;
                    }
                    keyToRebind = null;
                }
            }

            if (showMenu)
            {
                // apply res
                windowRect.width = menuWidth;
                windowRect.height = menuHeight;

                float border = 2f;
                GUI.DrawTexture(new Rect(windowRect.x - border, windowRect.y - border, windowRect.width + border * 2, windowRect.height + border * 2), borderTex);
                GUI.color = Color.white;
                GUI.backgroundColor = Color.white;
                windowRect = GUI.Window(999, windowRect, DrawMainWindow, "LegacyMod v16 menu", windowStyle);
            }
        }

        void DrawFPS()
        {
            float msec = deltaTime * 1000.0f;
            float fps = 1.0f / deltaTime;
            string text = string.Format("{0:0.0} ms ({1:0.} fps)", msec, fps);
            float w = 200, h = 30;
            Rect rect = new Rect(10, 10, w, h);
            switch (fpsPosition)
            {
                case 0: rect = new Rect(10, 30, w, h); break;
                case 1: rect = new Rect((Screen.width - w) / 2, 10, w, h); break;
                case 2: rect = new Rect(Screen.width - w - 10, 10, w, h); break;
                case 3: rect = new Rect(10, Screen.height - h - 10, w, h); break;
                case 4: rect = new Rect((Screen.width - w) / 2, Screen.height - h - 10, w, h); break;
                case 5: rect = new Rect(Screen.width - w - 10, Screen.height - h - 10, w, h); break;
            }
            Rect shadow = new Rect(rect); shadow.x += 1; shadow.y += 1;
            GUIStyle shadowStyle = new GUIStyle(fpsStyle); shadowStyle.normal.textColor = Color.black;
            GUI.Label(shadow, text, shadowStyle);
            GUI.Label(rect, text, fpsStyle);
        }

        void DrawMainWindow(int id)
        {
            GUI.color = Color.white;
            GUI.backgroundColor = Color.white;

            GUILayout.BeginHorizontal();
            for (int i = 0; i < tabNames.Length; i++)
                if (GUILayout.Button(tabNames[i], (currentTab == i) ? activeTabStyle : tabButtonStyle, GUILayout.Height(35))) currentTab = i;
            GUILayout.EndHorizontal();
            GUILayout.Space(15);

            switch (currentTab)
            {
                case 0: playerScrollPos = GUILayout.BeginScrollView(playerScrollPos); DrawPlayerTab(); GUILayout.EndScrollView(); break;
                case 1: mathScrollPos = GUILayout.BeginScrollView(mathScrollPos); DrawMathTab(); GUILayout.EndScrollView(); break;
                case 2: npcScrollPos = GUILayout.BeginScrollView(npcScrollPos); DrawNPCTab(); GUILayout.EndScrollView(); break;
                case 3: espScrollPos = GUILayout.BeginScrollView(espScrollPos); DrawESPTab(); GUILayout.EndScrollView(); break;
                case 4: cfgScrollPos = GUILayout.BeginScrollView(cfgScrollPos); DrawCFGTab(); GUILayout.EndScrollView(); break;
            }
            GUI.DragWindow();
        }

        // --- TABS ---
        void DrawPlayerTab()
        {
            GUILayout.Label("━━━━━━━━━━ ACTIONS ━━━━━━━━━━", headerStyle);
            GUILayout.Space(5);
            if (GUILayout.Button("Collect ALL Notebooks (buggy)", buttonStyle, GUILayout.Height(30))) CollectAllNotebooks();
            if (GUILayout.Button("Restore Stamina", buttonStyle, GUILayout.Height(30))) AddStaminaInstant();
            if (GUILayout.Button($"Shoot BSODA (Or key: {kBSODA})", buttonStyle, GUILayout.Height(30))) ShootBSODA();

            GUILayout.Space(10);
            GUILayout.Label("━━━━━━━━━━ SPEED HACK ━━━━━━━━━━", headerStyle);
            DrawToggleButton(ref speedHackEnabled, "Speed Hack");
            if (speedHackEnabled)
            {
                GUILayout.Space(5);
                GUILayout.Label($"Walk: x{walkSpeedMultiplier:F1}", labelStyle);
                walkSpeedMultiplier = GUILayout.HorizontalSlider(walkSpeedMultiplier, 0.5f, 5f, sliderStyle, sliderThumbStyle);
                GUILayout.Label($"Run: x{runSpeedMultiplier:F1}", labelStyle);
                runSpeedMultiplier = GUILayout.HorizontalSlider(runSpeedMultiplier, 0.5f, 5f, sliderStyle, sliderThumbStyle);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Apply", buttonStyle)) ApplySpeedHack();
                if (GUILayout.Button("Reset", buttonStyle)) ResetSpeed();
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(10);
            GUILayout.Label("━━━━━━━━━━ TOGGLES ━━━━━━━━━━", headerStyle);
            DrawToggleButton(ref godMode, "God Mode");
            DrawToggleButton(ref infiniteStamina, "Unlimited Stamina");
            DrawToggleButton(ref noclip, "Noclip");
        }

        void DrawNPCTab()
        {
            GUILayout.Label("━━━━━━━━━━ NPC CONTROL ━━━━━━━━━━", headerStyle);
            GUILayout.Space(5);

            GUILayout.Label("PRINCIPAL", headerStyle);
            DrawToggleButton(ref principalNoDetention, "No Detention");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Calm Down", buttonStyle)) PacifyPrincipal();
            if (GUILayout.Button("TP Away", buttonStyle)) TeleportAway<Principal>();
            GUILayout.EndHorizontal();

            GUILayout.Space(5);

            GUILayout.Label("BULLY", headerStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Force Spawn", buttonStyle)) TriggerBullySpawn();
            if (GUILayout.Button("Force Steal", buttonStyle)) TriggerBullySteal();
            GUILayout.EndHorizontal();

            GUILayout.Space(5);

            GUILayout.Label("ARTS & CRAFTERS", headerStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Summon", buttonStyle)) TriggerArtsTeleport();
            if (GUILayout.Button("Force Jealous", buttonStyle)) TriggerArtsJealous();
            GUILayout.EndHorizontal();

            GUILayout.Space(5);

            GUILayout.Label("FIRST PRIZE", headerStyle);
            DrawToggleButton(ref firstPrizeCutWires, "Cut Wires");
            if (GUILayout.Button("Force Aggro (Chase)", buttonStyle)) TriggerFirstPrizeAggro();

            GUILayout.Space(5);

            GUILayout.Label("BALDI", headerStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Send Away", buttonStyle)) SendBaldiAway();
            if (GUILayout.Button("Freeze", buttonStyle)) FreezeBaldi();
            GUILayout.EndHorizontal();

            GUILayout.Space(5);

            GUILayout.Label("PLAYTIME", headerStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Stop", buttonStyle)) DisablePlaytime();
            if (GUILayout.Button("Send Away", buttonStyle)) TeleportAway<Playtime>();
            GUILayout.EndHorizontal();

            GUILayout.Space(15);
            if (GUILayout.Button("Freeze ALL NPCs (buggy)", buttonStyle, GUILayout.Height(30))) FreezeAllNPCs();
            if (GUILayout.Button("Unfreeze ALL NPCs", buttonStyle, GUILayout.Height(30))) UnfreezeAllNPCs();
        }

        void DrawMathTab()
        {
            GUILayout.Label("━━━━━━━━━━ MATH AUTO-SOLVE ━━━━━━━━━━", headerStyle);
            GUILayout.Space(10);
            if (DrawThemeToggle(mathAlwaysZero, " Always Answer = 0")) { mathAlwaysZero = !mathAlwaysZero; if (mathAlwaysZero) mathUseCustom = false; }
            if (DrawThemeToggle(mathUseCustom, " Use Custom Answer")) { mathUseCustom = !mathUseCustom; if (mathUseCustom) mathAlwaysZero = false; }
            if (mathUseCustom)
            {
                GUILayout.Space(5);
                GUILayout.Label("Set Correct Answer:", labelStyle);
                mathCustomAnswerVal = GUILayout.TextField(mathCustomAnswerVal, textFieldStyle, GUILayout.Height(25));
            }
            GUILayout.Space(15);
            GUILayout.Label("━━━━━━━━━━ MANIPULATE ━━━━━━━━━━", headerStyle);
            if (GUILayout.Button("Solve Current Problem", buttonStyle, GUILayout.Height(25))) ForceMathState(false);
            if (GUILayout.Button("Break Current Problem", buttonStyle, GUILayout.Height(25))) ForceMathState(true);
            GUILayout.Space(15);
            GUILayout.Label("━━━━━━━━━━ SECRET CODES ━━━━━━━━━━", headerStyle);
            if (GUILayout.Button("Secret Music Room (04281989)", buttonStyle, GUILayout.Height(30))) SubmitSecretCode("04281989");
            if (GUILayout.Button("Chaos Mode (11211994)", buttonStyle, GUILayout.Height(30))) SubmitSecretCode("11211994");
            if (GUILayout.Button("Authentic Mode (10181996)", buttonStyle, GUILayout.Height(30))) SubmitSecretCode("10181996");
            if (GUILayout.Button("Debug Mode (09241993)", buttonStyle, GUILayout.Height(30))) SubmitSecretCode("09241993");
        }

        void DrawESPTab()
        {
            GUILayout.Label("━━━━━━━━━━ ESP SETTINGS ━━━━━━━━━━", headerStyle);
            GUILayout.Space(10);
            DrawToggleButton(ref espEnabled, "ESP Enable");
            GUI.enabled = espEnabled;

            GUILayout.Space(8);
            GUILayout.Label("OBJECT TYPES", headerStyle);
            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical();
            if (DrawThemeToggle(espNotebooks, " Notebooks")) espNotebooks = !espNotebooks;
            if (DrawThemeToggle(espItems, " Items")) espItems = !espItems;
            if (DrawThemeToggle(espNPCs, " NPCs")) espNPCs = !espNPCs;
            GUILayout.EndVertical();
            GUILayout.BeginVertical();
            if (DrawThemeToggle(espDoors, " Doors (buggy)")) espDoors = !espDoors;
            if (DrawThemeToggle(espExits, " Exits")) espExits = !espExits;
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();

            GUILayout.Space(8);
            GUILayout.Label("VISUAL OPTIONS", headerStyle);
            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical();
            if (DrawThemeToggle(espBoxes, " 2D Boxes")) espBoxes = !espBoxes;
            if (DrawThemeToggle(espLines, " Tracers")) espLines = !espLines;
            GUILayout.EndVertical();
            GUILayout.BeginVertical();
            if (DrawThemeToggle(espDistance, " Distance")) espDistance = !espDistance;
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();

            GUILayout.Space(8);
            GUILayout.Label("ADVANCED", headerStyle);
            GUILayout.Label($"Max Dist: {espMaxDistance:F0}m", labelStyle);
            espMaxDistance = GUILayout.HorizontalSlider(espMaxDistance, 10f, 500f, sliderStyle, sliderThumbStyle);

            GUILayout.Label($"Box Width: x{espBoxWidth:F1}", labelStyle);
            espBoxWidth = GUILayout.HorizontalSlider(espBoxWidth, 0.1f, 10f, sliderStyle, sliderThumbStyle);

            GUILayout.Label($"Box Height: x{espBoxHeight:F1}", labelStyle);
            espBoxHeight = GUILayout.HorizontalSlider(espBoxHeight, 0.1f, 10f, sliderStyle, sliderThumbStyle);

            GUILayout.Label($"Text Size: x{espTextSize:F1}", labelStyle);
            espTextSize = GUILayout.HorizontalSlider(espTextSize, 0.5f, 2f, sliderStyle, sliderThumbStyle);

            GUILayout.Label("Tracer Origin:", labelStyle);
            string[] tracerPos = { "Top", "Center", "Bottom" };
            espLinePosition = DrawThemeGrid(espLinePosition, tracerPos, 3);

            GUILayout.Space(8);
            GUILayout.Label("COLOR EDITOR", headerStyle);
            string[] colorTargets = { "Notebooks", "Items", "Baldi", "Playtime", "Principal", "Bully", "Arts&Crafts", "1st Prize", "Sweep", "Doors", "Exits" };
            currentColorTarget = (ESPColorTarget)DrawThemeGrid((int)currentColorTarget, colorTargets, 3);

            Color c = GetColorForTarget(currentColorTarget);
            GUILayout.BeginHorizontal();
            var oldBg = GUI.backgroundColor;
            GUI.backgroundColor = c;
            GUILayout.Box("", GUILayout.Width(40), GUILayout.Height(25));
            GUI.backgroundColor = oldBg;
            GUILayout.BeginVertical();

            GUILayout.BeginHorizontal();
            GUILayout.Label("R", labelStyle, GUILayout.Width(15));
            c.r = GUILayout.HorizontalSlider(c.r, 0f, 1f, sliderStyle, sliderThumbStyle);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("G", labelStyle, GUILayout.Width(15));
            c.g = GUILayout.HorizontalSlider(c.g, 0f, 1f, sliderStyle, sliderThumbStyle);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("B", labelStyle, GUILayout.Width(15));
            c.b = GUILayout.HorizontalSlider(c.b, 0f, 1f, sliderStyle, sliderThumbStyle);
            GUILayout.EndHorizontal();

            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            SetColorForTarget(currentColorTarget, c);
            if (GUILayout.Button("Reset ESP Colors", buttonStyle)) ResetESPColors();
            GUI.enabled = true;
        }

        void DrawCFGTab()
        {
            GUILayout.Label("━━━━━━━━━━ CFG & BINDS ━━━━━━━━━━", headerStyle);
            GUILayout.Space(10);

            // MENU SIZE
            GUILayout.Label("MENU SIZE", headerStyle);
            GUILayout.Label($"Menu Width: {menuWidth:F0}", labelStyle);
            menuWidth = GUILayout.HorizontalSlider(menuWidth, 350f, 800f, sliderStyle, sliderThumbStyle);
            GUILayout.Label($"Menu Height: {menuHeight:F0}", labelStyle);
            menuHeight = GUILayout.HorizontalSlider(menuHeight, 400f, 900f, sliderStyle, sliderThumbStyle);

            GUILayout.Space(10);

            // THEME SETTINGS
            GUILayout.Label("THEME SETTINGS", headerStyle);
            GUILayout.Label("Accent Color (Buttons, Borders)", labelStyle);
            DrawRGBSlider(ref themeAccent);
            GUILayout.Space(5);
            GUILayout.Label("Background Color", labelStyle);
            DrawRGBSlider(ref themeBackground);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Apply Theme", buttonStyle)) ApplyTheme();
            if (GUILayout.Button("Reset Theme", buttonStyle))
            {
                themeAccent = new Color(0f, 0.7f, 1f, 1f);
                themeBackground = new Color(0.08f, 0.08f, 0.15f, 1f);
                ApplyTheme();
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(10);
            GUILayout.Label("INTERFACE", headerStyle);
            DrawToggleButton(ref showFPS, "Show FPS");
            if (showFPS)
            {
                GUILayout.Label("FPS Position:", labelStyle);
                string[] fpsPositions = { "Top Left", "Top Mid", "Top Right", "Bot Left", "Bot Mid", "Bot Right" };
                fpsPosition = DrawThemeGrid(fpsPosition, fpsPositions, 3);
            }
            GUILayout.Space(10);
            GUILayout.Label("KEY BINDS (Click to rebind)", headerStyle);
            DrawKeyBindButton("Toggle Menu", ref kMenu, "Menu");
            DrawKeyBindButton("Shoot BSODA", ref kBSODA, "BSODA");
            DrawKeyBindButton("Collect Notebooks", ref kCollect, "Collect");
            DrawKeyBindButton("Restore Stamina", ref kStamina, "Stamina");
            DrawKeyBindButton("Toggle Speed", ref kSpeed, "Speed");
            DrawKeyBindButton("Toggle ESP", ref kESP, "ESP");
            DrawKeyBindButton("Toggle God", ref kGod, "God");
            DrawKeyBindButton("Toggle Noclip", ref kNoclip, "Noclip");
            GUILayout.Space(15);
            GUILayout.Label("CONFIGURATION", headerStyle);
            GUILayout.Label($"File: {Path.GetFileName(ConfigPath)}", labelStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Save Config", buttonStyle, GUILayout.Height(30))) SaveConfig();
            if (GUILayout.Button("Load Config", buttonStyle, GUILayout.Height(30))) LoadConfig();
            GUILayout.EndHorizontal();
            GUILayout.Space(15);
            GUILayout.Label($"Cheat Ver: LegacyMod v16", labelStyle);
            if (GUILayout.Button("Unload Cheat", buttonStyle, GUILayout.Height(35))) Destroy(gameObject);
        }

        // Logic
        void Update()
        {
            deltaTime += (Time.unscaledDeltaTime - deltaTime) * 0.1f;

            if (Input.GetKeyDown(kMenu)) { showMenu = !showMenu; SetPlayerLook(!showMenu); }

            if (keyToRebind == null)
            {
                if (Input.GetKeyDown(kCollect)) CollectAllNotebooks();
                if (Input.GetKeyDown(kStamina)) AddStaminaInstant();
                if (Input.GetKeyDown(kSpeed)) { speedHackEnabled = !speedHackEnabled; if (!speedHackEnabled) ResetSpeed(); else ApplySpeedHack(); }
                if (Input.GetKeyDown(kESP)) espEnabled = !espEnabled;
                if (Input.GetKeyDown(kGod)) godMode = !godMode;
                if (Input.GetKeyDown(kNoclip)) noclip = !noclip;
                if (Input.GetKeyDown(kBSODA)) ShootBSODA();
            }

            if (infiniteStamina) { var p = Singleton<CoreGameManager>.Instance.GetPlayer(0); if (p != null && p.plm != null) p.plm.AddStamina(p.plm.staminaMax, true); }

            if (godMode)
            {
                var b = FindObjectOfType<Baldi>();
                var p = Singleton<CoreGameManager>.Instance.GetPlayer(0);
                if (b != null && p != null && Vector3.Distance(b.transform.position, p.transform.position) < 15f)
                    SendBaldiAway();
                if (p != null) { var f = p.GetType().GetField("invincible", BindingFlags.Public | BindingFlags.Instance); if (f != null) f.SetValue(p, true); }
            }

            if (principalNoDetention) PacifyPrincipal();
            if (firstPrizeCutWires) Apply1stPrizeWires(true); else Apply1stPrizeWires(false);

            UpdateMathLogic();
            UpdateNoclip();
        }

        // --- NPC FUNCTIONS ---
        void PacifyPrincipal()
        {
            var p = FindObjectOfType<Principal>();
            if (p == null) return;
            var t = p.GetType();
            t.GetField("angry", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(p, false);
            t.GetField("aggroed", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(p, false);
            var times = t.GetField("timeInSight", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(p) as float[];
            if (times != null) for (int i = 0; i < times.Length; i++) times[i] = 0f;
        }

        void Apply1stPrizeWires(bool cut)
        {
            var fp = FindObjectOfType<FirstPrize>();
            if (fp != null)
            {
                var f = fp.GetType().GetField("wiresCut", BindingFlags.Public | BindingFlags.Instance | BindingFlags.NonPublic);
                if (f != null) f.SetValue(fp, cut);
            }
        }

        void TriggerFirstPrizeAggro()
        {
            var fp = FindObjectOfType<FirstPrize>();
            var p = Singleton<CoreGameManager>.Instance.GetPlayer(0);
            if (fp != null && p != null)
            {
                var m = fp.GetType().GetMethod("PlayerInSight", BindingFlags.Public | BindingFlags.Instance);
                if (m != null) m.Invoke(fp, new object[] { p });
            }
        }

        void TriggerBullySpawn()
        {
            var bully = FindObjectOfType<Bully>();
            if (bully != null) { var spawnMethod = bully.GetType().GetMethod("Spawn", BindingFlags.NonPublic | BindingFlags.Instance); if (spawnMethod != null) spawnMethod.Invoke(bully, null); }
        }

        void TriggerBullySteal()
        {
            var bully = FindObjectOfType<Bully>();
            var player = Singleton<CoreGameManager>.Instance.GetPlayer(0);
            if (bully != null && player != null) { var stealMethod = bully.GetType().GetMethod("StealItem", BindingFlags.NonPublic | BindingFlags.Instance); if (stealMethod != null) stealMethod.Invoke(bully, new object[] { player }); }
        }

        void TriggerArtsTeleport()
        {
            var arts = FindObjectOfType<ArtsAndCrafters>();
            var player = Singleton<CoreGameManager>.Instance.GetPlayer(0);
            if (arts != null && player != null)
            {
                try
                {
                    MethodInfo gridPosMethod = typeof(IntVector2).GetMethod("GetGridPosition");
                    object gridPos = gridPosMethod.Invoke(null, new object[] { player.transform.position });
                    var teleporterMethod = arts.GetType().GetMethod("Teleporter", BindingFlags.NonPublic | BindingFlags.Instance);
                    if (teleporterMethod != null) { var routine = (System.Collections.IEnumerator)teleporterMethod.Invoke(arts, new object[] { gridPos }); arts.StartCoroutine(routine); }
                }
                catch { }
            }
        }

        void TriggerArtsJealous()
        {
            var arts = FindObjectOfType<ArtsAndCrafters>();
            if (arts != null) { var f = arts.GetType().GetField("gettingJealous", BindingFlags.NonPublic | BindingFlags.Instance); if (f != null) f.SetValue(arts, true); }
        }

        // --- OTHER FUNCTIONS ---
        void UpdateMathLogic()
        {
            if (!mathAlwaysZero && !mathUseCustom) return;
            var mathGame = FindObjectOfType<YCTP>();
            if (mathGame == null) return;
            int answerToSet = 0;
            if (mathUseCustom) int.TryParse(mathCustomAnswerVal, out answerToSet);
            var correctValField = mathGame.GetType().GetField("correctVal", BindingFlags.NonPublic | BindingFlags.Instance);
            if (correctValField != null) correctValField.SetValue(mathGame, answerToSet);
        }

        void ForceMathState(bool corrupted)
        {
            var mathGame = FindObjectOfType<YCTP>();
            if (mathGame == null) return;
            var correctValField = mathGame.GetType().GetField("correctVal", BindingFlags.NonPublic | BindingFlags.Instance);
            var problemTxtField = mathGame.GetType().GetField("problemTxt", BindingFlags.NonPublic | BindingFlags.Instance);
            object txtObj = problemTxtField?.GetValue(mathGame);
            if (corrupted) { if (txtObj != null) txtObj.GetType().GetProperty("text").SetValue(txtObj, "99413+12213123=??", null); }
            else { if (txtObj != null) txtObj.GetType().GetProperty("text").SetValue(txtObj, "1+1=2", null); if (correctValField != null) correctValField.SetValue(mathGame, 2); }
        }

        void SubmitSecretCode(string code)
        {
            var mathGame = FindObjectOfType<YCTP>();
            if (mathGame == null) return;
            var submissionField = mathGame.GetType().GetField("submission", BindingFlags.NonPublic | BindingFlags.Instance);
            if (submissionField != null) { submissionField.SetValue(mathGame, code); mathGame.SubmitAnswer(); }
        }

        void ShootBSODA()
        {
            ITM_BSODA[] s = Resources.FindObjectsOfTypeAll<ITM_BSODA>();
            if (s != null && s.Length > 0)
            {
                GameObject n = Instantiate(s[0].gameObject);
                n.SetActive(true);
                var p = Singleton<CoreGameManager>.Instance.GetPlayer(0);
                if (p != null) n.GetComponent<ITM_BSODA>()?.Use(p);
            }
        }

        void UpdateNoclip()
        {
            var p = Singleton<CoreGameManager>.Instance.GetPlayer(0);
            if (p == null) return;
            var t = p.transform;
            if (noclip && !noclipWasActive)
            {
                noclipCachedColliders = t.GetComponentsInChildren<Collider>();
                foreach (var c in noclipCachedColliders) if (c != null) c.enabled = false;
                noclipCachedRigidbody = t.GetComponent<Rigidbody>();
                if (noclipCachedRigidbody != null) { noclipCachedRigidbody.useGravity = false; noclipCachedRigidbody.velocity = Vector3.zero; }
                noclipWasActive = true;
            }
            else if (!noclip && noclipWasActive)
            {
                foreach (var c in noclipCachedColliders) if (c != null) c.enabled = true;
                if (noclipCachedRigidbody != null) noclipCachedRigidbody.useGravity = true;
                noclipWasActive = false;
            }
            if (noclip)
            {
                Vector3 d = Vector3.zero;
                if (Input.GetKey(KeyCode.W)) d += t.forward;
                if (Input.GetKey(KeyCode.S)) d -= t.forward;
                if (Input.GetKey(KeyCode.A)) d -= t.right;
                if (Input.GetKey(KeyCode.D)) d += t.right;
                if (Input.GetKey(KeyCode.Space)) d += Vector3.up;
                if (Input.GetKey(KeyCode.LeftControl)) d -= Vector3.up;
                t.position += d * noclipSpeed * Time.deltaTime;
            }
        }

        void SetPlayerLook(bool active)
        {
            Cursor.visible = !active;
            Cursor.lockState = active ? CursorLockMode.Locked : CursorLockMode.None;
            var p = Singleton<CoreGameManager>.Instance.GetPlayer(0);
            if (p != null) { foreach (var c in p.GetComponentsInChildren<MonoBehaviour>()) if (c.GetType().Name.Contains("MouseLook")) c.enabled = active; }
        }

        // --- HELPER METHODS ---
        bool DrawThemeToggle(bool value, string text) { GUIStyle styleToUse = value ? activeTabStyle : tabButtonStyle; string display = (value ? "[x]" : "[ ]") + text; return GUILayout.Button(display, styleToUse, GUILayout.Height(25)); }
        int DrawThemeGrid(int selected, string[] texts, int xCount) { int newSelected = selected; GUILayout.BeginVertical(); for (int i = 0; i < texts.Length; i += xCount) { GUILayout.BeginHorizontal(); for (int j = 0; j < xCount; j++) { int idx = i + j; if (idx >= texts.Length) break; GUIStyle styleToUse = (idx == selected) ? activeTabStyle : tabButtonStyle; if (GUILayout.Button(texts[idx], styleToUse, GUILayout.Height(25))) newSelected = idx; } GUILayout.EndHorizontal(); } GUILayout.EndVertical(); return newSelected; }

        // NEW DYNAMIC TOGGLE
        void DrawToggleButton(ref bool value, string text)
        {
            GUI.backgroundColor = value ? toggleOnColor : toggleOffColor;
            if (GUILayout.Button($"{text}: {(value ? "ON" : "OFF")}", buttonStyle, GUILayout.Height(30))) value = !value;
            GUI.backgroundColor = Color.white;
        }

        void DrawKeyBindButton(string l, ref KeyCode k, string n) { bool b = (keyToRebind == n); string t = b ? $"{l}: [Wait...]" : $"{l}: [{k}]"; Color o = GUI.backgroundColor; if (b) GUI.backgroundColor = Color.yellow; if (GUILayout.Button(t, buttonStyle, GUILayout.Height(25))) keyToRebind = n; GUI.backgroundColor = o; }

        void DrawRGBSlider(ref Color c)
        {
            var old = GUI.backgroundColor; GUI.backgroundColor = c;
            GUILayout.Box("", GUILayout.Width(50), GUILayout.Height(20)); GUI.backgroundColor = old;
            GUILayout.BeginHorizontal();
            GUILayout.Label("R", labelStyle, GUILayout.Width(15)); c.r = GUILayout.HorizontalSlider(c.r, 0f, 1f, sliderStyle, sliderThumbStyle);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("G", labelStyle, GUILayout.Width(15)); c.g = GUILayout.HorizontalSlider(c.g, 0f, 1f, sliderStyle, sliderThumbStyle);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("B", labelStyle, GUILayout.Width(15)); c.b = GUILayout.HorizontalSlider(c.b, 0f, 1f, sliderStyle, sliderThumbStyle);
            GUILayout.EndHorizontal();
            c.a = 1f;
        }

        void CacheOriginalSpeed(object p) { if (speedOriginalCached || p == null) return; var t = p.GetType(); var w = t.GetField("walkSpeed", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public); var r = t.GetField("runSpeed", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public); if (w != null) originalWalkSpeed = (float)w.GetValue(p); if (r != null) originalRunSpeed = (float)r.GetValue(p); speedOriginalCached = true; }
        void ApplySpeedHack() { var p = Singleton<CoreGameManager>.Instance.GetPlayer(0); if (p == null || p.plm == null) return; CacheOriginalSpeed(p.plm); var t = p.plm.GetType(); t.GetField("walkSpeed", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.SetValue(p.plm, originalWalkSpeed * walkSpeedMultiplier); t.GetField("runSpeed", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.SetValue(p.plm, originalRunSpeed * runSpeedMultiplier); }
        void ResetSpeed() { walkSpeedMultiplier = 1f; runSpeedMultiplier = 1f; ApplySpeedHack(); }
        void CollectAllNotebooks() { foreach (var n in FindObjectsOfType<Notebook>()) if (n.gameObject.activeSelf) n.Clicked(0); }
        void AddStaminaInstant() { var p = Singleton<CoreGameManager>.Instance.GetPlayer(0); if (p != null && p.plm != null) p.plm.AddStamina(p.plm.staminaMax, true); }
        void DisablePlaytime() { var p = FindObjectOfType<Playtime>(); if (p != null) p.GetType().GetField("cooldown", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(p, 999f); }
        void CallPlaytime() { var p = FindObjectOfType<Playtime>(); if (p != null) { var t = p.GetType(); t.GetField("cooldown", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(p, 0f); t.GetField("aggroed", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(p, true); } }
        void CallBaldiToPlayer() { var b = FindObjectOfType<Baldi>(); var p = Singleton<CoreGameManager>.Instance.GetPlayer(0); if (b != null && p != null) b.GetType().GetMethod("TargetPosition", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.Invoke(b, new object[] { p.transform.position }); }
        void SendBaldiAway() { var b = FindObjectOfType<Baldi>(); var p = Singleton<CoreGameManager>.Instance.GetPlayer(0); if (b != null && p != null) b.GetType().GetMethod("TargetPosition", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.Invoke(b, new object[] { p.transform.position + Vector3.forward * 200f }); }
        void FreezeBaldi() { var b = FindObjectOfType<Baldi>(); if (b != null) b.enabled = !b.enabled; }
        void FreezeAllNPCs() { foreach (var m in FindObjectsOfType<MonoBehaviour>()) { string n = m.GetType().Name; if (n.Contains("Baldi") || n.Contains("Playtime") || n.Contains("Principal") || n.Contains("Bully")) m.enabled = false; } }
        void UnfreezeAllNPCs() { foreach (var m in FindObjectsOfType<MonoBehaviour>()) { string n = m.GetType().Name; if (n.Contains("Baldi") || n.Contains("Playtime") || n.Contains("Principal") || n.Contains("Bully")) m.enabled = true; } }
        void TeleportAway<T>() where T : MonoBehaviour { var n = FindObjectOfType<T>(); if (n != null) n.transform.position = new Vector3(1000, 0, 1000); }

        // --- ESP DRAWING ---
        void DrawESP()
        {
            if (Time.time - lastCacheUpdate > cacheUpdateTime) { UpdateESPCache(); lastCacheUpdate = Time.time; }
            Camera c = Camera.main; if (c == null) return;
            Vector2 ls = GetLineStartPosition();
            foreach (var o in espObjects)
            {
                if (o.gameObject == null) continue;
                bool s = false;
                switch (o.type) { case ESPType.Notebook: s = espNotebooks; break; case ESPType.Item: s = espItems; break; case ESPType.NPC: s = espNPCs; break; case ESPType.Door: s = espDoors; break; case ESPType.Exit: s = espExits; break; }
                if (!s || o.distance > espMaxDistance) continue;
                Vector3 wp = o.gameObject.transform.position;
                Vector3 sp = c.WorldToScreenPoint(wp);
                if (sp.z <= 0) continue;
                sp.y = Screen.height - sp.y;
                if (espBoxes) { float distScale = 500f / o.distance; float w = Mathf.Clamp(distScale * espBoxWidth, 5f, 200f); float h = Mathf.Clamp(distScale * espBoxHeight, 5f, 200f); DrawBox(sp.x - w / 2, sp.y - h / 2, w, h, o.color, 2f); }
                if (espLines) Drawing.DrawLine(ls, new Vector2(sp.x, sp.y), new Color(o.color.r, o.color.g, o.color.b, 0.6f), 1.5f);
                DrawESPText(sp, o);
            }
        }

        void UpdateESPCache()
        {
            espObjects.Clear();
            Camera c = Camera.main; if (c == null) return;
            if (espNotebooks) foreach (var n in FindObjectsOfType<Notebook>()) if (n.gameObject.activeSelf) espObjects.Add(new ESPObject { gameObject = n.gameObject, name = "📚 Notebook", color = notebookColor, type = ESPType.Notebook, distance = Vector3.Distance(c.transform.position, n.transform.position) });
            if (espItems) foreach (var i in FindObjectsOfType<Pickup>()) if (i.gameObject.activeSelf) espObjects.Add(new ESPObject { gameObject = i.gameObject, name = GetItemName(i.gameObject.name), color = itemColor, type = ESPType.Item, distance = Vector3.Distance(c.transform.position, i.transform.position) });
            if (espDoors) foreach (var m in FindObjectsOfType<MonoBehaviour>()) { if (m.GetType().Name.Contains("Door") && m.gameObject.activeSelf) espObjects.Add(new ESPObject { gameObject = m.gameObject, name = "🚪 Door", color = doorColor, type = ESPType.Door, distance = Vector3.Distance(c.transform.position, m.transform.position) }); }
            if (espNPCs) { AddNPCToESP<Baldi>("⚠ BALDI", baldiColor); AddNPCToESP<Playtime>("🎀 Playtime", playtimeColor); AddNPCToESP<Principal>("👔 Principal", principalColor); AddNPCToESP<Bully>("💢 Bully", bullyColor); AddNPCToESP<ArtsAndCrafters>("🎨 Arts&Crafters", artsCraftersColor); AddNPCToESP<FirstPrize>("🤖 1st Prize", firstPrizeColor); AddNPCToESP<GottaSweep>("🧹 Gotta Sweep", gottaSweepColor); }
        }

        void AddNPCToESP<T>(string n, Color c) where T : MonoBehaviour { var o = FindObjectOfType<T>(); if (o != null) espObjects.Add(new ESPObject { gameObject = o.gameObject, name = n, color = c, type = ESPType.NPC, distance = Vector3.Distance(Camera.main.transform.position, o.transform.position) }); }
        string GetItemName(string n) { n = n.ToLower(); if (n.Contains("quarter")) return "💰 Quarter"; if (n.Contains("zesty") || n.Contains("bsoda")) return "🥤 BSODA"; if (n.Contains("boots")) return "👟 Boots"; if (n.Contains("whistle")) return "📯 Whistle"; if (n.Contains("alarm")) return "⏰ Alarm"; if (n.Contains("keys")) return "🔑 Keys"; if (n.Contains("tape")) return "📼 Tape"; if (n.Contains("scissors")) return "✂ Scissors"; if (n.Contains("teleport")) return "🌀 Teleporter"; return "📦 Item"; }
        void DrawESPText(Vector3 p, ESPObject o) { string t = o.name; if (espDistance) t += $"\n[{o.distance:F0}m]"; espTextStyle.fontSize = Mathf.RoundToInt(11 * espTextSize); Vector2 s = espTextStyle.CalcSize(new GUIContent(t)); Color old = GUI.color; GUI.color = new Color(0, 0, 0, 0.8f); GUI.Label(new Rect(p.x - s.x / 2 + 1, p.y - s.y - 19, s.x, s.y), t, espTextStyle); GUI.color = o.color; GUI.Label(new Rect(p.x - s.x / 2, p.y - s.y - 20, s.x, s.y), t, espTextStyle); GUI.color = old; }
        void DrawBox(float x, float y, float w, float h, Color c, float t) { Drawing.DrawLine(new Vector2(x, y), new Vector2(x + w, y), c, t); Drawing.DrawLine(new Vector2(x, y + h), new Vector2(x + w, y + h), c, t); Drawing.DrawLine(new Vector2(x, y), new Vector2(x, y + h), c, t); Drawing.DrawLine(new Vector2(x + w, y), new Vector2(x + w, y + h), c, t); }
        Vector2 GetLineStartPosition() { return new Vector2(Screen.width / 2f, espLinePosition == 0 ? 0 : (espLinePosition == 1 ? Screen.height / 2f : (espLinePosition == 2 ? Screen.height : Screen.height))); }

        Color GetColorForTarget(ESPColorTarget t) { switch (t) { case ESPColorTarget.Notebooks: return notebookColor; case ESPColorTarget.Items: return itemColor; case ESPColorTarget.Baldi: return baldiColor; case ESPColorTarget.Playtime: return playtimeColor; case ESPColorTarget.Principal: return principalColor; case ESPColorTarget.Bully: return bullyColor; case ESPColorTarget.ArtsCrafters: return artsCraftersColor; case ESPColorTarget.FirstPrize: return firstPrizeColor; case ESPColorTarget.GottaSweep: return gottaSweepColor; case ESPColorTarget.Doors: return doorColor; case ESPColorTarget.Exits: return exitColor; default: return Color.white; } }
        void SetColorForTarget(ESPColorTarget t, Color c) { switch (t) { case ESPColorTarget.Notebooks: notebookColor = c; break; case ESPColorTarget.Items: itemColor = c; break; case ESPColorTarget.Baldi: baldiColor = c; break; case ESPColorTarget.Playtime: playtimeColor = c; break; case ESPColorTarget.Principal: principalColor = c; break; case ESPColorTarget.Bully: bullyColor = c; break; case ESPColorTarget.ArtsCrafters: artsCraftersColor = c; break; case ESPColorTarget.FirstPrize: firstPrizeColor = c; break; case ESPColorTarget.GottaSweep: gottaSweepColor = c; break; case ESPColorTarget.Doors: doorColor = c; break; case ESPColorTarget.Exits: exitColor = c; break; } }
        void ResetESPColors() { notebookColor = Color.green; itemColor = Color.yellow; baldiColor = Color.red; playtimeColor = Color.magenta; principalColor = Color.blue; bullyColor = new Color(1f, 0.5f, 0f); artsCraftersColor = new Color(0.5f, 0.2f, 0f); firstPrizeColor = new Color(0.2f, 0.8f, 0.8f); gottaSweepColor = new Color(0.3f, 0.3f, 0.3f); doorColor = Color.gray; exitColor = Color.cyan; }

        void SaveConfig()
        {
            try
            {
                CheatConfig cfg = new CheatConfig
                {
                    menuWidth = this.menuWidth,
                    menuHeight = this.menuHeight, // SAVED
                    themeAccent = this.themeAccent,
                    themeBackground = this.themeBackground, // SAVED
                    espEnabled = this.espEnabled,
                    espNotebooks = this.espNotebooks,
                    espItems = this.espItems,
                    espNPCs = this.espNPCs,
                    espDoors = this.espDoors,
                    espExits = this.espExits,
                    espDistance = this.espDistance,
                    espLines = this.espLines,
                    espBoxes = this.espBoxes,
                    espMaxDistance = this.espMaxDistance,
                    espBoxWidth = this.espBoxWidth,
                    espBoxHeight = this.espBoxHeight,
                    espTextSize = this.espTextSize,
                    espLinePosition = this.espLinePosition,
                    notebookColor = this.notebookColor,
                    itemColor = this.itemColor,
                    baldiColor = this.baldiColor,
                    playtimeColor = this.playtimeColor,
                    principalColor = this.principalColor,
                    bullyColor = this.bullyColor,
                    artsCraftersColor = this.artsCraftersColor,
                    firstPrizeColor = this.firstPrizeColor,
                    gottaSweepColor = this.gottaSweepColor,
                    doorColor = this.doorColor,
                    exitColor = this.exitColor,
                    godMode = this.godMode,
                    infiniteStamina = this.infiniteStamina,
                    speedHackEnabled = this.speedHackEnabled,
                    walkSpeedMultiplier = this.walkSpeedMultiplier,
                    runSpeedMultiplier = this.runSpeedMultiplier,
                    noclip = this.noclip,
                    principalNoDetention = this.principalNoDetention,
                    firstPrizeCutWires = this.firstPrizeCutWires,
                    mathAlwaysZero = this.mathAlwaysZero,
                    mathUseCustom = this.mathUseCustom,
                    mathCustomAnswerVal = this.mathCustomAnswerVal,
                    showFPS = this.showFPS,
                    fpsPosition = this.fpsPosition,
                    keyMenu = (int)kMenu,
                    keyCollect = (int)kCollect,
                    keyStamina = (int)kStamina,
                    keySpeed = (int)kSpeed,
                    keyESP = (int)kESP,
                    keyGod = (int)kGod,
                    keyNoclip = (int)kNoclip,
                    keyBSODA = (int)kBSODA
                };
                File.WriteAllText(ConfigPath, JsonUtility.ToJson(cfg, true));
            }
            catch { }
        }
        void LoadConfig()
        {
            try
            {
                if (!File.Exists(ConfigPath)) return;
                CheatConfig cfg = JsonUtility.FromJson<CheatConfig>(File.ReadAllText(ConfigPath));
                if (cfg == null) return;
                if (cfg.menuWidth > 100) this.menuWidth = cfg.menuWidth;
                if (cfg.menuHeight > 100) this.menuHeight = cfg.menuHeight;
                // Theme load logic
                if (cfg.themeAccent.a > 0) this.themeAccent = cfg.themeAccent;
                if (cfg.themeBackground.a > 0) this.themeBackground = cfg.themeBackground;

                this.espEnabled = cfg.espEnabled; this.espNotebooks = cfg.espNotebooks; this.espItems = cfg.espItems; this.espNPCs = cfg.espNPCs; this.espDoors = cfg.espDoors; this.espExits = cfg.espExits; this.espDistance = cfg.espDistance; this.espLines = cfg.espLines; this.espBoxes = cfg.espBoxes; this.espMaxDistance = cfg.espMaxDistance;
                this.espBoxWidth = (cfg.espBoxWidth == 0) ? 1.0f : cfg.espBoxWidth; this.espBoxHeight = (cfg.espBoxHeight == 0) ? 2.0f : cfg.espBoxHeight;
                this.espTextSize = cfg.espTextSize; this.espLinePosition = cfg.espLinePosition;
                this.notebookColor = cfg.notebookColor; this.itemColor = cfg.itemColor; this.baldiColor = cfg.baldiColor; this.playtimeColor = cfg.playtimeColor; this.principalColor = cfg.principalColor; this.bullyColor = cfg.bullyColor; this.artsCraftersColor = cfg.artsCraftersColor; this.firstPrizeColor = cfg.firstPrizeColor; this.gottaSweepColor = cfg.gottaSweepColor; this.doorColor = cfg.doorColor; this.exitColor = cfg.exitColor;
                this.godMode = cfg.godMode; this.infiniteStamina = cfg.infiniteStamina; this.speedHackEnabled = cfg.speedHackEnabled; this.walkSpeedMultiplier = cfg.walkSpeedMultiplier; this.runSpeedMultiplier = cfg.runSpeedMultiplier; this.noclip = cfg.noclip;
                this.principalNoDetention = cfg.principalNoDetention; this.firstPrizeCutWires = cfg.firstPrizeCutWires;
                this.mathAlwaysZero = cfg.mathAlwaysZero; this.mathUseCustom = cfg.mathUseCustom; if (!string.IsNullOrEmpty(cfg.mathCustomAnswerVal)) this.mathCustomAnswerVal = cfg.mathCustomAnswerVal;
                this.showFPS = cfg.showFPS; this.fpsPosition = cfg.fpsPosition;
                if (cfg.keyMenu != 0) kMenu = (KeyCode)cfg.keyMenu;
                if (cfg.keyCollect != 0) kCollect = (KeyCode)cfg.keyCollect;
                if (cfg.keyStamina != 0) kStamina = (KeyCode)cfg.keyStamina;
                if (cfg.keySpeed != 0) kSpeed = (KeyCode)cfg.keySpeed;
                if (cfg.keyESP != 0) kESP = (KeyCode)cfg.keyESP;
                if (cfg.keyGod != 0) kGod = (KeyCode)cfg.keyGod;
                if (cfg.keyNoclip != 0) kNoclip = (KeyCode)cfg.keyNoclip;
                if (cfg.keyBSODA != 0) kBSODA = (KeyCode)cfg.keyBSODA;

                ApplyTheme(); // Apply loaded colors
            }
            catch { }
        }
    }

    public static class Drawing
    {
        private static Texture2D lineTex;
        static Drawing() { lineTex = new Texture2D(1, 1); lineTex.SetPixel(0, 0, Color.white); lineTex.Apply(); }
        public static void DrawLine(Vector2 s, Vector2 e, Color c, float w)
        {
            Color old = GUI.color; GUI.color = c; Vector2 d = e - s; float a = Mathf.Rad2Deg * Mathf.Atan2(d.y, d.x);
            GUIUtility.RotateAroundPivot(a, s); GUI.DrawTexture(new Rect(s.x, s.y - w / 2, d.magnitude, w), lineTex); GUIUtility.RotateAroundPivot(-a, s); GUI.color = old;
        }
    }
}