using UnityEngine;

namespace DistopiaGames.Stillness
{
    public class HorrorHUD : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private FlashlightController flashlight;

        private void Start()
        {
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            if (flashlight == null) flashlight = FindFirstObjectByType<FlashlightController>();
        }

        private void OnGUI()
        {
            if (GameManager.Instance == null) return;
            GameState state = GameManager.Instance.CurrentState;

            if (state == GameState.Playing)
            {
                GUI.Box(new Rect(16, Screen.height - 74, 220, 58), string.Empty);
                int hp = player != null ? player.Health : 0;
                int stam = player != null ? Mathf.RoundToInt(player.Stamina) : 0;

                GUI.Label(new Rect(26, Screen.height - 68, 200, 22), $"HEALTH: {hp}");
                GUI.Label(new Rect(26, Screen.height - 46, 200, 22), $"STAMINA: {stam}%");

                if (player != null && player.IsMoving)
                {
                    GUI.Label(new Rect(Screen.width * 0.5f - 95f, 18, 200, 24), "THEY MOVE WHEN YOU MOVE");
                }
                return;
            }

            GUI.Box(new Rect(Screen.width * 0.5f - 180f, Screen.height * 0.5f - 95f, 360, 190), string.Empty);
            string title = state switch
            {
                GameState.Menu => "DISTOPIA GAMES — STILLNESS",
                GameState.Paused => "PAUSED",
                GameState.Won => "ESCAPED",
                GameState.Lost => "CAUGHT",
                _ => "STILLNESS",
            };
            string btn = state switch
            {
                GameState.Menu => "ENTER SECTOR",
                GameState.Paused => "RESUME",
                _ => "PLAY AGAIN",
            };

            GUI.Label(new Rect(Screen.width * 0.5f - 160f, Screen.height * 0.5f - 75f, 320, 30), title);
            GUI.Label(
                new Rect(Screen.width * 0.5f - 160f, Screen.height * 0.5f - 40f, 320, 50),
                "WASD: Move | Shift: Sprint | Mouse: Look | Esc: Pause"
            );

            if (GUI.Button(new Rect(Screen.width * 0.5f - 85f, Screen.height * 0.5f + 35f, 170, 36), btn))
            {
                GameManager.Instance.StartOrResumeGame();
            }
        }
    }
}
