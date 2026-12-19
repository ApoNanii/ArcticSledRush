using System.Collections.Generic;
using UnityEngine;
using ArcticSledRush.Core;
using ArcticSledRush.Data;

namespace ArcticSledRush.Gameplay
{
    public enum CollectibleKind { Coin, BigCoin, MysteryGift, Star, Gem, PowerUp }

    public struct ActiveObstacle
    {
        public GameObject obj;
        public ObstacleKind kind;
        public float x;
        public float z;
        public float halfW;
        public float halfL;
        public float height;
        public bool isMoving;
        public float moveSpeedZ;
        public float moveSpeedX;
        public bool nearMissAwarded;
        public bool triggered;
    }

    public struct ActiveCollectible
    {
        public GameObject obj;
        public CollectibleKind kind;
        public PowerUpType powerType;
        public Vector3 pos;
        public bool collected;
    }

    /// <summary>
    /// Seamless pooled infinite track, 40 validated obstacle patterns, moving vehicles,
    /// magnet attraction, biome transitions, and zero-physics-overhead collision detection (zero phantom hits).
    /// </summary>
    public class TrackGenerator : MonoBehaviour
    {
        public const float SegmentLength = 30f;
        public const float LaneWidth = 3.2f;
        public const int VisibleSegmentsAhead = 6;

        public ArcticGameCatalogSO catalog;
        public SledController player;
        public Light sunLight;
        public ParticleSystem ambientSnowVfx;

        public BiomeType CurrentBiome { get; private set; } = BiomeType.City;

        private readonly List<GameObject> _activeSegments = new List<GameObject>(12);
        private readonly List<GameObject> _activeDecor = new List<GameObject>(48);
        private readonly List<ActiveObstacle> _obstacles = new List<ActiveObstacle>(96);
        private readonly List<ActiveCollectible> _collectibles = new List<ActiveCollectible>(160);

        private float _nextSegmentZ;
        private int _segmentsSpawned;
        private BiomeType _targetBiome = BiomeType.City;
        private Color _curFogColor = new Color(0.56f, 0.79f, 1f);
        private float _curFogDensity = 0.008f;
        private int _adaptiveHelpBonus;

        public void ResetTrack(BiomeType startBiome, bool isEndless)
        {
            ClearAllPooled();
            _nextSegmentZ = -SegmentLength;
            _segmentsSpawned = 0;
            CurrentBiome = startBiome;
            _targetBiome = startBiome;
            _adaptiveHelpBonus = 0;

            ApplyBiomeImmediate(startBiome);

            // Spawn initial safe runway (2 clean segments) + ahead segments
            for (int i = 0; i < VisibleSegmentsAhead + 2; i++)
                SpawnNextSegment(i < 2, isEndless);
        }

        public void SetAdaptiveHelp(int bonus) => _adaptiveHelpBonus = bonus;

        private void ClearAllPooled()
        {
            var pm = PoolManager.Instance;
            if (pm == null) return;
            for (int i = 0; i < _activeSegments.Count; i++) pm.Despawn(_activeSegments[i]);
            for (int i = 0; i < _activeDecor.Count; i++) pm.Despawn(_activeDecor[i]);
            for (int i = 0; i < _obstacles.Count; i++) pm.Despawn(_obstacles[i].obj);
            for (int i = 0; i < _collectibles.Count; i++) pm.Despawn(_collectibles[i].obj);
            _activeSegments.Clear();
            _activeDecor.Clear();
            _obstacles.Clear();
            _collectibles.Clear();
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State != GameState.Playing || player == null || catalog == null) return;

            float dt = Time.deltaTime;
            float pz = player.transform.position.z;

            // Smooth biome cycling every 450m in Endless mode
            if (gm.IsEndlessMode)
            {
                int biomeIdx = ((int)(player.DistanceTraveled / 450f)) % 5;
                BiomeType desired = (BiomeType)biomeIdx;
                if (desired != _targetBiome)
                {
                    _targetBiome = desired;
                    CurrentBiome = desired;
                    ApplyBiomeTransition(desired);
                }
            }

