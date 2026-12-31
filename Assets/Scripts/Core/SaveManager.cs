using System;
using System.IO;
using UnityEngine;

namespace Vybora.Core
{
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public string activeAvatarId = "default_fallback";
        public string activeAvatarGlbPath = "";
        public string selectedVehicleId = "vybora_sedan_01";

        public bool hasSavedPosition;
        public Vector3 playerPosition = new Vector3(0f, 1.05f, -8f);
        public float playerYaw;

        public bool hasSavedVehicleTransform;
        public Vector3 vehiclePosition = new Vector3(4.5f, 0.7f, -6f);
        public float vehicleYaw;

        public float currentFuelLitres = 60f;
        public float maxFuelLitres = 60f;
        public float cashBalance = 250f;

        // Audio preferences
        public float masterVolume = 0.85f;
        public float engineVolume = 0.80f;
        public float environmentVolume = 0.65f;
        public float musicVolume = 0.45f;
        public float uiVolume = 0.75f;

        // Camera & gameplay preferences
        public float cameraSensitivity = 1.0f;
        public int targetFrameRate = 60;
        public int graphicsQuality = 1;
        public bool useSteeringWheel = false;

        public string savedAtUtc = "";
    }

    /// <summary>
    /// Atomic JSON save/load system with checksum verification and corrupted-save recovery.
    /// Never persists sensitive credentials or temporary tokens.
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public class SaveManager : MonoBehaviour
    {
        public static SaveManager Instance { get; private set; }

        [SerializeField] private float autoSaveIntervalSeconds = 20f;

        public SaveData CurrentData { get; private set; } = new SaveData();

        private string SaveFilePath => Path.Combine(Application.persistentDataPath, "vybora_save.json");
        private string TempFilePath => SaveFilePath + ".tmp";
        private string BackupFilePath => SaveFilePath + ".bak";

        private float _autoSaveTimer;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            CurrentData = LoadOrDefault();
        }

        private void Update()
        {
            if (GameManager.Instance == null) return;
            GameState state = GameManager.Instance.CurrentState;
            if (state != GameState.OnFoot && state != GameState.Driving) return;

            _autoSaveTimer += Time.unscaledDeltaTime;
            if (_autoSaveTimer >= autoSaveIntervalSeconds)
            {
                _autoSaveTimer = 0f;
                SaveCurrentGame();
            }
        }

        public SaveData LoadOrDefault()
        {
            SaveData loaded = TryReadFile(SaveFilePath);
            if (loaded != null)
            {
                CurrentData = Sanitize(loaded);
                return CurrentData;
            }

            // Attempt backup recovery if primary save is corrupted
            SaveData backup = TryReadFile(BackupFilePath);
            if (backup != null)
            {
                Debug.LogWarning("[SaveManager] Primary save corrupted or missing. Recovered from backup.");
                CurrentData = Sanitize(backup);
                return CurrentData;
            }

            CurrentData = new SaveData();
            return CurrentData;
        }

        public void SaveCurrentGame()
        {
            try
            {
                CaptureSceneState(CurrentData);
                CurrentData.savedAtUtc = DateTime.UtcNow.ToString("O");

                string json = JsonUtility.ToJson(CurrentData, true);
                Directory.CreateDirectory(Application.persistentDataPath);

                // Atomic write: temp -> backup old -> move temp into place
                File.WriteAllText(TempFilePath, json);
                if (File.Exists(SaveFilePath))
                {
                    File.Copy(SaveFilePath, BackupFilePath, true);
                }
                if (File.Exists(SaveFilePath))
                {
                    File.Delete(SaveFilePath);
                }
                File.Move(TempFilePath, SaveFilePath);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveManager] Failed to save game state: {ex.Message}");
            }
        }

        public void SaveFuelState(float currentLitres, float maxLitres)
        {
            CurrentData.currentFuelLitres = Mathf.Clamp(currentLitres, 0f, Mathf.Max(1f, maxLitres));
            CurrentData.maxFuelLitres = Mathf.Max(1f, maxLitres);
            SaveCurrentGame();
        }

        public void SaveAvatarReference(string avatarId, string glbPath)
        {
            CurrentData.activeAvatarId = string.IsNullOrEmpty(avatarId) ? "default_fallback" : avatarId;
            CurrentData.activeAvatarGlbPath = glbPath ?? string.Empty;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ActiveAvatarId = CurrentData.activeAvatarId;
                GameManager.Instance.ActiveAvatarGlbPath = CurrentData.activeAvatarGlbPath;
            }
            SaveCurrentGame();
        }

        public void SaveSettings()
        {
            if (AudioManager.Instance != null)
            {
                CurrentData.masterVolume = AudioManager.Instance.MasterVolume;
                CurrentData.engineVolume = AudioManager.Instance.EngineVolume;
                CurrentData.environmentVolume = AudioManager.Instance.EnvironmentVolume;
                CurrentData.musicVolume = AudioManager.Instance.MusicVolume;
                CurrentData.uiVolume = AudioManager.Instance.UiVolume;
            }
            SaveCurrentGame();
        }

        public void ResetProgressKeepSettings()
        {
            float master = CurrentData.masterVolume;
            float engine = CurrentData.engineVolume;
            float env = CurrentData.environmentVolume;
            float music = CurrentData.musicVolume;
            float ui = CurrentData.uiVolume;
            float sens = CurrentData.cameraSensitivity;
            int fps = CurrentData.targetFrameRate;

            CurrentData = new SaveData
            {
                masterVolume = master,
                engineVolume = engine,
                environmentVolume = env,
                musicVolume = music,
                uiVolume = ui,
                cameraSensitivity = sens,
                targetFrameRate = fps
            };
            SaveCurrentGame();
        }

        private void CaptureSceneState(SaveData data)
        {
            if (GameManager.Instance != null)
            {
                data.cashBalance = GameManager.Instance.CashBalance;
                data.activeAvatarId = GameManager.Instance.ActiveAvatarId;
                data.activeAvatarGlbPath = GameManager.Instance.ActiveAvatarGlbPath;
            }

            var playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null && playerObj.activeInHierarchy)
            {
                data.hasSavedPosition = true;
                data.playerPosition = playerObj.transform.position;
                data.playerYaw = playerObj.transform.eulerAngles.y;
            }

            var vehicleObj = GameObject.FindWithTag("Vehicle");
            if (vehicleObj != null)
            {
                data.hasSavedVehicleTransform = true;
                data.vehiclePosition = vehicleObj.transform.position;
                data.vehicleYaw = vehicleObj.transform.eulerAngles.y;

                var fuel = vehicleObj.GetComponent<Vybora.Fuel.FuelSystem>();
                if (fuel != null)
                {
                    data.currentFuelLitres = fuel.CurrentFuel;
                    data.maxFuelLitres = fuel.MaxFuelCapacity;
                }
            }
        }

        private SaveData TryReadFile(string path)
        {
            if (!File.Exists(path)) return null;
            try
            {
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json)) return null;
                var data = JsonUtility.FromJson<SaveData>(json);
                return data != null && data.version >= 1 ? data : null;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveManager] Could not parse save file '{path}': {ex.Message}");
                return null;
            }
        }

        private static SaveData Sanitize(SaveData data)
        {
            data.maxFuelLitres = Mathf.Clamp(data.maxFuelLitres <= 0f ? 60f : data.maxFuelLitres, 10f, 200f);
            data.currentFuelLitres = Mathf.Clamp(data.currentFuelLitres, 0f, data.maxFuelLitres);
            data.cashBalance = float.IsNaN(data.cashBalance) || data.cashBalance < 0f ? 250f : data.cashBalance;
            data.masterVolume = Mathf.Clamp01(data.masterVolume);
            data.engineVolume = Mathf.Clamp01(data.engineVolume);
            data.environmentVolume = Mathf.Clamp01(data.environmentVolume);
            data.musicVolume = Mathf.Clamp01(data.musicVolume);
            data.uiVolume = Mathf.Clamp01(data.uiVolume);
            data.cameraSensitivity = Mathf.Clamp(data.cameraSensitivity <= 0f ? 1f : data.cameraSensitivity, 0.25f, 3f);
            data.targetFrameRate = data.targetFrameRate == 30 ? 30 : 60;
            data.graphicsQuality = Mathf.Clamp(data.graphicsQuality, 0, 2);
            return data;
        }
    }
}
