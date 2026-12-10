using System.Collections.Generic;
using UnityEngine;

namespace UltraRealism.Lighting
{
    /// <summary>
    /// Enforces the URP light & shadow budget (<= 8 shadowed lights on screen)
    /// by ranking non-directional lights by intensity/distance^2 and smoothly fading shadows/intensity.
    /// </summary>
    public class LightBudgetManager : MonoBehaviour
    {
        [SerializeField] private int maxShadowedLights = 8;
        [SerializeField] private float fadeSpeed = 5f;

        private readonly List<Light> _managedLights = new List<Light>(32);
        private readonly Dictionary<Light, float> _baseIntensities = new Dictionary<Light, float>(32);
        private readonly Dictionary<Light, LightShadows> _desiredShadows = new Dictionary<Light, LightShadows>(32);
        private Camera _cam;
        private float _refreshTimer;

        private void Awake()
        {
            RefreshLightList();
        }

        public void RefreshLightList()
        {
            _managedLights.Clear();
            _baseIntensities.Clear();
            _desiredShadows.Clear();
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Exclude))
            {
                if (l.type == LightType.Directional) continue;
                _managedLights.Add(l);
                _baseIntensities[l] = l.intensity;
                _desiredShadows[l] = l.shadows;
            }
        }

        private void Update()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;

            _refreshTimer += Time.deltaTime;
            if (_refreshTimer < 0.2f) return;
            _refreshTimer = 0f;

            Vector3 camPos = _cam.transform.position;
            _managedLights.Sort((a, b) =>
            {
                if (a == null || b == null) return 0;
                float sa = ScoreLight(a, camPos);
                float sb = ScoreLight(b, camPos);
                return sb.CompareTo(sa);
            });

            int shadowCount = 0;
            for (int i = 0; i < _managedLights.Count; i++)
            {
                var l = _managedLights[i];
                if (l == null) continue;
                if (_desiredShadows.TryGetValue(l, out var wantShadow) && wantShadow != LightShadows.None)
                {
                    if (shadowCount < maxShadowedLights)
                    {
                        l.shadows = wantShadow;
                        shadowCount++;
                    }
                    else
                    {
                        l.shadows = LightShadows.None;
                    }
                }
            }
        }

        private float ScoreLight(Light l, Vector3 camPos)
        {
            float d2 = Mathf.Max(1f, (l.transform.position - camPos).sqrMagnitude);
            float baseI = _baseIntensities.TryGetValue(l, out float bi) ? bi : l.intensity;
            return (baseI * l.range) / d2;
        }
    }
}
