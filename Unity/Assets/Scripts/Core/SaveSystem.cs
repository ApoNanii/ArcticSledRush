using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace ArcticSledRush.Core
{
    [Serializable]
    public class MissionProgress
    {
        public string id;
        public string titleFr;
        public string titleEn;
        public string metric; // "distance", "coins", "tricks", "games"
        public int target;
        public int current;
        public int rewardCoins;
        public bool claimed;
        public bool isWeekly;
    }

    [Serializable]
    public class PendingScore
    {
        public string pseudo;
        public int score;
        public int distance;
    }

    [Serializable]
    public class SaveData
    {
        public int coins = 150;
        public int gems = 5;
        public int bestScore = 0;
        public int bestDistance = 0;
        public int highestLevelUnlocked = 1;
        public string pseudo = "Pingouin";
        public string equippedSkin = "skin_classic";
        public string equippedSled = "sled_green_rocket";
        public string equippedAccessory = "acc_santa_hat";
        public List<string> unlockedIds = new List<string> { "skin_classic", "sled_green_rocket", "acc_santa_hat" };
        public int[] powerUpLevels = new int[7] { 1, 1, 1, 1, 1, 1, 1 };

        // Settings
        public float musicVolume = 0.75f;
        public float sfxVolume = 0.90f;
        public bool vibrationEnabled = true;
        public int qualityTier = 0; // Auto
        public float touchSensitivity = 1.0f;
        public string language = "fr";
        public bool tutorialCompleted = false;

        // Retention: daily gift & login streak
        public string lastDailyClaimDate = "";
        public int loginStreak = 0;
        public List<MissionProgress> missions = new List<MissionProgress>();
        public List<PendingScore> pendingScores = new List<PendingScore>();
    }

    /// <summary>Encrypted JSON local save (XOR + Base64) compatible with WebGL, Android, iOS.</summary>
    public static class SaveSystem
    {
        private const string SaveKey = "ASR_SAVE_V1";
        private static readonly byte[] XorKey = Encoding.UTF8.GetBytes("ArcticSledRush2026!Frosty");
        public static SaveData Data { get; private set; }

        public static SaveData Load()
        {
            if (Data != null) return Data;
            string raw = PlayerPrefs.GetString(SaveKey, "");
            if (!string.IsNullOrEmpty(raw))
            {
                try
                {
                    byte[] bytes = Convert.FromBase64String(raw);
                    for (int i = 0; i < bytes.Length; i++)
                        bytes[i] ^= XorKey[i % XorKey.Length];
                    string json = Encoding.UTF8.GetString(bytes);
                    Data = JsonUtility.FromJson<SaveData>(json);
                }
                catch
                {
                    Data = null;
                }
            }
            if (Data == null) Data = new SaveData();
            EnsureDefaults(Data);
            return Data;
        }

        private static void EnsureDefaults(SaveData d)
        {
            if (d.powerUpLevels == null || d.powerUpLevels.Length < 7)
                d.powerUpLevels = new int[7] { 1, 1, 1, 1, 1, 1, 1 };
            if (d.unlockedIds == null || d.unlockedIds.Count == 0)
                d.unlockedIds = new List<string> { "skin_classic", "sled_green_rocket", "acc_santa_hat" };
            if (d.missions == null || d.missions.Count == 0)
            {
                d.missions = new List<MissionProgress>
                {
                    new MissionProgress { id = "d_dist", titleFr = "Glisser 1 000 m", titleEn = "Slide 1,000 m", metric = "distance", target = 1000, rewardCoins = 120, isWeekly = false },
                    new MissionProgress { id = "d_coins", titleFr = "Ramasser 80 pièces", titleEn = "Collect 80 coins", metric = "coins", target = 80, rewardCoins = 100, isWeekly = false },
                    new MissionProgress { id = "d_tricks", titleFr = "Réussir 5 figures", titleEn = "Land 5 tricks", metric = "tricks", target = 5, rewardCoins = 150, isWeekly = false },
                    new MissionProgress { id = "w_dist", titleFr = "Hebdo : Glisser 8 000 m", titleEn = "Weekly: Slide 8,000 m", metric = "distance", target = 8000, rewardCoins = 500, isWeekly = true },
                    new MissionProgress { id = "w_games", titleFr = "Hebdo : Jouer 10 parties", titleEn = "Weekly: Play 10 runs", metric = "games", target = 10, rewardCoins = 400, isWeekly = true },
                };
            }
            if (d.pendingScores == null) d.pendingScores = new List<PendingScore>();
        }

        public static void Save()
        {
            if (Data == null) return;
            string json = JsonUtility.ToJson(Data);
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            for (int i = 0; i < bytes.Length; i++)
                bytes[i] ^= XorKey[i % XorKey.Length];
            PlayerPrefs.SetString(SaveKey, Convert.ToBase64String(bytes));
            PlayerPrefs.Save();
        }

        public static bool CanClaimDailyGift()
        {
            string today = DateTime.UtcNow.ToString("yyyy-MM-dd");
            return Load().lastDailyClaimDate != today;
        }

        public static int ClaimDailyGift()
        {
            var d = Load();
            string today = DateTime.UtcNow.ToString("yyyy-MM-dd");
            if (d.lastDailyClaimDate == today) return 0;
            d.loginStreak = Mathf.Min(7, d.loginStreak + 1);
            d.lastDailyClaimDate = today;
            int reward = 100 + d.loginStreak * 50;
            d.coins += reward;
            Save();
            return reward;
        }
    }
}
