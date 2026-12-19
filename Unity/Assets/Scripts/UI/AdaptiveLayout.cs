using UnityEngine;
using UnityEngine.UI;
using ArcticSledRush.Core;

namespace ArcticSledRush.UI
{
    /// <summary>Section 11.C: Dynamically switches CanvasScaler reference resolution between Portrait (1080x1920) and Landscape (1920x1080).</summary>
    [RequireComponent(typeof(CanvasScaler))]
    public class AdaptiveCanvasController : MonoBehaviour
    {
        private CanvasScaler _scaler;

        private void Awake()
        {
            _scaler = GetComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            Apply(Screen.width, Screen.height, Screen.safeArea);
        }

        private void OnEnable()
        {
            if (ResolutionManager.Instance != null)
                ResolutionManager.Instance.OnViewportChanged += Apply;
            Apply(Screen.width, Screen.height, Screen.safeArea);
        }

        private void OnDisable()
        {
            if (ResolutionManager.Instance != null)
                ResolutionManager.Instance.OnViewportChanged -= Apply;
        }

        private void Apply(int w, int h, Rect safe)
        {
            if (_scaler == null || w <= 0 || h <= 0) return;
            float aspect = (float)w / h;
            bool portrait = aspect < 1.0f;
            _scaler.referenceResolution = portrait ? new Vector2(1080f, 1920f) : new Vector2(1920f, 1080f);
            // Smooth match factor prevents over-scaling on tablets (4:3) & ultrawide (21:9)
            if (portrait)
                _scaler.matchWidthOrHeight = aspect > 0.65f ? 0.85f : 0.45f;
            else
                _scaler.matchWidthOrHeight = aspect > 1.9f ? 1.0f : 0.55f;
        }
    }

    /// <summary>Section 11.C: Constrains RectTransform inside Screen.safeArea (notches, Dynamic Island, home bar).</summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform _rt;

        private void Awake()
        {
            _rt = GetComponent<RectTransform>();
            Apply(Screen.width, Screen.height, Screen.safeArea);
        }

        private void OnEnable()
        {
            if (ResolutionManager.Instance != null)
                ResolutionManager.Instance.OnViewportChanged += Apply;
            Apply(Screen.width, Screen.height, Screen.safeArea);
        }

        private void OnDisable()
        {
            if (ResolutionManager.Instance != null)
                ResolutionManager.Instance.OnViewportChanged -= Apply;
        }

        private void Apply(int w, int h, Rect safe)
        {
            if (_rt == null || w <= 0 || h <= 0) return;
            Vector2 min = safe.position;
            Vector2 max = safe.position + safe.size;
            min.x = Mathf.Clamp01(min.x / w);
            min.y = Mathf.Clamp01(min.y / h);
            max.x = Mathf.Clamp01(max.x / w);
            max.y = Mathf.Clamp01(max.y / h);
            _rt.anchorMin = min;
            _rt.anchorMax = max;
            _rt.offsetMin = Vector2.zero;
            _rt.offsetMax = Vector2.zero;
        }
    }

    /// <summary>Section 11.C: Adapts grid columns (2-3 on portrait phone, 4-6 on tablet/desktop).</summary>
    [RequireComponent(typeof(GridLayoutGroup))]
    public class AdaptiveGridFitter : MonoBehaviour
    {
        private GridLayoutGroup _grid;

        private void Awake()
        {
            _grid = GetComponent<GridLayoutGroup>();
            Apply(Screen.width, Screen.height, Screen.safeArea);
        }

        private void OnEnable()
        {
            if (ResolutionManager.Instance != null)
                ResolutionManager.Instance.OnViewportChanged += Apply;
            Apply(Screen.width, Screen.height, Screen.safeArea);
        }

        private void OnDisable()
        {
            if (ResolutionManager.Instance != null)
                ResolutionManager.Instance.OnViewportChanged -= Apply;
        }

        private void Apply(int w, int h, Rect safe)
        {
            if (_grid == null || w <= 0 || h <= 0) return;
            float aspect = (float)w / h;
            _grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            if (aspect >= 1.5f) { _grid.constraintCount = 5; _grid.cellSize = new Vector2(210, 240); }
            else if (aspect >= 0.72f) { _grid.constraintCount = 4; _grid.cellSize = new Vector2(215, 250); }
            else { _grid.constraintCount = 2; _grid.cellSize = new Vector2(360, 320); }
        }
    }

    /// <summary>Elastic pop-in animation for panels and buttons (zero allocations).</summary>
    public class ElasticAppear : MonoBehaviour
    {
        private float _t;
        private void OnEnable()
        {
            _t = 0f;
            transform.localScale = Vector3.one * 0.7f;
        }

        private void Update()
        {
            if (_t >= 1f) return;
            _t = Mathf.Min(1f, _t + Time.unscaledDeltaTime * 4.2f);
            float s = 1f + Mathf.Sin(_t * Mathf.PI) * 0.08f * (1f - _t);
            transform.localScale = Vector3.one * Mathf.Lerp(0.7f, s, _t);
        }
    }
}
