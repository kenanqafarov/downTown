using UnityEngine;
using UnityEngine.InputSystem;

namespace DistopiaGames.Stillness
{
    public class FlashlightController : MonoBehaviour
    {
        [SerializeField] private Light spotLight;
        [SerializeField] private float maxBattery = 100f;
        [SerializeField] private float drainPerSec = 1.6f;
        [SerializeField] private float baseIntensity = 8f;

        public float Battery { get; private set; }
        public bool IsOn { get; private set; } = true;

        private void Awake()
        {
            Battery = maxBattery;
            if (spotLight == null)
            {
                spotLight = GetComponentInChildren<Light>();
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                return;
            }

            var kb = Keyboard.current;
            if (kb != null && kb.fKey.wasPressedThisFrame)
            {
                IsOn = !IsOn;
            }

            if (IsOn && Battery > 0f)
            {
                Battery = Mathf.Max(0f, Battery - drainPerSec * Time.deltaTime);
            }

            if (spotLight != null)
            {
                bool active = IsOn && Battery > 0f;
                spotLight.enabled = active;
                if (active)
                {
                    spotLight.intensity = Battery < 15f && Random.value < 0.15f ? baseIntensity * 0.25f : baseIntensity;
                }
            }
        }
    }
}
