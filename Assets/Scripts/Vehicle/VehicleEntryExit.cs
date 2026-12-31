using UnityEngine;
using Vybora.Core;
using Vybora.Environment;
using Vybora.Player;

namespace Vybora.Vehicle
{
    /// <summary>
    /// Handles safe player entry and exit for a vehicle, verifying proximity,
    /// checking obstacle clearance before placing the character outside, and switching camera/input states.
    /// </summary>
    [RequireComponent(typeof(VehicleController))]
    public class VehicleEntryExit : MonoBehaviour, IInteractable
    {
        [SerializeField] private float enterRange = 3.2f;
        [SerializeField] private Transform leftExitPoint;
        [SerializeField] private Transform rightExitPoint;
        [SerializeField] private LayerMask obstacleMask = ~0;
        [SerializeField] private VehicleCamera vehicleCamera;

        private VehicleController _vehicleController;
        private VehicleAudio _vehicleAudio;
        private GameObject _currentDriver;

        public string InteractionPrompt => _currentDriver == null ? "ENTER" : "EXIT";
        public Transform InteractionTransform => transform;
        public float InteractionRange => enterRange;
        public bool HasDriver => _currentDriver != null;

        private void Awake()
        {
            _vehicleController = GetComponent<VehicleController>();
            _vehicleAudio = GetComponent<VehicleAudio>();
            if (vehicleCamera == null && Camera.main != null)
            {
                vehicleCamera = Camera.main.GetComponent<VehicleCamera>();
            }
        }

        private void OnEnable()
        {
            InteractionManager.Instance?.Register(this);
        }

        private void OnDisable()
        {
            InteractionManager.Instance?.Unregister(this);
        }

        public void SetExitPoints(Transform left, Transform right)
        {
            leftExitPoint = left;
            rightExitPoint = right;
        }

        public bool CanInteract(GameObject interactor)
        {
            if (interactor == null) return false;
            if (_currentDriver != null) return false;
            float dist = Vector3.Distance(interactor.transform.position, transform.position);
            return dist <= enterRange + 0.6f;
        }

        public void Interact(GameObject interactor)
        {
            EnterVehicle(interactor);
        }

        public bool EnterVehicle(GameObject playerObj)
        {
            if (_currentDriver != null || playerObj == null) return false;
            if (Vector3.Distance(playerObj.transform.position, transform.position) > enterRange + 1.0f) return false;

            _currentDriver = playerObj;
            PlayerController pc = playerObj.GetComponent<PlayerController>();
            if (pc != null) pc.SetInputEnabled(false);

            playerObj.SetActive(false);
            _vehicleAudio?.PlayDoorOpen();
            _vehicleController.SetDriverInside(true);

            if (vehicleCamera == null && Camera.main != null)
            {
                vehicleCamera = Camera.main.GetComponent<VehicleCamera>();
            }
            vehicleCamera?.SetDrivingMode(true);
            GameManager.Instance?.SetState(GameState.Driving);
            return true;
        }

        public bool ExitVehicle()
        {
            if (_currentDriver == null) return false;

            // Safely brake to low speed before allowing exit
            if (_vehicleController.SpeedKmh > 18f)
            {
                _vehicleController.Body.linearVelocity *= 0.25f;
            }

            Vector3 exitPos = FindSafeExitPosition();
            float exitYaw = transform.eulerAngles.y;

            GameObject playerObj = _currentDriver;
            _currentDriver = null;

            _vehicleController.SetDriverInside(false);
            _vehicleAudio?.PlayDoorClose();

            playerObj.SetActive(true);
            PlayerController pc = playerObj.GetComponent<PlayerController>();
            if (pc != null)
            {
                pc.TeleportSafely(exitPos, exitYaw);
                pc.SetInputEnabled(true);
            }
            else
            {
                playerObj.transform.SetPositionAndRotation(exitPos, Quaternion.Euler(0f, exitYaw, 0f));
            }

            vehicleCamera?.SetDrivingMode(false);
            GameManager.Instance?.SetState(GameState.OnFoot);
            SaveManager.Instance?.SaveCurrentGame();
            return true;
        }

        private Vector3 FindSafeExitPosition()
        {
            Vector3[] candidates =
            {
                leftExitPoint != null ? leftExitPoint.position : transform.TransformPoint(new Vector3(-1.85f, 0.2f, 0.1f)),
                rightExitPoint != null ? rightExitPoint.position : transform.TransformPoint(new Vector3(1.85f, 0.2f, 0.1f)),
                transform.TransformPoint(new Vector3(0f, 0.2f, -3.2f)),
                transform.TransformPoint(new Vector3(0f, 0.2f, 3.2f)),
                transform.position + Vector3.up * 2.4f
            };

            int playerLayer = LayerMask.NameToLayer("Player");
            int checkMask = obstacleMask & ~(1 << LayerMask.NameToLayer("Ground")) & ~(playerLayer >= 0 ? (1 << playerLayer) : 0);

            foreach (Vector3 candidate in candidates)
            {
                Vector3 groundPos = SnapToGround(candidate);
                Vector3 p1 = groundPos + Vector3.up * 0.45f;
                Vector3 p2 = groundPos + Vector3.up * 1.55f;
                if (!Physics.CheckCapsule(p1, p2, 0.34f, checkMask, QueryTriggerInteraction.Ignore))
                {
                    return groundPos;
                }
            }

            return SnapToGround(candidates[4]);
        }

        private static Vector3 SnapToGround(Vector3 position)
        {
            if (Physics.Raycast(position + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 8f, ~0, QueryTriggerInteraction.Ignore))
            {
                return hit.point + Vector3.up * 0.08f;
            }
            return position;
        }
    }
}
