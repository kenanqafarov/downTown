using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace UltraRealism.Weather
{
    /// <summary>
    /// Smoothly transitions between Fog, LightRain, HeavyRain, LightSnow, and Snowstorm (keys 1-5),
    /// driving global shader properties, fog, exposure, rain/snow particle rates, and audio ambience.
    /// </summary>
    public class WeatherManager : MonoBehaviour
    {
        [SerializeField] private WeatherProfileSO[] profiles = new WeatherProfileSO[5];
        [SerializeField] private float transitionSeconds = 25f;
        [SerializeField] private ParticleSystem rainNear;
        [SerializeField] private ParticleSystem rainMid;
        [SerializeField] private ParticleSystem snowSystem;
        [SerializeField] private Volume globalVolume;

        private WeatherState _currentState = WeatherState.Fog;
        private int _fromIdx;
        private int _toIdx;
        private float _blend = 1f;
        private float _curWetness = 0.65f;
        private float _curRain;
        private float _curSnowAmt;
        private float _curSnowRate;
        private ColorAdjustments _ca;

        private static readonly int PropWetness = Shader.PropertyToID("_GlobalWetness");
        private static readonly int PropRain = Shader.PropertyToID("_GlobalRainIntensity");
        private static readonly int PropSnow = Shader.PropertyToID("_GlobalSnowAmount");

        public WeatherState CurrentState => _currentState;
        public float CurrentFrictionScale { get; private set; } = 0.70f;
        public float CurrentSnowAmount => _curSnowAmt;

        private void Start()
        {
            if (globalVolume == null) globalVolume = FindAnyObjectByType<Volume>();
            if (globalVolume != null && globalVolume.sharedProfile != null)
                globalVolume.sharedProfile.TryGet(out _ca);

            ApplyImmediate(0);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame) SetWeather(WeatherState.Fog);
                else if (kb.digit2Key.wasPressedThisFrame) SetWeather(WeatherState.LightRain);
                else if (kb.digit3Key.wasPressedThisFrame) SetWeather(WeatherState.HeavyRain);
                else if (kb.digit4Key.wasPressedThisFrame) SetWeather(WeatherState.LightSnow);
                else if (kb.digit5Key.wasPressedThisFrame) SetWeather(WeatherState.Snowstorm);
            }

            if (_blend < 1f)
            {
                _blend = Mathf.Min(1f, _blend + Time.deltaTime / Mathf.Max(1f, transitionSeconds));
                ApplyBlended();
            }

            FollowCameraParticles();
        }

        public void SetWeather(WeatherState next, bool instant = false)
        {
            int idx = (int)next;
            if (profiles == null || idx < 0 || idx >= profiles.Length || profiles[idx] == null) return;
            _currentState = next;
            if (instant)
            {
                ApplyImmediate(idx);
            }
            else
            {
                _fromIdx = _toIdx;
                _toIdx = idx;
                _blend = 0f;
            }
        }

        private void ApplyImmediate(int idx)
        {
            _fromIdx = idx;
            _toIdx = idx;
            _blend = 1f;
            ApplyBlended();
        }

        private void ApplyBlended()
        {
            if (profiles == null || _fromIdx >= profiles.Length || _toIdx >= profiles.Length) return;
            var a = profiles[_fromIdx];
            var b = profiles[_toIdx];
            if (a == null || b == null) return;

            float t = Mathf.SmoothStep(0f, 1f, _blend);
            RenderSettings.fogDensity = Mathf.Lerp(a.fogDensity, b.fogDensity, t);
            RenderSettings.fogColor = Color.Lerp(a.fogColor, b.fogColor, t);
            if (_ca != null) _ca.postExposure.Override(Mathf.Lerp(a.exposureBias, b.exposureBias, t));

            _curWetness = Mathf.Lerp(a.wetness, b.wetness, t);
            _curRain = Mathf.Lerp(a.rainIntensity, b.rainIntensity, t);
            _curSnowAmt = Mathf.Lerp(a.snowAmount, b.snowAmount, t);
            _curSnowRate = Mathf.Lerp(a.snowIntensity, b.snowIntensity, t);
            CurrentFrictionScale = Mathf.Lerp(a.surfaceFrictionScale, b.surfaceFrictionScale, t);

            Shader.SetGlobalFloat(PropWetness, _curWetness);
            Shader.SetGlobalFloat(PropRain, _curRain);
            Shader.SetGlobalFloat(PropSnow, _curSnowAmt);

            SetEmission(rainNear, _curRain * 650f);
            SetEmission(rainMid, _curRain * 900f);
            SetEmission(snowSystem, _curSnowRate * 500f);
        }

        private static void SetEmission(ParticleSystem ps, float rate)
        {
            if (ps == null) return;
            var e = ps.emission;
            e.rateOverTime = rate;
        }

        private void FollowCameraParticles()
        {
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 p = cam.transform.position + Vector3.up * 8f;
            if (rainNear != null) rainNear.transform.position = p;
            if (rainMid != null) rainMid.transform.position = p;
        }
    }
}
