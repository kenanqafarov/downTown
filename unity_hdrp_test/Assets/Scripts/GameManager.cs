using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace DistopiaGames.Stillness
{
    public enum GameState
    {
        Menu,
        Playing,
        Paused,
        Won,
        Lost,
    }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] private int requiredKeys = 3;

        public GameState CurrentState { get; private set; } = GameState.Menu;
        public int KeysCollected { get; private set; }
        public int RequiredKeys => requiredKeys;

        public event Action<GameState> OnStateChanged;
        public event Action<int, int> OnKeysChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            SetState(GameState.Menu);
            OnKeysChanged?.Invoke(KeysCollected, requiredKeys);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                if (CurrentState == GameState.Playing) SetState(GameState.Paused);
                else if (CurrentState == GameState.Paused) SetState(GameState.Playing);
            }
        }

        public void StartOrResumeGame()
        {
            if (CurrentState == GameState.Won || CurrentState == GameState.Lost)
            {
                RestartScene();
                return;
            }
            SetState(GameState.Playing);
        }

        public void CollectKey()
        {
            KeysCollected++;
            OnKeysChanged?.Invoke(KeysCollected, requiredKeys);
        }

        public void WinGame()
        {
            if (CurrentState == GameState.Playing) SetState(GameState.Won);
        }

        public void LoseGame()
        {
            if (CurrentState == GameState.Playing) SetState(GameState.Lost);
        }

        public void RestartScene()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void SetState(GameState next)
        {
            CurrentState = next;
            bool playing = next == GameState.Playing;
            Cursor.lockState = playing ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !playing;
            OnStateChanged?.Invoke(next);
        }
    }
}
