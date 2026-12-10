using DistopiaGames.Stillness;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DistopiaGames.Stillness.Vehicles
{
    /// <summary>
    /// Makes parked cars interactable props (toggle headlights, hood/trunk/door ajar state).
    /// Press E when looking near the car to cycle interaction.
    /// </summary>
    public class InteractableCarProp : MonoBehaviour
    {
        [SerializeField] private float interactRange = 3.2f;
        [SerializeField] private Light[] hazardLights;
        [SerializeField] private Transform doorPivot;
        [SerializeField] private Transform hoodPivot;
        [SerializeField] private Transform trunkPivot;

        private bool _lightsOn;
        private bool _doorOpen;
        private bool _hoodOpen;
        private bool _trunkOpen;
        private Transform _player;

        private void Start()
        {
            var pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) _player = pc.transform;
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || !kb.eKey.wasPressedThisFrame) return;
            if (_player == null)
            {
                var pc = FindFirstObjectByType<PlayerController>();
                if (pc != null) _player = pc.transform;
                if (_player == null) return;
            }

            if (Vector3.Distance(_player.position, transform.position) > interactRange) return;

            ToggleNextPart();
        }

        public void ToggleNextPart()
        {
            _lightsOn = !_lightsOn;
            if (hazardLights != null)
            {
                for (int i = 0; i < hazardLights.Length; i++)
                {
                    if (hazardLights[i] != null) hazardLights[i].enabled = _lightsOn;
                }
            }

            _doorOpen = !_doorOpen;
            if (doorPivot != null)
                doorPivot.localRotation = Quaternion.Euler(0f, _doorOpen ? -48f : 0f, 0f);

            if (hoodPivot != null)
            {
                _hoodOpen = !_hoodOpen;
                hoodPivot.localRotation = Quaternion.Euler(_hoodOpen ? -32f : 0f, 0f, 0f);
            }

            if (trunkPivot != null)
            {
                _trunkOpen = !_trunkOpen;
                trunkPivot.localRotation = Quaternion.Euler(_trunkOpen ? 40f : 0f, 0f, 0f);
            }
        }
    }
}
