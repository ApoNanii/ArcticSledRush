using System;
using UnityEngine;
using UnityEngine.InputSystem;
using ArcticSledRush.Core;
using ArcticSledRush.Data;
using ArcticSledRush.Audio;

namespace ArcticSledRush.Gameplay
{
    /// <summary>
    /// Arcade sled movement, resolution-independent touch/PC controls, jumps, mid-air tricks,
    /// grind rails, near-miss detection, power-ups, and dynamic 3D skin/sled/accessory visuals.
    /// Zero GC allocations in Update.
    /// </summary>
    public class SledController : MonoBehaviour
    {
        public const float TrackHalfWidth = 5.1f;

        public ArcticGameCatalogSO catalog;
        public Transform visualRoot;
        public Transform sledMount;
        public Transform penguinMount;
        public Transform accessoryMount;
        public ParticleSystem snowSprayVfx;
        public ParticleSystem rocketFlameVfx;
        public ParticleSystem shieldVfx;
        public ParticleSystem speedLinesVfx;

        public float CurrentSpeed { get; private set; } = 20f;
        public float SpeedNormalized => catalog != null ? Mathf.InverseLerp(catalog.startSpeed, catalog.maxSpeed, CurrentSpeed) : 0f;
        public float DistanceTraveled { get; private set; }
        public float AirHeight => Mathf.Max(0f, _verticalY);
        public bool IsAirborne => _isAirborne;
        public bool IsGrinding => _isGrinding;
        public int ActivePowerCount { get; private set; }

        public event Action<string, int> OnTrickPerformed;
        public event Action<int> OnNearMiss;
        public event Action<PowerUpType, float> OnPowerUpChanged;
        public event Action OnPlayerHit;

        private float _targetX;
        private float _currentX;
        private float _lateralVel;
        private float _verticalY;
        private float _verticalVel;
        private bool _isAirborne;
        private bool _isGrinding;
        private float _grindEndZ;
        private float _grindCoinTimer;
        private float _trickSpinAngle;
        private int _tricksThisJump;
        private float _invincibleTimer;
        private float _slowdownTimer;
        private float _boostTimer;
        private float _baseScale = 1f;

        // Power-up remaining timers indexed by (int)PowerUpType
        private readonly float[] _powerTimers = new float[7];

        // Resolution-independent touch tracking (ignores accidental multi-touch / palm)
        private int _activeTouchId = -1;
        private float _lastPointerX;
        private bool _pointerDown;
        private float _tapStartTime;
        private Vector2 _tapStartPos;

        // Visual instances
        private GameObject _currentSledObj;
        private GameObject _currentSkinObj;
        private GameObject _currentAccObj;
        private Renderer[] _cachedRenderers;
        private float _blinkTimer;

        private static readonly string[] TrickNamesFr = { "FLIP !", "BACKFLIP !", "VRILLE 360 !", "GRAB ARCTIQUE !" };
        private static readonly string[] TrickNamesEn = { "FLIP!", "BACKFLIP!", "360 SPIN!", "ARCTIC GRAB!" };

        private void Awake()
        {
            if (visualRoot == null)
            {
                visualRoot = new GameObject("VisualRoot").transform;
                visualRoot.SetParent(transform, false);
            }
            if (sledMount == null)
            {
                sledMount = new GameObject("SledMount").transform;
                sledMount.SetParent(visualRoot, false);
            }
            if (penguinMount == null)
            {
                penguinMount = new GameObject("PenguinMount").transform;
                penguinMount.SetParent(visualRoot, false);
                penguinMount.localPosition = new Vector3(0f, 0.36f, -0.05f);
            }
            if (accessoryMount == null)
            {
                accessoryMount = new GameObject("AccessoryMount").transform;
                accessoryMount.SetParent(penguinMount, false);
                accessoryMount.localPosition = new Vector3(0f, 1.32f, 0.02f);
            }
        }

