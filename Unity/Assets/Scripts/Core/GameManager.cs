using System;
using UnityEngine;
using UnityEngine.InputSystem;
using ArcticSledRush.Data;
using ArcticSledRush.Gameplay;
using ArcticSledRush.Audio;
using ArcticSledRush.Services;

namespace ArcticSledRush.Core
{
    public enum GameState { Loading, MainMenu, LevelSelect, Shop, Missions, Leaderboard, Settings, Playing, Paused, GameOver, Victory }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public ArcticGameCatalogSO catalog;
        public SledController player;
        public TrackGenerator track;
        public AdaptiveCameraController camController;

        public GameState State { get; private set; } = GameState.Loading;
        public bool IsEndlessMode { get; private set; } = true;
        public int CurrentLevelIndex { get; private set; } = 0;

        public int Lives { get; private set; } = 3;
        public int RunScore { get; private set; }
        public int RunCoins { get; private set; }
        public int RunTricks { get; private set; }
        public int Combo { get; private set; } = 1;
        public bool UsedReviveThisRun { get; private set; }
        public bool IsNewRecord { get; private set; }
        public float LevelProgress01 { get; private set; }
        public bool ShowDebugOverlay { get; set; }

        public event Action<GameState> OnStateChanged;
        public event Action<string> OnToast;
        public event Action OnRunStatsChanged;

