using UnityEngine;

namespace TamilNaduBusSimulator.Performance
{
    public enum MobileQualityMode
    {
        Low,
        Balanced,
        High,
        Ultra
    }

    [DisallowMultipleComponent]
    public sealed class MobilePerformanceController : MonoBehaviour
    {
        [SerializeField] private bool adaptiveFrameRate = true;
        [SerializeField, Min(15)] private int targetFrameRate = 60;
        [SerializeField, Range(16, 120)] private int lowEndTargetFrameRate = 30;

        public MobileQualityMode QualityMode { get; private set; }

        private void Awake()
        {
            ApplyQuality(SystemInfo.systemMemorySize < 4000
                ? MobileQualityMode.Low
                : MobileQualityMode.Balanced);
        }

        public void ApplyQuality(MobileQualityMode mode)
        {
            QualityMode = mode;
            switch (mode)
            {
                case MobileQualityMode.Low:
                    QualitySettings.pixelLightCount = 1;
                    QualitySettings.shadowDistance = 30f;
                    QualitySettings.globalTextureMipmapLimit = 2;
                    QualitySettings.anisotropicFiltering =
                        AnisotropicFiltering.Disable;
                    Application.targetFrameRate = lowEndTargetFrameRate;
                    break;
                case MobileQualityMode.Balanced:
                    QualitySettings.pixelLightCount = 2;
                    QualitySettings.shadowDistance = 70f;
                    QualitySettings.globalTextureMipmapLimit = 1;
                    QualitySettings.anisotropicFiltering =
                        AnisotropicFiltering.Enable;
                    Application.targetFrameRate = Mathf.Min(targetFrameRate, 60);
                    break;
                case MobileQualityMode.High:
                case MobileQualityMode.Ultra:
                    QualitySettings.pixelLightCount = 4;
                    QualitySettings.shadowDistance =
                        mode == MobileQualityMode.Ultra ? 160f : 120f;
                    QualitySettings.globalTextureMipmapLimit = 0;
                    QualitySettings.anisotropicFiltering =
                        AnisotropicFiltering.ForceEnable;
                    Application.targetFrameRate = targetFrameRate;
                    break;
            }

            if (!adaptiveFrameRate)
                Application.targetFrameRate = targetFrameRate;
        }

        public void SetAdaptiveFrameRate(bool enabled)
        {
            adaptiveFrameRate = enabled;
            ApplyQuality(QualityMode);
        }
    }
}
