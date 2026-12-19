using UnityEngine;
using ArcticSledRush.Core;

namespace ArcticSledRush.Gameplay
{
    public enum CameraMode { Menu3D, Shop3D, Gameplay }

    /// <summary>
    /// Section 8 & 11.D: Smooth follow camera with aspect-ratio-adaptive FOV & framing
    /// (player in lower third on portrait, controlled horizontal FOV on ultrawide, dynamic speed FOV,
    /// jump zoom, controlled screen shake, 0.3s impact slow-motion).
    /// </summary>
    public class AdaptiveCameraController : MonoBehaviour
    {
        public Transform target;
        public CameraMode mode = CameraMode.Menu3D;

        [Header("Follow Offsets")]
        public Vector3 portraitOffset = new Vector3(0f, 5.4f, -8.8f);
        public Vector3 landscapeOffset = new Vector3(0f, 4.4f, -7.8f);
        public float followSmooth = 10f;
        public float lookAheadZ = 14f;

        private Camera _cam;
        private float _shakeTime;
        private float _shakeAmp;
        private float _slowMoTimer;
        private float _shopOrbitAngle;
        private float _currentFov = 62f;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            if (_cam == null) _cam = Camera.main;
        }

        private void OnEnable()
        {
            if (ResolutionManager.Instance != null)
                ResolutionManager.Instance.OnViewportChanged += HandleViewportChanged;
        }

        private void OnDisable()
        {
            if (ResolutionManager.Instance != null)
                ResolutionManager.Instance.OnViewportChanged -= HandleViewportChanged;
        }

        private void HandleViewportChanged(int w, int h, Rect safe)
        {
            // Immediate snap of FOV so rotation never distorts framing
            UpdateCameraPose(1f);
        }

        public void TriggerShake(float amplitude, float duration)
        {
            _shakeAmp = Mathf.Max(_shakeAmp, amplitude);
            _shakeTime = Mathf.Max(_shakeTime, duration);
        }

        public void TriggerImpactSlowMo(float duration = 0.3f)
        {
            _slowMoTimer = duration;
            Time.timeScale = 0.35f;
        }

        private void LateUpdate()
        {
            if (_slowMoTimer > 0f)
            {
                _slowMoTimer -= Time.unscaledDeltaTime;
                if (_slowMoTimer <= 0f)
                {
                    if (GameManager.Instance == null || GameManager.Instance.State == GameState.Playing)
                        Time.timeScale = 1f;
                }
            }

            UpdateCameraPose(Time.unscaledDeltaTime);
        }

        private void UpdateCameraPose(float dt)
        {
            if (target == null || _cam == null) return;

            float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            bool isPortrait = aspect < 1.0f;

            if (mode == CameraMode.Menu3D)
            {
                Vector3 menuPos = target.position + (isPortrait ? new Vector3(2.2f, 2.3f, 5.2f) : new Vector3(3.0f, 2.0f, 4.6f));
                transform.position = Vector3.Lerp(transform.position, menuPos, Mathf.Clamp01(dt * 6f));
                Vector3 lookPt = target.position + new Vector3(isPortrait ? 0f : -1.1f, 0.9f, 0f);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookPt - transform.position), Mathf.Clamp01(dt * 6f));
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, isPortrait ? 52f : 44f, Mathf.Clamp01(dt * 6f));
                return;
            }

            if (mode == CameraMode.Shop3D)
            {
                _shopOrbitAngle += dt * 32f;
                float rad = _shopOrbitAngle * Mathf.Deg2Rad;
                float dist = isPortrait ? 4.8f : 4.2f;
                Vector3 shopPos = target.position + new Vector3(Mathf.Sin(rad) * dist, 1.9f, Mathf.Cos(rad) * dist);
                transform.position = Vector3.Lerp(transform.position, shopPos, Mathf.Clamp01(dt * 8f));
                transform.LookAt(target.position + Vector3.up * 0.85f);
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, 45f, Mathf.Clamp01(dt * 8f));
                return;
            }

            // Gameplay adaptive framing (equal visibility across 9:20 phone, 4:3 iPad, 16:9 & 21:9 PC)
            float tWide = Mathf.InverseLerp(0.45f, 1.8f, aspect);
            Vector3 baseOff = Vector3.Lerp(portraitOffset, landscapeOffset, tWide);
            if (aspect < 0.56f) baseOff.z -= 1.2f; // Tall narrow phones keep full track width in view

            var sled = target.GetComponent<SledController>();
            float speedNorm = sled != null ? sled.SpeedNormalized : 0f;
            bool isTurbo = sled != null && sled.IsPowerActive(ArcticSledRush.Data.PowerUpType.Turbo);
            float airHeight = sled != null ? Mathf.Max(0f, sled.AirHeight) : 0f;

            // Jump zoom-out slightly so player sees landing zone clearly
            Vector3 desiredPos = target.position + baseOff + new Vector3(0f, airHeight * 0.35f, -airHeight * 0.55f);
            desiredPos.x = Mathf.Lerp(transform.position.x, target.position.x * 0.68f, Mathf.Clamp01(dt * 9f));
            desiredPos.y = Mathf.Lerp(transform.position.y, desiredPos.y, Mathf.Clamp01(dt * followSmooth));
            desiredPos.z = target.position.z + baseOff.z - airHeight * 0.45f;

            // Controlled camera shake
            if (_shakeTime > 0f)
            {
                _shakeTime -= dt;
                desiredPos += Random.insideUnitSphere * _shakeAmp;
                _shakeAmp = Mathf.Lerp(_shakeAmp, 0f, Mathf.Clamp01(dt * 8f));
            }

            transform.position = desiredPos;

            // Look ahead (slightly higher in portrait so player sits in lower third of screen)
            float portraitLookUp = isPortrait ? 1.4f : 0.6f;
            Vector3 lookTarget = new Vector3(target.position.x * 0.4f, target.position.y + portraitLookUp, target.position.z + lookAheadZ);
            transform.LookAt(lookTarget);

            // Adaptive vertical FOV: wider on narrow portrait, clamped on 21:9 ultrawide to prevent fisheye
            float baseFov = isPortrait ? Mathf.Lerp(74f, 64f, Mathf.InverseLerp(0.45f, 0.85f, aspect))
                                       : Mathf.Lerp(60f, 52f, Mathf.InverseLerp(1.0f, 2.4f, aspect));
            float speedKick = speedNorm * 10f + (isTurbo ? 9f : 0f);
            _currentFov = Mathf.Lerp(_currentFov, baseFov + speedKick, Mathf.Clamp01(dt * 6f));
            _cam.fieldOfView = _currentFov;
        }
    }
}
