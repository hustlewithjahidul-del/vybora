using UnityEngine;

namespace Vybora.Player
{
    /// <summary>
    /// Drives Animator parameters when a compatible humanoid Animator exists,
    /// and smoothly falls back to procedural limb-swing animation for static/fallback avatars
    /// so the character always looks alive when idling, walking, and running.
    /// </summary>
    public class PlayerAnimation : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int IsRunningHash = Animator.StringToHash("IsRunning");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");

        [SerializeField] private Animator animator;
        [SerializeField] private Transform visualRoot;

        private Transform _leftArm;
        private Transform _rightArm;
        private Transform _leftLeg;
        private Transform _rightLeg;
        private Transform _torso;
        private float _cyclePhase;
        private bool _hasAnimatorParams;

        public void BindAvatar(Transform root, Animator avatarAnimator)
        {
            visualRoot = root;
            animator = avatarAnimator;
            _hasAnimatorParams = HasRequiredParameters(animator);
            CacheProceduralLimbs(root);
        }

        private void Awake()
        {
            if (visualRoot == null)
            {
                Transform child = transform.Find("AvatarVisual");
                visualRoot = child != null ? child : transform;
            }
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }
            _hasAnimatorParams = HasRequiredParameters(animator);
            CacheProceduralLimbs(visualRoot);
        }

        public void UpdateLocomotion(float normalizedSpeed, bool isRunning, bool isGrounded)
        {
            if (animator != null && _hasAnimatorParams && animator.enabled)
            {
                animator.SetFloat(SpeedHash, normalizedSpeed, 0.1f, Time.deltaTime);
                animator.SetBool(IsRunningHash, isRunning);
                animator.SetBool(IsGroundedHash, isGrounded);
                return;
            }

            // Procedural locomotion fallback for unrigged or articulated primitive characters
            float freq = isRunning ? 10.5f : 6.2f;
            float amp = normalizedSpeed * (isRunning ? 38f : 24f);

            if (normalizedSpeed > 0.04f)
            {
                _cyclePhase += Time.deltaTime * freq;
            }
            else
            {
                _cyclePhase = Mathf.Lerp(_cyclePhase, 0f, Time.deltaTime * 6f);
            }

            float swing = Mathf.Sin(_cyclePhase) * amp;
            float bob = normalizedSpeed > 0.04f ? Mathf.Abs(Mathf.Sin(_cyclePhase)) * (isRunning ? 0.06f : 0.03f) : Mathf.Sin(Time.time * 1.8f) * 0.008f;

            if (_leftLeg != null) _leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
            if (_rightLeg != null) _rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            if (_leftArm != null) _leftArm.localRotation = Quaternion.Euler(-swing * 0.8f, 0f, 6f);
            if (_rightArm != null) _rightArm.localRotation = Quaternion.Euler(swing * 0.8f, 0f, -6f);
            if (_torso != null)
            {
                Vector3 lp = _torso.localPosition;
                _torso.localPosition = new Vector3(lp.x, 1.1f + bob, lp.z);
            }
            else if (visualRoot != null && visualRoot != transform)
            {
                Vector3 vp = visualRoot.localPosition;
                visualRoot.localPosition = new Vector3(vp.x, bob, vp.z);
            }
        }

        private void CacheProceduralLimbs(Transform root)
        {
            if (root == null) return;
            _leftArm = FindDeepChild(root, "LeftArmPivot");
            _rightArm = FindDeepChild(root, "RightArmPivot");
            _leftLeg = FindDeepChild(root, "LeftLegPivot");
            _rightLeg = FindDeepChild(root, "RightLegPivot");
            _torso = FindDeepChild(root, "Torso");
        }

        private static Transform FindDeepChild(Transform parent, string name)
        {
            foreach (Transform child in parent)
            {
                if (child.name == name) return child;
                Transform found = FindDeepChild(child, name);
                if (found != null) return found;
            }
            return null;
        }

        private static bool HasRequiredParameters(Animator anim)
        {
            if (anim == null || anim.runtimeAnimatorController == null) return false;
            bool hasSpeed = false;
            foreach (AnimatorControllerParameter param in anim.parameters)
            {
                if (param.nameHash == SpeedHash) hasSpeed = true;
            }
            return hasSpeed;
        }
    }
}
