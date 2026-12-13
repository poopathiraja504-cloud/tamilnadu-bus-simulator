using UnityEngine;

namespace TamilNaduBusSimulator.Vehicle
{
    public sealed class CameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 localOffset = new Vector3(0f, 4f, -9f);
        [SerializeField, Range(0.1f, 20f)] private float followSharpness = 6f;

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
        }

        private void LateUpdate()
        {
            if (target == null)
                return;

            Vector3 desiredPosition = target.TransformPoint(localOffset);
            float blend = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, desiredPosition, blend);
            transform.LookAt(target.position + target.forward * 7f + Vector3.up);
        }
    }
}
