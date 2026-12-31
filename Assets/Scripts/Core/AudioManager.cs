using System;
using UnityEngine;

namespace Vybora.Core
{
    /// <summary>
    /// Centralized audio manager providing independent volume channels for
    /// Master, Engine, Environment, Music, and UI, plus automatic Resources clip lookup.
    /// </summary>
    [DefaultExecutionOrder(-85)]
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [UnityEngine.Range(0f, 1f)] [SerializeField] private float masterVolume = 0.85f;
        [UnityEngine.Range(0f, 1f)] [SerializeField] private float engineVolume = 0.80f;
        [UnityEngine.Range(0f, 1f)] [SerializeField] private float environmentVolume = 0.65f;
        [UnityEngine.Range(0f, 1f)] [SerializeField] private float musicVolume = 0.45f;
        [UnityEngine.Range(0f, 1f)] [SerializeField] private float uiVolume = 0.75f;

        private AudioSource _uiSource;
        private AudioSource _ambientSource;
        private AudioSource _musicSource;

        public float MasterVolume => masterVolume;
        public float EngineVolume => engineVolume;
        public float EnvironmentVolume => environmentVolume;
        public float MusicVolume => musicVolume;
        public float UiVolume => uiVolume;

        public float EffectiveEngineVolume => masterVolume * engineVolume;
        public float EffectiveEnvironmentVolume => masterVolume * environmentVolume;
        public float EffectiveMusicVolume => masterVolume * musicVolume;
        public float EffectiveUiVolume => masterVolume * uiVolume;

        public event Action OnVolumeChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            _uiSource = gameObject.AddComponent<AudioSource>();
            _uiSource.playOnAwake = false;
            _uiSource.spatialBlend = 0f;

            _ambientSource = gameObject.AddComponent<AudioSource>();
            _ambientSource.playOnAwake = false;
            _ambientSource.loop = true;
            _ambientSource.spatialBlend = 0f;

            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.playOnAwake = false;
            _musicSource.loop = true;
            _musicSource.spatialBlend = 0f;

            if (SaveManager.Instance != null)
            {
                SaveData d = SaveManager.Instance.CurrentData;
                masterVolume = d.masterVolume;
                engineVolume = d.engineVolume;
                environmentVolume = d.environmentVolume;
                musicVolume = d.musicVolume;
                uiVolume = d.uiVolume;
            }

            ApplyVolumes();
        }

        private void Start()
        {
            AudioClip ambience = LoadClip("Audio/city_ambience");
            if (ambience != null)
            {
                _ambientSource.clip = ambience;
                _ambientSource.Play();
            }

            AudioClip music = LoadClip("Audio/vybora_ambient_music");
            if (music != null)
            {
                _musicSource.clip = music;
                _musicSource.Play();
            }
        }

        public AudioClip LoadClip(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath)) return null;
            return Resources.Load<AudioClip>(resourcePath);
        }

        public void SetMasterVolume(float value)
        {
            masterVolume = Mathf.Clamp01(value);
            ApplyVolumes();
        }

        public void SetEngineVolume(float value)
        {
            engineVolume = Mathf.Clamp01(value);
            ApplyVolumes();
        }

        public void SetEnvironmentVolume(float value)
        {
            environmentVolume = Mathf.Clamp01(value);
            ApplyVolumes();
        }

        public void SetMusicVolume(float value)
        {
            musicVolume = Mathf.Clamp01(value);
            ApplyVolumes();
        }

        public void SetUiVolume(float value)
        {
            uiVolume = Mathf.Clamp01(value);
            ApplyVolumes();
        }

        public void ApplyVolumes()
        {
            AudioListener.volume = masterVolume;
            if (_ambientSource != null) _ambientSource.volume = environmentVolume;
            if (_musicSource != null) _musicSource.volume = musicVolume;
            if (_uiSource != null) _uiSource.volume = uiVolume;
            OnVolumeChanged?.Invoke();
        }

        public void PlayUI(string clipName, float volumeScale = 1f)
        {
            AudioClip clip = LoadClip($"Audio/{clipName}");
            if (clip != null)
            {
                _uiSource.PlayOneShot(clip, Mathf.Clamp01(uiVolume * volumeScale));
            }
        }

        public void PlayOneShotAt(string clipName, Vector3 position, float channelVolume, float volumeScale = 1f)
        {
            AudioClip clip = LoadClip($"Audio/{clipName}");
            if (clip != null)
            {
                AudioSource.PlayClipAtPoint(clip, position, Mathf.Clamp01(channelVolume * volumeScale));
            }
        }

        public void PlayClick() => PlayUI("ui_click");
        public void PlayConfirm() => PlayUI("ui_confirm");
        public void PlayWarning() => PlayUI("low_fuel_warning", 0.9f);
        public void PlayError() => PlayUI("ui_error");
    }
}
