#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using ArcticSledRush.Core;
using ArcticSledRush.Data;
using ArcticSledRush.Gameplay;
using ArcticSledRush.Audio;
using ArcticSledRush.Services;
using ArcticSledRush.UI;

namespace ArcticSledRush.Editor
{
    public static class ArcticProjectBuilder
    {
        [MenuItem("ArcticSledRush/1. Build Catalog & Main Scene")]
        public static void BuildProjectAndScene()
        {
            Debug.Log("[ArcticBuilder] Starting full project & scene assembly...");

            // 0. Force-reimport all 2D art so every Sprite, 9-slice, Skybox, and Palette has exact settings
            ForceConfigureAllTextures();

            // 1. Ensure shared URP palette material & 5 panoramic skyboxes
            var paletteMat = EnsurePaletteMaterial();
            var skyMats = EnsureSkyboxMaterials();
            var snowParticleMat = EnsureSnowParticleMaterial();

            // 2. Build & populate ArcticGameCatalogSO
            var catalog = BuildCatalog(paletteMat, skyMats);

            // 3. Build Main.unity scene
            BuildMainScene(catalog, skyMats[0], snowParticleMat);

            // 4. Configure Android & iOS & PlayerSettings
            BuildScript.ConfigureMobileAndSharedSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            VerifyCriticalAssets(catalog);
            Debug.Log("[ArcticBuilder] Completed Catalog & Main.unity successfully!");
        }

        private static void ForceConfigureAllTextures()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art2D", "Assets/Materials" });
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string g in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(g);
                    var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (importer == null) continue;
                    string p = path.Replace("\\", "/");
                    bool dirty = false;

                    if (p.Contains("/Art2D/Icons/") || p.Contains("/Art2D/UI/") || p.Contains("/Art2D/Shop/") || p.Contains("/Art2D/Particles/"))
                    {
                        if (importer.textureType != TextureImporterType.Sprite)
                        {
                            importer.textureType = TextureImporterType.Sprite;
                            importer.spriteImportMode = SpriteImportMode.Single;
                            importer.mipmapEnabled = false;
                            importer.alphaIsTransparency = true;
                            dirty = true;
                        }
                        if (p.EndsWith("btn_green.png") || p.EndsWith("btn_blue.png") || p.EndsWith("btn_red.png"))
                        {
                            importer.spriteBorder = new Vector4(64, 56, 64, 56);
                            dirty = true;
                        }
                        else if (p.EndsWith("panel_ice.png"))
                        {
                            importer.spriteBorder = new Vector4(80, 80, 80, 80);
                            dirty = true;
                        }
                        else if (p.EndsWith("progress_bg.png") || p.EndsWith("progress_fill.png"))
                        {
                            importer.spriteBorder = new Vector4(36, 48, 36, 48);
                            dirty = true;
                        }
                    }
                    else if (p.EndsWith("palette_arctic.png"))
                    {
                        importer.textureType = TextureImporterType.Default;
                        importer.mipmapEnabled = false;
                        importer.filterMode = FilterMode.Point;
                        importer.textureCompression = TextureImporterCompression.Uncompressed;
                        dirty = true;
                    }

