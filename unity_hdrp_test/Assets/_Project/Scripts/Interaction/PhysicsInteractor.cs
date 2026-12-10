using DistopiaGames.Stillness.Core;
using DistopiaGames.Stillness.Inventory;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DistopiaGames.Stillness.Interaction
{
    /// <summary>
    /// Handles physical item pickup into inventory and Rigidbody object carry/push/drop.
    /// </summary>
    public class PhysicsInteractor : MonoBehaviour
    {
        [SerializeField] private SurvivalSettingsSO settings;
        [SerializeField] private SimpleInventory inventory;
        [SerializeField] private Transform cameraTransform;

        private Rigidbody _heldBody;

        private void Awake()
        {
            if (inventory == null) inventory = GetComponent<SimpleInventory>();
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;
            var kb = Keyboard.current;
            if (kb == null || !kb.eKey.wasPressedThisFrame) return;

            if (_heldBody != null)
            {
                ReleaseHeld();
                return;
            }

            if (cameraTransform == null || settings == null) return;
            if (Physics.Raycast(cameraTransform.position, cameraTransform.forward, out RaycastHit hit, settings.interactDistance))
            {
                var item = hit.collider.GetComponent<WorldItemPickup>();
                if (item != null && inventory != null && inventory.TryAdd(item.ItemName, item.WeightKg))
                {
                    item.gameObject.SetActive(false);
                    return;
                }

                var rb = hit.rigidbody;
                if (rb != null && !rb.isKinematic && rb.mass <= settings.maxCarryWeightKg)
                {
                    _heldBody = rb;
                    _heldBody.useGravity = false;
                    _heldBody.linearDamping = 8f;
                }
            }
        }

        private void FixedUpdate()
        {
            if (_heldBody == null || cameraTransform == null || settings == null) return;
            Vector3 target = cameraTransform.position + cameraTransform.forward * settings.holdDistance;
            Vector3 force = (target - _heldBody.position) * settings.holdSpringForce;
            _heldBody.AddForce(force, ForceMode.Acceleration);
        }

        private void ReleaseHeld()
        {
            if (_heldBody == null) return;
            _heldBody.useGravity = true;
            _heldBody.linearDamping = 0.2f;
            _heldBody = null;
        }
    }

    /// <summary>
    /// Physical collectible world item (battery, matches, medkit, note, key).
    /// </summary>
    public class WorldItemPickup : MonoBehaviour
    {
        [SerializeField] private string itemName = "Battery";
        [SerializeField] private float weightKg = 0.4f;

        public string ItemName => itemName;
        public float WeightKg => weightKg;
    }
}
