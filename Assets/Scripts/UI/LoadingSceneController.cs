using System;
using UnityEngine;
using UnityEngine.UI;

namespace TamilNaduBusSimulator.UI
{
    public sealed class LoadingSceneController : MonoBehaviour
    {
        [SerializeField] private Slider progressSlider;
        [SerializeField] private Text statusText;
        private bool loadStarted;
        private string destination;

        private async void Start()
        {
            if (loadStarted)
                return;
            loadStarted = true;

            try
            {
                destination = VisualSceneRouter.PendingScene;
                if (statusText != null)
                    statusText.text = "Preparing " + destination + "...";
                await VisualSceneRouter.LoadPendingSceneAsync(UpdateProgress);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                if (statusText != null)
                    statusText.text = "Scene load failed: " + exception.Message;
                enabled = false;
            }
        }

        private void UpdateProgress(float progress)
        {
            if (progressSlider != null)
                progressSlider.value = progress;
            if (statusText != null)
                statusText.text = "Loading " + destination + "  " +
                                  Mathf.RoundToInt(progress * 100f) + "%";
        }
    }
}
