using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using TamilNaduBusSimulator.Auth;
using TamilNaduBusSimulator.Services;
using UnityEngine;

namespace TamilNaduBusSimulator.Infrastructure
{
    public sealed class PlayerProfileStore
    {
        private const int CurrentSchemaVersion = 1;
        private readonly string directoryPath;

        public PlayerProfileStore()
        {
            directoryPath = Path.Combine(Application.persistentDataPath, "profiles");
        }

        public PlayerProfile GetOrCreate(AccountIdentity identity)
        {
            if (identity == null || string.IsNullOrWhiteSpace(identity.UserId))
                throw new ArgumentException("A verified account identity is required.", nameof(identity));

            Directory.CreateDirectory(directoryPath);
            string path = GetPath(identity.UserId);
            if (!File.Exists(path))
            {
                PlayerProfile firstLoginProfile = PlayerProfile.CreateFor(identity);
                SaveAtPath(path, firstLoginProfile);
                return firstLoginProfile;
            }

            PlayerProfile profile;
            try
            {
                profile = JsonUtility.FromJson<PlayerProfile>(File.ReadAllText(path));
            }
            catch (Exception exception) when (exception is IOException ||
                                               exception is UnauthorizedAccessException ||
                                               exception is ArgumentException)
            {
                throw new IOException("Unable to read the player profile.", exception);
            }

            if (profile == null || profile.SchemaVersion != CurrentSchemaVersion ||
                !string.Equals(profile.PlayerId, identity.UserId, StringComparison.Ordinal) ||
                profile.OwnedBuses == null || profile.Money < 0 || profile.XP < 0 || profile.Level < 1)
                throw new InvalidDataException("The saved player profile is invalid or unsupported.");

            profile.UpdateIdentity(identity);
            SaveAtPath(path, profile);
            return profile;
        }

        public void Save(PlayerProfile profile)
        {
            if (profile == null || string.IsNullOrWhiteSpace(profile.PlayerId))
                throw new ArgumentException("A valid player profile is required.", nameof(profile));
            if (profile.SchemaVersion != CurrentSchemaVersion || profile.Money < 0 ||
                profile.XP < 0 || profile.Level < 1 || profile.OwnedBuses == null)
                throw new InvalidDataException("The player profile contains invalid values.");

            Directory.CreateDirectory(directoryPath);
            SaveAtPath(GetPath(profile.PlayerId), profile);
        }

        private string GetPath(string playerId)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(playerId));
                StringBuilder fileName = new StringBuilder(hash.Length * 2);
                foreach (byte value in hash)
                    fileName.Append(value.ToString("x2"));
                return Path.Combine(directoryPath, fileName + ".json");
            }
        }

        private static void SaveAtPath(string path, PlayerProfile profile)
        {
            string temporaryPath = path + ".tmp";
            try
            {
                File.WriteAllText(temporaryPath, JsonUtility.ToJson(profile, true));
                if (File.Exists(path))
                    File.Replace(temporaryPath, path, null);
                else
                    File.Move(temporaryPath, path);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                throw new IOException("Unable to persist the player profile.", exception);
            }
            finally
            {
                if (File.Exists(temporaryPath))
                    File.Delete(temporaryPath);
            }
        }
    }
}