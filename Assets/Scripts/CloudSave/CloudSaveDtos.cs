using System;
using System.Collections.Generic;
using TamilNaduBusSimulator.Auth;
using TamilNaduBusSimulator.Infrastructure;

namespace TamilNaduBusSimulator.CloudSave
{
    [Serializable]
    public sealed class InitializeProfileRequest
    {
        public int schemaVersion = 1;
        public string requestId;

        public static InitializeProfileRequest Create()
        {
            return new InitializeProfileRequest { requestId = Guid.NewGuid().ToString("N") };
        }
    }

    [Serializable]
    public sealed class InitializeProfileResponse
    {
        public bool isNewProfile;
        public PlayerProfileDto profile;
        public int profileRevision;
        public int saveRevision;
        public int schemaVersion;
    }

    [Serializable]
    public sealed class LoadProfileResponse
    {
        public PlayerProfileDto profile;
        public int profileRevision;
        public int saveRevision;
        public int schemaVersion;
    }

    [Serializable]
    public sealed class PlayerProfileDto
    {
        public string playerId;
        public string name;
        public string email;
        public int money;
        public int xp;
        public int level;
        public List<string> ownedBuses = new List<string>();
        public PlayerSettingsDto settings = new PlayerSettingsDto();
        public int schemaVersion;

        public PlayerProfile ToPlayerProfile(string expectedPlayerId)
        {
            if (string.IsNullOrWhiteSpace(playerId) ||
                !string.Equals(playerId, expectedPlayerId, StringComparison.Ordinal))
                throw new CloudSaveException(
                    "The cloud profile player ID does not match the authenticated account.");
            if (schemaVersion != 1)
                throw new CloudSaveException("The cloud profile schema version is unsupported.");
            if (money < 0 || xp < 0 || level < 1 || ownedBuses == null)
                throw new CloudSaveException("The cloud profile contains invalid values.");

            return new PlayerProfile
            {
                SchemaVersion = schemaVersion,
                PlayerId = playerId,
                Name = string.IsNullOrWhiteSpace(name) ? "Driver" : name,
                Email = email ?? string.Empty,
                Money = money,
                XP = xp,
                Level = level,
                OwnedBuses = new List<string>(ownedBuses)
            };
        }
    }

    [Serializable]
    public sealed class PlayerSettingsDto
    {
        public string controlMode;
        public string cameraMode;
        public string language;
        public float musicVolume = 1f;
        public float soundVolume = 1f;
        public bool tamilRadioEnabled;
    }

    [Serializable]
    public sealed class SaveSettingsRequest
    {
        public int expectedRevision;
        public string clientMutationId;
        public PlayerSettingsDto settings;
    }

    [Serializable]
    public sealed class SaveSettingsResponse
    {
        public int saveRevision;
        public string savedAt;
        public bool duplicate;
    }

    [Serializable]
    public sealed class LoadSaveDataResponse
    {
        public PlayerSaveDataDto saveData;
        public int saveRevision;
        public int schemaVersion;
    }

    [Serializable]
    public sealed class PlayerSaveDataDto
    {
        public int schemaVersion = 1;
        public int moneyRupees;
        public int experiencePoints;
        public int completedRoutes;
        public string selectedBusId;
        public List<string> ownedBusIds = new List<string>();
        public List<string> unlockedRouteIds = new List<string>();

        public PlayerSaveData ToPlayerSaveData()
        {
            if (schemaVersion != 1 || moneyRupees < 0 || experiencePoints < 0 || completedRoutes < 0 ||
                ownedBusIds == null || unlockedRouteIds == null)
                throw new CloudSaveException("The cloud save data contains invalid values.");

            return new PlayerSaveData
            {
                SchemaVersion = schemaVersion,
                MoneyRupees = moneyRupees,
                ExperiencePoints = experiencePoints,
                CompletedRoutes = completedRoutes,
                SelectedBusId = selectedBusId,
                OwnedBusIds = new List<string>(ownedBusIds),
                UnlockedRouteIds = new List<string>(unlockedRouteIds)
            };
        }
    }

    [Serializable]
    public sealed class CloudApiErrorDto
    {
        public string code;
        public string message;
        public string requestId;
    }
}