            // Smooth fog interpolation
            var bData = catalog.GetBiome(_targetBiome);
            if (bData != null)
            {
                _curFogColor = Color.Lerp(_curFogColor, bData.fogColor, dt * 1.4f);
                _curFogDensity = Mathf.Lerp(_curFogDensity, bData.fogDensity, dt * 1.4f);
                RenderSettings.fogColor = _curFogColor;
                RenderSettings.fogDensity = _curFogDensity;
                if (sunLight != null)
                {
                    sunLight.color = Color.Lerp(sunLight.color, bData.sunColor, dt * 1.4f);
                    sunLight.intensity = Mathf.Lerp(sunLight.intensity, bData.sunIntensity, dt * 1.4f);
                }
            }

            // Recycle segments behind player and spawn ahead
            while (_nextSegmentZ < pz + VisibleSegmentsAhead * SegmentLength)
                SpawnNextSegment(false, gm.IsEndlessMode);

            float despawnZ = pz - SegmentLength * 1.4f;
            var pm = PoolManager.Instance;
            for (int i = _activeSegments.Count - 1; i >= 0; i--)
            {
                if (_activeSegments[i].transform.position.z < despawnZ)
                {
                    pm.Despawn(_activeSegments[i]);
                    _activeSegments.RemoveAt(i);
                }
            }
            for (int i = _activeDecor.Count - 1; i >= 0; i--)
            {
                if (_activeDecor[i].transform.position.z < despawnZ)
                {
                    pm.Despawn(_activeDecor[i]);
                    _activeDecor.RemoveAt(i);
                }
            }

            UpdateObstacles(dt, pz, despawnZ);
            UpdateCollectibles(dt, pz, despawnZ);
        }

        private void ApplyBiomeImmediate(BiomeType biome)
        {
            var b = catalog != null ? catalog.GetBiome(biome) : null;
            if (b == null) return;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            _curFogColor = b.fogColor;
            _curFogDensity = b.fogDensity;
            RenderSettings.fogColor = _curFogColor;
            RenderSettings.fogDensity = _curFogDensity;
            RenderSettings.ambientSkyColor = b.ambientSky;
            if (b.skyboxMaterial != null) RenderSettings.skybox = b.skyboxMaterial;
            if (sunLight != null) { sunLight.color = b.sunColor; sunLight.intensity = b.sunIntensity; }
            Audio.AudioManager.Instance?.PlayMusic(b.musicClip);
        }

        private void ApplyBiomeTransition(BiomeType biome)
        {
            var b = catalog.GetBiome(biome);
            if (b == null) return;
            if (b.skyboxMaterial != null) RenderSettings.skybox = b.skyboxMaterial;
            Audio.AudioManager.Instance?.PlayMusic(b.musicClip);
            if (ambientSnowVfx != null)
            {
                var em = ambientSnowVfx.emission;
                em.rateOverTime = 85f * b.snowDensityMultiplier;
            }
        }

        private void SpawnNextSegment(bool safeRunway, bool isEndless)
        {
            var pm = PoolManager.Instance;
            if (pm == null || catalog.trackModules == null || catalog.trackModules.Length == 0) return;

            int modIdx = safeRunway ? 0 : Random.Range(0, catalog.trackModules.Length);
            var segPrefab = catalog.trackModules[modIdx];
            var seg = pm.Spawn(segPrefab, new Vector3(0f, 0f, _nextSegmentZ), Quaternion.identity);
            _activeSegments.Add(seg);

            // Spawn biome side decor
            SpawnBiomeDecor(_nextSegmentZ);

            if (!safeRunway)
            {
                SpawnPatternForSegment(_nextSegmentZ);
                SpawnCollectiblesForSegment(_nextSegmentZ);
            }

            _nextSegmentZ += SegmentLength;
            _segmentsSpawned++;
        }

