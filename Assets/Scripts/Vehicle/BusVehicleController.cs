using UnityEngine;

namespace TamilNaduBusSimulator.Vehicle
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class BusVehicleController : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float engineAcceleration = 3.5f;
        [SerializeField, Min(1f)] private float serviceBrakeAcceleration = 9f;
        [SerializeField, Min(1f)] private float maximumSpeedKph = 90f;
        [SerializeField, Min(0f)] private float steeringDegreesPerSecond = 38f;
        [SerializeField, Range(0f, 1f)] private float lateralGrip = 0.88f;
        [SerializeField] private Rigidbody body;

        private float steeringInput;
        private float throttleInput;
        private float brakeInput;

        public float SpeedKph { get { return body == null ? 0f : body.linearVelocity.magnitude * 3.6f; } }

        private void Awake()
        {
            if (body == null)
                body = GetComponent<Rigidbody>();

            body.mass = Mathf.Max(body.mass, 6000f);
            body.centerOfMass = new Vector3(0f, -0.75f, 0.1f);
            body.interpolation = RigidbodyInterpolation.Interpolate;
        }

        public void SetControls(float steering, float throttle, float brake)
        {
            steeringInput = Mathf.Clamp(steering, -1f, 1f);
            throttleInput = Mathf.Clamp01(throttle);
            brakeInput = Mathf.Clamp01(brake);
        }

        private void FixedUpdate()
        {
            Vector3 localVelocity = transform.InverseTransformDirection(body.linearVelocity);
            Vector3 forwardVelocity = transform.forward * localVelocity.z;

            body.AddForce(transform.forward * (throttleInput * engineAcceleration), ForceMode.Acceleration);
            body.AddForce(-forwardVelocity * (brakeInput * serviceBrakeAcceleration), ForceMode.Acceleration);

            Vector3 lateralVelocity = transform.right * localVelocity.x;
            body.AddForce(-lateralVelocity * lateralGrip, ForceMode.Acceleration);

            float speedFactor = Mathf.Clamp01(Mathf.Abs(localVelocity.z) / 2f);
            float turn = steeringInput * steeringDegreesPerSecond * speedFactor * Time.fixedDeltaTime;
            if (Mathf.Abs(localVelocity.z) > 0.2f)
                body.MoveRotation(body.rotation * Quaternion.Euler(0f, turn * Mathf.Sign(localVelocity.z), 0f));

            float maximumSpeed = maximumSpeedKph / 3.6f;
            if (body.linearVelocity.sqrMagnitude > maximumSpeed * maximumSpeed)
                body.linearVelocity = body.linearVelocity.normalized * maximumSpeed;
        }
    }
}
