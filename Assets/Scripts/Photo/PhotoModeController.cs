using UnityEngine;

namespace TamilNaduBusSimulator.Photo
{
    [DisallowMultipleComponent]
    public sealed class PhotoModeController : MonoBehaviour
    {
        [SerializeField] private Camera photoCamera;
        [SerializeField, Min(0.1f)] private float minimumZoom = 20f;
        [SerializeField, Min(0.1f)] private float maximumZoom = 75f;
        [SerializeField, Range(0.1f, 5f)] private float orbitSensitivity = 1f;
        [SerializeField, Range(0.1f, 5f)] private float zoomSensitivity = 1f;

        private bool active;
        private float yaw;
        private float pitch = 10f;
        private float distance = 6f;

        public bool IsActive { get { return active; } }

        public void Enter(Vector3 subjectPosition)
        {
            active = true;
            if (photoCamera == null)
                return;
            photoCamera.gameObject.SetActive(true);
            photoCamera.transform.position =
                subjectPosition + new Vector3(0f, 2f, -distance);
        }

        public void Exit()
        {
            active = false;
            if (photoCamera != null)
                photoCamera.gameObject.SetActive(false);
        }

        public void Orbit(Vector2 input)
        {
            if (!active)
                return;
            yaw += input.x * orbitSensitivity;
            pitch = Mathf.Clamp(pitch - input.y * orbitSensitivity, -30f, 80f);
        }

        public void Zoom(float input)
        {
            if (!active)
                return;
            distance = Mathf.Clamp(distance - input * zoomSensitivity, 2f, 25f);
            if (photoCamera != null)
                photoCamera.fieldOfView =
                    Mathf.Clamp(photoCamera.fieldOfView - input * zoomSensitivity,
                        minimumZoom, maximumZoom);
        }

        private void LateUpdate()
        {
            if (!active || photoCamera == null)
                return;

            Transform cameraTransform = photoCamera.transform;
            Transform subject = transform;
            Quaternion orbit = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 offset = orbit * new Vector3(0f, 0f, -distance);
            cameraTransform.position = subject.position + Vector3.up * 1.5f + offset;
            cameraTransform.LookAt(subject.position + Vector3.up * 1.2f);
        }
    }
}
