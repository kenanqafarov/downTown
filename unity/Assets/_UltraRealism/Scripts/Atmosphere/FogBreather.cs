using UnityEngine;

namespace UltraRealism.Atmosphere
{
    /// <summary>
    /// Gently breathes RenderSettings.fogDensity by +/-15% over a 90s cycle
    /// to keep the mist feeling alive without per-frame allocations.
    /// </summary>
    public class FogBreather : MonoBehaviour
    {
        [SerializeField] private float baseDensity = 0.042f;
        [SerializeField] private float breathAmplitude = 0.15f;
        [SerializeField] private float cycleSeconds = 90f;

        private void Update()
        {
            float wave = Mathf.Sin((Time.time / cycleSeconds) * Mathf.PI * 2f);
            RenderSettings.fogDensity = baseDensity * (1f + wave * breathAmplitude);
        }
    }
}