        public void RefreshLoadout()
        {
            if (catalog == null) return;
            var save = SaveSystem.Load();

            if (_currentSledObj != null) Destroy(_currentSledObj);
            if (_currentSkinObj != null) Destroy(_currentSkinObj);
            if (_currentAccObj != null) Destroy(_currentAccObj);

            var sledData = catalog.sleds.Find(s => s.id == save.equippedSled) ?? (catalog.sleds.Count > 0 ? catalog.sleds[0] : null);
            if (sledData != null && sledData.modelPrefab != null)
            {
                _currentSledObj = Instantiate(sledData.modelPrefab, sledMount);
                _currentSledObj.transform.localPosition = Vector3.zero;
                _currentSledObj.transform.localRotation = Quaternion.identity;
            }

            var skinData = catalog.skins.Find(s => s.id == save.equippedSkin) ?? (catalog.skins.Count > 0 ? catalog.skins[0] : null);
            GameObject pPrefab = (skinData != null && skinData.modelPrefab != null) ? skinData.modelPrefab : catalog.heroRigPrefab;
            if (pPrefab != null)
            {
                _currentSkinObj = Instantiate(pPrefab, penguinMount);
                _currentSkinObj.transform.localPosition = Vector3.zero;
                _currentSkinObj.transform.localRotation = Quaternion.identity;
            }

            var accData = catalog.accessories.Find(a => a.id == save.equippedAccessory);
            if (accData != null && accData.modelPrefab != null)
            {
                _currentAccObj = Instantiate(accData.modelPrefab, accessoryMount);
                _currentAccObj.transform.localPosition = Vector3.zero;
                _currentAccObj.transform.localRotation = Quaternion.identity;
            }

            _cachedRenderers = visualRoot.GetComponentsInChildren<Renderer>(true);
            if (catalog.sharedPaletteMaterial != null)
            {
                for (int i = 0; i < _cachedRenderers.Length; i++)
                {
                    if (_cachedRenderers[i] != null)
                        _cachedRenderers[i].sharedMaterial = catalog.sharedPaletteMaterial;
                }
            }
        }

        public void ResetForRun()
        {
            transform.position = Vector3.zero;
            _targetX = 0f;
            _currentX = 0f;
            _lateralVel = 0f;
            _verticalY = 0f;
            _verticalVel = 0f;
            _isAirborne = false;
            _isGrinding = false;
            _trickSpinAngle = 0f;
            _tricksThisJump = 0;
            _invincibleTimer = 0f;
            _slowdownTimer = 0f;
            _boostTimer = 0f;
            DistanceTraveled = 0f;
            CurrentSpeed = catalog != null ? catalog.startSpeed : 20f;
            for (int i = 0; i < _powerTimers.Length; i++) _powerTimers[i] = 0f;
            ActivePowerCount = 0;
            visualRoot.localRotation = Quaternion.identity;
            visualRoot.localScale = Vector3.one;
            SetRenderersVisible(true);
        }

        public void GrantReviveInvincibility()
        {
            _invincibleTimer = 2.5f;
            _slowdownTimer = 0f;
            _isAirborne = false;
            _verticalY = 0f;
            _verticalVel = 0f;
        }

        public bool IsPowerActive(PowerUpType type) => _powerTimers[(int)type] > 0f;
        public float GetPowerRemaining(PowerUpType type) => _powerTimers[(int)type];

        public void ActivatePowerUp(PowerUpType type)
        {
            int idx = (int)type;
            var save = SaveSystem.Load();
            int lvl = (save.powerUpLevels != null && idx < save.powerUpLevels.Length) ? save.powerUpLevels[idx] : 1;
            float dur = 8f + (lvl - 1) * 1.5f;
            if (catalog != null && idx < catalog.powerUps.Count)
                dur = catalog.powerUps[idx].baseDuration + (lvl - 1) * catalog.powerUps[idx].durationPerLevel;

            _powerTimers[idx] = dur;
            OnPowerUpChanged?.Invoke(type, dur);

            if (type == PowerUpType.Turbo) AudioManager.Instance?.PlaySfx(SfxId.Turbo);
            else if (type == PowerUpType.Shield) AudioManager.Instance?.PlaySfx(SfxId.Shield);
            else AudioManager.Instance?.PlaySfx(SfxId.PowerUp);
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State != GameState.Playing)
            {
                // Cute gentle bobbing in menu/shop
                if (visualRoot != null)
                {
                    float bob = Mathf.Sin(Time.unscaledTime * 2.4f) * 0.06f;
                    visualRoot.localPosition = new Vector3(0f, bob, 0f);
                }
                AudioManager.Instance?.SetGlideVolume(0f);
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            UpdatePowerUps(dt);
            ReadControls(dt);
            UpdateMovement(dt);
            UpdateVisualsAndVfx(dt);

            if (ResolutionManager.Instance != null)
                ResolutionManager.Instance.IsAirborneOrImpact = _isAirborne || _invincibleTimer > 1.0f;
        }

