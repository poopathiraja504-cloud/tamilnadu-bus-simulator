using System;
using UnityEngine;
using UnityEngine.Events;

namespace TamilNaduBusSimulator.DriverWalk
{
    public enum WalkInteractionKind
    {
        FuelCheck,
        PetrolBunk,
        TeaShop,
        Hotel,
        TollOffice
    }

    [DisallowMultipleComponent]
    public sealed class WalkModeInteractable : MonoBehaviour
    {
        [SerializeField] private WalkInteractionKind kind;
        [SerializeField] private string displayName;
        [SerializeField] private Transform interactionPoint;
        [SerializeField] private UnityEvent onInteraction = new UnityEvent();

        public WalkInteractionKind Kind { get { return kind; } }
        public string DisplayName { get { return displayName; } }
        public Transform InteractionPoint
        {
            get { return interactionPoint == null ? transform : interactionPoint; }
        }
        public event Action<WalkModeInteractable> InteractionCompleted;

        public bool TryInteract()
        {
            if (string.IsNullOrWhiteSpace(displayName))
            {
                Debug.LogError("Walk-mode interactable needs a display name.", this);
                return false;
            }

            if (onInteraction == null)
            {
                Debug.LogError(
                    "Walk-mode interaction has no configured action.", this);
                return false;
            }

            onInteraction.Invoke();
            InteractionCompleted?.Invoke(this);
            return true;
        }
    }
}