        private float _comboDecayTimer;
        private float _runStartTime;
        private int _earlyHits;
        private int _lastDistScoreInt;
        private float _loadTimer = 0.8f;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            SaveSystem.Load();
        }

        private void Start()
        {
            if (ResolutionManager.Instance != null)
                ResolutionManager.Instance.ApplyQualityTier((QualityTier)SaveSystem.Load().qualityTier);

            if (PoolManager.Instance != null && catalog != null)
                PoolManager.Instance.fallbackUrpMaterial = catalog.sharedPaletteMaterial;

            if (player != null)
            {
                player.catalog = catalog;
                player.RefreshLoadout();
                player.OnPlayerHit += HandlePlayerHit;
                player.OnTrickPerformed += HandleTrick;
                player.OnNearMiss += HandleNearMiss;
            }
            if (track != null)
            {
                track.catalog = catalog;
                track.player = player;
                PrewarmPools();
                // Show live snowy 3D slope & skybox right behind the penguin in Main Menu!
                track.ResetTrack(BiomeType.City, true);
            }
            if (AudioManager.Instance != null)
                AudioManager.Instance.catalog = catalog;

            LeaderboardService.Instance?.FlushPendingScores();
            SetState(GameState.Loading);
        }

        private void PrewarmPools()
        {
            var pm = PoolManager.Instance;
            if (pm == null || catalog == null) return;
            if (catalog.trackModules != null)
                for (int i = 0; i < catalog.trackModules.Length; i++)
                    pm.Prewarm(catalog.trackModules[i], 3);
            if (catalog.coinPrefab != null) pm.Prewarm(catalog.coinPrefab, 60);
            if (catalog.bigCoinPrefab != null) pm.Prewarm(catalog.bigCoinPrefab, 12);
            if (catalog.obstaclePrefabs != null)
                for (int i = 0; i < catalog.obstaclePrefabs.Length; i++)
                    if (catalog.obstaclePrefabs[i] != null) pm.Prewarm(catalog.obstaclePrefabs[i], 4);
        }

        public void SetState(GameState next)
        {
            State = next;
            Time.timeScale = (next == GameState.Paused) ? 0f : 1f;

            if (camController != null)
            {
                if (next == GameState.Playing || next == GameState.Paused || next == GameState.GameOver || next == GameState.Victory)
                    camController.mode = CameraMode.Gameplay;
                else if (next == GameState.Shop)
                    camController.mode = CameraMode.Shop3D;
                else
                    camController.mode = CameraMode.Menu3D;
            }

            if (next == GameState.MainMenu && catalog != null)
                AudioManager.Instance?.PlayMusic(catalog.menuMusic);

            OnStateChanged?.Invoke(next);
        }

        public void StartEndless()
        {
            IsEndlessMode = true;
            BeginRun(BiomeType.City);
        }

        public void StartLevel(int levelIndex)
        {
            IsEndlessMode = false;
            CurrentLevelIndex = Mathf.Clamp(levelIndex, 0, catalog != null && catalog.levels.Count > 0 ? catalog.levels.Count - 1 : 0);
            BiomeType b = (catalog != null && catalog.levels.Count > 0) ? catalog.levels[CurrentLevelIndex].biome : BiomeType.City;
            BeginRun(b);
        }

        private void BeginRun(BiomeType startBiome)
        {
            AudioManager.Instance?.UnlockAudio();
            Lives = 3;
            RunScore = 0;
            RunCoins = 0;
            RunTricks = 0;
            Combo = 1;
            UsedReviveThisRun = false;
            IsNewRecord = false;
            LevelProgress01 = 0f;
            _comboDecayTimer = 0f;
            _runStartTime = Time.time;
            _earlyHits = 0;
            _lastDistScoreInt = 0;

            player?.ResetForRun();
            track?.ResetTrack(startBiome, IsEndlessMode);

            IncrementMission("games", 1);
            SetState(GameState.Playing);
            OnRunStatsChanged?.Invoke();
        }

        public void RestartRun()
        {
            if (IsEndlessMode) StartEndless();
            else StartLevel(CurrentLevelIndex);
        }

        public bool TryReviveWithCoins()
        {
            const int cost = 100;
            var save = SaveSystem.Load();
            if (UsedReviveThisRun || save.coins < cost) return false;
            save.coins -= cost;
            SaveSystem.Save();
            UsedReviveThisRun = true;
            Lives = 1;
            player?.GrantReviveInvincibility();
            AudioManager.Instance?.PlaySfx(SfxId.PowerUp);
            SetState(GameState.Playing);
            OnRunStatsChanged?.Invoke();
            return true;
        }

        public void AddCoin(int amount)
        {
            int mult = (player != null && player.IsPowerActive(PowerUpType.DoubleScore)) ? 2 : 1;
            RunCoins += amount;
            RunScore += amount * 10 * Combo * mult;
            Combo = Mathf.Min(10, Combo + 1);
            _comboDecayTimer = 3.5f;
            AudioManager.Instance?.PlayCoin(Combo);
            OnRunStatsChanged?.Invoke();
        }

        public void AddGem(int amount)
        {
            var save = SaveSystem.Load();
            save.gems += amount;
            SaveSystem.Save();
            OnToast?.Invoke($"+{amount} GEM!");
            OnRunStatsChanged?.Invoke();
        }

        public void AddBonusScore(int points, string toast)
        {
            int mult = (player != null && player.IsPowerActive(PowerUpType.DoubleScore)) ? 2 : 1;
            RunScore += points * Combo * mult;
            Combo = Mathf.Min(10, Combo + 1);
            _comboDecayTimer = 4.0f;
            if (!string.IsNullOrEmpty(toast)) OnToast?.Invoke($"{toast} +{points * mult}");
            OnRunStatsChanged?.Invoke();
        }

        public void GrantMysteryGift()
        {
            AudioManager.Instance?.PlaySfx(SfxId.Chest);
            float r = UnityEngine.Random.value;
            if (r < 0.45f) { AddCoin(25); OnToast?.Invoke("+25 COINS!"); }
            else if (r < 0.75f && player != null) { player.ActivatePowerUp((PowerUpType)UnityEngine.Random.Range(0, 7)); OnToast?.Invoke("BONUS POWER!"); }
            else { AddGem(1); }
        }

        private void HandleTrick(string label, int pts)
        {
            RunTricks++;
            AddBonusScore(pts, label);
        }

        private void HandleNearMiss(int pts)
        {
            AddBonusScore(pts, LocalizationManager.Get("nearmiss"));
        }

        private void HandlePlayerHit()
        {
            Lives--;
            Combo = 1;
            camController?.TriggerShake(0.45f, 0.30f);
            camController?.TriggerImpactSlowMo(0.28f);

            // Adaptive difficulty: if player loses hearts quickly, spawn more coins & power-ups
            if (Time.time - _runStartTime < 25f)
            {
                _earlyHits++;
                track?.SetAdaptiveHelp(_earlyHits);
            }

            OnRunStatsChanged?.Invoke();

            if (Lives <= 0)
                FinishRun(false);
        }

        private void FinishRun(bool victory)
        {
            var save = SaveSystem.Load();
            int dist = player != null ? Mathf.FloorToInt(player.DistanceTraveled) : 0;
            save.coins += RunCoins;

            if (RunScore > save.bestScore)
            {
                save.bestScore = RunScore;
                IsNewRecord = true;
            }
            if (dist > save.bestDistance) save.bestDistance = dist;

            if (victory && !IsEndlessMode && catalog != null && CurrentLevelIndex < catalog.levels.Count)
            {
                save.coins += catalog.levels[CurrentLevelIndex].rewardCoins;
                if (CurrentLevelIndex + 2 > save.highestLevelUnlocked)
                    save.highestLevelUnlocked = Mathf.Min(20, CurrentLevelIndex + 2);
            }

            if (dist >= 150) save.tutorialCompleted = true;

            IncrementMission("distance", dist);
            IncrementMission("coins", RunCoins);
            IncrementMission("tricks", RunTricks);
            SaveSystem.Save();

            LeaderboardService.Instance?.SubmitScore(save.pseudo, RunScore, dist);
            AudioManager.Instance?.PlaySfx(victory ? SfxId.Victory : SfxId.Defeat);
            SetState(victory ? GameState.Victory : GameState.GameOver);
        }

        private void IncrementMission(string metric, int delta)
        {
            var missions = SaveSystem.Load().missions;
            if (missions == null) return;
            for (int i = 0; i < missions.Count; i++)
                if (missions[i].metric == metric && !missions[i].claimed)
                    missions[i].current = Mathf.Min(missions[i].target, missions[i].current + delta);
        }

        private void Update()
        {
            // F3 toggles hidden debug HUD on PC
            var kb = Keyboard.current;
            if (kb != null && kb.f3Key.wasPressedThisFrame)
                ShowDebugOverlay = !ShowDebugOverlay;

            if (State == GameState.Loading)
            {
                _loadTimer -= Time.unscaledDeltaTime;
                if (_loadTimer <= 0f)
                    SetState(GameState.MainMenu);
                return;
            }

            if (State != GameState.Playing || player == null) return;

            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                SetState(GameState.Paused);
                return;
            }

            // Distance score
            int distInt = Mathf.FloorToInt(player.DistanceTraveled);
            if (distInt > _lastDistScoreInt)
            {
                int diff = distInt - _lastDistScoreInt;
                _lastDistScoreInt = distInt;
                int mult = player.IsPowerActive(PowerUpType.DoubleScore) ? 2 : 1;
                RunScore += diff * mult;
            }

            if (_comboDecayTimer > 0f)
            {
                _comboDecayTimer -= Time.deltaTime;
                if (_comboDecayTimer <= 0f) Combo = 1;
            }

            // Level progress bar
            if (!IsEndlessMode && catalog != null && CurrentLevelIndex < catalog.levels.Count)
            {
                var lvl = catalog.levels[CurrentLevelIndex];
                LevelProgress01 = Mathf.Clamp01(player.DistanceTraveled / Mathf.Max(100f, lvl.levelLengthMeters));
                if (LevelProgress01 >= 1f)
                    FinishRun(true);
            }
            else
            {
                // Endless progress bar loops every 450m biome milestone
                LevelProgress01 = (player.DistanceTraveled % 450f) / 450f;
            }
        }
    }
}
