using System;
using UnityEngine;
using UnityEngine.Events;
using TamilNaduBusSimulator.Vehicle;

namespace TamilNaduBusSimulator.DriverWalk
{
    public enum DriverMode
    {
        Driving,
        Walking
    }

    [Serializable]
    public sealed class DriverModeChangedEvent : UnityEvent<DriverMode>
    {
    }

    [DisallowMultipleComponent]
    public sealed class DriverWalkModeController : MonoBehaviour
    {
        [SerializeField] private Transform driver;
        [SerializeField] private Transform busEntryPoint;
        [SerializeField] private Transform busExitPoint;
        [SerializeField] private CharacterController characterController;
        [SerializeField] private BusVehicleController busController;
        [SerializeField] private Camera drivingCamera;
        [SerializeField] private Camera walkingCamera;
        [SerializeField, Min(0.5f)] private float interactionRangeMeters = 2.5f;
        [SerializeField] private DriverModeChangedEvent modeChanged = new DriverModeChangedEvent();

        public DriverMode Mode { get; private set; }
        public event Action<DriverMode> ModeChanged;
        public event Action<WalkInteractionKind> InteractionCompleted;

        private void Awake()
        {
            if (driver == null || busEntryPoint == null || busExitPoint == null ||
                characterController == null || busController == null ||
                drivingCamera == null || walkingCamera == null)
            {
                Debug.LogError(
                    "Driver walk mode requires player, bus entry/exit, vehicle, and camera references.",
                    this);
                enabled = false;
                return;
            }

            Mode = DriverMode.Driving;
            walkingCamera.enabled = false;
            characterController.enabled = false;
        }

        public bool TryExitBus()
        {
            if (!enabled || Mode != DriverMode.Driving ||
                Vector3.Distance(driver.position, busExitPoint.position) > interactionRangeMeters)
                return false;

            busController.SetControls(0f, 0f, 1f);
            driver.position = busExitPoint.position;
            characterController.enabled = true;
            drivingCamera.enabled = false;
            walkingCamera.enabled = true;
            SetMode(DriverMode.Walking);
            return true;
        }

        public bool TryEnterBus()
        {
            if (!enabled || Mode != DriverMode.Walking ||
                Vector3.Distance(driver.position, busEntryPoint.position) > interactionRangeMeters)
                return false;

            characterController.enabled = false;
            driver.position = busEntryPoint.position;
            walkingCamera.enabled = false;
            drivingCamera.enabled = true;
            SetMode(DriverMode.Driving);
            return true;
        }

        public bool TryInteract(WalkModeInteractable interactable)
        {
            if (!enabled || Mode != DriverMode.Walking || interactable == null ||
                !interactable.isActiveAndEnabled ||
                Vector3.Distance(driver.position, interactable.InteractionPoint.position) >
                interactionRangeMeters)
                return false;

            if (!interactable.TryInteract())
                return false;

            InteractionCompleted?.Invoke(interactable.Kind);
            return true;
        }

        private void SetMode(DriverMode mode)
        {
            Mode = mode;
            modeChanged.Invoke(mode);
            ModeChanged?.Invoke(mode);
        }
    }
}
