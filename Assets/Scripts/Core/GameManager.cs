using System;
using UnityEngine;

namespace Vybora.Core
{
    public enum GameState
    {
        Boot,
        MainMenu,
        CharacterCreator,
        Loading,
        OnFoot,
        Driving,
        Refueling,
        Paused
    }

    /// <summary>
    /// Central persistent singleton managing game lifecycle, state transitions,
    /// player wallet balance, active avatar reference, and Android pause/resume persistence.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Economy & Defaults")]
        [SerializeField] private float startingCash = 250f;
        [SerializeField] private float defaultFuelPricePerLitre = 1.65f;
        [SerializeField] private string backendBaseUrl = "https://your-vybora-backend.example.com";

        public GameState CurrentState { get; private set; } = GameState.Boot;
        public float CashBalance { get; private set; }
        public float FuelPricePerLitre => defaultFuelPricePerLitre;
        public string BackendBaseUrl
        {
            get => PlayerPrefs.GetString("Vybora_BackendUrl", backendBaseUrl);
            set
            {
                backendBaseUrl = value;
                PlayerPrefs.SetString("Vybora_BackendUrl", value);
                PlayerPrefs.Save();
            }
        }

        public string ActiveAvatarId { get; set; } = "default_fallback";
        public string ActiveAvatarGlbPath { get; set; } = string.Empty;

        public event Action<GameState, GameState> OnStateChanged;
        public event Action<float> OnCashChanged;

        private GameState _stateBeforePause = GameState.OnFoot;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            CashBalance = startingCash;

            // Load persisted settings early if SaveManager exists
            if (SaveManager.Instance != null)
            {
                ApplyLoadedData(SaveManager.Instance.LoadOrDefault());
            }
        }

        private void Start()
        {
            if (CurrentState == GameState.Boot)
            {
                string activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                if (activeScene == SceneLoader.BootScene)
                {
                    SetState(GameState.MainMenu);
                    if (SceneLoader.Instance != null)
                    {
                        SceneLoader.Instance.LoadScene(SceneLoader.MainMenuScene);
                    }
                }
                else if (activeScene == SceneLoader.GameWorldScene || activeScene == SceneLoader.TestEnvironmentScene)
                {
                    SetState(GameState.OnFoot);
                }
                else if (activeScene == SceneLoader.CharacterCreatorScene)
                {
                    SetState(GameState.CharacterCreator);
                }
                else
                {
                    SetState(GameState.MainMenu);
                }
            }
        }

        public void SetState(GameState newState)
        {
            if (CurrentState == newState) return;
            GameState previous = CurrentState;
            CurrentState = newState;
            Time.timeScale = newState == GameState.Paused ? 0f : 1f;
            OnStateChanged?.Invoke(previous, newState);
        }

        public void PauseGame()
        {
            if (CurrentState == GameState.Paused) return;
            _stateBeforePause = CurrentState;
            SetState(GameState.Paused);
        }

        public void ResumeGame()
        {
            if (CurrentState != GameState.Paused) return;
            SetState(_stateBeforePause);
        }

        public bool TrySpendCash(float amount)
        {
            if (amount < 0f) return false;
            if (CashBalance < amount) return false;
            CashBalance = Mathf.Max(0f, CashBalance - amount);
            OnCashChanged?.Invoke(CashBalance);
            return true;
        }

        public void AddCash(float amount)
        {
            if (amount <= 0f) return;
            CashBalance += amount;
            OnCashChanged?.Invoke(CashBalance);
        }

        public void ApplyLoadedData(SaveData data)
        {
            if (data == null) return;
            CashBalance = data.cashBalance >= 0f ? data.cashBalance : startingCash;
            ActiveAvatarId = string.IsNullOrEmpty(data.activeAvatarId) ? "default_fallback" : data.activeAvatarId;
            ActiveAvatarGlbPath = data.activeAvatarGlbPath ?? string.Empty;
            OnCashChanged?.Invoke(CashBalance);
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                SaveManager.Instance?.SaveCurrentGame();
            }
            else if (CurrentState != GameState.Paused)
            {
                Time.timeScale = 1f;
            }
        }

        private void OnApplicationQuit()
        {
            SaveManager.Instance?.SaveCurrentGame();
        }
    }
}
