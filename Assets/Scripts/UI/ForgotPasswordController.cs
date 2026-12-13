using System;
using TamilNaduBusSimulator.Auth;
using UnityEngine;
using UnityEngine.UI;

namespace TamilNaduBusSimulator.UI
{
    public sealed class ForgotPasswordController : MonoBehaviour
    {
        [SerializeField] private InputField emailInput;
        [SerializeField] private InputField confirmationCodeInput;
        [SerializeField] private InputField newPasswordInput;
        [SerializeField] private Text statusText;

        public async void SendResetCode()
        {
            try
            {
                if (AuthManager.Instance == null)
                    throw new InvalidOperationException("AuthManager is missing from the active scene.");
                await AuthManager.Instance.SendPasswordResetAsync(ReadEmail());
                SetStatus("If the account is eligible, a password-reset code has been sent.");
            }
            catch (Exception exception)
            {
                SetStatus(exception.Message);
                Debug.LogException(exception);
            }
        }

        public async void ConfirmPasswordReset()
        {
            try
            {
                if (AuthManager.Instance == null)
                    throw new InvalidOperationException("AuthManager is missing from the active scene.");
                await AuthManager.Instance.ConfirmPasswordResetAsync(
                    ReadEmail(),
                    confirmationCodeInput == null ? string.Empty : confirmationCodeInput.text,
                    newPasswordInput == null ? string.Empty : newPasswordInput.text);
                if (confirmationCodeInput != null)
                    confirmationCodeInput.text = string.Empty;
                if (newPasswordInput != null)
                    newPasswordInput.text = string.Empty;
                SetStatus("Password reset complete. Sign in with your new password.");
            }
            catch (Exception exception)
            {
                SetStatus(exception.Message);
                Debug.LogException(exception);
            }
        }

        private string ReadEmail()
        {
            return emailInput == null ? string.Empty : emailInput.text;
        }

        private void SetStatus(string message)
        {
            if (statusText != null)
                statusText.text = message;
        }
    }
}
