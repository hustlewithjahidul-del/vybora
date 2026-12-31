using System;
using UnityEngine;
using Vybora.Fuel;

namespace Vybora.Vehicle
{
    /// <summary>
    /// Realistic four-wheel vehicle controller using Unity WheelColliders.
    /// Includes tuned suspension, center of mass, braking, reverse, handbrake,
    /// automatic gear shifting, headlights/brake lights, and fuel-aware coasting.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class VehicleController : MonoBehaviour
    {
        [Header("Wheel Colliders")]
        [SerializeField] private WheelCollider frontLeftCollider;
        [SerializeField] private WheelCollider frontRightCollider;
        [SerializeField] private WheelCollider rearLeftCollider;
        [SerializeField] private WheelCollider rearRightCollider;

        [Header("Wheel Visual Meshes")]
        [SerializeField] private Transform frontLeftMesh;
        [SerializeField] private Transform frontRightMesh;
        [SerializeField] private Transform rearLeftMesh;
        [SerializeField] private Transform rearRightMesh;

        [Header("Physics Tuning")]
        [SerializeField] private float vehicleMass = 1380f;
        [SerializeField] private Vector3 centerOfMassOffset = new Vector3(0f, -0.45f, 0.1f);
        [SerializeField] private float maxMotorTorque = 2400f;
        [SerializeField] private float maxBrakeTorque = 3600f;
        [SerializeField] private float handbrakeTorque = 5200f;
        [SerializeField] private float maxSteerAngle = 31f;
        [SerializeField] private float highSpeedSteerFactor = 0.45f;
        [SerializeField] private float topSpeedKmh = 165f;
        [SerializeField] private float topReverseKmh = 42f;
        [SerializeField] private float antiRollStrength = 6500f;

        [Header("Lights")]
        [SerializeField] private Light[] headlights;
        [SerializeField] private Renderer[] brakeLightRenderers;
        [SerializeField] private Renderer[] headlightRenderers;

        [Header("References")]
        [SerializeField] private VehicleInput vehicleInput;
        [SerializeField] private FuelSystem fuelSystem;

        public Rigidbody Body { get; private set; }
        public float SpeedKmh { get; private set; }
        public float ForwardSpeedMs { get; private set; }
        public float EngineRpm { get; private set; } = 850f;
        public float EngineLoad { get; private set; }
        public string CurrentGearLabel { get; private set; } = "P";
        public int CurrentGearIndex { get; private set; }
        public bool IsEngineOn { get; private set; }
        public bool IsDriverInside { get; private set; }
        public bool IsBraking { get; private set; }
        public bool IsHandbrakeActive { get; private set; }
        public bool HeadlightsOn { get; private set; } = true;
        public bool IsStationary => SpeedKmh < 1.5f;
        public float ThrottleInput { get; private set; }
        public float SteerInput { get; private set; }
        public float MaxSlip { get; private set; }

        public event Action<bool> OnEngineStateChanged;
        public event Action<bool> OnHeadlightsChanged;

        private readonly float[] _gearSpeedThresholds = { 0f, 28f, 54f, 82f, 118f, 165f };
        private MaterialPropertyBlock _brakeBlock;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private void Awake()
        {
            Body = GetComponent<Rigidbody>();
            Body.mass = vehicleMass;
            Body.centerOfMass = centerOfMassOffset;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            if (vehicleInput == null) vehicleInput = GetComponent<VehicleInput>();
            if (fuelSystem == null) fuelSystem = GetComponent<FuelSystem>();

            _brakeBlock = new MaterialPropertyBlock();
            ConfigureWheelSuspension();
            SetHeadlights(false);
            UpdateBrakeLights(false);
        }

        public void ConfigureReferences(
            WheelCollider fl, WheelCollider fr, WheelCollider rl, WheelCollider rr,
            Transform flMesh, Transform frMesh, Transform rlMesh, Transform rrMesh,
            Light[] frontLights = null, Renderer[] brakeRenderers = null, Renderer[] frontRenderers = null)
        {
            frontLeftCollider = fl;
            frontRightCollider = fr;
            rearLeftCollider = rl;
            rearRightCollider = rr;
            frontLeftMesh = flMesh;
            frontRightMesh = frMesh;
            rearLeftMesh = rlMesh;
            rearRightMesh = rrMesh;
            if (frontLights != null) headlights = frontLights;
            if (brakeRenderers != null) brakeLightRenderers = brakeRenderers;
            if (frontRenderers != null) headlightRenderers = frontRenderers;
            ConfigureWheelSuspension();
        }

        public void SetDriverInside(bool inside)
        {
            IsDriverInside = inside;
            if (inside)
            {
                bool hasFuel = fuelSystem == null || !fuelSystem.IsEmpty;
                SetEngineOn(hasFuel);
                SetHeadlights(true);
            }
            else
            {
                SetEngineOn(false);
                SetHeadlights(false);
                ThrottleInput = 0f;
                SteerInput = 0f;
                IsBraking = false;
                IsHandbrakeActive = true;
                ApplyParkedBrakes();
            }
        }

        public void SetEngineOn(bool on)
        {
            if (on && fuelSystem != null && fuelSystem.IsEmpty)
            {
                on = false;
            }
            if (IsEngineOn == on) return;
            IsEngineOn = on;
            if (!on)
            {
                EngineLoad = 0f;
                CurrentGearLabel = IsDriverInside ? "N" : "P";
            }
            OnEngineStateChanged?.Invoke(on);
        }

        public void ToggleEngine()
        {
            if (IsEngineOn)
            {
                SetEngineOn(false);
            }
            else if (fuelSystem == null || !fuelSystem.IsEmpty)
            {
                SetEngineOn(true);
            }
        }

        public void ToggleHeadlights()
        {
            SetHeadlights(!HeadlightsOn);
        }

        public void SetHeadlights(bool on)
        {
            HeadlightsOn = on;
            if (headlights != null)
            {
                foreach (Light l in headlights)
                {
                    if (l != null) l.enabled = on;
                }
            }
            if (headlightRenderers != null)
            {
                foreach (Renderer r in headlightRenderers)
                {
                    if (r == null) continue;
                    r.GetPropertyBlock(_brakeBlock);
                    _brakeBlock.SetColor(EmissionColorId, on ? new Color(1f, 0.96f, 0.8f) * 3f : Color.black);
                    r.SetPropertyBlock(_brakeBlock);
                }
            }
            OnHeadlightsChanged?.Invoke(on);
        }

        private void FixedUpdate()
        {
            if (frontLeftCollider == null || frontRightCollider == null || rearLeftCollider == null || rearRightCollider == null)
            {
                return;
            }

            ForwardSpeedMs = Vector3.Dot(Body.linearVelocity, transform.forward);
            SpeedKmh = Body.linearVelocity.magnitude * 3.6f;

            // Stop engine cleanly when fuel reaches zero — allow coasting with steering & braking preserved
            if (IsEngineOn && fuelSystem != null && fuelSystem.IsEmpty)
            {
                SetEngineOn(false);
            }

            if (!IsDriverInside)
            {
                ApplyParkedBrakes();
                UpdateWheelMeshes();
                EngineRpm = Mathf.Lerp(EngineRpm, 0f, Time.fixedDeltaTime * 5f);
                return;
            }

            float rawSteer = vehicleInput != null ? vehicleInput.Steer : 0f;
            float rawThrottle = vehicleInput != null ? vehicleInput.Throttle : 0f;
            float rawBrake = vehicleInput != null ? vehicleInput.Brake : 0f;
            bool reverseMode = vehicleInput != null && vehicleInput.ReverseHeld;
            IsHandbrakeActive = vehicleInput != null && vehicleInput.HandbrakeHeld;

            SteerInput = rawSteer;

            // Speed-sensitive steering limit for stable highway driving
            float steerSpeedT = Mathf.Clamp01(SpeedKmh / topSpeedKmh);
            float effectiveMaxSteer = Mathf.Lerp(maxSteerAngle, maxSteerAngle * highSpeedSteerFactor, steerSpeedT);
            float steerAngle = rawSteer * effectiveMaxSteer;

            frontLeftCollider.steerAngle = steerAngle;
            frontRightCollider.steerAngle = steerAngle;

            // Compute desired torque and braking
            float desiredThrottle = 0f;
            float brakeTorque = 0f;
            bool reversing = false;

            if (reverseMode)
            {
                if (ForwardSpeedMs > 1.2f)
                {
                    brakeTorque = maxBrakeTorque;
                }
                else
                {
                    reversing = true;
                    desiredThrottle = Mathf.Max(rawThrottle, 0.75f);
                }
            }
            else if (rawBrake > 0.05f)
            {
                if (ForwardSpeedMs > 0.6f)
                {
                    brakeTorque = rawBrake * maxBrakeTorque;
                }
                else
                {
                    // Hold-brake automatically reverses smoothly from a standstill
                    reversing = true;
                    desiredThrottle = rawBrake * 0.65f;
                }
            }
            else
            {
                desiredThrottle = rawThrottle;
            }

            ThrottleInput = IsEngineOn ? desiredThrottle : 0f;
            IsBraking = brakeTorque > 10f || IsHandbrakeActive;

            float motorTorque = 0f;
            if (IsEngineOn && desiredThrottle > 0.01f)
            {
                float speedLimit = reversing ? topReverseKmh : topSpeedKmh;
                if (SpeedKmh < speedLimit)
                {
                    float torqueScale = Mathf.Lerp(1.0f, 0.35f, Mathf.Clamp01(SpeedKmh / speedLimit));
                    motorTorque = (reversing ? -1f : 1f) * desiredThrottle * maxMotorTorque * torqueScale;
                }
            }

            // Apply drive torque (AWD light bias: 60% rear / 40% front for controllable mobile handling)
            frontLeftCollider.motorTorque = motorTorque * 0.4f;
            frontRightCollider.motorTorque = motorTorque * 0.4f;
            rearLeftCollider.motorTorque = motorTorque * 0.6f;
            rearRightCollider.motorTorque = motorTorque * 0.6f;

            // Apply brakes (steering & braking ALWAYS work even at zero fuel)
            float frontBrake = brakeTorque;
            float rearBrake = IsHandbrakeActive ? handbrakeTorque : brakeTorque * 0.85f;
            frontLeftCollider.brakeTorque = frontBrake;
            frontRightCollider.brakeTorque = frontBrake;
            rearLeftCollider.brakeTorque = rearBrake;
            rearRightCollider.brakeTorque = rearBrake;

            ApplyAntiRollBar(frontLeftCollider, frontRightCollider);
            ApplyAntiRollBar(rearLeftCollider, rearRightCollider);

            UpdateGearsAndRpm(reversing, desiredThrottle);
            UpdateWheelSlip();
            UpdateBrakeLights(IsBraking);
            UpdateWheelMeshes();
        }

        private void ApplyParkedBrakes()
        {
            frontLeftCollider.motorTorque = 0f;
            frontRightCollider.motorTorque = 0f;
            rearLeftCollider.motorTorque = 0f;
            rearRightCollider.motorTorque = 0f;
            frontLeftCollider.steerAngle = 0f;
            frontRightCollider.steerAngle = 0f;

            float parkBrake = maxBrakeTorque * 0.9f;
            frontLeftCollider.brakeTorque = parkBrake;
            frontRightCollider.brakeTorque = parkBrake;
            rearLeftCollider.brakeTorque = parkBrake;
            rearRightCollider.brakeTorque = parkBrake;
            UpdateBrakeLights(false);
        }

        private void UpdateGearsAndRpm(bool reversing, float throttle)
        {
            if (!IsEngineOn)
            {
                EngineRpm = Mathf.Lerp(EngineRpm, 0f, Time.fixedDeltaTime * 4f);
                EngineLoad = 0f;
                CurrentGearLabel = "N";
                CurrentGearIndex = 0;
                return;
            }

            if (reversing)
            {
                CurrentGearLabel = "R";
                CurrentGearIndex = -1;
                float rRatio = Mathf.Clamp01(SpeedKmh / topReverseKmh);
                EngineRpm = Mathf.Lerp(EngineRpm, 1100f + rRatio * 3400f, Time.fixedDeltaTime * 6f);
                EngineLoad = Mathf.Clamp01(0.25f + throttle * 0.75f);
                return;
            }

            int gear = 1;
            for (int i = 1; i < _gearSpeedThresholds.Length - 1; i++)
            {
                if (SpeedKmh > _gearSpeedThresholds[i]) gear = i + 1;
            }

            CurrentGearIndex = gear;
            CurrentGearLabel = SpeedKmh < 0.5f && throttle < 0.05f ? "N" : gear.ToString();

            float gearMin = _gearSpeedThresholds[Mathf.Clamp(gear - 1, 0, _gearSpeedThresholds.Length - 1)];
            float gearMax = _gearSpeedThresholds[Mathf.Clamp(gear, 1, _gearSpeedThresholds.Length - 1)];
            float gearT = Mathf.InverseLerp(gearMin, gearMax, SpeedKmh);
            float targetRpm = 880f + gearT * 4800f + throttle * 900f;
            EngineRpm = Mathf.Lerp(EngineRpm, Mathf.Clamp(targetRpm, 820f, 6800f), Time.fixedDeltaTime * 6f);
            EngineLoad = Mathf.Clamp01(0.12f + throttle * 0.88f);
        }

        private void UpdateWheelSlip()
        {
            float maxSlip = 0f;
            WheelCollider[] cols = { frontLeftCollider, frontRightCollider, rearLeftCollider, rearRightCollider };
            foreach (WheelCollider wc in cols)
            {
                if (wc.GetGroundHit(out WheelHit hit))
                {
                    maxSlip = Mathf.Max(maxSlip, Mathf.Abs(hit.sidewaysSlip), Mathf.Abs(hit.forwardSlip));
                }
            }
            MaxSlip = maxSlip;
        }

        private void ApplyAntiRollBar(WheelCollider left, WheelCollider right)
        {
            float travelL = 1f;
            float travelR = 1f;

            bool groundedL = left.GetGroundHit(out WheelHit hitL);
            if (groundedL)
            {
                travelL = (-left.transform.InverseTransformPoint(hitL.point).y - left.radius) / left.suspensionDistance;
            }

            bool groundedR = right.GetGroundHit(out WheelHit hitR);
            if (groundedR)
            {
                travelR = (-right.transform.InverseTransformPoint(hitR.point).y - right.radius) / right.suspensionDistance;
            }

            float antiRollForce = (travelL - travelR) * antiRollStrength;
            if (groundedL) Body.AddForceAtPosition(left.transform.up * -antiRollForce, left.transform.position);
            if (groundedR) Body.AddForceAtPosition(right.transform.up * antiRollForce, right.transform.position);
        }

        private void UpdateWheelMeshes()
        {
            SyncWheel(frontLeftCollider, frontLeftMesh);
            SyncWheel(frontRightCollider, frontRightMesh);
            SyncWheel(rearLeftCollider, rearLeftMesh);
            SyncWheel(rearRightCollider, rearRightMesh);
        }

        private static void SyncWheel(WheelCollider col, Transform mesh)
        {
            if (col == null || mesh == null) return;
            col.GetWorldPose(out Vector3 pos, out Quaternion rot);
            mesh.position = pos;
            mesh.rotation = rot;
        }

        private void UpdateBrakeLights(bool braking)
        {
            if (brakeLightRenderers == null) return;
            foreach (Renderer r in brakeLightRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_brakeBlock);
                _brakeBlock.SetColor(BaseColorId, braking ? new Color(1f, 0.1f, 0.1f) : new Color(0.45f, 0.05f, 0.05f));
                _brakeBlock.SetColor(EmissionColorId, braking ? new Color(1f, 0.08f, 0.06f) * 3.5f : new Color(0.25f, 0.02f, 0.02f));
                r.SetPropertyBlock(_brakeBlock);
            }
        }

        private void ConfigureWheelSuspension()
        {
            WheelCollider[] all = { frontLeftCollider, frontRightCollider, rearLeftCollider, rearRightCollider };
            foreach (WheelCollider wc in all)
            {
                if (wc == null) continue;
                JointSpring spring = wc.suspensionSpring;
                spring.spring = 34000f;
                spring.damper = 4500f;
                spring.targetPosition = 0.5f;
                wc.suspensionSpring = spring;
                wc.suspensionDistance = 0.22f;
                wc.mass = 22f;

                WheelFrictionCurve fwd = wc.forwardFriction;
                fwd.extremumSlip = 0.35f;
                fwd.extremumValue = 1.25f;
                fwd.asymptoteSlip = 0.75f;
                fwd.asymptoteValue = 0.9f;
                fwd.stiffness = 1.35f;
                wc.forwardFriction = fwd;

                WheelFrictionCurve side = wc.sidewaysFriction;
                side.extremumSlip = 0.28f;
                side.extremumValue = 1.3f;
                side.asymptoteSlip = 0.6f;
                side.asymptoteValue = 0.95f;
                side.stiffness = 1.55f;
                wc.sidewaysFriction = side;
            }
        }
    }
}
