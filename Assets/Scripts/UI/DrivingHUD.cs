using UnityEngine;
using UnityEngine.UI;
using Vybora.Core;
using Vybora.Fuel;
using Vybora.Vehicle;

namespace Vybora.UI
{
    /// <summary>
    /// Displays live speed, gear, engine state, fuel percentage bar, LOW FUEL / EMPTY FUEL
    /// alerts, cash balance, and contextual REFUEL button when parked at a petrol station.
    /// </summary>
    public class DrivingHUD : MonoBehaviour
    {
        [SerializeField] private GameObject hudRoot;
        [SerializeField] private Text speedText;
        [SerializeField] private Text gearText;
        [SerializeField] private Text engineText;
        [SerializeField] private Text fuelPercentText;
        [SerializeField] private Text cashText;
        [SerializeField] private Slider fuelBar;
        [SerializeField] private Image fuelBarFill;
        [SerializeField] private GameObject lowFuelBanner;
        [SerializeField] private Text lowFuelBannerText;
        [SerializeField] private Button refuelButton;
        [SerializeField] private RefuelUI refuelUI;

        private VehicleController _vc;
        private FuelSystem _fuel;
        private FuelWarning _warning;

        public void WireReferences(
            GameObject root, Text speed, Text gear, Text engine, Text fuelPct, Text cash,
            Slider fBar, Image fFill, GameObject banner, Text bannerText, Button refuelBtn, RefuelUI rUi)
        {
            hudRoot = root;
            speedText = speed;
            gearText = gear;
            engineText = engine;
            fuelPercentText = fuelPct;
            cashText = cash;
            fuelBar = fBar;
            fuelBarFill = fFill;
            lowFuelBanner = banner;
            lowFuelBannerText = bannerText;
            refuelButton = refuelBtn;
            refuelUI = rUi;
        }

        private void Start()
        {
            FindVehicleComponents();
            if (refuelButton != null)
            {
                refuelButton.onClick.AddListener(OnRefuelButtonClicked);
                refuelButton.gameObject.SetActive(false);
            }
            if (lowFuelBanner != null) lowFuelBanner.SetActive(false);
        }

        private void FindVehicleComponents()
        {
            GameObject carObj = GameObject.FindWithTag("Vehicle");
            if (carObj == null) return;
            _vc = carObj.GetComponent<VehicleController>();
            _fuel = carObj.GetComponent<FuelSystem>();
            _warning = carObj.GetComponent<FuelWarning>();
        }

        private void Update()
        {
            if (_vc == null) FindVehicleComponents();

            bool driving = GameManager.Instance != null &&
                           (GameManager.Instance.CurrentState == GameState.Driving ||
                            GameManager.Instance.CurrentState == GameState.Refueling);

            if (hudRoot != null) hudRoot.SetActive(driving);
            if (!driving || _vc == null) return;

            if (speedText != null) speedText.text = $"{Mathf.RoundToInt(_vc.SpeedKmh)}";
            if (gearText != null) gearText.text = _vc.CurrentGearLabel;
            if (engineText != null)
            {
                engineText.text = _vc.IsEngineOn ? "ENGINE ON" : (_fuel != null && _fuel.IsEmpty ? "OUT OF FUEL" : "ENGINE OFF");
                engineText.color = _vc.IsEngineOn ? new Color(0.28f, 0.92f, 0.56f) : new Color(0.95f, 0.35f, 0.30f);
            }

            if (_fuel != null)
            {
                float pct = _fuel.FuelPercent;
                if (fuelBar != null) fuelBar.value = pct;
                if (fuelPercentText != null) fuelPercentText.text = $"FUEL {Mathf.RoundToInt(pct * 100f)}% ({_fuel.CurrentFuel:F1}L)";
                if (fuelBarFill != null)
                {
                    if (_fuel.IsEmpty) fuelBarFill.color = new Color(0.9f, 0.15f, 0.15f);
                    else if (_fuel.IsLowFuel) fuelBarFill.color = new Color(0.98f, 0.65f, 0.12f);
                    else fuelBarFill.color = new Color(0.18f, 0.85f, 0.55f);
                }

                if (lowFuelBanner != null)
                {
                    bool showBanner = _fuel.IsEmpty || _fuel.IsLowFuel || (_warning != null && _warning.IsLowFuelActive);
                    lowFuelBanner.SetActive(showBanner);
                    if (showBanner && lowFuelBannerText != null)
                    {
                        lowFuelBannerText.text = _fuel.IsEmpty
                            ? "EMPTY FUEL — Coast to a petrol station"
                            : $"LOW FUEL — {_fuel.CurrentFuel:F1}L left — Visit Petrol Station";
                    }
                }
            }

            if (cashText != null && GameManager.Instance != null)
            {
                cashText.text = $"${GameManager.Instance.CashBalance:F2}";
            }

            bool canRefuel = RefuelingManager.ActiveStation != null && RefuelingManager.ActiveStation.IsVehicleInZone;
            if (refuelButton != null)
            {
                refuelButton.gameObject.SetActive(canRefuel);
            }
        }

        private void OnRefuelButtonClicked()
        {
            AudioManager.Instance?.PlayClick();
            if (refuelUI != null && RefuelingManager.ActiveStation != null)
            {
                refuelUI.Open(RefuelingManager.ActiveStation);
            }
        }
    }
}
