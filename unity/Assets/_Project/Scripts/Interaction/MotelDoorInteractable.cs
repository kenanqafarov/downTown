using DistopiaGames.Stillness;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DistopiaGames.Stillness.Interaction
{
    /// <summary>
    /// Allows the player to open/close the motel/house door with E and walk inside.
    /// Rotates prefab door parts directly around the hinge point without needing reparenting.
    /// </summary>
    public class MotelDoorInteractable : MonoBehaviour
    {
        [SerializeField] private float interactRange = 3.2f;
        [SerializeField] private float openAngle = 92f;
        [SerializeField] private float swingSpeed = 240f;
        [SerializeField] private Vector3 hingeWorldPos = new Vector3(-7.10f, 0.25f, -3.78f);
        [SerializeField] private Transform[] doorParts;
        [SerializeField] private Collider[] doorColliders;

        private bool _isOpen;
        private bool _inRange;
        private float _currentAngle;
        private Transform _player;

        private void Start()
        {
            var pc = FindAnyObjectByType<PlayerController>();
            if (pc != null) _player = pc.transform;
        }

        private void Update()
        {
            if (_player == null)
            {
                var pc = FindAnyObjectByType<PlayerController>();
                if (pc != null) _player = pc.transform;
            }

            _inRange = _player != null && Vector3.Distance(_player.position, transform.position) <= interactRange;

            var kb = Keyboard.current;
            if (_inRange && kb != null && kb.eKey.wasPressedThisFrame)
            {
                ToggleDoor();
            }

            float target = _isOpen ? openAngle : 0f;
            if (!Mathf.Approximately(_currentAngle, target))
            {
                float nextAngle = Mathf.MoveTowards(_currentAngle, target, swingSpeed * Time.deltaTime);
                float delta = nextAngle - _currentAngle;
                _currentAngle = nextAngle;

                if (doorParts != null && Mathf.Abs(delta) > 0.0001f)
                {
                    for (int i = 0; i < doorParts.Length; i++)
                    {
                        if (doorParts[i] != null)
                            doorParts[i].RotateAround(hingeWorldPos, Vector3.up, delta);
                    }
                }
            }
        }

        public void ToggleDoor()
        {
            _isOpen = !_isOpen;
            if (doorColliders != null)
            {
                for (int i = 0; i < doorColliders.Length; i++)
                {
                    if (doorColliders[i] != null)
                        doorColliders[i].enabled = !_isOpen;
                }
            }
        }

        private void OnGUI()
        {
            // Prompt hidden for clean video capture
        }
    }
}
