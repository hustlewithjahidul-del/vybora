using UnityEngine;
using Vybora.Core;

namespace Vybora.Vehicle
{
    /// <summary>
    /// Dynamic vehicle audio: engine start, continuous idle/rev pitch blending,
    /// tyre skid/brake audio, horn, and door open/close cues.
    /// </summary>
    [RequireComponent(typeof(VehicleController))]
    public class VehicleAudio : MonoBehaviour
    {
        private VehicleController _vc;
        private VehicleInput _input;

        private AudioSource _engineSource;
        private AudioSource _skidSource;
        private AudioSource _hornSource;
        private AudioSource _sfxSource;

        private void Awake()
        {
            _vc = GetComponent<VehicleController>();
            _input = GetComponent<VehicleInput>();

            _engineSource = CreateSource("engine_idle", true, 0.7f);
            _skidSource = CreateSource("tyre_skid", true, 0f);
            _hornSource = CreateSource("car_horn", true, 0.85f);
            _sfxSource = CreateSource(null, false, 0.9f);

            _vc.OnEngineStateChanged += HandleEngineStateChanged;
        }

        private void OnDestroy()
        {
            if (_vc != null) _vc.OnEngineStateChanged -= HandleEngineStateChanged;
        }

        private void HandleEngineStateChanged(bool isOn)
        {
            if (isOn)
            {
                PlaySfx("engine_start", 0.85f);
                if (_engineSource.clip != null && !_engineSource.isPlaying)
                {
                    _engineSource.Play();
                }
            }
            else if (_engineSource.isPlaying)
            {
                _engineSource.Stop();
            }
        }

        private void Update()
        {
            float engineChannel = AudioManager.Instance != null ? AudioManager.Instance.EngineVolume : 0.8f;

            // Dynamic engine pitch & load volume
            if (_vc.IsEngineOn && _engineSource.clip != null)
            {
                if (!_engineSource.isPlaying) _engineSource.Play();
                float rpmNorm = Mathf.InverseLerp(800f, 6500f, _vc.EngineRpm);
                _engineSource.pitch = Mathf.Lerp(_engineSource.pitch, Mathf.Lerp(0.72f, 2.15f, rpmNorm), Time.deltaTime * 8f);
                float targetVol = engineChannel * Mathf.Lerp(0.32f, 0.85f, _vc.EngineLoad);
                _engineSource.volume = Mathf.Lerp(_engineSource.volume, targetVol, Time.deltaTime * 6f);
            }
            else
            {
                _engineSource.volume = Mathf.Lerp(_engineSource.volume, 0f, Time.deltaTime * 8f);
            }

            // Tyre skid audio on heavy slip or braking at speed
            bool shouldSkid = _vc.IsDriverInside && _vc.SpeedKmh > 18f && (_vc.MaxSlip > 0.45f || (_vc.IsHandbrakeActive && _vc.SpeedKmh > 14f));
            if (shouldSkid && _skidSource.clip != null)
            {
                if (!_skidSource.isPlaying) _skidSource.Play();
                float skidIntensity = Mathf.Clamp01(Mathf.Max(_vc.MaxSlip, _vc.IsHandbrakeActive ? 0.8f : 0f));
                _skidSource.volume = Mathf.Lerp(_skidSource.volume, engineChannel * skidIntensity * 0.6f, Time.deltaTime * 10f);
            }
            else
            {
                _skidSource.volume = Mathf.Lerp(_skidSource.volume, 0f, Time.deltaTime * 8f);
                if (_skidSource.volume < 0.01f && _skidSource.isPlaying) _skidSource.Stop();
            }

            // Horn
            bool horn = _vc.IsDriverInside && _input != null && _input.HornHeld;
            if (horn && _hornSource.clip != null)
            {
                _hornSource.volume = engineChannel * 0.85f;
                if (!_hornSource.isPlaying) _hornSource.Play();
            }
            else if (_hornSource.isPlaying)
            {
                _hornSource.Stop();
            }
        }

        public void PlayDoorOpen() => PlaySfx("door_open", 0.75f);
        public void PlayDoorClose() => PlaySfx("door_close", 0.85f);

        private void PlaySfx(string clipName, float scale)
        {
            AudioClip clip = Resources.Load<AudioClip>($"Audio/{clipName}");
            float engineChannel = AudioManager.Instance != null ? AudioManager.Instance.EngineVolume : 0.8f;
            if (clip != null && _sfxSource != null)
            {
                _sfxSource.PlayOneShot(clip, Mathf.Clamp01(engineChannel * scale));
            }
        }

        private AudioSource CreateSource(string clipName, bool loop, float spatial)
        {
            AudioSource src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = spatial;
            src.minDistance = 3f;
            src.maxDistance = 45f;
            if (!string.IsNullOrEmpty(clipName))
            {
                src.clip = Resources.Load<AudioClip>($"Audio/{clipName}");
            }
            return src;
        }
    }
}
