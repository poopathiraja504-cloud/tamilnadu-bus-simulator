using TamilNaduBusSimulator.Auth;
using UnityEngine;
using UnityEngine.UI;

namespace TamilNaduBusSimulator.UI
{
    public sealed class ProfileSceneView : MonoBehaviour
    {
        [SerializeField] private Text profileText;

        private void OnEnable()
        {
            if (AuthManager.Instance != null)
                AuthManager.Instance.StateChanged += UpdateProfile;
            UpdateProfile(AuthManager.Instance);
        }

        private void OnDisable()
        {
            if (AuthManager.Instance != null)
                AuthManager.Instance.StateChanged -= UpdateProfile;
        }

        private void UpdateProfile(AuthManager manager)
        {
            if (profileText == null)
                return;

            if (manager == null || manager.CurrentIdentity == null ||
                manager.CurrentProfile == null)
            {
                profileText.text = "No authenticated profile.";
                return;
            }

            profileText.text = "Driver: " + manager.CurrentProfile.Name +
                               "\nAccount: " + manager.CurrentIdentity.UserId +
                               "\nStatus: " + manager.StatusMessage;
        }
    }
}
