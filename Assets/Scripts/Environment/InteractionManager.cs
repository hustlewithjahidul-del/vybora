using System.Collections.Generic;
using UnityEngine;
using Vybora.Player;

namespace Vybora.Environment
{
    /// <summary>
    /// Central registry tracking all active world interactables (vehicles, fuel pumps, doors).
    /// </summary>
    [DefaultExecutionOrder(-80)]
    public class InteractionManager : MonoBehaviour
    {
        public static InteractionManager Instance { get; private set; }

        private readonly List<IInteractable> _interactables = new List<IInteractable>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void Register(IInteractable interactable)
        {
            if (interactable != null && !_interactables.Contains(interactable))
            {
                _interactables.Add(interactable);
            }
        }

        public void Unregister(IInteractable interactable)
        {
            if (interactable != null)
            {
                _interactables.Remove(interactable);
            }
        }

        public IInteractable FindNearest(Vector3 origin, GameObject interactor)
        {
            IInteractable best = null;
            float bestDist = float.MaxValue;

            for (int i = _interactables.Count - 1; i >= 0; i--)
            {
                IInteractable item = _interactables[i];
                if (item == null || item.InteractionTransform == null)
                {
                    _interactables.RemoveAt(i);
                    continue;
                }

                if (!item.CanInteract(interactor)) continue;

                float dist = Vector3.Distance(origin, item.InteractionTransform.position);
                if (dist <= item.InteractionRange && dist < bestDist)
                {
                    bestDist = dist;
                    best = item;
                }
            }

            return best;
        }
    }
}