        private void UpdatePowerUps(float dt)
        {
            int count = 0;
            for (int i = 0; i < _powerTimers.Length; i++)
            {
                if (_powerTimers[i] > 0f)
                {
                    _powerTimers[i] -= dt;
                    if (_powerTimers[i] <= 0f)
                    {
                        _powerTimers[i] = 0f;
                        OnPowerUpChanged?.Invoke((PowerUpType)i, 0f);
                    }
                    else count++;
                }
            }
            ActivePowerCount = count;

            float targetScale = IsPowerActive(PowerUpType.Giant) ? 1.55f : 1.0f;
            _baseScale = Mathf.Lerp(_baseScale, targetScale, dt * 8f);
            visualRoot.localScale = Vector3.one * _baseScale;
        }

        private void ReadControls(float dt)
        {
            float sens = SaveSystem.Load().touchSensitivity;
            float screenW = Mathf.Max(320f, Screen.width);

            // 1. Keyboard (PC: A/D or Left/Right, Space for jump/trick)
            var kb = Keyboard.current;
            if (kb != null)
            {
                float h = 0f;
                if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) h -= 1f;
                if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) h += 1f;
                if (Mathf.Abs(h) > 0.01f)
                    _targetX += h * 15f * sens * dt;

                if (kb.spaceKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame)
                {
                    if (_isAirborne) TryPerformTrick();
                }
            }

            // 2. Touch (Mobile/Tablet: resolution-independent drag as proportion of screen width)
            var ts = Touchscreen.current;
            bool handledTouch = false;
            if (ts != null)
            {
                var touches = ts.touches;
                for (int i = 0; i < touches.Count; i++)
                {
                    var t = touches[i];
                    int tid = t.touchId.ReadValue();
                    var phase = t.phase.ReadValue();
                    Vector2 pos = t.position.ReadValue();

                    if (phase == UnityEngine.InputSystem.TouchPhase.Began && _activeTouchId == -1)
                    {
                        _activeTouchId = tid;
                        _lastPointerX = pos.x;
                        _tapStartTime = Time.unscaledTime;
                        _tapStartPos = pos;
                        handledTouch = true;
                        AudioManager.Instance?.UnlockAudio();
                    }
                    else if (tid == _activeTouchId)
                    {
                        handledTouch = true;
                        if (phase == UnityEngine.InputSystem.TouchPhase.Moved || phase == UnityEngine.InputSystem.TouchPhase.Stationary)
                        {
                            float deltaProp = (pos.x - _lastPointerX) / screenW;
                            if (Mathf.Abs(deltaProp) > 0.001f) // minimal deadzone
                                _targetX += deltaProp * (TrackHalfWidth * 2.4f) * sens;
                            _lastPointerX = pos.x;
                        }
                        else if (phase == UnityEngine.InputSystem.TouchPhase.Ended || phase == UnityEngine.InputSystem.TouchPhase.Canceled)
                        {
                            if (_isAirborne && Time.unscaledTime - _tapStartTime < 0.25f && Vector2.Distance(pos, _tapStartPos) < screenW * 0.08f)
                                TryPerformTrick();
                            _activeTouchId = -1;
                        }
                    }
                }
            }

