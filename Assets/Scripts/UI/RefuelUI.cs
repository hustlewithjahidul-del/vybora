using UnityEngine;
using UnityEngine.UI;
using Vybora.Core;
using Vybora.Fuel;

namespace Vybora.UI
{
    /// <summary>
    /// Interactive petrol station refueling UI supporting +L/-L, 25%, 50%, Full Tank,
    /// live price calculation, stationary verification, and completion confirmation.
    /// </summary>
    public class RefuelUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Text stationTitleText;
        [SerializeField] private Text currentFuelText;
        [SerializeField] private Text selectedLitresText;
        [SerializeField] private Text pricePerLitreText;
        [SerializeField] private Text totalCostText;
        [SerializeField] private Text feedbackText;
        [SerializeField] private Button minusBtn;
        [SerializeField] private Button plusBtn;
        [SerializeField] private Button pct25Btn;
        [SerializeField] private Button pct50Btn;
        [SerializeField] private Button fullBtn;
        [SerializeField] private Button confirmBtn;
        [SerializeField] private Button closeBtn;

        private RefuelingManager _station;
        private float _selectedLitres;

        public void WireReferences(
            GameObject panelObj, Text title, Text current, Text selected, Text pricePerL, Text total, Text feedback,
            Button minus, Button plus, Button p25, Button p50, Button full, Button confirm, Button close)
        {
            panel = panelObj;
            stationTitleText = title;
            currentFuelText = current;
            selectedLitresText = selected;
            pricePerLitreText = pricePerL;
            totalCostText = total;
            feedbackText = feedback;
            minusBtn = minus;
            plusBtn = plus;
            pct25Btn = p25;
            pct50Btn = p50;
            fullBtn = full;
            confirmBtn = confirm;
            closeBtn = close;
        }

        private void Awake()
        {
            if (minusBtn != null) minusBtn.onClick.AddListener(() => AdjustLitres(-5f));
            if (plusBtn != null) plusBtn.onClick.AddListener(() => AdjustLitres(5f));
            if (pct25Btn != null) pct25Btn.onClick.AddListener(() => SelectFraction(0.25f));
            if (pct50Btn != null) pct50Btn.onClick.AddListener(() => SelectFraction(0.50f));
            if (fullBtn != null) fullBtn.onClick.AddListener(() => SelectFraction(1.0f));
            if (confirmBtn != null) confirmBtn.onClick.AddListener(OnConfirmClicked);
            if (closeBtn != null) closeBtn.onClick.AddListener(Close);
            if (panel != null) panel.SetActive(false);
        }

        public void Open(RefuelingManager station)
        {
            _station = station;
            if (_station == null || !_station.IsVehicleInZone) return;

            if (panel != null) panel.SetActive(true);
            if (feedbackText != null) feedbackText.text = "Select fuel quantity to add.";
            SelectFraction(1.0f);
            GameManager.Instance?.SetState(GameState.Refueling);
            RefreshDisplay();
        }

        public void Close()
        {
            AudioManager.Instance?.PlayClick();
            if (panel != null) panel.SetActive(false);
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Refueling)
            {
                GameManager.Instance.SetState(GameState.Driving);
            }
        }

        private void AdjustLitres(float delta)
        {
            AudioManager.Instance?.PlayClick();
            float maxAdd = GetAvailableSpace();
            _selectedLitres = Mathf.Clamp(_selectedLitres + delta, 0f, maxAdd);
            RefreshDisplay();
        }

        private void SelectFraction(float fraction)
        {
            AudioManager.Instance?.PlayClick();
            if (_station == null || _station.NearbyFuelSystem == null) return;
            float maxCap = _station.NearbyFuelSystem.MaxFuelCapacity;
            float space = GetAvailableSpace();
            _selectedLitres = Mathf.Clamp(maxCap * fraction, 0f, space);
            RefreshDisplay();
        }

        private float GetAvailableSpace()
        {
            if (_station == null || _station.NearbyFuelSystem == null) return 0f;
            return Mathf.Max(0f, _station.NearbyFuelSystem.MaxFuelCapacity - _station.NearbyFuelSystem.CurrentFuel);
        }

        private void RefreshDisplay()
        {
            if (_station == null || _station.NearbyFuelSystem == null) return;
            FuelSystem f = _station.NearbyFuelSystem;

            if (stationTitleText != null) stationTitleText.text = _station.StationName.ToUpperInvariant();
            if (currentFuelText != null) currentFuelText.text = $"Current Fuel: {f.CurrentFuel:F1} / {f.MaxFuelCapacity:F0} L ({Mathf.RoundToInt(f.FuelPercent * 100f)}%)";
            if (selectedLitresText != null) selectedLitresText.text = $"{_selectedLitres:F1} L";
            if (pricePerLitreText != null) pricePerLitreText.text = $"Price: ${_station.PricePerLitre:F2} / L";
            if (totalCostText != null) totalCostText.text = $"Total: ${_selectedLitres * _station.PricePerLitre:F2}";
        }

        private void OnConfirmClicked()
        {
            if (_station == null) return;
            RefuelResult result = _station.TryRefuel(_selectedLitres, out float added, out float cost);

            switch (result)
            {
                case RefuelResult.Success:
                    if (feedbackText != null) feedbackText.text = $"Refueled +{added:F1}L for ${cost:F2}. Ready to drive!";
                    _selectedLitres = 0f;
                    break;
                case RefuelResult.VehicleNotStationary:
                    AudioManager.Instance?.PlayError();
                    if (feedbackText != null) feedbackText.text = "Bring the vehicle to a complete stop first.";
                    break;
                case RefuelResult.TankAlreadyFull:
                    if (feedbackText != null) feedbackText.text = "Your tank is already full!";
                    break;
                case RefuelResult.InsufficientFunds:
                    AudioManager.Instance?.PlayError();
                    if (feedbackText != null) feedbackText.text = "Insufficient cash balance for this amount.";
                    break;
                default:
                    AudioManager.Instance?.PlayError();
                    if (feedbackText != null) feedbackText.text = "Select a valid fuel amount above 0 L.";
                    break;
            }
            RefreshDisplay();
        }
    }
}
