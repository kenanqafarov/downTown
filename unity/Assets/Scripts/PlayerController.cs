using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DistopiaGames.Stillness
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float walkSpeed = 3.8f;
        [SerializeField] private float sprintSpeed = 6.5f;
        [SerializeField] private float acceleration = 14f;
        [SerializeField] private float deceleration = 11f;
        [SerializeField] private float gravity = -18f;
        [SerializeField] private float turnSpeed = 8.5f;
        [SerializeField] private float movingThreshold = 0.1f;

        [Header("Stats")]
        [SerializeField] private int maxHealth = 100;
        [SerializeField] private float maxStamina = 100f;
        [SerializeField] private float staminaDrainPerSec = 28f;
        [SerializeField] private float staminaRegenPerSec = 18f;
        [SerializeField] private float invulnDuration = 1.2f;

        [Header("References")]
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private Animator animator;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");

        private CharacterController _controller;
        private Vector3 _currentHorizontalVel;
        private float _verticalVelocity;
        private float _invulnTimer;

        public int Health { get; private set; }
        public float Stamina { get; private set; }
        public bool IsMoving { get; private set; }
        public float CurrentSpeed { get; private set; }
        public bool IsSprinting { get; private set; }

        public event Action<int, int> OnHealthChanged;
        public event Action OnPlayerDied;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            Health = maxHealth;
            Stamina = maxStamina;
        }

        private void Start()
        {
            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                IsMoving = false;
                CurrentSpeed = 0f;
                IsSprinting = false;
                return;
            }

            if (_invulnTimer > 0f)
            {
                _invulnTimer = Mathf.Max(0f, _invulnTimer - Time.deltaTime);
            }

            Vector2 moveInput = ReadMoveInput();
            bool hasInput = moveInput.sqrMagnitude > 0.01f;

            var kb = Keyboard.current;
            bool wantsSprint = hasInput && kb != null && kb.leftShiftKey.isPressed && Stamina > 1f;
            float speed = wantsSprint ? sprintSpeed : walkSpeed;

            if (wantsSprint)
            {
                Stamina = Mathf.Max(0f, Stamina - staminaDrainPerSec * Time.deltaTime);
            }
            else
            {
                Stamina = Mathf.Min(maxStamina, Stamina + staminaRegenPerSec * Time.deltaTime);
            }

            Vector3 targetHorizontal = Vector3.zero;
            if (hasInput)
            {
                Vector3 camForward = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
                Vector3 camRight = cameraTransform != null ? cameraTransform.right : Vector3.right;
                camForward.y = 0f;
                camRight.y = 0f;
                camForward.Normalize();
                camRight.Normalize();

                Vector3 moveDir = (camForward * moveInput.y + camRight * moveInput.x).normalized;
                targetHorizontal = moveDir * speed;
            }

            float rate = hasInput ? acceleration : deceleration;
            _currentHorizontalVel = Vector3.MoveTowards(_currentHorizontalVel, targetHorizontal, rate * Time.deltaTime);

            if (_currentHorizontalVel.sqrMagnitude > 0.02f)
            {
                Quaternion targetRot = Quaternion.LookRotation(_currentHorizontalVel.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
            }

            if (_controller.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2f;
            }
            _verticalVelocity += gravity * Time.deltaTime;

            Vector3 velocity = _currentHorizontalVel;
            velocity.y = _verticalVelocity;
            _controller.Move(velocity * Time.deltaTime);

            Vector3 flatVel = _controller.velocity;
            flatVel.y = 0f;
            CurrentSpeed = flatVel.magnitude;
            IsMoving = CurrentSpeed > movingThreshold;
            IsSprinting = wantsSprint && IsMoving;

            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.SetFloat(SpeedHash, CurrentSpeed, 0.14f, Time.deltaTime);
                animator.SetBool(IsGroundedHash, _controller.isGrounded);
            }
        }

        private static Vector2 ReadMoveInput()
        {
            var kb = Keyboard.current;
            if (kb == null) return Vector2.zero;

            float x = 0f;
            float y = 0f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) y += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) y -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
            return new Vector2(x, y);
        }

        public bool TakeDamage(int amount)
        {
            if (_invulnTimer > 0f || Health <= 0) return false;

            Health = Mathf.Max(0, Health - amount);
            _invulnTimer = invulnDuration;
            OnHealthChanged?.Invoke(Health, maxHealth);

            if (Health <= 0)
            {
                OnPlayerDied?.Invoke();
                GameManager.Instance?.LoseGame();
            }
            return true;
        }
    }
}
