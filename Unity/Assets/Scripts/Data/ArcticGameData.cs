using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArcticSledRush.Data
{
    public enum Rarity { Common, Rare, Epic, Legendary }
    public enum BiomeType { City, Forest, Mountain, ChristmasVillage, Ice }
    public enum PowerUpType { Magnet, Shield, Turbo, DoubleScore, AutoJump, Giant, Ghost }
    public enum LevelGoalType { Distance, Coins, Tricks, NoDamage }
    public enum ObstacleKind
    {
        None, PineTree, SnowyTree, Rock, Snowman, Barrier, Sign, BusStop, StreetLamp, Cabin,
        JumpRamp, BigSpringboard, GrindRail, Icicle, IceSpikes,
        CarRed, CarBlue, CarYellow, CarMint, Taxi, Bus, Truck, Ambulance, DeliveryVan, Snowplow, Snowmobile,
        GiantGift, Snowball
    }

    [Serializable]
    public class ShopItemData
    {
        public string id;
        public string nameFr;
        public string nameEn;
        public int priceCoins;
        public Rarity rarity;
        public GameObject modelPrefab;
        public Sprite cardSprite;
    }

    [Serializable]
    public class PowerUpData
    {
        public PowerUpType type;
        public string nameFr;
        public string nameEn;
        public float baseDuration = 8f;
        public float durationPerLevel = 1.5f;
        public int baseUpgradeCost = 200;
        public Color accentColor = Color.cyan;
        public GameObject pickupPrefab;
        public Sprite icon;
    }

    [Serializable]
    public class BiomeData
    {
        public BiomeType type;
        public string nameFr;
        public string nameEn;
        public Material skyboxMaterial;
        public Color fogColor = new Color(0.56f, 0.79f, 1f);
        public float fogDensity = 0.0085f;
        public Color sunColor = new Color(1f, 0.97f, 0.92f);
        public float sunIntensity = 1.2f;
        public Color ambientSky = new Color(0.66f, 0.85f, 1f);
        public float snowDensityMultiplier = 1f;
        public bool christmasEventProps = false;
        public AudioClip musicClip;
        public GameObject[] sideDecorPrefabs;
        public GameObject[] overheadDecorPrefabs;
    }

    [Serializable]
    public class LevelData
    {
        public int levelNumber;
        public BiomeType biome;
        public LevelGoalType goalType;
        public int targetValue;
        public float levelLengthMeters;
        public int rewardCoins;
        public float difficultyWeight; // 0..1
    }

    [Serializable]
    public struct PatternSlot
    {
        public int lane; // -1 (left), 0 (center), 1 (right)
        public float zOffset; // 0..26 inside 30m segment
        public ObstacleKind kind;
        public bool isMoving;
    }

    [Serializable]
    public class ObstaclePatternData
    {
        public string patternId;
        public int difficultyTier; // 1 (easy) .. 4 (hard)
        public PatternSlot[] slots;

        /// <summary>Guarantees at least one lane is passable at every Z slice.</summary>
        public bool ValidatePassable()
        {
            if (slots == null || slots.Length == 0) return true;
            for (float z = 0f; z <= 28f; z += 4f)
            {
                bool blockedL = false, blockedC = false, blockedR = false;
                for (int i = 0; i < slots.Length; i++)
                {
                    var s = slots[i];
                    if (s.kind == ObstacleKind.JumpRamp || s.kind == ObstacleKind.BigSpringboard || s.kind == ObstacleKind.GrindRail)
                        continue; // ramps and rails are passable!
                    if (Mathf.Abs(s.zOffset - z) < 3.5f)
                    {
                        if (s.lane == -1) blockedL = true;
                        else if (s.lane == 0) blockedC = true;
                        else if (s.lane == 1) blockedR = true;
                    }
                }
                if (blockedL && blockedC && blockedR) return false;
            }
            return true;
        }
    }

    [CreateAssetMenu(fileName = "ArcticGameCatalog", menuName = "ArcticSledRush/Game Catalog")]
    public class ArcticGameCatalogSO : ScriptableObject
    {
        [Header("Shared URP Materials")]
        public Material sharedPaletteMaterial;

        [Header("Speed Curve (20 m/s -> 55 m/s)")]
        public float startSpeed = 20f;
        public float maxSpeed = 55f;
        public float distanceToMaxSpeed = 2200f;
        public AnimationCurve speedCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Header("Shop & Customization")]
        public GameObject heroRigPrefab;
        public List<ShopItemData> skins = new List<ShopItemData>();
        public List<ShopItemData> sleds = new List<ShopItemData>();
        public List<ShopItemData> accessories = new List<ShopItemData>();

        [Header("Power-Ups")]
        public List<PowerUpData> powerUps = new List<PowerUpData>();

        [Header("Biomes & Levels")]
        public List<BiomeData> biomes = new List<BiomeData>();
        public List<LevelData> levels = new List<LevelData>();

        [Header("Track & Collectibles")]
        public GameObject[] trackModules;
        public GameObject coinPrefab;
        public GameObject bigCoinPrefab;
        public GameObject mysteryGiftPrefab;
        public GameObject starPrefab;
        public GameObject gemPrefab;

        [Header("Obstacle Prefab Lookup")]
        public GameObject[] obstaclePrefabs; // Indexed by ObstacleKind enum int

        [Header("40 Handcrafted Obstacle Patterns")]
        public List<ObstaclePatternData> patterns = new List<ObstaclePatternData>();

        [Header("Audio Clips")]
        public AudioClip menuMusic;
        public AudioClip sfxGlideLoop;
        public AudioClip sfxTurn;
        public AudioClip sfxCoin;
        public AudioClip sfxJump;
        public AudioClip sfxLand;
        public AudioClip sfxCrash;
        public AudioClip sfxShield;
        public AudioClip sfxPowerUp;
        public AudioClip sfxTurbo;
        public AudioClip sfxTrick;
        public AudioClip sfxNearMiss;
        public AudioClip sfxVictory;
        public AudioClip sfxDefeat;
        public AudioClip sfxUiClick;
        public AudioClip sfxChest;
        public AudioClip sfxPurchase;

        [Header("UI Sprites")]
        public Sprite logoSprite;
        public Sprite menuBgSprite;
        public Sprite btnGreen;
        public Sprite btnBlue;
        public Sprite btnRed;
        public Sprite panelIce;
        public Sprite progressBg;
        public Sprite progressFill;
        public Sprite flagCheckered;
        public Sprite iconCoin;
        public Sprite iconGem;
        public Sprite iconHeart;
        public Sprite iconShield;
        public Sprite iconMagnet;
        public Sprite iconRocket;
        public Sprite iconStar;
        public Sprite iconTrophy;
        public Sprite iconGear;
        public Sprite iconShop;
        public Sprite iconMissions;
        public Sprite iconLeaderboard;
        public Sprite iconPause;
        public Sprite iconReplay;
        public Sprite iconSound;
        public Sprite iconMusic;
        public Sprite[] particleSprites;

        public float EvaluateSpeed(float distanceMeters)
        {
            float t = Mathf.Clamp01(distanceMeters / Mathf.Max(1f, distanceToMaxSpeed));
            return Mathf.Lerp(startSpeed, maxSpeed, speedCurve.Evaluate(t));
        }

        public GameObject GetObstaclePrefab(ObstacleKind kind)
        {
            int idx = (int)kind;
            if (obstaclePrefabs != null && idx >= 0 && idx < obstaclePrefabs.Length)
                return obstaclePrefabs[idx];
            return null;
        }

        public BiomeData GetBiome(BiomeType type)
        {
            for (int i = 0; i < biomes.Count; i++)
                if (biomes[i].type == type) return biomes[i];
            return biomes.Count > 0 ? biomes[0] : null;
        }
    }
}
