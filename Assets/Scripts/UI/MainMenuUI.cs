using UnityEngine;
using UnityEngine.UI;
using Vybora.Core;

namespace Vybora.UI
{
    /// <summary>
    /// Modern main menu UI connecting PLAY, CHARACTER CREATOR, TEST TRACK, SETTINGS, and QUIT.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        [SerializeField] private Button playButton;
        [SerializeField] private Button characterButton;
        [SerializeField] private Button testEnvironmentButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private Text statusText;

        private void Awake()
        {
            if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);
            if (characterButton != null) characterButton.onClick.AddListener(OnCharacterClicked);
            if (testEnvironmentButton != null) testEnvironmentButton.onClick.AddListener(OnTestEnvClicked);
            if (settingsButton != null) settingsButton.onClick.AddListener(OnSettingsClicked);
            if (quitButton != null) quitButton.onClick.AddListener(OnQuitClicked);
        }

        private void Start()
        {
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (statusText != null && GameManager.Instance != null)
            {
                string avatarLabel = GameManager.Instance.ActiveAvatarId == "default_fallback"
                    ? "Default Avatar (Offline Ready)"
                    : $"Personal Avatar: {GameManager.Instance.ActiveAvatarId}";
                statusText.text = $"{avatarLabel}  |  Cash: ${GameManager.Instance.CashBalance:F0}";
            }
        }

        public void WireReferences(Button play, Button character, Button testEnv, Button settings, Button quit, GameObject settingsObj, Text status)
        {
            playButton = play;
            characterButton = character;
            testEnvironmentButton = testEnv;
            settingsButton = settings;
            quitButton = quit;
            settingsPanel = settingsObj;
            statusText = status;
        }

        public void OnPlayClicked()
        {
            AudioManager.Instance?.PlayClick();
            SceneLoader.Instance?.LoadGameWorld();
        }

        public void OnCharacterClicked()
        {
            AudioManager.Instance?.PlayClick();
            SceneLoader.Instance?.LoadCharacterCreator();
        }

        public void OnTestEnvClicked()
        {
            AudioManager.Instance?.PlayClick();
            SceneLoader.Instance?.LoadTestEnvironment();
        }

        public void OnSettingsClicked()
        {
            AudioManager.Instance?.PlayClick();
            if (settingsPanel != null) settingsPanel.SetActive(!settingsPanel.activeSelf);
        }

        public void OnQuitClicked()
        {
            AudioManager.Instance?.PlayClick();
            SaveManager.Instance?.SaveCurrentGame();
            Application.Quit();
        }
    }
}
