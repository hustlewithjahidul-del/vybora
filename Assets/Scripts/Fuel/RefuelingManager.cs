using System;
using UnityEngine;
using Vybora.Core;
using Vybora.Vehicle;

namespace Vybora.Fuel
{
    public enum RefuelResult
    {
        Success,
        VehicleNotStationary,
        NoVehicleInZone,
        TankAlreadyFull,
        InsufficientFunds,
        InvalidAmount
    }

    /// <summary>
    /// Attached to petrol station fuel pump zones. Tracks when the player's vehicle
    /// is parked close to a pump and performs validated refueling transactions.
    /// </summary>
    public class RefuelingManager : MonoBehaviour
    {
        public static RefuelingManager ActiveStation { get; private set; }

        [Header("Station Config")]
        [SerializeField] private string stationName = "VYBORA Central Fuel";
        [SerializeField] private float pricePerLitre = 1.65f;
        [SerializeField] private float detectionRadius = 5.5f;

        public string StationName => stationName;
        public float PricePerLitre => pricePerLitre;
        public VehicleController NearbyVehicle { get; private set; }
        public FuelSystem NearbyFuelSystem { get; private set; }
        public bool IsVehicleInZone => NearbyVehicle != null && NearbyFuelSystem != null;

        public event Action<bool> OnVehicleZoneChanged;
        public event Action<RefuelResult, float, float> OnRefuelCompleted;

        private void Awake()
        {
            if (GameManager.Instance != null)
            {
                pricePerLitre = GameManager.Instance.FuelPricePerLitre;
            }
        }

        private void Update()
        {
            GameObject carObj = GameObject.FindWithTag("Vehicle");
            if (carObj == null)
            {
                SetNearbyVehicle(null);
                return;
            }

            float dist = Vector3.Distance(transform.position, carObj.transform.position);
            if (dist <= detectionRadius)
            {
                SetNearbyVehicle(carObj);
            }
            else if (NearbyVehicle != null && NearbyVehicle.gameObject == carObj)
            {
                SetNearbyVehicle(null);
            }
        }

        private void SetNearbyVehicle(GameObject carObj)
        {
            bool hadVehicle = NearbyVehicle != null;
            bool hasVehicle = carObj != null;

            if (hasVehicle)
            {
                NearbyVehicle = carObj.GetComponent<VehicleController>();
                NearbyFuelSystem = carObj.GetComponent<FuelSystem>();
                ActiveStation = this;
            }
            else
            {
                NearbyVehicle = null;
                NearbyFuelSystem = null;
                if (ActiveStation == this) ActiveStation = null;
            }

            if (hadVehicle != hasVehicle)
            {
                if (hasVehicle) AudioManager.Instance?.PlayUI("pump_activate", 0.7f);
                OnVehicleZoneChanged?.Invoke(hasVehicle);
            }
        }

        public RefuelResult TryRefuel(float requestedLitres, out float litresAdded, out float totalCost)
        {
            litresAdded = 0f;
            totalCost = 0f;

            if (!IsVehicleInZone) return RefuelResult.NoVehicleInZone;
            if (!NearbyVehicle.IsStationary) return RefuelResult.VehicleNotStationary;
            if (requestedLitres <= 0.01f) return RefuelResult.InvalidAmount;

            float space = NearbyFuelSystem.MaxFuelCapacity - NearbyFuelSystem.CurrentFuel;
            if (space <= 0.05f) return RefuelResult.TankAlreadyFull;

            float clampedLitres = Mathf.Min(requestedLitres, space);
            totalCost = clampedLitres * pricePerLitre;

            if (GameManager.Instance != null && !GameManager.Instance.TrySpendCash(totalCost))
            {
                return RefuelResult.InsufficientFunds;
            }

            litresAdded = NearbyFuelSystem.AddFuel(clampedLitres);
            AudioManager.Instance?.PlayUI("refuel_flow", 0.85f);
            AudioManager.Instance?.PlayUI("pump_confirm", 0.9f);
            SaveManager.Instance?.SaveCurrentGame();

            OnRefuelCompleted?.Invoke(RefuelResult.Success, litresAdded, totalCost);
            return RefuelResult.Success;
        }
    }
}
