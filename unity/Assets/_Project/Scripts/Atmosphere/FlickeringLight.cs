using UnityEngine;

namespace DistopiaGames.Stillness.Atmosphere
{
    /// <summary>
    /// Simulates realistic fluorescent/neon flicker and dying bulb stutters with zero per-frame allocations.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class FlickeringLight : MonoBehaviour
    {
        [SerializeField] private float minIntensity = 0.6f;
        [SerializeField] private float maxIntensity = 3.5f;
        [SerializeField] private float noiseSpeed = 11f;
        [SerializeField, Range(0f, 0.25f)] private float stutterChance = 0.04f;

        private Light _light;
        private float _seed;
        private float _stutterTimer;

        private void Awake()
        {
            _light = GetComponent<Light>();
            _seed = (transform.position.x * 13.7f + transform.position.z * 7.3f) % 100f;
        }

        private void Update()
        {
            if (_light == null) return;

            if (_stutterTimer > 0f)
            {
                _stutterTimer -= Time.deltaTime;
                _light.intensity = minIntensity * 0.25f;
                return;
            }

            if (Random.value < stutterChance * Time.deltaTime * 60f)
            {
                _stutterTimer = Random.Range(0.03f, 0.09f);
                return;
            }

            float n = Mathf.PerlinNoise(_seed, Time.time * noiseSpeed);
            _light.intensity = Mathf.Lerp(minIntensity, maxIntensity, n);
        }
    }
}
