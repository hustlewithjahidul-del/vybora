using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Vybora.Core;
using Vybora.Environment;
using Vybora.Player;
using Vybora.Vehicle;

namespace Vybora.UI
{
    /// <summary>
    /// Touch-hold UI button helper for Android pedals, steering, run, and horn controls.
    /// </summary>
    public class HoldControlButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public bool IsPressed { get; private set; }
        public void OnPointerDown(PointerEventData eventData) => IsPressed = true;
        public void OnPointerUp(PointerEventData eventData) => IsPressed = false;
        public void OnPointerExit(PointerEventData eventData) => IsPressed = false;
    }

    /// <summary>
    /// Touch drag zone controlling the orbiting third-person / driving camera.
    /// </summary>
    public class CameraDragPanel : MonoBehaviour, IDragHandler
    {
        public VehicleCamera targetCamera;

        public void OnDrag(PointerEventData eventData)
        {
            if (targetCamera == null && Camera.main != null)
            {
                targetCamera = Camera.main.GetComponent<VehicleCamera>();
            }
            targetCamera?.AddLookDelta(eventData.delta);
        }
    }

    /// <summary>
    /// Touch virtual joystick for smooth 360-degree walking movement.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform handle;
        public float maxRadius = 65f;
        public Vector2 Value { get; private set; }

        private RectTransform _bg;

        private void Awake()
        {
            _bg = GetComponent<RectTransform>();
        }

        public void OnPointerDown(PointerEventData eventData) => OnDrag(eventData);

        public void OnDrag(PointerEventData eventData)
        {
            if (_bg == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_bg, eventData.position, eventData.pressEventCamera, out Vector2 local);
            Vector2 clamped = Vector2.ClampMagnitude(local, maxRadius);
            if (handle != null) handle.anchoredPosition = clamped;
            Value = clamped / maxRadius;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Value = Vector2.zero;
            if (handle != null) handle.anchoredPosition = Vector2.zero;
        }
    }

    /// <summary>
    /// Coordinates on-foot and driving Android touchscreen controls cleanly by GameState.
    /// </summary>
    public class MobileControls : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject walkingPanel;
        [SerializeField] private GameObject drivingPanel;

        [Header("Walking Controls")]
        [SerializeField] private VirtualJoystick joystick;
        [SerializeField] private HoldControlButton runButton;
        [SerializeField] private Button interactButton;
        [SerializeField] private Text interactButtonLabel;

        [Header("Driving Controls")]
        [SerializeField] private HoldControlButton steerLeftBtn;
        [SerializeField] private HoldControlButton steerRightBtn;
        [SerializeField] private HoldControlButton gasBtn;
        [SerializeField] private HoldControlButton brakeBtn;
        [SerializeField] private HoldControlButton reverseBtn;
        [SerializeField] private HoldControlButton handbrakeBtn;
        [SerializeField] private HoldControlButton hornBtn;
        [SerializeField] private Button cameraSwitchBtn;
        [SerializeField] private Button exitVehicleBtn;
        [SerializeField] private Button headlightsBtn;
        [SerializeField] private Button timeOfDayBtn;
        [SerializeField] private Button settingsBtn;
        [SerializeField] private GameObject settingsPanel;

        private PlayerController _player;
        private PlayerInteraction _interaction;
        private VehicleInput _vehicleInput;
        private VehicleController _vehicle;
        private VehicleEntryExit _entryExit;
        private VehicleCamera _camera;

        public void WireWalking(GameObject panel, VirtualJoystick joy, HoldControlButton run, Button interact, Text interactLabel)
        {
            walkingPanel = panel;
            joystick = joy;
            runButton = run;
            interactButton = interact;
            interactButtonLabel = interactLabel;
        }

        public void WireDriving(
            GameObject panel, HoldControlButton left, HoldControlButton right,
            HoldControlButton gas, HoldControlButton brake, HoldControlButton rev,
            HoldControlButton hbrake, HoldControlButton horn, Button camBtn, Button exitBtn,
            Button lightsBtn, Button todBtn, Button setBtn, GameObject setPanel)
        {
            drivingPanel = panel;
            steerLeftBtn = left;
            steerRightBtn = right;
            gasBtn = gas;
            brakeBtn = brake;
            reverseBtn = rev;
            handbrakeBtn = hbrake;
            hornBtn = horn;
            cameraSwitchBtn = camBtn;
            exitVehicleBtn = exitBtn;
            headlightsBtn = lightsBtn;
            timeOfDayBtn = todBtn;
            settingsBtn = setBtn;
            settingsPanel = setPanel;
        }

        private void Start()
        {
            BindSceneRefs();

            if (interactButton != null) interactButton.onClick.AddListener(OnInteractClicked);
            if (cameraSwitchBtn != null) cameraSwitchBtn.onClick.AddListener(() => { AudioManager.Instance?.PlayClick(); _camera?.CycleViewMode(); });
            if (exitVehicleBtn != null) exitVehicleBtn.onClick.AddListener(OnExitVehicleClicked);
            if (headlightsBtn != null) headlightsBtn.onClick.AddListener(() => { AudioManager.Instance?.PlayClick(); _vehicle?.ToggleHeadlights(); });
            if (timeOfDayBtn != null) timeOfDayBtn.onClick.AddListener(() => { AudioManager.Instance?.PlayClick(); EnvironmentManager.Instance?.CycleTimeOfDay(); });
            if (settingsBtn != null) settingsBtn.onClick.AddListener(OnToggleSettings);
        }

        private void BindSceneRefs()
        {
            if (_player == null)
            {
                var p = GameObject.FindWithTag("Player");
                if (p != null)
                {
                    _player = p.GetComponent<PlayerController>();
                    _interaction = p.GetComponent<PlayerInteraction>();
                }
            }

            if (_vehicle == null)
            {
                var v = GameObject.FindWithTag("Vehicle");
                if (v != null)
                {
                    _vehicle = v.GetComponent<VehicleController>();
                    _vehicleInput = v.GetComponent<VehicleInput>();
                    _entryExit = v.GetComponent<VehicleEntryExit>();
                }
            }

            if (_camera == null && Camera.main != null)
            {
                _camera = Camera.main.GetComponent<VehicleCamera>();
            }
        }

        private void Update()
        {
            if (_vehicle == null || _camera == null) BindSceneRefs();

            GameState state = GameManager.Instance != null ? GameManager.Instance.CurrentState : GameState.OnFoot;
            bool onFoot = state == GameState.OnFoot;
            bool driving = state == GameState.Driving;

            if (walkingPanel != null) walkingPanel.SetActive(onFoot);
            if (drivingPanel != null) drivingPanel.SetActive(driving);

            if (onFoot && _player != null)
            {
                Vector2 joyVal = joystick != null ? joystick.Value : Vector2.zero;
                bool runHeld = runButton != null && runButton.IsPressed;
                _player.SetMobileInput(joyVal, runHeld);

                if (interactButton != null)
                {
                    IInteractable target = _interaction != null ? _interaction.CurrentInteractable : null;
                    interactButton.gameObject.SetActive(target != null);
                    if (target != null && interactButtonLabel != null)
                    {
                        interactButtonLabel.text = target.InteractionPrompt;
                    }
                }
            }

            if (driving && _vehicleInput != null)
            {
                float steer = 0f;
                if (steerLeftBtn != null && steerLeftBtn.IsPressed) steer -= 1f;
                if (steerRightBtn != null && steerRightBtn.IsPressed) steer += 1f;

                _vehicleInput.SetMobileSteer(steer);
                _vehicleInput.SetMobileThrottle(gasBtn != null && gasBtn.IsPressed ? 1f : 0f);
                _vehicleInput.SetMobileBrake(brakeBtn != null && brakeBtn.IsPressed ? 1f : 0f);
                _vehicleInput.SetMobileReverse(reverseBtn != null && reverseBtn.IsPressed);
                _vehicleInput.SetMobileHandbrake(handbrakeBtn != null && handbrakeBtn.IsPressed);
                _vehicleInput.SetMobileHorn(hornBtn != null && hornBtn.IsPressed);
            }
        }

        private void OnInteractClicked()
        {
            _interaction?.TriggerCurrentInteraction();
        }

        private void OnExitVehicleClicked()
        {
            AudioManager.Instance?.PlayClick();
            _entryExit?.ExitVehicle();
        }

        private void OnToggleSettings()
        {
            AudioManager.Instance?.PlayClick();
            if (settingsPanel != null) settingsPanel.SetActive(!settingsPanel.activeSelf);
        }
    }
}
