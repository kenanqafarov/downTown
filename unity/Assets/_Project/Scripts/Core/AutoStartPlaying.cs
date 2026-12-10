using DistopiaGames.Stillness;
using UnityEngine;

namespace DistopiaGames.Stillness.Core
{
    /// <summary>
    /// Automatically starts gameplay when HorrorHUD is disabled for clean video recording.
    /// </summary>
    public class AutoStartPlaying : MonoBehaviour
    {
        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Menu)
            {
                GameManager.Instance.StartOrResumeGame();
                enabled = false;
            }
        }
    }
}
