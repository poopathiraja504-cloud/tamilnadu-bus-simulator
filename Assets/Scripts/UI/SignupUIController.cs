using System;
using TamilNaduBusSimulator.Auth;
using UnityEngine;
using UnityEngine.UI;

namespace TamilNaduBusSimulator.UI
{
    public sealed class SignupUIController : MonoBehaviour
    {
        [SerializeField] private InputField emailInput;
        [SerializeField] private Text statusText;

        public async void Register()
        {
            try
            {
                if (AuthManager.Instance == null)
                    throw new InvalidOperationException("AuthManager is missing from the active scene.");

                SetStatus("Opening secure registration...");
                await AuthManager.Instance.SignUpWithEmailAsync(emailInput == null ? string.Empty : emailInput.text);
                SetStatus(AuthManager.Instance.StatusMessage);
            }
            catch (Exception exception)
            {
                SetStatus(exception.Message);
                Debug.LogException(exception);
            }
        }

        private void SetStatus(string message)
        {
            if (statusText != null)
                statusText.text = message;
        }
    }
}
