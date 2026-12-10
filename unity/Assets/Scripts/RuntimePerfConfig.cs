using UnityEngine;

namespace DistopiaGames.Stillness
{
    public class RuntimePerfConfig : MonoBehaviour
    {
        [SerializeField] private int targetFps = 60;

        private void Awake()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = targetFps;
        }
    }
}
