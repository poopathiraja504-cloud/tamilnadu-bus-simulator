using System;
using System.Collections.Generic;
using TamilNaduBusSimulator.Services;

namespace TamilNaduBusSimulator.Auth
{
    [Serializable]
    public sealed class PlayerProfile
    {
        public int SchemaVersion = 1;
        public string PlayerId;
        public string Name;
        public string Email;
        public int Money;
        public int XP;
        public int Level;
        public List<string> OwnedBuses = new List<string>();

        public static PlayerProfile CreateFor(AccountIdentity identity)
        {
            if (identity == null || string.IsNullOrWhiteSpace(identity.UserId))
                throw new ArgumentException("A verified account identity is required.", nameof(identity));

            return new PlayerProfile
            {
                PlayerId = identity.UserId,
                Name = string.IsNullOrWhiteSpace(identity.DisplayName) ? "Driver" : identity.DisplayName,
                Email = identity.Email ?? string.Empty,
                Money = 5000,
                XP = 0,
                Level = 1,
                OwnedBuses = new List<string> { "starter-used" }
            };
        }

        public void UpdateIdentity(AccountIdentity identity)
        {
            if (identity == null || !string.Equals(PlayerId, identity.UserId, StringComparison.Ordinal))
                throw new ArgumentException("The profile can only be updated by its owner.", nameof(identity));

            if (!string.IsNullOrWhiteSpace(identity.DisplayName))
                Name = identity.DisplayName;
            if (!string.IsNullOrWhiteSpace(identity.Email))
                Email = identity.Email;
        }
    }
}