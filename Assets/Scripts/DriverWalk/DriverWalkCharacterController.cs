using UnityEngine;

namespace TamilNaduBusSimulator.DriverWalk
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class DriverWalkCharacterController : MonoBehaviour
    {
        [SerializeField] private CharacterController characterController;
        [SerializeField] private Transform movementView;
        [SerializeField, Min(0.1f)] private float movementSpeedMetersPerSecond = 3.5f;

        private float verticalSpeed;

        private void Awake()
        {
            if (characterController == null)
                characterController = GetComponent<CharacterController>();
        }

        public void Move(Vector2 input)
        {
            if (characterController == null || !characterController.enabled)
                return;
            if (movementView == null)
                throw new System.InvalidOperationException(
                    "Assign a camera or movement reference for walk-mode input.");

            input = Vector2.ClampMagnitude(input, 1f);
            Vector3 forward = movementView.forward;
            forward.y = 0f;
            forward.Normalize();
            Vector3 right = movementView.right;
            right.y = 0f;
            right.Normalize();

            Vector3 horizontal =
                (forward * input.y + right * input.x) * movementSpeedMetersPerSecond;
            if (characterController.isGrounded && verticalSpeed < 0f)
                verticalSpeed = -1f;
            else
                verticalSpeed += Physics.gravity.y * Time.deltaTime;

            characterController.Move(
                (horizontal + Vector3.up * verticalSpeed) * Time.deltaTime);
        }
    }
}
