using UnityEngine;
using UnityEngine.InputSystem;

namespace DistopiaGames.Stillness
{
    public class GTACameraController : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float distance = 4.5f;
        [SerializeField] private float minDistance = 1.0f;
        [SerializeField] private float targetHeight = 1.6f;
        [SerializeField] private float sensitivity = 0.14f;
        [SerializeField] private float minPitch = -30f;
        [SerializeField] private float maxPitch = 60f;
        [SerializeField] private float followSmooth = 14f;
        [SerializeField] private LayerMask collisionMask = ~0;

        private float _yaw;
        private float _pitch = 15f;

        private void Start()
        {
            if (target != null)
            {
                _yaw = target.eulerAngles.y;
            }
        }

        private void LateUpdate()
        {
            if (target == null) return;

            bool isPlaying = GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Playing;
            if (isPlaying && Mouse.current != null && Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 delta = Mouse.current.delta.ReadValue();
                _yaw += delta.x * sensitivity;
                _pitch = Mathf.Clamp(_pitch - delta.y * sensitivity, minPitch, maxPitch);
            }

            Vector3 pivot = target.position + Vector3.up * targetHeight;
            Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 dir = rot * Vector3.back;

            float safeDist = distance;
            if (Physics.SphereCast(pivot, 0.2f, dir, out RaycastHit hit, distance, collisionMask, QueryTriggerInteraction.Ignore))
            {
                safeDist = Mathf.Clamp(hit.distance - 0.15f, minDistance, distance);
            }

            Vector3 desiredPos = pivot + dir * safeDist;
            transform.position = Vector3.Lerp(transform.position, desiredPos, 1f - Mathf.Exp(-followSmooth * Time.deltaTime));
            transform.LookAt(pivot);
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
        }
    }
}
