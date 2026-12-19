using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ArcticSledRush.Core
{
    public enum QualityTier { Auto = 0, Low = 1, Medium = 2, High = 3 }

    /// <summary>
    /// Section 11: Perfect sharpness on all screens, capped DPR, dynamic resolution scaling (50-58 FPS),
    /// instant portrait/landscape & resize recalculation without breaking gameplay.
    /// </summary>
    public class ResolutionManager : MonoBehaviour
    {
        public static ResolutionManager Instance { get; private set; }

        public event Action<int, int, Rect> OnViewportChanged;

        public float CurrentRenderScale { get; private set; } = 1.0f;
        public float SmoothedFps { get; private set; } = 60f;
        public QualityTier ActiveTier { get; private set; } = QualityTier.High;
        public bool IsAirborneOrImpact { get; set; }

        private int _lastWidth;
        private int _lastHeight;
        private Rect _lastSafeArea;
        private float _lowFpsTimer;
        private float _highFpsTimer;
        private float _targetBaseScale = 1.0f;
        private float _fpsAccum;
        private int _fpsFrames;
        private float _fpsTimer;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            // Let browser drive frame rate on WebGL; 60 FPS on mobile
#if UNITY_WEBGL && !UNITY_EDITOR
            Application.targetFrameRate = -1;
#else
            Application.targetFrameRate = 60;
#endif
            QualitySettings.vSyncCount = 0;
            Screen.orientation = ScreenOrientation.AutoRotation;
            Screen.autorotateToPortrait = true;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;

            _lastWidth = Screen.width;
            _lastHeight = Screen.height;
            _lastSafeArea = Screen.safeArea;

            ApplyQualityTier(QualityTier.Auto);
        }

        public void ApplyQualityTier(QualityTier requested)
        {
            QualityTier effective = requested;
            if (requested == QualityTier.Auto)
            {
                bool isMobile = Application.isMobilePlatform || SystemInfo.deviceType == DeviceType.Handheld;
                int mem = SystemInfo.systemMemorySize;
                if (isMobile && mem > 0 && mem < 3500) effective = QualityTier.Low;
                else if (isMobile) effective = QualityTier.Medium;
                else effective = QualityTier.High;
            }

            ActiveTier = effective;
            _targetBaseScale = effective == QualityTier.Low ? 0.6f : (effective == QualityTier.Medium ? 0.8f : 1.0f);
            CurrentRenderScale = ComputeCappedScale(_targetBaseScale);

            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
            {
                urp.renderScale = CurrentRenderScale;
                bool isMobile = Application.isMobilePlatform;
                urp.msaaSampleCount = effective == QualityTier.Low ? 1 : (isMobile ? 2 : 4);
                urp.shadowDistance = effective == QualityTier.Low ? 35f : (effective == QualityTier.Medium ? 65f : 95f);
            }

            OnViewportChanged?.Invoke(Screen.width, Screen.height, Screen.safeArea);
        }

        private float ComputeCappedScale(float desiredScale)
        {
            int maxSide = Mathf.Max(Screen.width, Screen.height);
            int limit = Application.isMobilePlatform ? 2560 : 3840;
            float cap = maxSide > limit ? (float)limit / maxSide : 1.0f;
            return Mathf.Clamp(desiredScale * cap, 0.5f, 1.0f);
        }

        private void Update()
        {
            // Detect live resize, browser zoom, or device rotation
            if (Screen.width != _lastWidth || Screen.height != _lastHeight || Screen.safeArea != _lastSafeArea)
            {
                _lastWidth = Screen.width;
                _lastHeight = Screen.height;
                _lastSafeArea = Screen.safeArea;
                ApplyRenderScale(ComputeCappedScale(CurrentRenderScale));
                OnViewportChanged?.Invoke(_lastWidth, _lastHeight, _lastSafeArea);
            }

            // Zero-alloc smoothed FPS sampling
            float dt = Time.unscaledDeltaTime;
            if (dt > 0.0001f && dt < 0.5f)
            {
                _fpsAccum += 1f / dt;
                _fpsFrames++;
                _fpsTimer += dt;
                if (_fpsTimer >= 0.5f)
                {
                    SmoothedFps = _fpsAccum / _fpsFrames;
                    _fpsAccum = 0f;
                    _fpsFrames = 0;
                    _fpsTimer = 0f;

                    // Dynamic resolution scaling (never during jump or impact!)
                    if (!IsAirborneOrImpact)
                    {
                        if (SmoothedFps < 50f)
                        {
                            _lowFpsTimer += 0.5f;
                            _highFpsTimer = 0f;
                            if (_lowFpsTimer >= 2.0f)
                            {
                                _lowFpsTimer = 0f;
                                ApplyRenderScale(Mathf.Max(0.5f, CurrentRenderScale - 0.1f));
                            }
                        }
                        else if (SmoothedFps > 58f && CurrentRenderScale < ComputeCappedScale(_targetBaseScale) - 0.02f)
                        {
                            _highFpsTimer += 0.5f;
                            _lowFpsTimer = 0f;
                            if (_highFpsTimer >= 3.0f)
                            {
                                _highFpsTimer = 0f;
                                ApplyRenderScale(Mathf.Min(ComputeCappedScale(_targetBaseScale), CurrentRenderScale + 0.1f));
                            }
                        }
                        else
                        {
                            _lowFpsTimer = 0f;
                            _highFpsTimer = 0f;
                        }
                    }
                }
            }
        }

        private void ApplyRenderScale(float scale)
        {
            scale = Mathf.Clamp(scale, 0.5f, 1.0f);
            if (Mathf.Abs(scale - CurrentRenderScale) < 0.01f) return;
            CurrentRenderScale = scale;
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null) urp.renderScale = CurrentRenderScale;
        }
    }
}
