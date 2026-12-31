using UnityEngine;
using UnityEngine.UI;
using Vybora.Core;
using Vybora.Vehicle;

namespace Vybora.UI
{
    /// <summary>
    /// Audio mixer, camera sensitivity, graphics quality, backend URL, and save management settings.
    /// </summary>
    public class SettingsUI : MonoBehaviour
    {
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider engineSlider;
        [SerializeField] private Slider envSlider;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider uiSlider;
        [SerializeField] private Slider camSensSlider;
        [SerializeField] private InputField backendUrlInput;
        [SerializeField] private Button saveBtn;
        [SerializeField] private Button mainMenuBtn;
        [SerializeField] private Button closeBtn;

        public void WireReferences(
            Slider master, Slider engine, Slider env, Slider music, Slider ui,
            Slider camSens, InputField backendInput, Button save, Button menu, Button close)
        {
            masterSlider = master;
            engineSlider = engine;
            envSlider = env;
            musicSlider = music;
            uiSlider = ui;
            camSensSlider = camSens;
            backendUrlInput = backendInput;
            saveBtn = save;
            mainMenuBtn = menu;
            closeBtn = close;
        }

        private void OnEnable()
        {
            if (AudioManager.Instance != null)
            {
                if (masterSlider != null) masterSlider.value = AudioManager.Instance.MasterVolume;
                if (engineSlider != null) engineSlider.value = AudioManager.Instance.EngineVolume;
                if (envSlider != null) envSlider.value = AudioManager.Instance.EnvironmentVolume;
                if (musicSlider != null) musicSlider.value = AudioManager.Instance.MusicVolume;
                if (uiSlider != null) uiSlider.value = AudioManager.Instance.UiVolume;
            }
            if (camSensSlider != null && SaveManager.Instance != null)
            {
                camSensSlider.value = SaveManager.Instance.CurrentData.cameraSensitivity;
            }
            if (backendUrlInput != null && GameManager.Instance != null)
            {
                backendUrlInput.text = GameManager.Instance.BackendBaseUrl;
            }
        }

        private void Awake()
        {
            if (masterSlider != null) masterSlider.onValueChanged.AddListener(v => AudioManager.Instance?.SetMasterVolume(v));
            if (engineSlider != null) engineSlider.onValueChanged.AddListener(v => AudioManager.Instance?.SetEngineVolume(v));
            if (envSlider != null) envSlider.onValueChanged.AddListener(v => AudioManager.Instance?.SetEnvironmentVolume(v));
            if (musicSlider != null) musicSlider.onValueChanged.AddListener(v => AudioManager.Instance?.SetMusicVolume(v));
            if (uiSlider != null) uiSlider.onValueChanged.AddListener(v => AudioManager.Instance?.SetUiVolume(v));
            if (camSensSlider != null)
            {
                camSensSlider.onValueChanged.AddListener(v =>
                {
                    if (SaveManager.Instance != null) SaveManager.Instance.CurrentData.cameraSensitivity = v;
                    var cam = Camera.main != null ? Camera.main.GetComponent<VehicleCamera>() : null;
                    if (cam != null) cam.Sensitivity = v;
                });
            }

            if (saveBtn != null) saveBtn.onClick.AddListener(OnSaveClicked);
            if (mainMenuBtn != null) mainMenuBtn.onClick.AddListener(OnMainMenuClicked);
            if (closeBtn != null) closeBtn.onClick.AddListener(OnCloseClicked);
        }

        private void OnSaveClicked()
        {
            if (backendUrlInput != null && GameManager.Instance != null && !string.IsNullOrWhiteSpace(backendUrlInput.text))
            {
                GameManager.Instance.BackendBaseUrl = backendUrlInput.text.Trim();
            }
            SaveManager.Instance?.SaveSettings();
            AudioManager.Instance?.PlayConfirm();
        }

        private void OnMainMenuClicked()
        {
            AudioManager.Instance?.PlayClick();
            SaveManager.Instance?.SaveCurrentGame();
            SceneLoader.Instance?.LoadMainMenu();
        }

        private void OnCloseClicked()
        {
            AudioManager.Instance?.PlayClick();
            SaveManager.Instance?.SaveSettings();
            gameObject.SetActive(false);
        }
    }
}
