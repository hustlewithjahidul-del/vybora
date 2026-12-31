using UnityEngine;
using UnityEngine.UI;
using Vybora.Character;
using Vybora.Core;

namespace Vybora.UI
{
    /// <summary>
    /// Controller for the CharacterCreator scene: photo selection, preview,
    /// Neural4D generation progress, retry, fallback avatar selection, and entering the city.
    /// </summary>
    public class CharacterCreatorUI : MonoBehaviour
    {
        [SerializeField] private CharacterGenerator generator;
        [SerializeField] private RawImage photoPreview;
        [SerializeField] private Slider progressBar;
        [SerializeField] private Text statusText;
        [SerializeField] private Button pickPhotoBtn;
        [SerializeField] private Button generateBtn;
        [SerializeField] private Button retryBtn;
        [SerializeField] private Button useFallbackBtn;
        [SerializeField] private Button enterCityBtn;
        [SerializeField] private Button backBtn;

        public void WireReferences(
            CharacterGenerator gen, RawImage preview, Slider prog, Text status,
            Button pick, Button generate, Button retry, Button fallback, Button enterCity, Button back)
        {
            generator = gen;
            photoPreview = preview;
            progressBar = prog;
            statusText = status;
            pickPhotoBtn = pick;
            generateBtn = generate;
            retryBtn = retry;
            useFallbackBtn = fallback;
            enterCityBtn = enterCity;
            backBtn = back;
        }

        private void Awake()
        {
            if (generator == null) generator = GetComponent<CharacterGenerator>();

            if (pickPhotoBtn != null) pickPhotoBtn.onClick.AddListener(OnPickPhoto);
            if (generateBtn != null) generateBtn.onClick.AddListener(OnGenerate);
            if (retryBtn != null) retryBtn.onClick.AddListener(OnRetry);
            if (useFallbackBtn != null) useFallbackBtn.onClick.AddListener(OnFallback);
            if (enterCityBtn != null) enterCityBtn.onClick.AddListener(OnEnterCity);
            if (backBtn != null) backBtn.onClick.AddListener(OnBack);
        }

        private void OnEnable()
        {
            if (generator != null) generator.OnStatusChanged += HandleStatusChanged;
        }

        private void OnDisable()
        {
            if (generator != null) generator.OnStatusChanged -= HandleStatusChanged;
        }

        private void HandleStatusChanged(AvatarGenStatus status, float progress, string message)
        {
            if (progressBar != null) progressBar.value = progress;
            if (statusText != null) statusText.text = message;
            if (photoPreview != null && generator != null && generator.PreviewTexture != null)
            {
                photoPreview.texture = generator.PreviewTexture;
                photoPreview.color = Color.white;
            }
            if (retryBtn != null) retryBtn.gameObject.SetActive(status == AvatarGenStatus.Failed);
        }

        private void OnPickPhoto()
        {
            AudioManager.Instance?.PlayClick();
            generator?.OpenSystemPhotoPicker();
        }

        private void OnGenerate()
        {
            AudioManager.Instance?.PlayClick();
            generator?.StartGeneration();
        }

        private void OnRetry()
        {
            AudioManager.Instance?.PlayClick();
            generator?.RetryLastTask();
        }

        private void OnFallback()
        {
            AudioManager.Instance?.PlayConfirm();
            generator?.UseFallbackAvatar();
        }

        private void OnEnterCity()
        {
            AudioManager.Instance?.PlayConfirm();
            SaveManager.Instance?.SaveCurrentGame();
            SceneLoader.Instance?.LoadGameWorld();
        }

        private void OnBack()
        {
            AudioManager.Instance?.PlayClick();
            SceneLoader.Instance?.LoadMainMenu();
        }
    }
}
