using UnityEngine;

namespace UltraRealism.Atmosphere
{
    /// <summary>
    /// Drives subtle 80-150ms neon dips (~every 40s) and slight dim buzz on E/L tubes.
    /// </summary>
    public class NeonSignFlicker : MonoBehaviour
    {
        [SerializeField] private Light neonLight;
        [SerializeField] private Renderer[] dimTubeRenderers;
        [SerializeField] private float baseIntensity = 34f;

        private float _nextDipTimer = 18f;
        private float _dipRemaining;
        private MaterialPropertyBlock _mpb;

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
        }

        private void Update()
        {
            _nextDipTimer -= Time.deltaTime;
            if (_nextDipTimer <= 0f)
            {
                _dipRemaining = Random.Range(0.08f, 0.15f);
                _nextDipTimer = Random.Range(32f, 48f);
            }

            float mult = 1.0f;
            if (_dipRemaining > 0f)
            {
                _dipRemaining -= Time.deltaTime;
                mult = 0.28f;
            }
            else
            {
                mult = 0.96f + Mathf.Sin(Time.time * 47f) * 0.04f;
            }

            if (neonLight != null)
                neonLight.intensity = baseIntensity * mult;

            if (dimTubeRenderers != null)
            {
                if (_mpb == null) _mpb = new MaterialPropertyBlock();
                float eMult = mult * (0.78f + Mathf.Sin(Time.time * 62f) * 0.06f);
                Color col = new Color(1.0f, 0.29f, 0.36f) * (4.2f * eMult);
                for (int i = 0; i < dimTubeRenderers.Length; i++)
                {
                    if (dimTubeRenderers[i] == null) continue;
                    dimTubeRenderers[i].GetPropertyBlock(_mpb);
                    _mpb.SetColor("_BaseColor", col);
                    dimTubeRenderers[i].SetPropertyBlock(_mpb);
                }
            }
        }
    }
}
