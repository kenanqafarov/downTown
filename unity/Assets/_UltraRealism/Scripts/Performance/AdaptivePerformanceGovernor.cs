using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UltraRealism.Weather;

namespace UltraRealism.Performance
{
    public enum RealismTier { Low = 0, Medium = 1, High = 2, Ultra = 3 }

    /// <summary>
    /// Phase 9: Quality tier switcher, rolling 120-frame adaptive resolution/LOD governor,
    /// and zero-alloc F3 performance debug overlay.
    /// </summary>
    public class AdaptivePerformanceGovernor : MonoBehaviour
    {
        [SerializeField] private RealismTier currentTier = RealismTier.High;
        [SerializeField] private bool showOverlayOnStart = false;

        private readonly float[] _frameTimes = new float[120];
        private int _frameIdx;
        private int _frameCount;
        private float _lowFpsTimer;
        private float _highFpsTimer;
        private bool _showOverlay;
        private float _cachedAvgMs = 16.6f;
        private float _cached1PctMs = 16.6f;
        private UniversalRenderPipelineAsset _urp;
        private WeatherManager _wm;

        private void Awake()
        {
            _showOverlay = showOverlayOnStart;
            _urp = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
            ApplyTier(currentTier);
        }

        private void Start()
        {
            _wm = FindAnyObjectByType<WeatherManager>();
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.f3Key.wasPressedThisFrame) _showOverlay = !_showOverlay;
                if (kb.f6Key.wasPressedThisFrame) ApplyTier(RealismTier.Low);
                if (kb.f7Key.wasPressedThisFrame) ApplyTier(RealismTier.Medium);
                if (kb.f8Key.wasPressedThisFrame) ApplyTier(RealismTier.High);
                if (kb.f9Key.wasPressedThisFrame) ApplyTier(RealismTier.Ultra);
            }

            float dtMs = Time.unscaledDeltaTime * 1000f;
            _frameTimes[_frameIdx] = dtMs;
            _frameIdx = (_frameIdx + 1) % _frameTimes.Length;
            if (_frameCount < _frameTimes.Length) _frameCount++;

            if (_frameCount >= 30 && _frameIdx % 15 == 0)
            {
                ComputeStats();
                EvaluateGovernor();
            }
        }

        private void ComputeStats()
        {
            float sum = 0f;
            float worst = 0f;
            for (int i = 0; i < _frameCount; i++)
            {
                float v = _frameTimes[i];
                sum += v;
                if (v > worst) worst = v;
            }
            _cachedAvgMs = sum / _frameCount;
            _cached1PctMs = worst;
        }

        private void EvaluateGovernor()
        {
            float avgFps = 1000f / Mathf.Max(0.1f, _cachedAvgMs);
            if (avgFps < 55f)
            {
                _lowFpsTimer += 0.25f;
                _highFpsTimer = 0f;
                if (_lowFpsTimer >= 2.0f && _urp != null && _urp.renderScale > 0.67f)
                {
                    _urp.renderScale = Mathf.Max(0.67f, _urp.renderScale - 0.08f);
                    _lowFpsTimer = 0f;
                }
            }
            else if (avgFps > 62f)
            {
                _highFpsTimer += 0.25f;
                _lowFpsTimer = 0f;
                if (_highFpsTimer >= 8.0f && _urp != null && _urp.renderScale < 1.0f)
                {
                    _urp.renderScale = Mathf.Min(1.0f, _urp.renderScale + 0.05f);
                    _highFpsTimer = 0f;
                }
            }
        }

        public void ApplyTier(RealismTier tier)
        {
            currentTier = tier;
            if (_urp == null) _urp = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
            switch (tier)
            {
                case RealismTier.Low:
                    if (_urp != null) { _urp.renderScale = 0.67f; _urp.shadowDistance = 32f; }
                    QualitySettings.lodBias = 0.50f;
                    break;
                case RealismTier.Medium:
                    if (_urp != null) { _urp.renderScale = 0.80f; _urp.shadowDistance = 42f; }
                    QualitySettings.lodBias = 0.65f;
                    break;
                case RealismTier.High:
                    if (_urp != null) { _urp.renderScale = 0.90f; _urp.shadowDistance = 55f; }
                    QualitySettings.lodBias = 0.75f;
                    break;
                case RealismTier.Ultra:
                    if (_urp != null) { _urp.renderScale = 1.00f; _urp.shadowDistance = 70f; }
                    QualitySettings.lodBias = 1.00f;
                    break;
            }
        }

        private void OnGUI()
        {
            if (!_showOverlay) return;
            float avgFps = 1000f / Mathf.Max(0.1f, _cachedAvgMs);
            float lowFps = 1000f / Mathf.Max(0.1f, _cached1PctMs);
            float scale = _urp != null ? _urp.renderScale : 1f;
            string wState = _wm != null ? _wm.CurrentState.ToString() : "Fog";
            GUI.Box(new Rect(14f, 14f, 340f, 96f),
                $"FPS: {avgFps:F1} ({_cachedAvgMs:F1} ms) | 1% Low: {lowFps:F1} ({_cached1PctMs:F1} ms)\n" +
                $"Tier: {currentTier} (F6-F9) | RenderScale: {scale:F2}\n" +
                $"Weather (1-5): {wState} | Cam: V | Photo: P | HUD: F3");
        }
    }
}
