using UnityEngine;

namespace DistopiaGames.Stillness
{
    /// <summary>
    /// Unrigged lifeless mannequin enemy: freezes when the player is still,
    /// advances stiffly toward the player whenever the player moves.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class LifelessMannequinAI : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private float activationRadius = 22f;
        [SerializeField] private float moveSpeed = 3.1f;
        [SerializeField] private float catchRadius = 1.05f;
        [SerializeField] private int contactDamage = 34;
        [SerializeField] private float tiltAmplitudeDeg = 3.5f;
        [SerializeField] private float tiltFrequency = 16f;

        private CharacterController _controller;
        private float _wobblePhase;

        public bool IsAdvancing { get; private set; }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _wobblePhase = (transform.position.x * 1.7f + transform.position.z * 2.3f) % (Mathf.PI * 2f);
        }

        private void Start()
        {
            if (player == null)
            {
                player = FindFirstObjectByType<PlayerController>();
            }
        }

        private void Update()
        {
            if (player == null) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                IsAdvancing = false;
                return;
            }

            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;

            if (!player.IsMoving || dist > activationRadius)
            {
                IsAdvancing = false;
                ResetTilt();
                return;
            }

            if (dist <= catchRadius)
            {
                IsAdvancing = false;
                player.TakeDamage(contactDamage);
                return;
            }

            IsAdvancing = true;
            Vector3 dir = toPlayer / Mathf.Max(dist, 0.001f);

            // Stiff, uncanny mannequin snap toward player + slight lateral tilt
            Quaternion faceRot = Quaternion.LookRotation(dir, Vector3.up);
            _wobblePhase += Time.deltaTime * tiltFrequency;
            float tilt = Mathf.Sin(_wobblePhase) * tiltAmplitudeDeg;
            transform.rotation = faceRot * Quaternion.Euler(0f, 0f, tilt);

            Vector3 move = dir * moveSpeed;
            move.y = -9.8f;
            _controller.Move(move * Time.deltaTime);
        }

        private void ResetTilt()
        {
            Vector3 euler = transform.eulerAngles;
            transform.rotation = Quaternion.Euler(0f, euler.y, 0f);
        }
    }
}
