using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Vybora.Core
{
    /// <summary>
    /// Asynchronous scene loader with progress callbacks and duplicate-load protection.
    /// Supports all five required VYBORA scenes.
    /// </summary>
    public class SceneLoader : MonoBehaviour
    {
        public const string BootScene = "Boot";
        public const string MainMenuScene = "MainMenu";
        public const string CharacterCreatorScene = "CharacterCreator";
        public const string GameWorldScene = "GameWorld";
        public const string TestEnvironmentScene = "TestEnvironment";

        public static SceneLoader Instance { get; private set; }

        public bool IsLoading { get; private set; }
        public float Progress { get; private set; }

        public event Action<string> OnLoadStarted;
        public event Action<float> OnLoadProgress;
        public event Action<string> OnLoadCompleted;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public void LoadScene(string sceneName)
        {
            if (IsLoading || string.IsNullOrWhiteSpace(sceneName)) return;
            StartCoroutine(LoadSceneRoutine(sceneName));
        }

        public void LoadMainMenu() => LoadScene(MainMenuScene);
        public void LoadCharacterCreator() => LoadScene(CharacterCreatorScene);
        public void LoadGameWorld() => LoadScene(GameWorldScene);
        public void LoadTestEnvironment() => LoadScene(TestEnvironmentScene);

        private IEnumerator LoadSceneRoutine(string sceneName)
        {
            IsLoading = true;
            Progress = 0f;
            Time.timeScale = 1f;
            GameManager.Instance?.SetState(GameState.Loading);
            OnLoadStarted?.Invoke(sceneName);

            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
            if (op == null)
            {
                Debug.LogError($"[SceneLoader] Failed to start async load for scene '{sceneName}'. Verify it is added to Build Settings.");
                IsLoading = false;
                yield break;
            }

            op.allowSceneActivation = false;
            while (op.progress < 0.9f)
            {
                Progress = Mathf.Clamp01(op.progress / 0.9f);
                OnLoadProgress?.Invoke(Progress);
                yield return null;
            }

            Progress = 1f;
            OnLoadProgress?.Invoke(1f);
            op.allowSceneActivation = true;

            while (!op.isDone)
            {
                yield return null;
            }

            IsLoading = false;

            if (sceneName == MainMenuScene)
                GameManager.Instance?.SetState(GameState.MainMenu);
            else if (sceneName == CharacterCreatorScene)
                GameManager.Instance?.SetState(GameState.CharacterCreator);
            else if (sceneName == GameWorldScene || sceneName == TestEnvironmentScene)
                GameManager.Instance?.SetState(GameState.OnFoot);

            OnLoadCompleted?.Invoke(sceneName);
        }
    }
}
