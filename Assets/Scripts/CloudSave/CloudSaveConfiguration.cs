using System;
using UnityEngine;

namespace TamilNaduBusSimulator.CloudSave
{
    [CreateAssetMenu(
        fileName = "CloudSaveConfiguration",
        menuName = "Tamil Nadu Bus Simulator/Cloud Save Configuration")]
    public sealed class CloudSaveConfiguration : ScriptableObject
    {
        [SerializeField] private string apiBaseUrl;
        [SerializeField, Min(5)] private int requestTimeoutSeconds = 20;

        public int RequestTimeoutSeconds
        {
            get { return Mathf.Max(5, requestTimeoutSeconds); }
        }

        public string BuildUrl(string path)
        {
            if (string.IsNullOrWhiteSpace(apiBaseUrl) ||
                !Uri.TryCreate(apiBaseUrl.TrimEnd('/') + "/", UriKind.Absolute, out Uri baseUri) ||
                baseUri.Scheme != Uri.UriSchemeHttps ||
                string.IsNullOrWhiteSpace(baseUri.Host) ||
                !string.IsNullOrEmpty(baseUri.UserInfo) ||
                !string.IsNullOrEmpty(baseUri.Query) ||
                !string.IsNullOrEmpty(baseUri.Fragment))
                throw new InvalidOperationException(
                    "Set Cloud Save API Base URL to the HTTPS API Gateway endpoint.");

            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("An API path is required.", nameof(path));

            return new Uri(baseUri, path.TrimStart('/')).AbsoluteUri;
        }
    }
}
