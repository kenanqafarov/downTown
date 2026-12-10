using UnityEngine;

namespace UltraRealism.Weather
{
    /// <summary>
    /// Drives the 3D SNW.fbx mesh ParticleSystem with clamped random min/max flake sizes,
    /// smooth wind gusts, and camera-following bounds.
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public class SNW_FallingSnowController : MonoBehaviour
    {
        [Header("Snowflake Size Limits")]
        [SerializeField, Range(0.3f, 4.0f)] private float minFlakeSize = 0.85f;
        [SerializeField, Range(0.5f, 6.0f)] private float maxFlakeSize = 2.10f;
        [SerializeField] private float heightAboveCamera = 7.0f;

        [Header("Wind Gusts")]
        [SerializeField] private float baseWindX = 0.55f;
        [SerializeField] private float gustStrength = 0.45f;

        private ParticleSystem _ps;
        private ParticleSystem.VelocityOverLifetimeModule _vel;
        private Camera _cam;

        private void Awake()
        {
            _ps = GetComponent<ParticleSystem>();
            _vel = _ps.velocityOverLifetime;
            ApplySizeLimits();
        }

        private void OnValidate()
        {
            if (maxFlakeSize < minFlakeSize) maxFlakeSize = minFlakeSize;
            if (_ps == null) _ps = GetComponent<ParticleSystem>();
            if (_ps != null) ApplySizeLimits();
        }

        public void ApplySizeLimits()
        {
            if (_ps == null) return;
            var main = _ps.main;
            main.startSize = new ParticleSystem.MinMaxCurve(minFlakeSize, maxFlakeSize);
        }

        private void LateUpdate()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam != null)
            {
                Vector3 cp = _cam.transform.position;
                transform.position = new Vector3(cp.x, cp.y + heightAboveCamera, cp.z);
            }

            if (_ps != null && _vel.enabled)
            {
                float gust = Mathf.Sin(Time.time * 0.42f) * 0.65f + Mathf.Cos(Time.time * 0.95f) * 0.35f;
                float wx = baseWindX + gust * gustStrength;
                _vel.x = new ParticleSystem.MinMaxCurve(wx - 0.25f, wx + 0.30f);
            }
        }
    }
}
