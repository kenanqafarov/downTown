using DistopiaGames.Stillness.Core;
using UnityEngine;

namespace DistopiaGames.Stillness.Player
{
    /// <summary>
    /// Simulates hypothermia / body temperature affected by shelter, shivering, and breath vapor.
    /// </summary>
    public class ColdSurvivalSystem : MonoBehaviour
    {
        [SerializeField] private SurvivalSettingsSO settings;
        [SerializeField] private ParticleSystem breathVapor;

        public float BodyTemperature { get; private set; } = 37.0f;
        public bool IsSheltered { get; private set; }
        public bool IsShivering => settings != null && BodyTemperature <= settings.shiverThresholdTemp;

        private void Awake()
        {
            if (settings != null) BodyTemperature = settings.maxBodyTemp;
            if (breathVapor == null)
            {
                var t = transform.Find("BreathVapor");
                if (t != null) breathVapor = t.GetComponent<ParticleSystem>();
            }
        }

        private void Update()
        {
            if (settings == null) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            // Roof overhead = sheltered from wind & snow
            IsSheltered = Physics.Raycast(transform.position + Vector3.up * 1.4f, Vector3.up, 5.5f);

            float delta = IsSheltered ? settings.shelterWarmPerSec : -settings.coldDrainPerSec;
            BodyTemperature = Mathf.Clamp(BodyTemperature + delta * Time.deltaTime, settings.minBodyTemp, settings.maxBodyTemp);

            if (breathVapor != null)
            {
                var em = breathVapor.emission;
                em.rateOverTime = IsShivering ? 11f : 5f;
            }
        }

        public void SetTemperature(float temp)
        {
            BodyTemperature = settings != null
                ? Mathf.Clamp(temp, settings.minBodyTemp, settings.maxBodyTemp)
                : temp;
        }
    }
}
