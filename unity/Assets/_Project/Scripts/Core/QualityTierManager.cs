using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DistopiaGames.Stillness.Core
{
    public enum QualityTier { Low, Medium, High, Ultra }

    /// <summary>
    /// Runtime quality tier switcher (F1 cycles Low/Medium/High/Ultra) targeting 60 FPS on GTX 1660 / RTX 3050.
    /// </summary>
    public class QualityTierManager : MonoBehaviour
    {
        [SerializeField] private QualityTier currentTier = QualityTier.High;

        private void Start()
        {
            ApplyTier(currentTier);
        }

        private void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.f1Key.wasPressedThisFrame)
            {
                currentTier = (QualityTier)(((int)currentTier + 1) % 4);
                ApplyTier(currentTier);
            }
        }

        public void ApplyTier(QualityTier tier)
        {
            currentTier = tier;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                switch (tier)
                {
                    case QualityTier.Low:
                        urp.renderScale = 0.75f; urp.shadowDistance = 40f; urp.msaaSampleCount = 1; QualitySettings.lodBias = 0.7f;
                        break;
                    case QualityTier.Medium:
                        urp.renderScale = 0.85f; urp.shadowDistance = 55f; urp.msaaSampleCount = 1; QualitySettings.lodBias = 1.0f;
                        break;
                    case QualityTier.High:
                        urp.renderScale = 0.95f; urp.shadowDistance = 65f; urp.msaaSampleCount = 1; QualitySettings.lodBias = 1.2f;
                        break;
                    case QualityTier.Ultra:
                        urp.renderScale = 1.0f; urp.shadowDistance = 80f; urp.msaaSampleCount = 2; QualitySettings.lodBias = 1.5f;
                        break;
                }
            }
            Debug.Log($"[QualityTier] Applied {tier}");
        }
    }
}
