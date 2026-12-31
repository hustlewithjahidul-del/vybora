using UnityEngine;
using Vybora.Core;

namespace Vybora.Vehicle
{
    public enum CameraViewMode
    {
        Chase,
        CloseChase,
        Hood
    }

    /// <summary>
    /// Unified smooth camera controller for both third-person on-foot exploration
    /// and multi-angle vehicle driving, with touch orbit and SphereCast obstacle avoidance.
    /// </summary>
    public class VehicleCamera : MonoBehaviour
    {
        [Header("Targets")]
        [SerializeField] private Transform playerTarget;
        [SerializeField] private Transform vehicleTarget;
        [SerializeField] private VehicleController vehicleController;

        [Header("Player Camera")]
        [SerializeField] private float playerDistance = 4.6f;
        [SerializeField] private float playerMinDistance = 1.6f;
        [SerializeField] private float playerHeightOffset = 1.55f;
        [SerializeField] private float playerPitchMin = -18f;
        [SerializeField] private float playerPitchMax = 55f;

        [Header("Vehicle Camera")]
        [SerializeField] private float vehicleDistance = 6.8f;
        [SerializeField] private float vehicleHeight = 2.65f;
        [SerializeField] private float vehicleLookHeight = 1.15f;
        [SerializeField] private float baseFov = 60f;
        [SerializeField] private float maxSpeedFov = 74f;

        [Header("Collision & Smoothing")]
        [SerializeField] private float collisionRadius = 0.28f;
        [SerializeField] private LayerMask collisionMask = ~0;
        [SerializeField] private float sensitivity = 1.0f;
        [SerializeField] private float followSharpness = 9f;

        public CameraViewMode CurrentMode { get; private set; } = CameraViewMode.Chase;
        public float Sensitivity
        {
            get => sensitivity;
            set
            {
                sensitivity = Mathf.Clamp(value, 0.25f, 3.0f);
                if (SaveManager.Instance != null)
                {
                    SaveManager.Instance.CurrentData.cameraSensitivity = sensitivity;
                }
            }
        }

        private Camera _cam;
        private float _yaw;
        private float _pitch = 16f;
        private float _vehicleOrbitTimer;
        private bool _isDrivingMode;
        private Vector3 _velocity;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            if (_cam == null) _cam = Camera.main;
            if (SaveManager.Instance != null)
            {
                sensitivity = SaveManager.Instance.CurrentData.cameraSensitivity;
            }
        }

        public void SetTargets(Transform player, Transform vehicle, VehicleController vc)
        {
            playerTarget = player;
            vehicleTarget = vehicle;
            vehicleController = vc;
            if (player != null)
            {
                _yaw = player.eulerAngles.y;
            }
        }

        public void SetDrivingMode(bool driving)
        {
            _isDrivingMode = driving;
            if (driving && vehicleTarget != null)
            {
                _yaw = vehicleTarget.eulerAngles.y;
                _pitch = 14f;
                _vehicleOrbitTimer = 0f;
            }
            else if (playerTarget != null)
            {
                _yaw = playerTarget.eulerAngles.y;
                _pitch = 16f;
            }
        }

        public void AddLookDelta(Vector2 delta)
        {
            float scale = 0.18f * sensitivity;
            _yaw += delta.x * scale;
            _pitch = Mathf.Clamp(_pitch - delta.y * scale, playerPitchMin, playerPitchMax);
            if (_isDrivingMode) _vehicleOrbitTimer = 2.2f;
        }

        public void CycleViewMode()
        {
            CurrentMode = CurrentMode switch
            {
                CameraViewMode.Chase => CameraViewMode.CloseChase,
                CameraViewMode.CloseChase => CameraViewMode.Hood,
                _ => CameraViewMode.Chase
            };
        }

        private void LateUpdate()
        {
            // Optional right-mouse look in Editor/desktop testing
            if (Input.GetMouseButton(1))
            {
                AddLookDelta(new Vector2(Input.GetAxis("Mouse X") * 12f, Input.GetAxis("Mouse Y") * 12f));
            }

            if (_isDrivingMode && vehicleTarget != null)
            {
                UpdateVehicleCamera();
            }
            else if (playerTarget != null)
            {
                UpdatePlayerCamera();
            }
        }

        private void UpdatePlayerCamera()
        {
            Vector3 pivot = playerTarget.position + Vector3.up * playerHeightOffset;
            Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 desiredOffset = rot * (Vector3.back * playerDistance);
            Vector3 desiredPos = ResolveObstacle(pivot, pivot + desiredOffset, playerMinDistance);

            transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref _velocity, 1f / Mathf.Max(2f, followSharpness));
            transform.LookAt(pivot);

            if (_cam != null)
            {
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, baseFov, Time.deltaTime * 5f);
            }
        }

        private void UpdateVehicleCamera()
        {
            if (CurrentMode == CameraViewMode.Hood)
            {
                Vector3 hoodPos = vehicleTarget.TransformPoint(new Vector3(0f, 1.38f, 0.72f));
                Vector3 lookTarget = vehicleTarget.TransformPoint(new Vector3(0f, 1.25f, 18f));
                transform.position = hoodPos;
                transform.rotation = Quaternion.LookRotation(lookTarget - hoodPos, Vector3.up);
                UpdateDynamicFov();
                return;
            }

            if (_vehicleOrbitTimer > 0f)
            {
                _vehicleOrbitTimer -= Time.deltaTime;
            }
            else
            {
                float targetYaw = vehicleTarget.eulerAngles.y;
                _yaw = Mathf.LerpAngle(_yaw, targetYaw, Time.deltaTime * 4.5f);
                _pitch = Mathf.Lerp(_pitch, 13f, Time.deltaTime * 3.5f);
            }

            float dist = CurrentMode == CameraViewMode.CloseChase ? vehicleDistance * 0.72f : vehicleDistance;
            float height = CurrentMode == CameraViewMode.CloseChase ? vehicleHeight * 0.82f : vehicleHeight;

            Vector3 pivot = vehicleTarget.position + Vector3.up * vehicleLookHeight;
            Quaternion orbit = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 desiredPos = pivot + orbit * (Vector3.back * dist) + Vector3.up * (height * 0.25f);
            desiredPos = ResolveObstacle(pivot, desiredPos, 2.0f);

            transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref _velocity, 1f / Mathf.Max(3f, followSharpness));
            transform.LookAt(pivot + vehicleTarget.forward * 1.6f);
            UpdateDynamicFov();
        }

        private void UpdateDynamicFov()
        {
            if (_cam == null) return;
            float speedT = vehicleController != null ? Mathf.Clamp01(vehicleController.SpeedKmh / 140f) : 0f;
            float targetFov = Mathf.Lerp(baseFov, maxSpeedFov, speedT);
            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, Time.deltaTime * 4f);
        }

        private Vector3 ResolveObstacle(Vector3 origin, Vector3 desired, float minDistance)
        {
            Vector3 dir = desired - origin;
            float dist = dir.magnitude;
            if (dist <= 0.01f) return origin;
            dir /= dist;

            int ignoreMask = collisionMask & ~(1 << LayerMask.NameToLayer("Player"));
            if (Physics.SphereCast(origin, collisionRadius, dir, out RaycastHit hit, dist, ignoreMask, QueryTriggerInteraction.Ignore))
            {
                float safeDist = Mathf.Clamp(hit.distance - 0.15f, minDistance, dist);
                return origin + dir * safeDist;
            }
            return desired;
        }
    }
}
