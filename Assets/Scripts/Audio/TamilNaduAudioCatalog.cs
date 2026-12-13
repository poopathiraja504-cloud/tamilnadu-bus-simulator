using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TamilNaduBusSimulator.Audio
{
    public enum TamilNaduSoundKind
    {
        EngineIdle,
        EngineDrive,
        Horn,
        PassengerAmbience,
        Rain,
        TrafficAmbience,
        NextStop,
        PassengerDrop,
        BusStopAhead,
        BoardingOpen,
        BusDeparting
    }

    [Serializable]
    public sealed class TamilNaduAudioRecord
    {
        public string id;
        public TamilNaduSoundKind kind;
        public string addressablesAddress;
        [Range(0f, 1f)] public float volume = 1f;
        public bool loop;
    }

    [CreateAssetMenu(
        fileName = "TamilNaduAudioCatalog",
        menuName = "Tamil Nadu Bus Simulator/Audio/Audio Catalog")]
    public sealed class TamilNaduAudioCatalog : ScriptableObject
    {
        [SerializeField] private int schemaVersion = 1;
        [SerializeField] private List<TamilNaduAudioRecord> records =
            new List<TamilNaduAudioRecord>();

        public int SchemaVersion { get { return schemaVersion; } }
        public IReadOnlyList<TamilNaduAudioRecord> Records { get { return records; } }

        public TamilNaduAudioRecord Find(TamilNaduSoundKind kind)
        {
            return records.FirstOrDefault(record =>
                record != null && record.kind == kind &&
                !string.IsNullOrWhiteSpace(record.addressablesAddress));
        }

        public void Validate()
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (TamilNaduAudioRecord record in records)
            {
                if (record == null ||
                    string.IsNullOrWhiteSpace(record.id) ||
                    string.IsNullOrWhiteSpace(record.addressablesAddress) ||
                    !ids.Add(record.id))
                    throw new InvalidOperationException(
                        "Audio catalog contains a missing ID, address, or duplicate ID.");
            }
        }
    }
}
