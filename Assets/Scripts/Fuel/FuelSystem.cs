using System;
using UnityEngine;
using Vybora.Core;
using Vybora.Vehicle;

namespace Vybora.Fuel
{
    /// <summary>
    /// Genuine fuel simulation: capacity 60L, starts at 60L, consumes fuel based on
    /// engine state, idle time, speed, acceleration, and engine load. Zero fuel stops
    /// powered acceleration while allowing coasting, steering, and braking.
    /// </summary>
    public class FuelSystem : MonoBehaviour
    {
        [Header("Fuel Configuration")]
        [SerializeField] private float maxFuelCapacity = 60f;
        [SerializeField] private float initialFuel = 60f;
        [SerializeField] [UnityEngine.Range(0.05f, 0.4f)] private float lowFuelThreshold = 0.15f;

        [Header("Consumption Tuning (enjoyable mobile pace)")]
        [SerializeField] private float idleLitresPerSecond = 0.008f;
        [SerializeField] private float speedLitresPerKmhPerSec = 0.0018f;
        [SerializeField] private float throttleLoadMultiplier = 0.14f;

        [SerializeField] private VehicleController vehicleController;

        public float MaxFuelCapacity => maxFuelCapacity;
        public float CurrentFuel { get; private set; }
        public float FuelPercent => maxFuelCapacity > 0f ? Mathf.Clamp01(CurrentFuel / maxFuelCapacity) : 0f;
        public float LowFuelThreshold => lowFuelThreshold;
        public bool IsLowFuel => FuelPercent <= lowFuelThreshold && CurrentFuel > 0.01f;
        public bool IsEmpty => CurrentFuel <= 0.01f;

        public event Action<float, float> OnFuelChanged;
        public event Action OnFuelDepleted;

        private bool _depletedNotified;

        private void Awake()
        {
            if (vehicleController == null) vehicleController = GetComponent<VehicleController>();
            CurrentFuel = Mathf.Clamp(initialFuel, 0f, maxFuelCapacity);
        }

        private void Start()
        {
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentData.maxFuelLitres > 0f)
            {
                maxFuelCapacity = SaveManager.Instance.CurrentData.maxFuelLitres;
                CurrentFuel = Mathf.Clamp(SaveManager.Instance.CurrentData.currentFuelLitres, 0f, maxFuelCapacity);
            }
            _depletedNotified = IsEmpty;
            OnFuelChanged?.Invoke(CurrentFuel, maxFuelCapacity);
        }

        private void Update()
        {
            if (vehicleController == null || !vehicleController.IsEngineOn || IsEmpty)
            {
                return;
            }

            float speedFactor = vehicleController.SpeedKmh * speedLitresPerKmhPerSec;
            float loadFactor = (vehicleController.ThrottleInput + vehicleController.EngineLoad * 0.5f) * throttleLoadMultiplier;
            float consumptionPerSec = idleLitresPerSecond + speedFactor + loadFactor;

            ConsumeFuel(consumptionPerSec * Time.deltaTime);
        }

        public void ConsumeFuel(float litres)
        {
            if (litres <= 0f || IsEmpty) return;

            CurrentFuel = Mathf.Max(0f, CurrentFuel - litres);
            OnFuelChanged?.Invoke(CurrentFuel, maxFuelCapacity);

            if (IsEmpty && !_depletedNotified)
            {
                _depletedNotified = true;
                OnFuelDepleted?.Invoke();
                SaveManager.Instance?.SaveFuelState(0f, maxFuelCapacity);
            }
        }

        public float AddFuel(float litres)
        {
            if (litres <= 0f) return 0f;
            float previous = CurrentFuel;
            CurrentFuel = Mathf.Min(maxFuelCapacity, CurrentFuel + litres);
            float added = CurrentFuel - previous;

            if (added > 0f)
            {
                if (CurrentFuel > 0.1f) _depletedNotified = false;
                OnFuelChanged?.Invoke(CurrentFuel, maxFuelCapacity);
                SaveManager.Instance?.SaveFuelState(CurrentFuel, maxFuelCapacity);
            }
            return added;
        }

        /// <summary>
        /// Helper for QA testing low-fuel warnings quickly without waiting.
        /// </summary>
        public void SetFuelForTesting(float litres)
        {
            CurrentFuel = Mathf.Clamp(litres, 0f, maxFuelCapacity);
            _depletedNotified = IsEmpty;
            OnFuelChanged?.Invoke(CurrentFuel, maxFuelCapacity);
        }
    }
}