                    if (dirty) importer.SaveAndReimport();
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        private static Material EnsureSnowParticleMaterial()
        {
            const string matPath = "Assets/Materials/Mat_SnowParticleURP.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (shader != null)
            {
                mat.shader = shader;
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art2D/Particles/part_snowflake.png");
            if (tex != null)
            {
                mat.SetTexture("_BaseMap", tex);
                mat.mainTexture = tex;
            }
            mat.SetFloat("_Surface", 1f); // Transparent
            mat.SetFloat("_Blend", 0f);   // Alpha
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetColor("_BaseColor", Color.white);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3000;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void VerifyCriticalAssets(ArcticGameCatalogSO cat)
        {
            int missing = 0;
            if (cat.sharedPaletteMaterial == null) { Debug.LogError("[ArcticBuilder] MISSING sharedPaletteMaterial!"); missing++; }
            if (cat.logoSprite == null) { Debug.LogError("[ArcticBuilder] MISSING logoSprite!"); missing++; }
            if (cat.btnGreen == null) { Debug.LogError("[ArcticBuilder] MISSING btnGreen!"); missing++; }
            if (cat.btnBlue == null) { Debug.LogError("[ArcticBuilder] MISSING btnBlue!"); missing++; }
            if (cat.btnRed == null) { Debug.LogError("[ArcticBuilder] MISSING btnRed!"); missing++; }
            if (cat.panelIce == null) { Debug.LogError("[ArcticBuilder] MISSING panelIce!"); missing++; }
            if (cat.sleds.Count == 0 || cat.sleds[0].modelPrefab == null) { Debug.LogError("[ArcticBuilder] MISSING sled model!"); missing++; }
            if (cat.skins.Count == 0 || cat.skins[0].modelPrefab == null) { Debug.LogError("[ArcticBuilder] MISSING skin model!"); missing++; }
            if (cat.trackModules == null || cat.trackModules.Length == 0 || cat.trackModules[0] == null) { Debug.LogError("[ArcticBuilder] MISSING track module!"); missing++; }
            Debug.Log($"[ArcticBuilder] Asset verification complete. Missing critical assets: {missing}");
            if (missing > 0) throw new System.Exception($"Build aborted: {missing} critical assets are null!");
        }

        private static Material EnsurePaletteMaterial()
        {
            const string matPath = "Assets/Materials/ArcticPaletteURP.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            var urpShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (mat == null)
            {
                mat = new Material(urpShader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Materials/palette_arctic.png");
            if (tex != null)
            {
                mat.SetTexture("_BaseMap", tex);
                mat.mainTexture = tex;
            }
            mat.SetFloat("_Smoothness", 0.35f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material[] EnsureSkyboxMaterials()
        {
            string[] names = { "skybox_day", "skybox_dawn", "skybox_sunset", "skybox_aurora", "skybox_blizzard" };
            var result = new Material[names.Length];
            var skyShader = Shader.Find("Skybox/Panoramic") ?? Shader.Find("Skybox/Procedural");
            for (int i = 0; i < names.Length; i++)
            {
                string matPath = $"Assets/Materials/Mat_{names[i]}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null)
                {
                    mat = new Material(skyShader);
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art2D/Skyboxes/{names[i]}.png");
                if (tex != null && mat.HasProperty("_MainTex"))
                    mat.SetTexture("_MainTex", tex);
                EditorUtility.SetDirty(mat);
                result[i] = mat;
            }
            return result;
        }

        private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

        private static ArcticGameCatalogSO BuildCatalog(Material paletteMat, Material[] skyMats)
        {
            const string catPath = "Assets/Data/ArcticGameCatalog.asset";
            var cat = AssetDatabase.LoadAssetAtPath<ArcticGameCatalogSO>(catPath);
            if (cat == null)
            {
                cat = ScriptableObject.CreateInstance<ArcticGameCatalogSO>();
                AssetDatabase.CreateAsset(cat, catPath);
            }

            cat.sharedPaletteMaterial = paletteMat;
            cat.startSpeed = 20f;
            cat.maxSpeed = 55f;
            cat.distanceToMaxSpeed = 2200f;
            cat.heroRigPrefab = Load<GameObject>("Assets/Models/Characters/Penguin_Hero.fbx");

            // 8 Skins
            cat.skins = new List<ShopItemData>
            {
                MakeShopItem("skin_classic", "Classique", "Classic", 0, Rarity.Common, "Assets/Models/Skins/Skin_Classic.fbx", "Assets/Art2D/Shop/card_skin_classic.png"),
                MakeShopItem("skin_polar", "Polaire", "Polar", 250, Rarity.Common, "Assets/Models/Skins/Skin_Polar.fbx", "Assets/Art2D/Shop/card_skin_polar.png"),
                MakeShopItem("skin_ninja", "Ninja", "Ninja", 450, Rarity.Rare, "Assets/Models/Skins/Skin_Ninja.fbx", "Assets/Art2D/Shop/card_skin_ninja.png"),
                MakeShopItem("skin_astronaut", "Astronaute", "Astronaut", 650, Rarity.Rare, "Assets/Models/Skins/Skin_Astronaut.fbx", "Assets/Art2D/Shop/card_skin_astronaut.png"),
                MakeShopItem("skin_pirate", "Pirate", "Pirate", 850, Rarity.Epic, "Assets/Models/Skins/Skin_Pirate.fbx", "Assets/Art2D/Shop/card_skin_pirate.png"),
                MakeShopItem("skin_elf", "Lutin de Noël", "Christmas Elf", 1000, Rarity.Epic, "Assets/Models/Skins/Skin_Elf.fbx", "Assets/Art2D/Shop/card_skin_elf.png"),
                MakeShopItem("skin_robot", "Robot", "Robot", 1400, Rarity.Legendary, "Assets/Models/Skins/Skin_Robot.fbx", "Assets/Art2D/Shop/card_skin_robot.png"),
                MakeShopItem("skin_unicorn", "Licorne", "Unicorn", 1800, Rarity.Legendary, "Assets/Models/Skins/Skin_Unicorn.fbx", "Assets/Art2D/Shop/card_skin_unicorn.png"),
            };

            // 8 Sleds
            cat.sleds = new List<ShopItemData>
            {
                MakeShopItem("sled_green_rocket", "Fusées Verte", "Green Rocket", 0, Rarity.Common, "Assets/Models/Sleds/Sled_GreenRocket.fbx", "Assets/Art2D/Shop/card_sled_green_rocket.png"),
                MakeShopItem("sled_pink", "Bouée Rose", "Pink Tube", 300, Rarity.Common, "Assets/Models/Sleds/Sled_Pink.fbx", "Assets/Art2D/Shop/card_sled_pink.png"),
                MakeShopItem("sled_blue", "Luge Bleue", "Blue Toboggan", 500, Rarity.Rare, "Assets/Models/Sleds/Sled_Blue.fbx", "Assets/Art2D/Shop/card_sled_blue.png"),
                MakeShopItem("sled_flame", "Flamme", "Flame Racer", 750, Rarity.Rare, "Assets/Models/Sleds/Sled_Flame.fbx", "Assets/Art2D/Shop/card_sled_flame.png"),
                MakeShopItem("sled_gold", "Dorée", "Royal Gold", 1200, Rarity.Epic, "Assets/Models/Sleds/Sled_Gold.fbx", "Assets/Art2D/Shop/card_sled_gold.png"),
                MakeShopItem("sled_rainbow", "Arc-en-ciel", "Rainbow", 1500, Rarity.Epic, "Assets/Models/Sleds/Sled_Rainbow.fbx", "Assets/Art2D/Shop/card_sled_rainbow.png"),
                MakeShopItem("sled_pumpkin", "Citrouille", "Pumpkin", 1700, Rarity.Legendary, "Assets/Models/Sleds/Sled_Pumpkin.fbx", "Assets/Art2D/Shop/card_sled_pumpkin.png"),
                MakeShopItem("sled_christmas_tree", "Sapin de Noël", "Christmas Tree", 2000, Rarity.Legendary, "Assets/Models/Sleds/Sled_ChristmasTree.fbx", "Assets/Art2D/Shop/card_sled_christmas_tree.png"),
            };

            // 6 Accessories
            cat.accessories = new List<ShopItemData>
            {
                MakeShopItem("acc_santa_hat", "Bonnet de Noël", "Santa Hat", 0, Rarity.Common, "Assets/Models/Accessories/Acc_SantaHat.fbx", "Assets/Art2D/Icons/icon_star.png"),
                MakeShopItem("acc_red_scarf", "Écharpe Rouge", "Red Scarf", 200, Rarity.Common, "Assets/Models/Accessories/Acc_RedScarf.fbx", "Assets/Art2D/Icons/icon_heart.png"),
                MakeShopItem("acc_ski_goggles", "Lunettes Ski", "Ski Goggles", 350, Rarity.Rare, "Assets/Models/Accessories/Acc_SkiGoggles.fbx", "Assets/Art2D/Icons/icon_shield.png"),
                MakeShopItem("acc_helmet", "Casque", "Helmet", 500, Rarity.Rare, "Assets/Models/Accessories/Acc_Helmet.fbx", "Assets/Art2D/Icons/icon_shield.png"),
                MakeShopItem("acc_crown", "Couronne", "Crown", 900, Rarity.Legendary, "Assets/Models/Accessories/Acc_Crown.fbx", "Assets/Art2D/Icons/icon_trophy.png"),
                MakeShopItem("acc_cape", "Cape", "Cape", 700, Rarity.Epic, "Assets/Models/Accessories/Acc_Cape.fbx", "Assets/Art2D/Icons/icon_rocket.png"),
            };

            // 7 Power-ups
            cat.powerUps = new List<PowerUpData>
            {
                new PowerUpData { type = PowerUpType.Magnet, nameFr = "Aimant", nameEn = "Magnet", pickupPrefab = Load<GameObject>("Assets/Models/Collectibles/Pow_Magnet.fbx"), icon = Load<Sprite>("Assets/Art2D/Icons/icon_magnet.png") },
                new PowerUpData { type = PowerUpType.Shield, nameFr = "Bouclier", nameEn = "Shield", pickupPrefab = Load<GameObject>("Assets/Models/Collectibles/Pow_Shield.fbx"), icon = Load<Sprite>("Assets/Art2D/Icons/icon_shield.png") },
                new PowerUpData { type = PowerUpType.Turbo, nameFr = "Turbo-Fusées", nameEn = "Rocket Turbo", pickupPrefab = Load<GameObject>("Assets/Models/Collectibles/Pow_Turbo.fbx"), icon = Load<Sprite>("Assets/Art2D/Icons/icon_rocket.png") },
                new PowerUpData { type = PowerUpType.DoubleScore, nameFr = "Double Score", nameEn = "2x Score", pickupPrefab = Load<GameObject>("Assets/Models/Collectibles/Pow_DoubleScore.fbx"), icon = Load<Sprite>("Assets/Art2D/Icons/icon_star.png") },
                new PowerUpData { type = PowerUpType.AutoJump, nameFr = "Saut Auto", nameEn = "Auto Jump", pickupPrefab = Load<GameObject>("Assets/Models/Collectibles/Pow_AutoJump.fbx"), icon = Load<Sprite>("Assets/Art2D/Icons/icon_star.png") },
                new PowerUpData { type = PowerUpType.Giant, nameFr = "Géant", nameEn = "Giant", pickupPrefab = Load<GameObject>("Assets/Models/Collectibles/Pow_Giant.fbx"), icon = Load<Sprite>("Assets/Art2D/Icons/icon_trophy.png") },
                new PowerUpData { type = PowerUpType.Ghost, nameFr = "Fantôme", nameEn = "Ghost", pickupPrefab = Load<GameObject>("Assets/Models/Collectibles/Pow_Ghost.fbx"), icon = Load<Sprite>("Assets/Art2D/Icons/icon_shield.png") },
            };

            // 5 Biomes
            cat.biomes = new List<BiomeData>
            {
                new BiomeData { type = BiomeType.City, nameFr = "Ville", nameEn = "City", skyboxMaterial = skyMats[0], fogColor = new Color(0.62f, 0.83f, 1f), fogDensity = 0.0075f, sunColor = new Color(1f, 0.98f, 0.92f), sunIntensity = 1.25f, musicClip = Load<AudioClip>("Assets/Audio/Music/music_city.wav"),
                    sideDecorPrefabs = new[] { Load<GameObject>("Assets/Models/Biomes/Dec_SkyscraperGlass.fbx"), Load<GameObject>("Assets/Models/Biomes/Dec_BuildingA.fbx"), Load<GameObject>("Assets/Models/Biomes/Dec_BuildingB.fbx") },
                    overheadDecorPrefabs = new[] { Load<GameObject>("Assets/Models/Biomes/Dec_Bridge.fbx"), Load<GameObject>("Assets/Models/Biomes/Dec_CrossroadArch.fbx") } },
                new BiomeData { type = BiomeType.Forest, nameFr = "Forêt de Noël", nameEn = "Christmas Forest", skyboxMaterial = skyMats[1], fogColor = new Color(0.95f, 0.78f, 0.86f), fogDensity = 0.0085f, sunColor = new Color(1f, 0.90f, 0.86f), sunIntensity = 1.15f, christmasEventProps = true, snowDensityMultiplier = 1.4f, musicClip = Load<AudioClip>("Assets/Audio/Music/music_forest.wav"),
                    sideDecorPrefabs = new[] { Load<GameObject>("Assets/Models/Biomes/Dec_DecoratedPine.fbx"), Load<GameObject>("Assets/Models/Biomes/Dec_GiantGift.fbx") },
                    overheadDecorPrefabs = new[] { Load<GameObject>("Assets/Models/Biomes/Dec_LightGarland.fbx") } },
                new BiomeData { type = BiomeType.Mountain, nameFr = "Montagne", nameEn = "Mountain", skyboxMaterial = skyMats[2], fogColor = new Color(0.92f, 0.72f, 0.68f), fogDensity = 0.008f, sunColor = new Color(1f, 0.84f, 0.68f), sunIntensity = 1.2f, musicClip = Load<AudioClip>("Assets/Audio/Music/music_mountain.wav"),
                    sideDecorPrefabs = new[] { Load<GameObject>("Assets/Models/Biomes/Dec_Cliff.fbx"), Load<GameObject>("Assets/Models/Biomes/Dec_Chalet.fbx"), Load<GameObject>("Assets/Models/Biomes/Dec_SkiLift.fbx") },
                    overheadDecorPrefabs = new[] { Load<GameObject>("Assets/Models/Biomes/Dec_IceArch.fbx") } },
                new BiomeData { type = BiomeType.ChristmasVillage, nameFr = "Village de Noël", nameEn = "Christmas Village", skyboxMaterial = skyMats[3], fogColor = new Color(0.18f, 0.28f, 0.52f), fogDensity = 0.007f, sunColor = new Color(0.82f, 0.92f, 1f), sunIntensity = 1.05f, christmasEventProps = true, snowDensityMultiplier = 1.6f, musicClip = Load<AudioClip>("Assets/Audio/Music/music_village.wav"),
                    sideDecorPrefabs = new[] { Load<GameObject>("Assets/Models/Biomes/Dec_VillageHouseA.fbx"), Load<GameObject>("Assets/Models/Biomes/Dec_VillageHouseB.fbx"), Load<GameObject>("Assets/Models/Biomes/Dec_MarketStall.fbx"), Load<GameObject>("Assets/Models/Biomes/Dec_GiantCandyCane.fbx"), Load<GameObject>("Assets/Models/Biomes/Dec_GiantChristmasTree.fbx") },
                    overheadDecorPrefabs = new[] { Load<GameObject>("Assets/Models/Biomes/Dec_LightGarland.fbx") } },
                new BiomeData { type = BiomeType.Ice, nameFr = "Glace", nameEn = "Ice Tundra", skyboxMaterial = skyMats[4], fogColor = new Color(0.54f, 0.82f, 0.98f), fogDensity = 0.009f, sunColor = new Color(0.88f, 0.96f, 1f), sunIntensity = 1.3f, snowDensityMultiplier = 1.8f, musicClip = Load<AudioClip>("Assets/Audio/Music/music_ice.wav"),
                    sideDecorPrefabs = new[] { Load<GameObject>("Assets/Models/Biomes/Dec_IceCrystal.fbx"), Load<GameObject>("Assets/Models/Biomes/Dec_IceGeyser.fbx") },
                    overheadDecorPrefabs = new[] { Load<GameObject>("Assets/Models/Biomes/Dec_IceTunnel.fbx") } },
            };

            // 20 Levels across all 5 biomes
            cat.levels = new List<LevelData>(20);
            for (int i = 0; i < 20; i++)
            {
                cat.levels.Add(new LevelData
                {
                    levelNumber = i + 1,
                    biome = (BiomeType)(i % 5),
                    goalType = (LevelGoalType)(i % 4),
                    targetValue = 10 + i * 5,
                    levelLengthMeters = 450f + i * 90f,
                    rewardCoins = 100 + i * 25,
                    difficultyWeight = i / 19f
                });
            }

            // 8 Track modules
            cat.trackModules = new[]
            {
                Load<GameObject>("Assets/Models/Track/Track_Straight.fbx"),
                Load<GameObject>("Assets/Models/Track/Track_CurveLeft.fbx"),
                Load<GameObject>("Assets/Models/Track/Track_CurveRight.fbx"),
                Load<GameObject>("Assets/Models/Track/Track_Bump.fbx"),
                Load<GameObject>("Assets/Models/Track/Track_Dip.fbx"),
                Load<GameObject>("Assets/Models/Track/Track_HalfPipe.fbx"),
                Load<GameObject>("Assets/Models/Track/Track_TunnelEntry.fbx"),
                Load<GameObject>("Assets/Models/Track/Track_TunnelExit.fbx"),
            };

            // Collectibles
            cat.coinPrefab = Load<GameObject>("Assets/Models/Collectibles/Col_Coin.fbx");
            cat.bigCoinPrefab = Load<GameObject>("Assets/Models/Collectibles/Col_BigCoin.fbx");
            cat.mysteryGiftPrefab = Load<GameObject>("Assets/Models/Collectibles/Col_MysteryGift.fbx");
            cat.starPrefab = Load<GameObject>("Assets/Models/Collectibles/Col_Star.fbx");
            cat.gemPrefab = Load<GameObject>("Assets/Models/Collectibles/Col_Gem.fbx");

            // Obstacle lookup indexed by ObstacleKind
            int maxKind = System.Enum.GetValues(typeof(ObstacleKind)).Length;
            cat.obstaclePrefabs = new GameObject[maxKind];
            cat.obstaclePrefabs[(int)ObstacleKind.PineTree] = Load<GameObject>("Assets/Models/Obstacles/Obs_PineTree.fbx");
            cat.obstaclePrefabs[(int)ObstacleKind.SnowyTree] = Load<GameObject>("Assets/Models/Obstacles/Obs_SnowyDeciduous.fbx");
            cat.obstaclePrefabs[(int)ObstacleKind.Rock] = Load<GameObject>("Assets/Models/Obstacles/Obs_Rock.fbx");
            cat.obstaclePrefabs[(int)ObstacleKind.Snowman] = Load<GameObject>("Assets/Models/Obstacles/Obs_Snowman.fbx");
            cat.obstaclePrefabs[(int)ObstacleKind.Barrier] = Load<GameObject>("Assets/Models/Obstacles/Obs_Barrier.fbx");
            cat.obstaclePrefabs[(int)ObstacleKind.Sign] = Load<GameObject>("Assets/Models/Obstacles/Obs_Sign.fbx");
            cat.obstaclePrefabs[(int)ObstacleKind.BusStop] = Load<GameObject>("Assets/Models/Obstacles/Obs_BusStop.fbx");
            cat.obstaclePrefabs[(int)ObstacleKind.StreetLamp] = Load<GameObject>("Assets/Models/Obstacles/Obs_StreetLamp.fbx");
            cat.obstaclePrefabs[(int)ObstacleKind.Cabin] = Load<GameObject>("Assets/Models/Obstacles/Obs_Cabin.fbx");
            cat.obstaclePrefabs[(int)ObstacleKind.JumpRamp] = Load<GameObject>("Assets/Models/Obstacles/Obs_JumpRamp.fbx");
            cat.obstaclePrefabs[(int)ObstacleKind.BigSpringboard] = Load<GameObject>("Assets/Models/Obstacles/Obs_BigSpringboard.fbx");
            cat.obstaclePrefabs[(int)ObstacleKind.GrindRail] = Load<GameObject>("Assets/Models/Obstacles/Obs_GrindRail.fbx");
            cat.obstaclePrefabs[(int)ObstacleKind.Icicle] = Load<GameObject>("Assets/Models/Obstacles/Obs_Icicle.fbx");
            cat.obstaclePrefabs[(int)ObstacleKind.IceSpikes] = Load<GameObject>("Assets/Models/Obstacles/Obs_IceSpikes.fbx");
            cat.obstaclePrefabs[(int)ObstacleKind.CarRed] = Load<GameObject>("Assets/Models/Vehicles/Veh_CarRed.fbx");
            cat.obstaclePrefabs[(int)ObstacleKind.CarBlue] = Load<GameObject>("Assets/Models/Vehicles/Veh_CarBlue.fbx");
            cat.obstaclePrefabs[(int)ObstacleKind.CarYellow] = Load<GameObject>("Assets/Models/Vehicles/Veh_CarYellow.fbx");
            cat.obstaclePrefabs[(int)ObstacleKind.CarMint] = Load<GameObject>("Assets/Models/Vehicles/Veh_CarMint.fbx");
            cat.obstaclePrefabs[(int)ObstacleKind.Taxi] = Load<GameObject>("Assets/Models/Vehicles/Veh_Taxi.fbx");
            cat.obstaclePrefabs[(int)ObstacleKind.Bus] = Load<GameObject>("Assets/Models/Vehicles/Veh_Bus.fbx");
            cat.obstaclePrefabs[(int)ObstacleKind.Truck] = Load<GameObject>("Assets/Models/Vehicles/Veh_Truck.fbx");
            cat.obstaclePrefabs[(int)ObstacleKind.Ambulance] = Load<GameObject>("Assets/Models/Vehicles/Veh_Ambulance.fbx");
            cat.obstaclePrefabs[(int)ObstacleKind.DeliveryVan] = Load<GameObject>("Assets/Models/Vehicles/Veh_DeliveryVan.fbx");
            cat.obstaclePrefabs[(int)ObstacleKind.Snowplow] = Load<GameObject>("Assets/Models/Vehicles/Veh_Snowplow.fbx");
            cat.obstaclePrefabs[(int)ObstacleKind.Snowmobile] = Load<GameObject>("Assets/Models/Vehicles/Veh_Snowmobile.fbx");
            cat.obstaclePrefabs[(int)ObstacleKind.GiantGift] = Load<GameObject>("Assets/Models/Biomes/Dec_GiantGift.fbx");
            cat.obstaclePrefabs[(int)ObstacleKind.Snowball] = Load<GameObject>("Assets/Models/Obstacles/Obs_Rock.fbx");

            // 40 Handcrafted Obstacle Patterns (guaranteed passable!)
            cat.patterns = Build40ValidatedPatterns();

            // Audio
            cat.menuMusic = Load<AudioClip>("Assets/Audio/Music/music_menu.wav");
            cat.sfxGlideLoop = Load<AudioClip>("Assets/Audio/SFX/sfx_glide_loop.wav");
            cat.sfxTurn = Load<AudioClip>("Assets/Audio/SFX/sfx_turn.wav");
            cat.sfxCoin = Load<AudioClip>("Assets/Audio/SFX/sfx_coin.wav");
            cat.sfxJump = Load<AudioClip>("Assets/Audio/SFX/sfx_jump.wav");
            cat.sfxLand = Load<AudioClip>("Assets/Audio/SFX/sfx_land.wav");
            cat.sfxCrash = Load<AudioClip>("Assets/Audio/SFX/sfx_crash.wav");
            cat.sfxShield = Load<AudioClip>("Assets/Audio/SFX/sfx_shield.wav");
            cat.sfxPowerUp = Load<AudioClip>("Assets/Audio/SFX/sfx_powerup.wav");
            cat.sfxTurbo = Load<AudioClip>("Assets/Audio/SFX/sfx_turbo.wav");
            cat.sfxTrick = Load<AudioClip>("Assets/Audio/SFX/sfx_trick.wav");
            cat.sfxNearMiss = Load<AudioClip>("Assets/Audio/SFX/sfx_nearmiss.wav");
            cat.sfxVictory = Load<AudioClip>("Assets/Audio/SFX/sfx_victory.wav");
            cat.sfxDefeat = Load<AudioClip>("Assets/Audio/SFX/sfx_defeat.wav");
            cat.sfxUiClick = Load<AudioClip>("Assets/Audio/SFX/sfx_ui_click.wav");
            cat.sfxChest = Load<AudioClip>("Assets/Audio/SFX/sfx_chest.wav");
            cat.sfxPurchase = Load<AudioClip>("Assets/Audio/SFX/sfx_purchase.wav");

            // UI Sprites
            cat.logoSprite = Load<Sprite>("Assets/Art2D/UI/game_logo.png");
            cat.menuBgSprite = Load<Sprite>("Assets/Art2D/UI/menu_bg.png");
            cat.btnGreen = Load<Sprite>("Assets/Art2D/UI/btn_green.png");
            cat.btnBlue = Load<Sprite>("Assets/Art2D/UI/btn_blue.png");
            cat.btnRed = Load<Sprite>("Assets/Art2D/UI/btn_red.png");
            cat.panelIce = Load<Sprite>("Assets/Art2D/UI/panel_ice.png");
            cat.progressBg = Load<Sprite>("Assets/Art2D/UI/progress_bg.png");
            cat.progressFill = Load<Sprite>("Assets/Art2D/UI/progress_fill.png");
            cat.flagCheckered = Load<Sprite>("Assets/Art2D/UI/flag_checkered.png");
            cat.iconCoin = Load<Sprite>("Assets/Art2D/Icons/icon_coin.png");
            cat.iconGem = Load<Sprite>("Assets/Art2D/Icons/icon_gem.png");
            cat.iconHeart = Load<Sprite>("Assets/Art2D/Icons/icon_heart.png");
            cat.iconShield = Load<Sprite>("Assets/Art2D/Icons/icon_shield.png");
            cat.iconMagnet = Load<Sprite>("Assets/Art2D/Icons/icon_magnet.png");
            cat.iconRocket = Load<Sprite>("Assets/Art2D/Icons/icon_rocket.png");
            cat.iconStar = Load<Sprite>("Assets/Art2D/Icons/icon_star.png");
            cat.iconTrophy = Load<Sprite>("Assets/Art2D/Icons/icon_trophy.png");
            cat.iconGear = Load<Sprite>("Assets/Art2D/Icons/icon_gear.png");
            cat.iconShop = Load<Sprite>("Assets/Art2D/Icons/icon_shop.png");
            cat.iconMissions = Load<Sprite>("Assets/Art2D/Icons/icon_missions.png");
            cat.iconLeaderboard = Load<Sprite>("Assets/Art2D/Icons/icon_leaderboard.png");
            cat.iconPause = Load<Sprite>("Assets/Art2D/Icons/icon_pause.png");
            cat.iconReplay = Load<Sprite>("Assets/Art2D/Icons/icon_replay.png");
            cat.iconSound = Load<Sprite>("Assets/Art2D/Icons/icon_sound.png");
            cat.iconMusic = Load<Sprite>("Assets/Art2D/Icons/icon_music.png");

            EditorUtility.SetDirty(cat);
            return cat;
        }

        private static ShopItemData MakeShopItem(string id, string fr, string en, int price, Rarity r, string modelPath, string cardPath)
        {
            return new ShopItemData
            {
                id = id,
                nameFr = fr,
                nameEn = en,
                priceCoins = price,
                rarity = r,
                modelPrefab = Load<GameObject>(modelPath),
                cardSprite = Load<Sprite>(cardPath)
            };
        }

        private static List<ObstaclePatternData> Build40ValidatedPatterns()
        {
            var list = new List<ObstaclePatternData>(40);
            ObstacleKind[] statics = { ObstacleKind.PineTree, ObstacleKind.Rock, ObstacleKind.Snowman, ObstacleKind.Barrier, ObstacleKind.SnowyTree, ObstacleKind.IceSpikes, ObstacleKind.Icicle, ObstacleKind.GiantGift };
            ObstacleKind[] vehicles = { ObstacleKind.CarRed, ObstacleKind.CarBlue, ObstacleKind.CarYellow, ObstacleKind.Taxi, ObstacleKind.Bus, ObstacleKind.Truck, ObstacleKind.Ambulance, ObstacleKind.DeliveryVan, ObstacleKind.Snowplow, ObstacleKind.Snowmobile };

            for (int i = 0; i < 40; i++)
            {
                int tier = (i / 10) + 1; // 10 patterns per tier (1..4)
                var slots = new List<PatternSlot>();
                int openLane = (i % 3) - 1; // -1, 0, 1 guaranteed open path!

                // Row 1 (z = 8m)
                for (int lane = -1; lane <= 1; lane++)
                {
                    if (lane == openLane)
                    {
                        if (i % 4 == 0) slots.Add(new PatternSlot { lane = lane, zOffset = 8f, kind = ObstacleKind.JumpRamp });
                        else if (i % 7 == 0) slots.Add(new PatternSlot { lane = lane, zOffset = 10f, kind = ObstacleKind.GrindRail });
                        continue;
                    }
                    if (tier == 1 && lane == ((openLane + 2) % 3) - 1) continue; // Tier 1 leaves 2 lanes open
                    bool veh = tier >= 2 && (i + lane) % 2 == 0;
                    slots.Add(new PatternSlot
                    {
                        lane = lane,
                        zOffset = 8f,
                        kind = veh ? vehicles[(i + lane + 5) % vehicles.Length] : statics[(i + lane + 3) % statics.Length],
                        isMoving = veh && tier >= 3
                    });
                }

                // Row 2 (z = 21m) for tiers 2..4 with a shifted guaranteed open lane
                if (tier >= 2)
                {
                    int open2 = ((i + 1) % 3) - 1;
                    for (int lane = -1; lane <= 1; lane++)
                    {
                        if (lane == open2)
                        {
                            if (i % 5 == 0) slots.Add(new PatternSlot { lane = lane, zOffset = 20f, kind = ObstacleKind.BigSpringboard });
                            continue;
                        }
                        if (tier == 2 && lane != ((open2 + 1) % 3) - 1) continue;
                        bool veh = tier >= 3 && (i + lane) % 2 == 1;
                        slots.Add(new PatternSlot
                        {
                            lane = lane,
                            zOffset = 21f,
                            kind = veh ? vehicles[(i * 2 + lane + 4) % vehicles.Length] : statics[(i * 2 + lane + 5) % statics.Length],
                            isMoving = veh
                        });
                    }
                }

                var pat = new ObstaclePatternData { patternId = $"PAT_{i + 1:00}", difficultyTier = tier, slots = slots.ToArray() };
                if (!pat.ValidatePassable())
                    Debug.LogError($"[ArcticBuilder] Pattern {pat.patternId} failed passability validation!");
                list.Add(pat);
            }
            return list;
        }

        private static void BuildMainScene(ArcticGameCatalogSO catalog, Material defaultSkybox, Material snowParticleMat)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Bright festive skybox & soft snow fog right from frame 0
            if (defaultSkybox != null) RenderSettings.skybox = defaultSkybox;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.66f, 0.85f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.85f, 0.93f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.50f, 0.65f, 0.84f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.62f, 0.83f, 1f);
            RenderSettings.fogDensity = 0.0075f;

            // Sun Light
            var lightGo = new GameObject("SunLight");
            var sun = lightGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.97f, 0.92f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            // EventSystem (Input System)
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // Player Sled
            var playerGo = new GameObject("PlayerSled");
            var sled = playerGo.AddComponent<SledController>();
            sled.catalog = catalog;

            // Main Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = new Color(0.56f, 0.79f, 1f);
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 240f;
            camGo.AddComponent<AudioListener>();
            var camCtrl = camGo.AddComponent<AdaptiveCameraController>();
            camCtrl.target = playerGo.transform;

            // Ambient Snow attached to Camera
            var snowGo = new GameObject("AmbientSnowVFX");
            snowGo.transform.SetParent(camGo.transform, false);
            snowGo.transform.localPosition = new Vector3(0f, 8f, 18f);
            var snowPs = snowGo.AddComponent<ParticleSystem>();
            var main = snowPs.main;
            main.startLifetime = 4f;
            main.startSpeed = 4f;
            main.startSize = 0.16f;
            main.maxParticles = 300;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var shape = snowPs.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(26f, 6f, 26f);
            var em = snowPs.emission;
            em.rateOverTime = 75f;
            var snowRend = snowGo.GetComponent<ParticleSystemRenderer>();
            if (snowRend != null && snowParticleMat != null)
            {
                snowRend.sharedMaterial = snowParticleMat;
                snowRend.renderMode = ParticleSystemRenderMode.Billboard;
            }

            // Core Systems
            var sysGo = new GameObject("GameSystems");
            sysGo.AddComponent<ResolutionManager>();
            sysGo.AddComponent<PoolManager>();
            var audioMgr = sysGo.AddComponent<AudioManager>();
            audioMgr.catalog = catalog;
            sysGo.AddComponent<LeaderboardService>();

            var track = sysGo.AddComponent<TrackGenerator>();
            track.catalog = catalog;
            track.player = sled;
            track.sunLight = sun;
            track.ambientSnowVfx = snowPs;

            var gm = sysGo.AddComponent<GameManager>();
            gm.catalog = catalog;
            gm.player = sled;
            gm.track = track;
            gm.camController = camCtrl;

            var ui = sysGo.AddComponent<UIManager>();
            ui.catalog = catalog;

            // Save Main.unity
            const string scenePath = "Assets/Scenes/Main.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
        }
    }
}
#endif
