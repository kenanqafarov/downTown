using UnityEngine;

namespace DistopiaGames.Stillness
{
    public class ExitGate : MonoBehaviour
    {
        [SerializeField] private Renderer gateRenderer;
        [SerializeField] private Color lockedColor = new Color(0.6f, 0.1f, 0.1f);
        [SerializeField] private Color unlockedColor = new Color(0.08f, 0.72f, 0.45f);

        private bool _unlocked;

        private void Awake()
        {
            if (gateRenderer == null)
            {
                gateRenderer = GetComponent<Renderer>();
            }
            UpdateVisual(false);
        }

        private void OnEnable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnKeysChanged += HandleKeysChanged;
            }
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnKeysChanged -= HandleKeysChanged;
                GameManager.Instance.OnKeysChanged += HandleKeysChanged;
                HandleKeysChanged(GameManager.Instance.KeysCollected, GameManager.Instance.RequiredKeys);
            }
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnKeysChanged -= HandleKeysChanged;
            }
        }

        private void HandleKeysChanged(int collected, int required)
        {
            _unlocked = collected >= required;
            UpdateVisual(_unlocked);
        }

        private void UpdateVisual(bool unlocked)
        {
            if (gateRenderer != null && gateRenderer.material != null)
            {
                gateRenderer.material.color = unlocked ? unlockedColor : lockedColor;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_unlocked) return;
            if (other.GetComponent<PlayerController>() != null)
            {
                GameManager.Instance?.WinGame();
            }
        }
    }
}
