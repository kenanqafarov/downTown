using UnityEngine;

namespace UltraRealism.Weather
{
    public enum WeatherState
    {
        Fog = 0,
        LightRain = 1,
        HeavyRain = 2,
        LightSnow = 3,
        Snowstorm = 4
    }

    [CreateAssetMenu(fileName = "WeatherProfile", menuName = "UltraRealism/Weather Profile")]
    public class WeatherProfileSO : ScriptableObject
    {
        public WeatherState state = WeatherState.Fog;
        [Range(0.01f, 0.12f)] public float fogDensity = 0.042f;
        public Color fogColor = new Color(0.239f, 0.322f, 0.376f);
        [Range(-0.5f, 0.8f)] public float exposureBias = 0.20f;
        [Range(0f, 1f)] public float wetness = 0.65f;
        [Range(0f, 1f)] public float rainIntensity = 0.0f;
        [Range(0f, 1f)] public float snowAmount = 0.0f;
        [Range(0f, 1f)] public float snowIntensity = 0.0f;
        [Range(0.15f, 1.0f)] public float surfaceFrictionScale = 0.70f;
        [Range(0f, 1f)] public float windStrength = 0.25f;
    }
}
