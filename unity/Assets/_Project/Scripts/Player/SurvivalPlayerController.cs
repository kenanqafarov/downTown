using DistopiaGames.Stillness.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DistopiaGames.Stillness.Player
{
    public enum SurfaceKind { Snow, Asphalt, Ice, Wood, Metal }

    /// <summary>
    /// Tracks crouch, lean, surface friction (deep snow vs ice), and camera head-bob inertia.
    /// </summary>
    public class SurvivalPlayerController : MonoBehaviour
    {
        [SerializeField] private SurvivalSettingsSO settings;
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private float crouchHeight = 1.15f;
        [SerializeField] private float standHeight = 1.74f;
        [SerializeField] private float leanAngle = 12f;

        private CharacterController _cc;
        private PlayerController _basePlayer;
        private Vector3 _iceVelocity;
        private float _bobTimer;
        private float _currentLean;

        public bool IsCrouching { get; private set; }
        public SurfaceKind CurrentSurface { get; private set; } = SurfaceKind.Snow;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _basePlayer = GetComponent<PlayerController>();
            if (cameraPivot == null && Camera.main != null) cameraPivot = Camera.main.transform;
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.cKey.wasPressedThisFrame)
            {
                IsCrouching = !IsCrouching;
                if (_cc != null)
                {
                    _cc.height = IsCrouching ? crouchHeight : standHeight;
                    _cc.center = new Vector3(0f, _cc.height * 0.5f, 0f);
                }
            }

            DetectSurface();
            ApplyIceSlipAndDeepSnow();
            ApplyLeanAndHeadBob(kb);
        }

        private void DetectSurface()
        {
            if (!Physics.Raycast(transform.position + Vector3.up * 0.4f, Vector3.down, out RaycastHit hit, 1.5f))
            {
                CurrentSurface = SurfaceKind.Snow;
                return;
            }
            string n = hit.collider.gameObject.name.ToLowerInvariant();
            if (n.Contains("street")) CurrentSurface = SurfaceKind.Asphalt;
            else if (n.Contains("creek") || n.Contains("ice")) CurrentSurface = SurfaceKind.Ice;
            else if (n.Contains("wood") || n.Contains("porch") || n.Contains("bridge")) CurrentSurface = SurfaceKind.Wood;
            else CurrentSurface = SurfaceKind.Snow;
        }

        private void ApplyIceSlipAndDeepSnow()
        {
            if (_cc == null || _basePlayer == null || settings == null) return;
            if (CurrentSurface == SurfaceKind.Ice && _basePlayer.IsMoving)
            {
                _iceVelocity = Vector3.Lerp(_iceVelocity, transform.forward * 1.4f, Time.deltaTime * 2f);
            }
            else
            {
                _iceVelocity = Vector3.MoveTowards(_iceVelocity, Vector3.zero, settings.iceSlideDamping * Time.deltaTime);
            }

            if (_iceVelocity.sqrMagnitude > 0.001f)
            {
                _cc.Move(_iceVelocity * Time.deltaTime);
            }
        }

        private void ApplyLeanAndHeadBob(Keyboard kb)
        {
            if (cameraPivot == null) return;
            float targetLean = 0f;
            if (kb != null)
            {
                if (kb.qKey.isPressed) targetLean = leanAngle;
                else if (kb.eKey.isPressed) targetLean = -leanAngle;
            }
            _currentLean = Mathf.Lerp(_currentLean, targetLean, Time.deltaTime * 10f);

            if (_basePlayer != null && _basePlayer.IsMoving)
            {
                _bobTimer += Time.deltaTime * (_basePlayer.IsSprinting ? 12f : 7.5f);
            }
        }
    }
}
