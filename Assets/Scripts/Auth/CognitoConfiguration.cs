using System;

namespace TamilNaduBusSimulator.Auth
{
    [Serializable]
    public sealed class CognitoConfiguration
    {
        public const string DefaultClientId = "1rcgq0800v12mlg9693c3qs172";
        public const string DefaultDomain = "https://ap-southeast-2x4hvqkoef.auth.ap-southeast-2.amazoncognito.com";
        public const string DefaultRegion = "ap-southeast-2";
        public const string DefaultRedirectUri = "tamilbus://auth/callback";

        public string ClientId = DefaultClientId;
        public string Domain = DefaultDomain;
        public string Region = DefaultRegion;
        public string RedirectUri = DefaultRedirectUri;
        public string LogoutUri = DefaultRedirectUri;
        public string GoogleProviderName = "Google";

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(ClientId))
                throw new InvalidOperationException("Set the Cognito app client ID.");
            if (!Uri.TryCreate(Domain, UriKind.Absolute, out Uri domainUri) ||
                domainUri.Scheme != Uri.UriSchemeHttps)
                throw new InvalidOperationException("The Cognito Hosted UI domain must be an HTTPS URL.");
            if (!Uri.TryCreate(RedirectUri, UriKind.Absolute, out _))
                throw new InvalidOperationException("Set a valid Cognito callback URI.");
            if (!Uri.TryCreate(LogoutUri, UriKind.Absolute, out _))
                throw new InvalidOperationException("Set a valid Cognito logout URI.");
            if (string.IsNullOrWhiteSpace(Region))
                throw new InvalidOperationException("Set the Cognito user-pool region.");
            if (string.IsNullOrWhiteSpace(GoogleProviderName))
                throw new InvalidOperationException("Set the Cognito Google identity provider name.");
        }

        public string NormalizedDomain
        {
            get { return Domain.TrimEnd('/'); }
        }

        public string IdentityProviderEndpoint
        {
            get { return "https://cognito-idp." + Region + ".amazonaws.com/"; }
        }
    }
}