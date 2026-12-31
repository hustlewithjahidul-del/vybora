using System;
using UnityEngine;
using Vybora.Core;
using Vybora.Environment;

namespace Vybora.Player
{
    public interface IInteractable
    {
        string InteractionPrompt { get; }
        Transform InteractionTransform { get; }
        float InteractionRange { get; }
        bool CanInteract(GameObject interactor);
        void Interact(GameObject interactor);
    }

    /// <summary>
    /// Detects the nearest valid interactable (vehicle door, fuel pump, etc.)
    /// and invokes interaction when triggered from mobile UI or keyboard [E].
    /// </summary>
    public class PlayerInteraction : MonoBehaviour
    {
        [SerializeField] private float scanInterval = 0.1f;

        public IInteractable CurrentInteractable { get; private set; }
        public event Action<IInteractable> OnInteractableChanged;

        private float _scanTimer;

        private void Update()
        {
            if (GameManager.Instance != null &&
                GameManager.Instance.CurrentState != GameState.OnFoot &&
                GameManager.Instance.CurrentState != GameState.Driving)
            {
                SetCurrent(null);
                return;
            }

            _scanTimer += Time.deltaTime;
            if (_scanTimer >= scanInterval)
            {
                _scanTimer = 0f;
                ScanForNearest();
            }

            if (Input.GetKeyDown(KeyCode.E) && CurrentInteractable != null)
            {
                TriggerCurrentInteraction();
            }
        }

        public void TriggerCurrentInteraction()
        {
            if (CurrentInteractable == null) return;
            if (!CurrentInteractable.CanInteract(gameObject)) return;

            AudioManager.Instance?.PlayClick();
            CurrentInteractable.Interact(gameObject);
            ScanForNearest();
        }

        private void ScanForNearest()
        {
            if (InteractionManager.Instance == null)
            {
                SetCurrent(null);
                return;
            }

            IInteractable best = InteractionManager.Instance.FindNearest(transform.position, gameObject);
            SetCurrent(best);
        }

        private void SetCurrent(IInteractable next)
        {
            if (ReferenceEquals(CurrentInteractable, next)) return;
            CurrentInteractable = next;
            OnInteractableChanged?.Invoke(next);
        }
    }
}
