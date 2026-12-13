using System;

namespace TamilNaduBusSimulator.Auth
{
    [Serializable]
    public sealed class CognitoTokenSet
    {
        public string access_token;
        public string id_token;
        public string refresh_token;
        public int expires_in;
        public string token_type;

        [NonSerialized] public DateTime ExpiresAtUtc;
    }
}