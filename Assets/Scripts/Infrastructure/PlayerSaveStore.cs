using System;
using System.IO;
using UnityEngine;

namespace TamilNaduBusSimulator.Infrastructure
{
    public sealed class PlayerSaveStore
    {
        private readonly string savePath;

        public PlayerSaveStore(string fileName = "player-save.json")
        {
            savePath = Path.Combine(Application.persistentDataPath, fileName);
        }

        public PlayerSaveData LoadOrCreate()
        {
            if (!File.Exists(savePath))
            {
                var newSave = new PlayerSaveData();
                Save(newSave);
                return newSave;
            }

            string json;
            try
            {
                json = File.ReadAllText(savePath);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                throw new IOException("Unable to read the player save at " + savePath, exception);
            }

            PlayerSaveData data = JsonUtility.FromJson<PlayerSaveData>(json);
            if (data == null || data.SchemaVersion != 1 || data.OwnedBusIds == null || data.UnlockedRouteIds == null)
                throw new InvalidDataException("The player save is invalid or uses an unsupported schema: " + savePath);
            if (data.AppliedLiveryIds == null)
                data.AppliedLiveryIds = new System.Collections.Generic.List<string>();
            if (data.AppliedPaintBusIds == null)
                data.AppliedPaintBusIds = new System.Collections.Generic.List<string>();
            if (data.AppliedLedBoardBusIds == null)
                data.AppliedLedBoardBusIds = new System.Collections.Generic.List<string>();
            if (data.AppliedRouteBoardBusIds == null)
                data.AppliedRouteBoardBusIds = new System.Collections.Generic.List<string>();

            return data;
        }

        public void Save(PlayerSaveData data)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            string directory = Path.GetDirectoryName(savePath);
            Directory.CreateDirectory(directory);

            string temporaryPath = savePath + ".tmp";
            try
            {
                File.WriteAllText(temporaryPath, JsonUtility.ToJson(data, true));
                if (File.Exists(savePath))
                    File.Replace(temporaryPath, savePath, null);
                else
                    File.Move(temporaryPath, savePath);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                throw new IOException("Unable to persist the player save at " + savePath, exception);
            }
            finally
            {
                if (File.Exists(temporaryPath))
                    File.Delete(temporaryPath);
            }
        }
    }
}