            // 3. Mouse drag (PC)
            var mouse = Mouse.current;
            if (!handledTouch && mouse != null)
            {
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    _pointerDown = true;
                    _lastPointerX = mouse.position.ReadValue().x;
                    _tapStartTime = Time.unscaledTime;
                    _tapStartPos = mouse.position.ReadValue();
                    AudioManager.Instance?.UnlockAudio();
                }
                else if (mouse.leftButton.isPressed && _pointerDown)
                {
                    float px = mouse.position.ReadValue().x;
                    float deltaProp = (px - _lastPointerX) / screenW;
                    if (Mathf.Abs(deltaProp) > 0.0005f)
                        _targetX += deltaProp * (TrackHalfWidth * 2.2f) * sens;
                    _lastPointerX = px;
                }
                else if (mouse.leftButton.wasReleasedThisFrame && _pointerDown)
                {
                    _pointerDown = false;
                    if (_isAirborne && Time.unscaledTime - _tapStartTime < 0.25f)
                        TryPerformTrick();
                }
            }

            _targetX = Mathf.Clamp(_targetX, -TrackHalfWidth, TrackHalfWidth);
        }

        private void UpdateMovement(float dt)
        {
            float baseSpeed = catalog != null ? catalog.EvaluateSpeed(DistanceTraveled) : 25f;
            if (IsPowerActive(PowerUpType.Turbo)) baseSpeed = Mathf.Max(baseSpeed * 1.45f, 68f);
            if (_boostTimer > 0f) { _boostTimer -= dt; baseSpeed += 8f; }
            if (_slowdownTimer > 0f) { _slowdownTimer -= dt; baseSpeed *= 0.68f; }

            CurrentSpeed = Mathf.Lerp(CurrentSpeed, baseSpeed, dt * 5f);
            float dz = CurrentSpeed * dt;
            DistanceTraveled += dz;

            // Smooth damped lateral motion
            float prevX = _currentX;
            _currentX = Mathf.SmoothDamp(_currentX, _targetX, ref _lateralVel, 0.075f, 38f, dt);

            // Grinding on rail
            if (_isGrinding)
            {
                _grindCoinTimer += dt;
                if (_grindCoinTimer >= 0.14f)
                {
                    _grindCoinTimer = 0f;
                    GameManager.Instance?.AddCoin(1);
                }
                if (transform.position.z >= _grindEndZ)
                {
                    _isGrinding = false;
                    LaunchJump(9f);
                }
            }
            else if (_isAirborne)
            {
                _verticalVel -= 32f * dt;
                _verticalY += _verticalVel * dt;
                if (_trickSpinAngle > 0f)
                {
                    float spinStep = 540f * dt;
                    _trickSpinAngle = Mathf.Max(0f, _trickSpinAngle - spinStep);
                }

                if (_verticalY <= 0f)
                {
                    _verticalY = 0f;
                    _verticalVel = 0f;
                    _isAirborne = false;
                    AudioManager.Instance?.PlaySfx(SfxId.Land);

                    if (_tricksThisJump > 0)
                    {
                        if (_trickSpinAngle <= 35f)
                        {
                            // Perfect landing!
                            _boostTimer = 1.2f;
                            GameManager.Instance?.AddBonusScore(150 * _tricksThisJump, LocalizationManager.Get("perfect_land"));
                            HapticsHelper.VibrateLight();
                        }
                        else
                        {
                            // Missed landing = slight slowdown
                            _slowdownTimer = 0.6f;
                        }
                    }
                    _trickSpinAngle = 0f;
                    _tricksThisJump = 0;
                }
            }

            transform.position = new Vector3(_currentX, _verticalY, transform.position.z + dz);

            // Dynamic glide sound linked to speed
            AudioManager.Instance?.SetGlideVolume(_isAirborne ? 0.05f : Mathf.Lerp(0.18f, 0.65f, SpeedNormalized));

            // Turn swoosh on sharp lateral movement
            if (Mathf.Abs(_currentX - prevX) / dt > 12f && !_isAirborne && Time.frameCount % 18 == 0)
                AudioManager.Instance?.PlaySfx(SfxId.Turn, 0.45f);
        }

        private void UpdateVisualsAndVfx(float dt)
        {
            if (_invincibleTimer > 0f)
            {
                _invincibleTimer -= dt;
                _blinkTimer += dt * 18f;
                SetRenderersVisible(_invincibleTimer <= 0f || Mathf.Sin(_blinkTimer) > 0f);
            }

            // Realistic bank/lean + drift yaw + trick flip rotation
            float bank = Mathf.Clamp(-_lateralVel * 2.2f, -28f, 28f);
            float driftYaw = Mathf.Clamp(_lateralVel * 1.1f, -16f, 16f);
            float pitch = _isAirborne ? (_trickSpinAngle > 0f ? -_trickSpinAngle : Mathf.Clamp(-_verticalVel * 1.8f, -25f, 25f)) : 0f;
            visualRoot.localRotation = Quaternion.Euler(pitch, driftYaw, bank);

            if (snowSprayVfx != null)
            {
                var em = snowSprayVfx.emission;
                em.enabled = !_isAirborne;
            }
            if (rocketFlameVfx != null)
            {
                var em = rocketFlameVfx.emission;
                em.enabled = IsPowerActive(PowerUpType.Turbo) || _boostTimer > 0f;
            }
            if (shieldVfx != null)
            {
                shieldVfx.gameObject.SetActive(IsPowerActive(PowerUpType.Shield));
            }
        }

        private void SetRenderersVisible(bool visible)
        {
            if (_cachedRenderers == null) return;
            for (int i = 0; i < _cachedRenderers.Length; i++)
                if (_cachedRenderers[i] != null) _cachedRenderers[i].enabled = visible;
        }

        public void LaunchJump(float impulse = 13.5f)
        {
            _isAirborne = true;
            _isGrinding = false;
            _verticalVel = impulse;
            _tricksThisJump = 0;
            _trickSpinAngle = 0f;
            AudioManager.Instance?.PlaySfx(SfxId.Jump);
        }

        public void StartGrind(float railX, float endZ)
        {
            _isGrinding = true;
            _isAirborne = false;
            _targetX = railX;
            _currentX = railX;
            _verticalY = 1.05f;
            _grindEndZ = endZ;
            AudioManager.Instance?.PlaySfx(SfxId.Trick, 0.7f);
        }

        public void TryPerformTrick()
        {
            if (!_isAirborne || _trickSpinAngle > 40f) return;
            _trickSpinAngle = 360f;
            _tricksThisJump++;
            bool en = SaveSystem.Load().language == "en";
            int idx = (_tricksThisJump - 1) % TrickNamesFr.Length;
            string label = en ? TrickNamesEn[idx] : TrickNamesFr[idx];
            int pts = 200 * _tricksThisJump;
            AudioManager.Instance?.PlaySfx(SfxId.Trick);
            HapticsHelper.VibrateLight();
            OnTrickPerformed?.Invoke(label, pts);
        }

        public void HandleObstacleHit(GameObject obstacleObj, bool isRamp, bool isSpringboard, bool isRail, float railEndZ)
        {
            if (isRamp) { LaunchJump(13.5f); return; }
            if (isSpringboard) { LaunchJump(18.5f); return; }
            if (isRail) { StartGrind(obstacleObj.transform.position.x, railEndZ); return; }

            // Auto-jump power-up vaults safely over ground obstacles
            if (IsPowerActive(PowerUpType.AutoJump) && !_isAirborne)
            {
                LaunchJump(13f);
                return;
            }

            // Ghost passes right through
            if (IsPowerActive(PowerUpType.Ghost)) return;

            // Giant or Turbo smashes obstacles for bonus points!
            if (IsPowerActive(PowerUpType.Giant) || IsPowerActive(PowerUpType.Turbo))
            {
                PoolManager.Instance?.Despawn(obstacleObj);
                GameManager.Instance?.AddBonusScore(120, "SMASH!");
                AudioManager.Instance?.PlaySfx(SfxId.Crash, 0.5f);
                return;
            }

            if (_invincibleTimer > 0f) return;

            // Shield absorbs one hit cleanly
            if (IsPowerActive(PowerUpType.Shield))
            {
                _powerTimers[(int)PowerUpType.Shield] = 0f;
                _invincibleTimer = 1.2f;
                OnPowerUpChanged?.Invoke(PowerUpType.Shield, 0f);
                AudioManager.Instance?.PlaySfx(SfxId.Shield);
                PoolManager.Instance?.Despawn(obstacleObj);
                return;
            }

            // Standard hit: lose 1 heart, 1.5s invincibility, brief slowdown, shake & slow-mo
            _invincibleTimer = 1.5f;
            _slowdownTimer = 0.85f;
            AudioManager.Instance?.PlaySfx(SfxId.Crash);
            HapticsHelper.VibrateHeavy();
            OnPlayerHit?.Invoke();
        }

        public void TriggerNearMiss(int bonus)
        {
            AudioManager.Instance?.PlaySfx(SfxId.NearMiss);
            OnNearMiss?.Invoke(bonus);
        }
    }

    public static class HapticsHelper
    {
        public static void VibrateLight()
        {
            if (!SaveSystem.Load().vibrationEnabled) return;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }

        public static void VibrateHeavy() => VibrateLight();
    }
}
