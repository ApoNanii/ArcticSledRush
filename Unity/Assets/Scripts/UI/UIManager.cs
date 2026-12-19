using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ArcticSledRush.Core;
using ArcticSledRush.Data;
using ArcticSledRush.Audio;
using ArcticSledRush.Services;

namespace ArcticSledRush.UI
{
    /// <summary>
    /// Section 10 & 11: Builds and drives all 10 responsive adaptive screens using 9-slice glossy sprites,
    /// Unity built-in LegacyRuntime.ttf with BestFit + navy Outline (100% reliable on Android/WebGL/iOS),
    /// SafeAreaFitter, ElasticAppear, rotating 3D shop preview, tutorial, and hidden debug overlay.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        public ArcticGameCatalogSO catalog;

        private Canvas _canvas;
        private RectTransform _safeRoot;
        private Font _uiFont;
        private readonly Dictionary<GameState, GameObject> _panels = new Dictionary<GameState, GameObject>();

        // HUD elements
        private Text _hudScoreTxt;
        private Text _hudCoinsTxt;
        private Text _hudComboTxt;
        private Text _hudToastTxt;
        private Text _hudTutTxt;
        private Image[] _heartIcons;
        private Image _progressFillImg;
        private Text _progressPctTxt;
        private Image _activePowerIcon;
        private Image _activePowerFill;
        private GameObject _activePowerBadge;

        // Menu counters
        private Text _menuCoinsTxt;
        private Text _menuGemsTxt;
        private Button _dailyGiftBtn;
        private Text _dailyGiftTxt;

        // End screen
        private Text _endTitleTxt;
        private Text _endStatsTxt;
        private GameObject _endNewRecordBadge;
        private Button _reviveBtn;

        // Dynamic containers
        private Transform _shopGridRoot;
        private Transform _levelGridRoot;
        private Transform _missionsRoot;
        private Transform _lbRoot;
        private int _shopTab;

        // Debug overlay
        private GameObject _debugPanel;
        private Text _debugTxt;
        private float _toastTimer;
        private int _versionTapCount;

        private void Start()
        {
            if (catalog == null && GameManager.Instance != null)
                catalog = GameManager.Instance.catalog;

            _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_uiFont == null)
                _uiFont = Font.CreateDynamicFontFromOSFont("Arial", 32);