        private void SpawnBiomeDecor(float baseZ)
        {
            var pm = PoolManager.Instance;
            var b = catalog.GetBiome(_targetBiome);
            if (b == null || b.sideDecorPrefabs == null || b.sideDecorPrefabs.Length == 0) return;

            for (int side = -1; side <= 1; side += 2)
            {
                for (int k = 0; k < 2; k++)
                {
                    var prefab = b.sideDecorPrefabs[Random.Range(0, b.sideDecorPrefabs.Length)];
                    if (prefab == null) continue;
                    float x = side * Random.Range(9.5f, 15.5f);
                    float z = baseZ + k * 14f + Random.Range(1f, 6f);
                    var go = pm.Spawn(prefab, new Vector3(x, 0f, z), Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                    _activeDecor.Add(go);
                }
            }

            if (b.overheadDecorPrefabs != null && b.overheadDecorPrefabs.Length > 0 && _segmentsSpawned % 3 == 0)
            {
                var arch = b.overheadDecorPrefabs[Random.Range(0, b.overheadDecorPrefabs.Length)];
                if (arch != null)
                {
                    var go = pm.Spawn(arch, new Vector3(0f, 0f, baseZ + 15f), Quaternion.identity);
                    _activeDecor.Add(go);
                }
            }
        }

        private void SpawnPatternForSegment(float baseZ)
        {
            if (catalog.patterns == null || catalog.patterns.Count == 0) return;

            float dist = player != null ? player.DistanceTraveled : 0f;
            int maxTier = dist < 250f ? 1 : (dist < 700f ? 2 : (dist < 1400f ? 3 : 4));

            // Pick a valid pattern within current difficulty tier
            ObstaclePatternData chosen = null;
            for (int tries = 0; tries < 8; tries++)
            {
                var cand = catalog.patterns[Random.Range(0, catalog.patterns.Count)];
                if (cand.difficultyTier <= maxTier && cand.ValidatePassable())
                {
                    chosen = cand;
                    break;
                }
            }
            if (chosen == null) chosen = catalog.patterns[0];

            var pm = PoolManager.Instance;
            for (int i = 0; i < chosen.slots.Length; i++)
            {
                var slot = chosen.slots[i];
                var prefab = catalog.GetObstaclePrefab(slot.kind);
                if (prefab == null) continue;

                float x = slot.lane * LaneWidth;
                float z = baseZ + slot.zOffset;
                var go = pm.Spawn(prefab, new Vector3(x, 0f, z), Quaternion.identity);

                GetObstacleBounds(slot.kind, out float hw, out float hl, out float h);
                float moveZ = 0f, moveX = 0f;
                if (slot.isMoving)
                {
                    if (slot.kind == ObstacleKind.Snowmobile) moveX = (slot.lane <= 0 ? 5.5f : -5.5f);
                    else moveZ = -10f; // Vehicles sliding downhill
                }

                _obstacles.Add(new ActiveObstacle
                {
                    obj = go,
                    kind = slot.kind,
                    x = x,
                    z = z,
                    halfW = hw,
                    halfL = hl,
                    height = h,
                    isMoving = slot.isMoving,
                    moveSpeedZ = moveZ,
                    moveSpeedX = moveX,
                });
            }
        }

        private void SpawnCollectiblesForSegment(float baseZ)
        {
            var pm = PoolManager.Instance;
            int lane = Random.Range(-1, 2);
            float x = lane * LaneWidth;

            // Coin line or arc
            int coinCount = 5 + _adaptiveHelpBonus;
            for (int i = 0; i < coinCount; i++)
            {
                float cz = baseZ + 4f + i * 3.2f;
                float cy = 0.7f + Mathf.Sin(i / (float)coinCount * Mathf.PI) * 0.4f;
                bool isBig = (i == coinCount - 1 && Random.value < 0.25f);
                var prefab = isBig && catalog.bigCoinPrefab != null ? catalog.bigCoinPrefab : catalog.coinPrefab;
                if (prefab == null) continue;
                var go = pm.Spawn(prefab, new Vector3(x, cy, cz), Quaternion.identity);
                _collectibles.Add(new ActiveCollectible
                {
                    obj = go,
                    kind = isBig ? CollectibleKind.BigCoin : CollectibleKind.Coin,
                    pos = new Vector3(x, cy, cz)
                });
            }

            // Power-up or Mystery Gift / Star / Gem chance
            float powChance = 0.26f + _adaptiveHelpBonus * 0.08f;
            if (Random.value < powChance)
            {
                int otherLane = (lane == 0) ? (Random.value < 0.5f ? -1 : 1) : 0;
                Vector3 p = new Vector3(otherLane * LaneWidth, 1.0f, baseZ + 18f);

                if (Random.value < 0.58f && catalog.powerUps.Count > 0)
                {
                    var pData = catalog.powerUps[Random.Range(0, catalog.powerUps.Count)];
                    if (pData.pickupPrefab != null)
                    {
                        var go = pm.Spawn(pData.pickupPrefab, p, Quaternion.identity);
                        _collectibles.Add(new ActiveCollectible { obj = go, kind = CollectibleKind.PowerUp, powerType = pData.type, pos = p });
                    }
                }
                else
                {
                    float r = Random.value;
                    CollectibleKind ck = r < 0.45f ? CollectibleKind.MysteryGift : (r < 0.8f ? CollectibleKind.Star : CollectibleKind.Gem);
                    GameObject pf = ck == CollectibleKind.MysteryGift ? catalog.mysteryGiftPrefab : (ck == CollectibleKind.Star ? catalog.starPrefab : catalog.gemPrefab);
                    if (pf != null)
                    {
                        var go = pm.Spawn(pf, p, Quaternion.identity);
                        _collectibles.Add(new ActiveCollectible { obj = go, kind = ck, pos = p });
                    }
                }
            }
        }

        private void UpdateObstacles(float dt, float pz, float despawnZ)
        {
            var pm = PoolManager.Instance;
            Vector3 pPos = player.transform.position;

            for (int i = _obstacles.Count - 1; i >= 0; i--)
            {
                var o = _obstacles[i];
                if (o.obj == null || !o.obj.activeSelf || o.z < despawnZ)
                {
                    if (o.obj != null && o.obj.activeSelf) pm.Despawn(o.obj);
                    _obstacles.RemoveAt(i);
                    continue;
                }

                if (o.isMoving)
                {
                    o.z += o.moveSpeedZ * dt;
                    o.x += o.moveSpeedX * dt;
                    if (o.x < -SledController.TrackHalfWidth || o.x > SledController.TrackHalfWidth)
                        o.moveSpeedX = -o.moveSpeedX;
                    o.obj.transform.position = new Vector3(o.x, 0f, o.z);
                }

                // Exact AABB collision (zero phantom collisions!)
                float dx = Mathf.Abs(pPos.x - o.x);
                float dz = Mathf.Abs(pPos.z - o.z);
                bool isRamp = o.kind == ObstacleKind.JumpRamp;
                bool isSpring = o.kind == ObstacleKind.BigSpringboard;
                bool isRail = o.kind == ObstacleKind.GrindRail;

                if (!o.triggered && dx < (o.halfW + 0.55f) && dz < (o.halfL + 0.75f))
                {
                    if (pPos.y < o.height || isRamp || isSpring || isRail)
                    {
                        o.triggered = true;
                        player.HandleObstacleHit(o.obj, isRamp, isSpring, isRail, o.z + o.halfL);
                    }
                }
                // Near-miss bonus!
                else if (!o.nearMissAwarded && !o.triggered && !isRamp && !isSpring && !isRail &&
                         pPos.z > o.z && pPos.z < o.z + 2.5f && dx < (o.halfW + 1.55f) && dx >= (o.halfW + 0.55f))
                {
                    o.nearMissAwarded = true;
                    player.TriggerNearMiss(75);
                }

                _obstacles[i] = o;
            }
        }

        private void UpdateCollectibles(float dt, float pz, float despawnZ)
        {
            var pm = PoolManager.Instance;
            var gm = GameManager.Instance;
            Vector3 pPos = player.transform.position + Vector3.up * 0.6f;
            bool hasMagnet = player.IsPowerActive(PowerUpType.Magnet);
            float spinY = 140f * dt;

            for (int i = _collectibles.Count - 1; i >= 0; i--)
            {
                var c = _collectibles[i];
                if (c.obj == null || !c.obj.activeSelf || c.pos.z < despawnZ)
                {
                    if (c.obj != null && c.obj.activeSelf) pm.Despawn(c.obj);
                    _collectibles.RemoveAt(i);
                    continue;
                }

                c.obj.transform.Rotate(0f, spinY, 0f, Space.World);

                // Magnet pulls coins, big coins, stars, gems directly into player!
                if (hasMagnet && c.kind != CollectibleKind.PowerUp)
                {
                    float distSq = (c.pos - pPos).sqrMagnitude;
                    if (distSq < 180f) // ~13.4m magnet radius
                    {
                        c.pos = Vector3.MoveTowards(c.pos, pPos, 48f * dt);
                        c.obj.transform.position = c.pos;
                    }
                }

                float dSq = (c.pos - pPos).sqrMagnitude;
                if (dSq < 2.25f) // 1.5m pickup radius
                {
                    pm.Despawn(c.obj);
                    _collectibles.RemoveAt(i);

                    switch (c.kind)
                    {
                        case CollectibleKind.Coin: gm?.AddCoin(1); break;
                        case CollectibleKind.BigCoin: gm?.AddCoin(5); break;
                        case CollectibleKind.Star: gm?.AddBonusScore(250, "STAR!"); Audio.AudioManager.Instance?.PlaySfx(Audio.SfxId.PowerUp); break;
                        case CollectibleKind.Gem: gm?.AddGem(1); Audio.AudioManager.Instance?.PlaySfx(Audio.SfxId.PowerUp); break;
                        case CollectibleKind.MysteryGift: gm?.GrantMysteryGift(); break;
                        case CollectibleKind.PowerUp: player.ActivatePowerUp(c.powerType); break;
                    }
                    continue;
                }

                _collectibles[i] = c;
            }
        }

        private static void GetObstacleBounds(ObstacleKind k, out float hw, out float hl, out float h)
        {
            switch (k)
            {
                case ObstacleKind.Bus:
                case ObstacleKind.Truck: hw = 1.15f; hl = 3.0f; h = 2.4f; break;
                case ObstacleKind.CarRed:
                case ObstacleKind.CarBlue:
                case ObstacleKind.CarYellow:
                case ObstacleKind.CarMint:
                case ObstacleKind.Taxi:
                case ObstacleKind.Ambulance:
                case ObstacleKind.DeliveryVan:
                case ObstacleKind.Snowplow: hw = 1.0f; hl = 2.0f; h = 1.8f; break;
                case ObstacleKind.JumpRamp: hw = 1.4f; hl = 1.8f; h = 1.2f; break;
                case ObstacleKind.BigSpringboard: hw = 1.6f; hl = 2.4f; h = 1.6f; break;
                case ObstacleKind.GrindRail: hw = 0.7f; hl = 3.8f; h = 1.4f; break;
                case ObstacleKind.Barrier: hw = 1.25f; hl = 0.5f; h = 1.1f; break;
                default: hw = 0.85f; hl = 0.85f; h = 2.2f; break;
            }
        }
    }
}
