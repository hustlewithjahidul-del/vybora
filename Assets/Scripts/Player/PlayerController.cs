using UnityEngine;
using Vybora.Core;

namespace Vybora.Player
{
    /// <summary>
    /// Third-person character controller with camera-relative movement, sprint,
    /// gravity, slope handling, ground detection, collision safety, and footsteps.
    /// Supports both mobile virtual joystick input and desktop keyboard input for testing.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float walkSpeed = 3.2f;
        [SerializeField] private float runSpeed = 6.2f;
        [SerializeField] private float rotationSpeed = 12f;
        [SerializeField] private float acceleration = 14f;

        [Header("Gravity & Grounding")]
        [SerializeField] private float gravity = -19.62f;
        [SerializeField] private float groundStickForce = -2.5f;
        [SerializeField] private float groundCheckRadius = 0.28f;
        [SerializeField] private LayerMask groundMask = ~0;

        [Header("Footsteps")]
        [SerializeField] private float walkStepInterval = 0.52f;
        [SerializeField] private float runStepInterval = 0.34f;

        [Header("References")]
        [SerializeField] private Transform cameraTransform;

        private CharacterController _controller;
        private PlayerAnimation _playerAnimation;

        private Vector2 _mobileMoveInput;
        private bool _mobileRunHeld;
        private float _verticalVelocity;
        private float _currentSpeed;
        private float _stepTimer;
        private bool _isGrounded;
        private bool _inputEnabled = true;

        public float CurrentSpeed => _currentSpeed;
        public bool IsRunning { get; private set; }
        public bool IsGrounded => _isGrounded;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _playerAnimation = GetComponent<PlayerAnimation>();
            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }
        }

        private void Start()
        {
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentData.hasSavedPosition)
            {
                Vector3 savedPos = SaveManager.Instance.CurrentData.playerPosition;
                if (savedPos.y > -5f && savedPos.y < 100f)
                {
                    TeleportSafely(savedPos, SaveManager.Instance.CurrentData.playerYaw);
                }
            }
        }

        private void Update()
        {
            if (!_inputEnabled)
            {
                _currentSpeed = 0f;
                IsRunning = false;
                _playerAnimation?.UpdateLocomotion(0f, false, true);
                return;
            }

            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.OnFoot)
            {
                _currentSpeed = 0f;
                IsRunning = false;
                _playerAnimation?.UpdateLocomotion(0f, false, true);
                return;
            }

            UpdateGroundState();
            Vector2 moveInput = GatherMoveInput();
            bool wantsRun = _mobileRunHeld || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            MoveCharacter(moveInput, wantsRun);
            UpdateFootsteps();
        }

        public void SetMobileInput(Vector2 move, bool runHeld)
        {
            _mobileMoveInput = Vector2.ClampMagnitude(move, 1f);
            _mobileRunHeld = runHeld;
        }

        public void SetInputEnabled(bool enabled)
        {
            _inputEnabled = enabled;
            if (!enabled)
            {
                _mobileMoveInput = Vector2.zero;
                _mobileRunHeld = false;
                _currentSpeed = 0f;
            }
        }

        public void SetCameraTransform(Transform cam)
        {
            cameraTransform = cam;
        }

        public void TeleportSafely(Vector3 position, float yaw)
        {
            bool wasEnabled = _controller.enabled;
            _controller.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            _verticalVelocity = groundStickForce;
            _controller.enabled = wasEnabled;
        }

        private void UpdateGroundState()
        {
            Vector3 probeOrigin = transform.position + Vector3.up * (_controller.radius + 0.05f);
            bool sphereHit = Physics.CheckSphere(probeOrigin - Vector3.up * 0.12f, groundCheckRadius, groundMask, QueryTriggerInteraction.Ignore);
            _isGrounded = _controller.isGrounded || sphereHit;

            if (_isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = groundStickForce;
            }
            else
            {
                _verticalVelocity += gravity * Time.deltaTime;
                _verticalVelocity = Mathf.Max(_verticalVelocity, -40f);
            }
        }

        private Vector2 GatherMoveInput()
        {
            Vector2 input = _mobileMoveInput;
            float kx = Input.GetAxisRaw("Horizontal");
            float ky = Input.GetAxisRaw("Vertical");
            if (Mathf.Abs(kx) > 0.05f || Mathf.Abs(ky) > 0.05f)
            {
                input = Vector2.ClampMagnitude(new Vector2(kx, ky), 1f);
            }
            return input;
        }

        private void MoveCharacter(Vector2 input, bool wantsRun)
        {
            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }

            Vector3 camForward = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
            Vector3 camRight = cameraTransform != null ? cameraTransform.right : Vector3.right;
            camForward.y = 0f;
            camRight.y = 0f;
            camForward.Normalize();
            camRight.Normalize();

            Vector3 moveDir = camForward * input.y + camRight * input.x;
            float inputMag = Mathf.Clamp01(moveDir.magnitude);
            IsRunning = inputMag > 0.15f && wantsRun;
            float targetSpeed = inputMag * (IsRunning ? runSpeed : walkSpeed);

            _currentSpeed = Mathf.MoveTowards(_currentSpeed, targetSpeed, acceleration * Time.deltaTime);

            Vector3 horizontalVelocity = Vector3.zero;
            if (inputMag > 0.05f)
            {
                moveDir.Normalize();
                horizontalVelocity = moveDir * _currentSpeed;

                Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
            }

            Vector3 motion = horizontalVelocity + Vector3.up * _verticalVelocity;
            _controller.Move(motion * Time.deltaTime);

            // Safety recovery if somehow pushed below world floor
            if (transform.position.y < -25f)
            {
                TeleportSafely(new Vector3(0f, 2f, -8f), 0f);
            }

            float normalizedSpeed = _currentSpeed / runSpeed;
            _playerAnimation?.UpdateLocomotion(normalizedSpeed, IsRunning, _isGrounded);
        }

        private void UpdateFootsteps()
        {
            if (!_isGrounded || _currentSpeed < 0.6f)
            {
                _stepTimer = 0f;
                return;
            }

            _stepTimer += Time.deltaTime;
            float interval = IsRunning ? runStepInterval : walkStepInterval;
            if (_stepTimer >= interval)
            {
                _stepTimer = 0f;
                float vol = AudioManager.Instance != null ? AudioManager.Instance.EffectiveEnvironmentVolume : 0.5f;
                AudioManager.Instance?.PlayOneShotAt("footstep_asphalt", transform.position, vol, IsRunning ? 0.6f : 0.35f);
            }
        }
    }
}
