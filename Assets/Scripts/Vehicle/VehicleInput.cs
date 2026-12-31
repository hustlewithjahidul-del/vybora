using UnityEngine;
using Vybora.Core;

namespace Vybora.Vehicle
{
    /// <summary>
    /// Aggregates Android touch controls and desktop keyboard fallback into normalized vehicle inputs.
    /// </summary>
    public class VehicleInput : MonoBehaviour
    {
        [SerializeField] private float steerSmoothSpeed = 6.5f;

        private float _mobileSteer;
        private float _mobileThrottle;
        private float _mobileBrake;
        private bool _mobileReverse;
        private bool _mobileHandbrake;
        private bool _mobileHorn;
        private float _smoothedSteer;

        public float Steer => _smoothedSteer;
        public float Throttle { get; private set; }
        public float Brake { get; private set; }
        public bool ReverseHeld { get; private set; }
        public bool HandbrakeHeld { get; private set; }
        public bool HornHeld { get; private set; }

        public void SetMobileSteer(float value) => _mobileSteer = Mathf.Clamp(value, -1f, 1f);
        public void SetMobileThrottle(float value) => _mobileThrottle = Mathf.Clamp01(value);
        public void SetMobileBrake(float value) => _mobileBrake = Mathf.Clamp01(value);
        public void SetMobileReverse(bool held) => _mobileReverse = held;
        public void SetMobileHandbrake(bool held) => _mobileHandbrake = held;
        public void SetMobileHorn(bool held) => _mobileHorn = held;

        public void ClearAllInputs()
        {
            _mobileSteer = 0f;
            _mobileThrottle = 0f;
            _mobileBrake = 0f;
            _mobileReverse = false;
            _mobileHandbrake = false;
            _mobileHorn = false;
            Throttle = 0f;
            Brake = 0f;
            _smoothedSteer = 0f;
            ReverseHeld = false;
            HandbrakeHeld = false;
            HornHeld = false;
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Driving)
            {
                Throttle = 0f;
                Brake = 0f;
                ReverseHeld = false;
                HandbrakeHeld = false;
                HornHeld = false;
                _smoothedSteer = Mathf.MoveTowards(_smoothedSteer, 0f, steerSmoothSpeed * Time.deltaTime);
                return;
            }

            float keySteer = Input.GetAxisRaw("Horizontal");
            float targetSteer = Mathf.Abs(keySteer) > 0.05f ? keySteer : _mobileSteer;
            _smoothedSteer = Mathf.MoveTowards(_smoothedSteer, targetSteer, steerSmoothSpeed * Time.deltaTime);

            float keyVert = Input.GetAxisRaw("Vertical");
            float keyThrottle = keyVert > 0.05f ? keyVert : 0f;
            float keyBrake = keyVert < -0.05f ? -keyVert : 0f;

            Throttle = Mathf.Max(_mobileThrottle, keyThrottle);
            Brake = Mathf.Max(_mobileBrake, keyBrake);
            ReverseHeld = _mobileReverse || Input.GetKey(KeyCode.R);
            HandbrakeHeld = _mobileHandbrake || Input.GetKey(KeyCode.Space);
            HornHeld = _mobileHorn || Input.GetKey(KeyCode.H);
        }
    }
}
