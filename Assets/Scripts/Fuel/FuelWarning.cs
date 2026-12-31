using System;
using UnityEngine;
using Vybora.Core;

namespace Vybora.Fuel
{
    /// <summary>
    /// Monitors FuelSystem and raises non-spammy LOW FUEL and EMPTY FUEL warnings.
    /// </summary>
    public class FuelWarning : MonoBehaviour
    {
        [SerializeField] private FuelSystem fuelSystem;
        [SerializeField] private float warningCooldownSeconds = 35f;

        public bool IsLowFuelActive { get; private set; }
        public bool IsEmptyActive { get; private set; }

        public event Action<float> OnLowFuelWarning;
        public event Action OnEmptyFuelWarning;
        public event Action OnFuelWarningCleared;

        private bool _lowWarningArmed = true;
        private float _lastWarningTime = -999f;

        private void Awake()
        {
            if (fuelSystem == null) fuelSystem = GetComponent<FuelSystem>();
        }

        private void OnEnable()
        {
            if (fuelSystem != null)
            {
                fuelSystem.OnFuelChanged += HandleFuelChanged;
                fuelSystem.OnFuelDepleted += HandleFuelDepleted;
            }
        }

        private void OnDisable()
        {
            if (fuelSystem != null)
            {
                fuelSystem.OnFuelChanged -= HandleFuelChanged;
                fuelSystem.OnFuelDepleted -= HandleFuelDepleted;
            }
        }

        private void HandleFuelChanged(float current, float max)
        {
            float pct = max > 0f ? current / max : 0f;
            float threshold = fuelSystem != null ? fuelSystem.LowFuelThreshold : 0.15f;

            if (current <= 0.01f)
            {
                IsEmptyActive = true;
                IsLowFuelActive = true;
                return;
            }

            IsEmptyActive = false;
            if (pct <= threshold)
            {
                IsLowFuelActive = true;
                if (_lowWarningArmed || Time.unscaledTime - _lastWarningTime >= warningCooldownSeconds)
                {
                    _lowWarningArmed = false;
                    _lastWarningTime = Time.unscaledTime;
                    AudioManager.Instance?.PlayWarning();
                    OnLowFuelWarning?.Invoke(current);
                }
            }
            else if (pct > threshold + 0.05f)
            {
                IsLowFuelActive = false;
                _lowWarningArmed = true;
                OnFuelWarningCleared?.Invoke();
            }
        }

        private void HandleFuelDepleted()
        {
            IsEmptyActive = true;
            IsLowFuelActive = true;
            AudioManager.Instance?.PlayError();
            OnEmptyFuelWarning?.Invoke();
        }
    }
}