            BuildCanvas();
            BuildAllScreens();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged += HandleStateChanged;
                GameManager.Instance.OnToast += ShowToast;
                GameManager.Instance.OnRunStatsChanged += RefreshHud;
                HandleStateChanged(GameManager.Instance.State);
            }
        }

        private void BuildCanvas()
        {
            var cGo = new GameObject("AdaptiveUICanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(AdaptiveCanvasController));
            cGo.transform.SetParent(transform, false);
            _canvas = cGo.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;

            var safeGo = new GameObject("SafeAreaRoot", typeof(RectTransform), typeof(SafeAreaFitter));
            safeGo.transform.SetParent(cGo.transform, false);
            _safeRoot = safeGo.GetComponent<RectTransform>();
            Stretch(_safeRoot);
        }

        private void BuildAllScreens()
        {
            BuildLoadingScreen();
            BuildMainMenuScreen();
            BuildHudScreen();
            BuildPauseScreen();
            BuildEndScreen();
            BuildLevelSelectScreen();
            BuildShopScreen();
            BuildMissionsScreen();
            BuildLeaderboardScreen();
            BuildSettingsScreen();
            BuildDebugOverlay();
        }

        private GameObject CreateScreenPanel(GameState state, bool dimBg = false)
        {
            var go = new GameObject("Screen_" + state, typeof(RectTransform));
            go.transform.SetParent(_safeRoot, false);
            var rt = go.GetComponent<RectTransform>();
            Stretch(rt);
            if (dimBg)
            {
                var img = go.AddComponent<Image>();
                img.color = new Color(0.08f, 0.16f, 0.30f, 0.72f);
            }
            _panels[state] = go;
            go.SetActive(false);
            return go;
        }

        private void BuildLoadingScreen()
        {
            var p = CreateScreenPanel(GameState.Loading, false);
            var bg = p.AddComponent<Image>();
            bg.sprite = catalog != null ? catalog.menuBgSprite : null;
            bg.color = bg.sprite != null ? Color.white : new Color(0.56f, 0.79f, 1f);
            bg.preserveAspect = false;

            if (catalog != null && catalog.logoSprite != null)
            {
                var logo = CreateImage("Logo", p.transform, catalog.logoSprite);
                logo.preserveAspect = true;
                SetAnchors(logo.rectTransform, new Vector2(0.12f, 0.42f), new Vector2(0.88f, 0.80f));
            }
            else
            {
                var title = CreateText("TitleFallback", p.transform, "ARCTIC SLED RUSH", 64, Color.white);
                SetAnchors(title.rectTransform, new Vector2(0.10f, 0.48f), new Vector2(0.90f, 0.72f));
            }
            var tip = CreateText("Tip", p.transform, "GLISSEZ À GAUCHE / DROITE POUR ESQUIVER !", 34, Color.white);
            SetAnchors(tip.rectTransform, new Vector2(0.08f, 0.14f), new Vector2(0.92f, 0.28f));
        }

        private void BuildMainMenuScreen()
        {
            var p = CreateScreenPanel(GameState.MainMenu, false);

            // Top currency bar
            var topBar = CreatePanelBox("TopBar", p.transform, new Color(0.10f, 0.20f, 0.38f, 0.78f), false);
            SetAnchors(topBar, new Vector2(0.03f, 0.90f), new Vector2(0.97f, 0.985f));
            var hlg = topBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(20, 20, 8, 8);
            hlg.spacing = 16;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;

            _menuCoinsTxt = CreateText("CoinsTxt", topBar, "150", 36, new Color(1f, 0.86f, 0.25f));
            _menuGemsTxt = CreateText("GemsTxt", topBar, "5", 36, new Color(0.40f, 0.88f, 1f));
            CreateButton("BtnSettings", topBar, LocalizationManager.Get("settings"), catalog?.btnBlue, () => GameManager.Instance?.SetState(GameState.Settings));

            // Logo top-center
            if (catalog != null && catalog.logoSprite != null)
            {
                var logo = CreateImage("MenuLogo", p.transform, catalog.logoSprite);
                logo.preserveAspect = true;
                SetAnchors(logo.rectTransform, new Vector2(0.14f, 0.66f), new Vector2(0.86f, 0.89f));
            }
            else
            {
                var t = CreateText("MenuTitle", p.transform, "ARCTIC SLED RUSH", 64, Color.white);
                SetAnchors(t.rectTransform, new Vector2(0.10f, 0.72f), new Vector2(0.90f, 0.88f));
            }

            // Bottom action buttons (leaves center clear for 3D animated penguin!)
            var bottomCol = new GameObject("BottomActions", typeof(RectTransform), typeof(VerticalLayoutGroup));
            bottomCol.transform.SetParent(p.transform, false);
            SetAnchors(bottomCol.GetComponent<RectTransform>(), new Vector2(0.08f, 0.03f), new Vector2(0.92f, 0.34f));
            var vlg = bottomCol.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 12;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;

            var playRow = new GameObject("PlayRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            playRow.transform.SetParent(bottomCol.transform, false);
            var phlg = playRow.GetComponent<HorizontalLayoutGroup>();
            phlg.spacing = 14; phlg.childControlWidth = true; phlg.childControlHeight = true;
            CreateButton("BtnPlayEndless", playRow.transform, LocalizationManager.Get("play") + " (" + LocalizationManager.Get("endless") + ")", catalog?.btnGreen, () => GameManager.Instance?.StartEndless());
            CreateButton("BtnLevels", playRow.transform, LocalizationManager.Get("levels"), catalog?.btnBlue, () => { RefreshLevelGrid(); GameManager.Instance?.SetState(GameState.LevelSelect); });

            var navRow = new GameObject("NavRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            navRow.transform.SetParent(bottomCol.transform, false);
            var nhlg = navRow.GetComponent<HorizontalLayoutGroup>();
            nhlg.spacing = 12; nhlg.childControlWidth = true; nhlg.childControlHeight = true;
            CreateButton("BtnShop", navRow.transform, LocalizationManager.Get("shop"), catalog?.btnBlue, () => { RefreshShopGrid(); GameManager.Instance?.SetState(GameState.Shop); });
            CreateButton("BtnMissions", navRow.transform, LocalizationManager.Get("missions"), catalog?.btnBlue, () => { RefreshMissionsList(); GameManager.Instance?.SetState(GameState.Missions); });
            CreateButton("BtnLeaderboard", navRow.transform, LocalizationManager.Get("leaderboard"), catalog?.btnBlue, () => { RefreshLeaderboard("all"); GameManager.Instance?.SetState(GameState.Leaderboard); });

            _dailyGiftBtn = CreateButton("BtnDailyGift", bottomCol.transform, LocalizationManager.Get("daily_gift"), catalog?.btnGreen, OnClaimDailyGift);
            _dailyGiftTxt = _dailyGiftBtn.GetComponentInChildren<Text>();

            // Subtle version button (5 taps toggles hidden debug HUD)
            var verBtn = CreateButton("VerDebug", p.transform, "v1.0", null, () =>
            {
                _versionTapCount++;
                if (_versionTapCount >= 5 && GameManager.Instance != null)
                {
                    _versionTapCount = 0;
                    GameManager.Instance.ShowDebugOverlay = !GameManager.Instance.ShowDebugOverlay;
                }
            });
            SetAnchors(verBtn.GetComponent<RectTransform>(), new Vector2(0.01f, 0.005f), new Vector2(0.11f, 0.04f));
        }

        private void BuildHudScreen()
        {
            var p = CreateScreenPanel(GameState.Playing, false);

            // Top-left: Hearts + Score + Combo
            var topLeft = new GameObject("HudTopLeft", typeof(RectTransform), typeof(VerticalLayoutGroup));
            topLeft.transform.SetParent(p.transform, false);
            SetAnchors(topLeft.GetComponent<RectTransform>(), new Vector2(0.025f, 0.80f), new Vector2(0.48f, 0.98f));
            var vlg = topLeft.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 6; vlg.childControlWidth = true; vlg.childControlHeight = true;

            var heartsRow = new GameObject("Hearts", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            heartsRow.transform.SetParent(topLeft.transform, false);
            var hh = heartsRow.GetComponent<HorizontalLayoutGroup>();
            hh.spacing = 8; hh.childAlignment = TextAnchor.MiddleLeft; hh.childControlWidth = false; hh.childControlHeight = false;
            _heartIcons = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                _heartIcons[i] = CreateImage("Heart" + i, heartsRow.transform, catalog?.iconHeart);
                if (_heartIcons[i].sprite == null) _heartIcons[i].color = new Color(0.90f, 0.22f, 0.24f);
                _heartIcons[i].rectTransform.sizeDelta = new Vector2(52, 52);
            }

            _hudScoreTxt = CreateText("ScoreTxt", topLeft.transform, "0", 48, Color.white, TextAnchor.MiddleLeft);
            _hudComboTxt = CreateText("ComboTxt", topLeft.transform, "", 32, new Color(1f, 0.85f, 0.25f), TextAnchor.MiddleLeft);

            // Top-right: Coins + Pause + Replay
            var topRight = new GameObject("HudTopRight", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            topRight.transform.SetParent(p.transform, false);
            SetAnchors(topRight.GetComponent<RectTransform>(), new Vector2(0.54f, 0.89f), new Vector2(0.975f, 0.98f));
            var rh = topRight.GetComponent<HorizontalLayoutGroup>();
            rh.spacing = 10; rh.childAlignment = TextAnchor.MiddleRight; rh.childControlWidth = true; rh.childControlHeight = true;

            _hudCoinsTxt = CreateText("HudCoins", topRight.transform, "0", 38, new Color(1f, 0.85f, 0.25f), TextAnchor.MiddleRight);
            CreateButton("BtnHudReplay", topRight.transform, "R", catalog?.btnBlue, () => GameManager.Instance?.RestartRun());
            CreateButton("BtnHudPause", topRight.transform, "II", catalog?.btnBlue, () => GameManager.Instance?.SetState(GameState.Paused));

            // Right-edge Vertical Progress Bar with Checkered Flag
            var progBg = CreateImage("ProgressBarBg", p.transform, catalog?.progressBg);
            progBg.type = catalog?.progressBg != null ? Image.Type.Sliced : Image.Type.Simple;
            if (progBg.sprite == null) progBg.color = new Color(0.12f, 0.22f, 0.40f, 0.8f);
            SetAnchors(progBg.rectTransform, new Vector2(0.935f, 0.28f), new Vector2(0.975f, 0.78f));

            _progressFillImg = CreateImage("ProgressFill", progBg.transform, catalog?.progressFill);
            _progressFillImg.type = Image.Type.Filled;
            _progressFillImg.fillMethod = Image.FillMethod.Vertical;
            _progressFillImg.fillOrigin = 0;
            if (_progressFillImg.sprite == null) _progressFillImg.color = new Color(1f, 0.82f, 0.25f);
            Stretch(_progressFillImg.rectTransform);

            var flag = CreateImage("CheckeredFlag", progBg.transform, catalog?.flagCheckered);
            SetAnchors(flag.rectTransform, new Vector2(-0.3f, 0.96f), new Vector2(1.3f, 1.12f));
            _progressPctTxt = CreateText("ProgPct", progBg.transform, "0%", 22, Color.white);
            SetAnchors(_progressPctTxt.rectTransform, new Vector2(-0.9f, -0.10f), new Vector2(1.9f, 0.02f));

            // Active Power-Up circular gauge
            _activePowerBadge = new GameObject("PowerBadge", typeof(RectTransform));
            _activePowerBadge.transform.SetParent(p.transform, false);
            SetAnchors(_activePowerBadge.GetComponent<RectTransform>(), new Vector2(0.03f, 0.66f), new Vector2(0.14f, 0.77f));
            _activePowerFill = CreateImage("PowerRing", _activePowerBadge.transform, catalog?.btnBlue);
            _activePowerFill.type = Image.Type.Filled;
            _activePowerFill.fillMethod = Image.FillMethod.Radial360;
            Stretch(_activePowerFill.rectTransform);
            _activePowerIcon = CreateImage("PowerIcon", _activePowerBadge.transform, catalog?.iconMagnet);
            SetAnchors(_activePowerIcon.rectTransform, new Vector2(0.18f, 0.18f), new Vector2(0.82f, 0.82f));
            _activePowerBadge.SetActive(false);

            // Center-top floating toast
            _hudToastTxt = CreateText("ToastTxt", p.transform, "", 46, new Color(1f, 0.90f, 0.25f));
            SetAnchors(_hudToastTxt.rectTransform, new Vector2(0.12f, 0.72f), new Vector2(0.88f, 0.83f));

            // 20-second interactive tutorial prompt
            _hudTutTxt = CreateText("TutTxt", p.transform, "", 32, Color.white);
            SetAnchors(_hudTutTxt.rectTransform, new Vector2(0.08f, 0.04f), new Vector2(0.92f, 0.14f));
        }

        private void BuildPauseScreen()
        {
            var p = CreateScreenPanel(GameState.Paused, true);
            var card = CreateCenteredCard("PauseCard", p.transform, new Vector2(0.14f, 0.22f), new Vector2(0.86f, 0.78f));
            CreateText("PauseTitle", card, LocalizationManager.Get("pause"), 54, new Color(0.12f, 0.18f, 0.30f), TextAnchor.MiddleCenter, false);
            CreateButton("BtnResume", card, LocalizationManager.Get("resume"), catalog?.btnGreen, () => GameManager.Instance?.SetState(GameState.Playing));
            CreateButton("BtnRestart", card, LocalizationManager.Get("restart"), catalog?.btnBlue, () => GameManager.Instance?.RestartRun());
            CreateButton("BtnSettings", card, LocalizationManager.Get("settings"), catalog?.btnBlue, () => GameManager.Instance?.SetState(GameState.Settings));
            CreateButton("BtnQuit", card, LocalizationManager.Get("quit"), catalog?.btnRed, () => GameManager.Instance?.SetState(GameState.MainMenu));
        }

        private void BuildEndScreen()
        {
            var p = CreateScreenPanel(GameState.GameOver, true);
            _panels[GameState.Victory] = p;

            var card = CreateCenteredCard("EndCard", p.transform, new Vector2(0.10f, 0.12f), new Vector2(0.90f, 0.88f));
            _endTitleTxt = CreateText("EndTitle", card, LocalizationManager.Get("gameover"), 54, new Color(0.12f, 0.18f, 0.30f), TextAnchor.MiddleCenter, false);
            _endNewRecordBadge = CreateText("NewRecord", card, LocalizationManager.Get("new_record"), 38, new Color(0.90f, 0.22f, 0.24f), TextAnchor.MiddleCenter, false).gameObject;
            _endStatsTxt = CreateText("EndStats", card, "", 34, new Color(0.14f, 0.22f, 0.36f), TextAnchor.MiddleCenter, false);

            CreateButton("BtnReplay", card, LocalizationManager.Get("replay"), catalog?.btnGreen, () => GameManager.Instance?.RestartRun());
            _reviveBtn = CreateButton("BtnRevive", card, LocalizationManager.Get("revive"), catalog?.btnBlue, () => GameManager.Instance?.TryReviveWithCoins());
            CreateButton("BtnEndLB", card, LocalizationManager.Get("leaderboard"), catalog?.btnBlue, () => { RefreshLeaderboard("all"); GameManager.Instance?.SetState(GameState.Leaderboard); });
            CreateButton("BtnEndMenu", card, LocalizationManager.Get("quit"), catalog?.btnRed, () => GameManager.Instance?.SetState(GameState.MainMenu));
        }

        private void BuildLevelSelectScreen()
        {
            var p = CreateScreenPanel(GameState.LevelSelect, true);
            var card = CreateCenteredCard("LevelsCard", p.transform, new Vector2(0.05f, 0.06f), new Vector2(0.95f, 0.94f));
            CreateText("LvlTitle", card, LocalizationManager.Get("levels") + " (1 - 20)", 44, new Color(0.12f, 0.18f, 0.30f), TextAnchor.MiddleCenter, false);

            var gridGo = new GameObject("LevelGrid", typeof(RectTransform), typeof(GridLayoutGroup), typeof(AdaptiveGridFitter));
            gridGo.transform.SetParent(card, false);
            var le = gridGo.AddComponent<LayoutElement>(); le.flexibleHeight = 1;
            _levelGridRoot = gridGo.transform;

            CreateButton("BtnLvlBack", card, LocalizationManager.Get("back"), catalog?.btnRed, () => GameManager.Instance?.SetState(GameState.MainMenu));
        }

        private void BuildShopScreen()
        {
            var p = CreateScreenPanel(GameState.Shop, false);
            var card = CreateCenteredCard("ShopCard", p.transform, new Vector2(0.04f, 0.03f), new Vector2(0.96f, 0.58f));

            var tabRow = new GameObject("ShopTabs", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            tabRow.transform.SetParent(card, false);
            var th = tabRow.GetComponent<HorizontalLayoutGroup>();
            th.spacing = 8; th.childControlWidth = true; th.childControlHeight = true;
            CreateButton("TabSkins", tabRow.transform, LocalizationManager.Get("skins"), catalog?.btnBlue, () => { _shopTab = 0; RefreshShopGrid(); });
            CreateButton("TabSleds", tabRow.transform, LocalizationManager.Get("sleds"), catalog?.btnBlue, () => { _shopTab = 1; RefreshShopGrid(); });
            CreateButton("TabAcc", tabRow.transform, LocalizationManager.Get("accessories"), catalog?.btnBlue, () => { _shopTab = 2; RefreshShopGrid(); });
            CreateButton("TabPow", tabRow.transform, LocalizationManager.Get("upgrades"), catalog?.btnBlue, () => { _shopTab = 3; RefreshShopGrid(); });

            var gridGo = new GameObject("ShopGrid", typeof(RectTransform), typeof(GridLayoutGroup), typeof(AdaptiveGridFitter));
            gridGo.transform.SetParent(card, false);
            var le = gridGo.AddComponent<LayoutElement>(); le.flexibleHeight = 1;
            _shopGridRoot = gridGo.transform;

            CreateButton("BtnShopBack", card, LocalizationManager.Get("back"), catalog?.btnRed, () => GameManager.Instance?.SetState(GameState.MainMenu));
        }

        private void BuildMissionsScreen()
        {
            var p = CreateScreenPanel(GameState.Missions, true);
            var card = CreateCenteredCard("MissionsCard", p.transform, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.92f));
            CreateText("MisTitle", card, LocalizationManager.Get("missions"), 46, new Color(0.12f, 0.18f, 0.30f), TextAnchor.MiddleCenter, false);

            var listGo = new GameObject("MissionsList", typeof(RectTransform), typeof(VerticalLayoutGroup));
            listGo.transform.SetParent(card, false);
            var vlg = listGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 12; vlg.childControlWidth = true; vlg.childControlHeight = true;
            var le = listGo.AddComponent<LayoutElement>(); le.flexibleHeight = 1;
            _missionsRoot = listGo.transform;

            CreateButton("BtnMisBack", card, LocalizationManager.Get("back"), catalog?.btnRed, () => GameManager.Instance?.SetState(GameState.MainMenu));
        }

        private void BuildLeaderboardScreen()
        {
            var p = CreateScreenPanel(GameState.Leaderboard, true);
            var card = CreateCenteredCard("LBCard", p.transform, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f));
            CreateText("LBTitle", card, LocalizationManager.Get("leaderboard"), 46, new Color(0.12f, 0.18f, 0.30f), TextAnchor.MiddleCenter, false);

            var tabs = new GameObject("LBTabs", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            tabs.transform.SetParent(card, false);
            var th = tabs.GetComponent<HorizontalLayoutGroup>();
            th.spacing = 10; th.childControlWidth = true; th.childControlHeight = true;
            CreateButton("LBDay", tabs.transform, LocalizationManager.Get("today"), catalog?.btnBlue, () => RefreshLeaderboard("day"));
            CreateButton("LBWeek", tabs.transform, LocalizationManager.Get("week"), catalog?.btnBlue, () => RefreshLeaderboard("week"));
            CreateButton("LBAll", tabs.transform, LocalizationManager.Get("alltime"), catalog?.btnBlue, () => RefreshLeaderboard("all"));

            var listGo = new GameObject("LBList", typeof(RectTransform), typeof(VerticalLayoutGroup));
            listGo.transform.SetParent(card, false);
            var vlg = listGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 6; vlg.childControlWidth = true; vlg.childControlHeight = true;
            var le = listGo.AddComponent<LayoutElement>(); le.flexibleHeight = 1;
            _lbRoot = listGo.transform;

            CreateButton("BtnLBBack", card, LocalizationManager.Get("back"), catalog?.btnRed, () => GameManager.Instance?.SetState(GameState.MainMenu));
        }

        private void BuildSettingsScreen()
        {
            var p = CreateScreenPanel(GameState.Settings, true);
            var card = CreateCenteredCard("SettingsCard", p.transform, new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.92f));
            CreateText("SetTitle", card, LocalizationManager.Get("settings"), 46, new Color(0.12f, 0.18f, 0.30f), TextAnchor.MiddleCenter, false);

            var save = SaveSystem.Load();
            Text musicTxt = null, sfxTxt = null, vibTxt = null, qualTxt = null, sensTxt = null, langTxt = null;

            musicTxt = CreateButton("ToggleMusic", card, $"{LocalizationManager.Get("music")}: {(int)(save.musicVolume * 100)}%", catalog?.btnBlue, () =>
            {
                save.musicVolume = save.musicVolume > 0.1f ? 0f : 0.75f;
                SaveSystem.Save();
                if (musicTxt != null) musicTxt.text = $"{LocalizationManager.Get("music")}: {(int)(save.musicVolume * 100)}%";
            }).GetComponentInChildren<Text>();

            sfxTxt = CreateButton("ToggleSfx", card, $"{LocalizationManager.Get("sfx")}: {(int)(save.sfxVolume * 100)}%", catalog?.btnBlue, () =>
            {
                save.sfxVolume = save.sfxVolume > 0.1f ? 0f : 0.90f;
                SaveSystem.Save();
                if (sfxTxt != null) sfxTxt.text = $"{LocalizationManager.Get("sfx")}: {(int)(save.sfxVolume * 100)}%";
            }).GetComponentInChildren<Text>();

            vibTxt = CreateButton("ToggleVib", card, $"{LocalizationManager.Get("vibration")}: {(save.vibrationEnabled ? "ON" : "OFF")}", catalog?.btnBlue, () =>
            {
                save.vibrationEnabled = !save.vibrationEnabled;
                SaveSystem.Save();
                if (vibTxt != null) vibTxt.text = $"{LocalizationManager.Get("vibration")}: {(save.vibrationEnabled ? "ON" : "OFF")}";
            }).GetComponentInChildren<Text>();

            qualTxt = CreateButton("CycleQuality", card, $"{LocalizationManager.Get("quality")}: {(QualityTier)save.qualityTier}", catalog?.btnBlue, () =>
            {
                save.qualityTier = (save.qualityTier + 1) % 4;
                SaveSystem.Save();
                ResolutionManager.Instance?.ApplyQualityTier((QualityTier)save.qualityTier);
                if (qualTxt != null) qualTxt.text = $"{LocalizationManager.Get("quality")}: {(QualityTier)save.qualityTier}";
            }).GetComponentInChildren<Text>();

            sensTxt = CreateButton("CycleSens", card, $"{LocalizationManager.Get("sensitivity")}: {save.touchSensitivity:0.0}x", catalog?.btnBlue, () =>
            {
                save.touchSensitivity = save.touchSensitivity >= 1.5f ? 0.7f : save.touchSensitivity + 0.2f;
                SaveSystem.Save();
                if (sensTxt != null) sensTxt.text = $"{LocalizationManager.Get("sensitivity")}: {save.touchSensitivity:0.0}x";
            }).GetComponentInChildren<Text>();

            langTxt = CreateButton("ToggleLang", card, $"{LocalizationManager.Get("language")}: {save.language.ToUpper()}", catalog?.btnGreen, () =>
            {
                save.language = save.language == "fr" ? "en" : "fr";
                SaveSystem.Save();
                if (langTxt != null) langTxt.text = $"{LocalizationManager.Get("language")}: {save.language.ToUpper()}";
            }).GetComponentInChildren<Text>();

            CreateButton("BtnSetBack", card, LocalizationManager.Get("back"), catalog?.btnRed, () => GameManager.Instance?.SetState(GameState.MainMenu));
        }

        private void BuildDebugOverlay()
        {
            _debugPanel = new GameObject("DebugOverlay", typeof(RectTransform), typeof(Image));
            _debugPanel.transform.SetParent(_safeRoot, false);
            _debugPanel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);
            SetAnchors(_debugPanel.GetComponent<RectTransform>(), new Vector2(0.01f, 0.02f), new Vector2(0.50f, 0.16f));
            _debugTxt = CreateText("DebugTxt", _debugPanel.transform, "FPS: 60", 22, Color.green, TextAnchor.MiddleLeft, false);
            Stretch(_debugTxt.rectTransform);
            _debugPanel.SetActive(false);
        }

        private void HandleStateChanged(GameState st)
        {
            foreach (var kv in _panels)
                if (kv.Value != null) kv.Value.SetActive(false);

            if (_panels.TryGetValue(st, out var active) && active != null)
                active.SetActive(true);

            var save = SaveSystem.Load();
            if (_menuCoinsTxt != null) _menuCoinsTxt.text = $"{LocalizationManager.Get("coins")}: {save.coins}";
            if (_menuGemsTxt != null) _menuGemsTxt.text = $"GEMS: {save.gems}";
            if (_dailyGiftTxt != null)
                _dailyGiftTxt.text = SaveSystem.CanClaimDailyGift() ? LocalizationManager.Get("daily_gift") : LocalizationManager.Get("claimed");

            if (st == GameState.GameOver || st == GameState.Victory)
            {
                var gm = GameManager.Instance;
                int dist = gm.player != null ? Mathf.FloorToInt(gm.player.DistanceTraveled) : 0;
                _endTitleTxt.text = LocalizationManager.Get(st == GameState.Victory ? "victory" : "gameover");
                _endNewRecordBadge.SetActive(gm.IsNewRecord);
                _endStatsTxt.text = $"{LocalizationManager.Get("score")}: {gm.RunScore}\n{LocalizationManager.Get("distance")}: {dist} m\n{LocalizationManager.Get("coins")}: +{gm.RunCoins}";
                _reviveBtn.gameObject.SetActive(st == GameState.GameOver && !gm.UsedReviveThisRun && save.coins >= 100);
            }

            RefreshHud();
        }

        private void OnClaimDailyGift()
        {
            int reward = SaveSystem.ClaimDailyGift();
            if (reward > 0)
            {
                AudioManager.Instance?.PlaySfx(SfxId.Chest);
                ShowToast($"+{reward} COINS!");
                HandleStateChanged(GameState.MainMenu);
            }
        }

        private void RefreshShopGrid()
        {
            if (_shopGridRoot == null || catalog == null) return;
            ClearChildren(_shopGridRoot);
            var save = SaveSystem.Load();

            if (_shopTab == 3)
            {
                for (int i = 0; i < catalog.powerUps.Count; i++)
                {
                    int idx = i;
                    var p = catalog.powerUps[i];
                    int lvl = save.powerUpLevels[idx];
                    int cost = p.baseUpgradeCost * lvl;
                    string label = $"{(save.language == "en" ? p.nameEn : p.nameFr)}\nLv.{lvl} ({cost})";
                    CreateButton("Pow_" + idx, _shopGridRoot, label, catalog.btnBlue, () =>
                    {
                        if (save.coins >= cost && lvl < 5)
                        {
                            save.coins -= cost;
                            save.powerUpLevels[idx]++;
                            SaveSystem.Save();
                            AudioManager.Instance?.PlaySfx(SfxId.Purchase);
                            RefreshShopGrid();
                        }
                    });
                }
                return;
            }

            List<ShopItemData> list = _shopTab == 0 ? catalog.skins : (_shopTab == 1 ? catalog.sleds : catalog.accessories);
            string eqId = _shopTab == 0 ? save.equippedSkin : (_shopTab == 1 ? save.equippedSled : save.equippedAccessory);

            for (int i = 0; i < list.Count; i++)
            {
                var item = list[i];
                bool unlocked = save.unlockedIds.Contains(item.id) || item.priceCoins <= 0;
                bool equipped = eqId == item.id;
                string stateLbl = equipped ? LocalizationManager.Get("equipped") : (unlocked ? LocalizationManager.Get("equip") : $"{item.priceCoins}");
                string title = save.language == "en" ? item.nameEn : item.nameFr;
                var btn = CreateButton("Item_" + item.id, _shopGridRoot, $"{title}\n{stateLbl}", equipped ? catalog.btnGreen : catalog.btnBlue, () =>
                {
                    if (unlocked)
                    {
                        if (_shopTab == 0) save.equippedSkin = item.id;
                        else if (_shopTab == 1) save.equippedSled = item.id;
                        else save.equippedAccessory = item.id;
                        SaveSystem.Save();
                        GameManager.Instance?.player?.RefreshLoadout();
                        RefreshShopGrid();
                    }
                    else if (save.coins >= item.priceCoins)
                    {
                        save.coins -= item.priceCoins;
                        save.unlockedIds.Add(item.id);
                        if (_shopTab == 0) save.equippedSkin = item.id;
                        else if (_shopTab == 1) save.equippedSled = item.id;
                        else save.equippedAccessory = item.id;
                        SaveSystem.Save();
                        AudioManager.Instance?.PlaySfx(SfxId.Purchase);
                        GameManager.Instance?.player?.RefreshLoadout();
                        RefreshShopGrid();
                    }
                });
                if (item.cardSprite != null)
                {
                    var img = btn.GetComponent<Image>();
                    img.sprite = item.cardSprite;
                    img.type = Image.Type.Simple;
                    img.preserveAspect = true;
                }
            }
        }

        private void RefreshLevelGrid()
        {
            if (_levelGridRoot == null || catalog == null) return;
            ClearChildren(_levelGridRoot);
            int maxUnlocked = SaveSystem.Load().highestLevelUnlocked;
            for (int i = 0; i < catalog.levels.Count; i++)
            {
                int idx = i;
                var lvl = catalog.levels[i];
                bool unlocked = (i + 1) <= maxUnlocked;
                var btn = CreateButton("Lvl_" + (i + 1), _levelGridRoot, $"{i + 1}\n{lvl.biome}", unlocked ? catalog.btnGreen : catalog.btnRed, () =>
                {
                    if (unlocked) GameManager.Instance?.StartLevel(idx);
                });
                btn.interactable = unlocked;
            }
        }

        private void RefreshMissionsList()
        {
            if (_missionsRoot == null) return;
            ClearChildren(_missionsRoot);
            var save = SaveSystem.Load();
            for (int i = 0; i < save.missions.Count; i++)
            {
                var m = save.missions[i];
                string t = save.language == "en" ? m.titleEn : m.titleFr;
                bool ready = m.current >= m.target && !m.claimed;
                string suffix = m.claimed ? LocalizationManager.Get("claimed") : $"{m.current}/{m.target} (+{m.rewardCoins})";
                CreateButton("M_" + m.id, _missionsRoot, $"{t} — {suffix}", ready ? catalog?.btnGreen : catalog?.btnBlue, () =>
                {
                    if (ready)
                    {
                        m.claimed = true;
                        save.coins += m.rewardCoins;
                        SaveSystem.Save();
                        AudioManager.Instance?.PlaySfx(SfxId.Chest);
                        RefreshMissionsList();
                    }
                });
            }
        }

        private void RefreshLeaderboard(string period)
        {
            if (_lbRoot == null) return;
            ClearChildren(_lbRoot);
            CreateText("LoadingLB", _lbRoot, "...", 30, new Color(0.14f, 0.22f, 0.36f), TextAnchor.MiddleCenter, false);

            LeaderboardService.Instance?.FetchLeaderboard(period, resp =>
            {
                if (_lbRoot == null) return;
                ClearChildren(_lbRoot);
                string me = SaveSystem.Load().pseudo.ToLower();
                int count = resp.top != null ? Mathf.Min(10, resp.top.Length) : 0;
                for (int i = 0; i < count; i++)
                {
                    var e = resp.top[i];
                    bool isMe = e.pseudo != null && e.pseudo.ToLower() == me;
                    Color col = isMe ? new Color(0.16f, 0.56f, 0.28f) : new Color(0.14f, 0.22f, 0.36f);
                    CreateText("Row_" + i, _lbRoot, $"#{e.rank}  {e.pseudo}  —  {e.score} pts ({e.distance}m)", 28, col, TextAnchor.MiddleCenter, false);
                }
            });
        }

        private void ShowToast(string msg)
        {
            if (_hudToastTxt == null) return;
            _hudToastTxt.text = msg;
            _toastTimer = 1.4f;
        }

        private void RefreshHud()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            if (_hudScoreTxt != null) _hudScoreTxt.text = gm.RunScore.ToString();
            if (_hudCoinsTxt != null) _hudCoinsTxt.text = gm.RunCoins.ToString();
            if (_hudComboTxt != null) _hudComboTxt.text = gm.Combo > 1 ? $"x{gm.Combo}" : "";
            if (_heartIcons != null)
                for (int i = 0; i < _heartIcons.Length; i++)
                    if (_heartIcons[i] != null) _heartIcons[i].color = i < gm.Lives ? Color.white : new Color(0.3f, 0.3f, 0.3f, 0.35f);
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f && _hudToastTxt != null) _hudToastTxt.text = "";
            }

            if (gm.State == GameState.Playing)
            {
                if (_hudScoreTxt != null) _hudScoreTxt.text = gm.RunScore.ToString();
                if (_progressFillImg != null) _progressFillImg.fillAmount = gm.LevelProgress01;
                if (_progressPctTxt != null) _progressPctTxt.text = $"{Mathf.FloorToInt(gm.LevelProgress01 * 100f)}%";

                if (_hudTutTxt != null)
                {
                    if (!SaveSystem.Load().tutorialCompleted && gm.player != null)
                    {
                        float d = gm.player.DistanceTraveled;
                        _hudTutTxt.text = d < 80f ? LocalizationManager.Get("tut_swipe")
                                        : (d < 180f ? LocalizationManager.Get("tut_jump")
                                        : (d < 280f ? LocalizationManager.Get("tut_go") : ""));
                    }
                    else _hudTutTxt.text = "";
                }

                if (_activePowerBadge != null && gm.player != null)
                {
                    PowerUpType shown = PowerUpType.Magnet;
                    float rem = 0f;
                    for (int i = 0; i < 7; i++)
                    {
                        float r = gm.player.GetPowerRemaining((PowerUpType)i);
                        if (r > rem) { rem = r; shown = (PowerUpType)i; }
                    }
                    _activePowerBadge.SetActive(rem > 0f);
                    if (rem > 0f)
                    {
                        _activePowerFill.fillAmount = Mathf.Clamp01(rem / 10f);
                        _activePowerIcon.sprite = shown == PowerUpType.Shield ? catalog?.iconShield
                                                : (shown == PowerUpType.Turbo ? catalog?.iconRocket : catalog?.iconMagnet);
                    }
                }
            }

            if (_debugPanel != null)
            {
                _debugPanel.SetActive(gm.ShowDebugOverlay);
                if (gm.ShowDebugOverlay && _debugTxt != null && ResolutionManager.Instance != null)
                {
                    var rm = ResolutionManager.Instance;
                    long memMb = System.GC.GetTotalMemory(false) / (1024 * 1024);
                    _debugTxt.text = $"FPS: {rm.SmoothedFps:0.0} | {Screen.width}x{Screen.height} | Scale: {rm.CurrentRenderScale:0.00} | Q: {rm.ActiveTier} | Mem: {memMb}MB";
                }
            }
        }

        // --- UI Factory Helpers ---
        private RectTransform CreateCenteredCard(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
        {
            var card = CreatePanelBox(name, parent, Color.white, true);
            SetAnchors(card, anchorMin, anchorMax);
            card.gameObject.AddComponent<ElasticAppear>();
            var vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(28, 28, 26, 26);
            vlg.spacing = 14;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            return card;
        }

        private RectTransform CreatePanelBox(string name, Transform parent, Color tint, bool useIcePanel)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = tint;
            if (useIcePanel && catalog != null && catalog.panelIce != null)
            {
                img.sprite = catalog.panelIce;
                img.type = Image.Type.Sliced;
            }
            return go.GetComponent<RectTransform>();
        }

        private Image CreateImage(string name, Transform parent, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            return img;
        }

        private Text CreateText(string name, Transform parent, string text, int maxSize, Color color, TextAnchor align = TextAnchor.MiddleCenter, bool addOutline = true)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var txt = go.GetComponent<Text>();
            txt.font = _uiFont;
            txt.text = text;
            txt.color = color;
            txt.alignment = align;
            txt.fontStyle = FontStyle.Bold;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = 14;
            txt.resizeTextMaxSize = maxSize;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            if (addOutline)
            {
                var ol = go.AddComponent<Outline>();
                ol.effectColor = new Color(0.11f, 0.17f, 0.27f, 0.92f);
                ol.effectDistance = new Vector2(2f, -2f);
            }
            return txt;
        }

        private Button CreateButton(string name, Transform parent, string label, Sprite bgSprite, Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            if (bgSprite != null)
            {
                img.sprite = bgSprite;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
            }
            else
            {
                img.color = new Color(0.18f, 0.62f, 0.92f, 0.85f);
            }

            var le = go.AddComponent<LayoutElement>();
            le.minHeight = 68f;

            var txt = CreateText("Label", go.transform, label, 30, Color.white);
            var trt = txt.rectTransform;
            trt.anchorMin = new Vector2(0.05f, 0.10f);
            trt.anchorMax = new Vector2(0.95f, 0.90f);
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;

            var btn = go.GetComponent<Button>();
            btn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlaySfx(SfxId.UiClick);
                onClick?.Invoke();
            });
            return btn;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void SetAnchors(RectTransform rt, Vector2 min, Vector2 max)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void ClearChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
                Destroy(t.GetChild(i).gameObject);
        }
    }
}
