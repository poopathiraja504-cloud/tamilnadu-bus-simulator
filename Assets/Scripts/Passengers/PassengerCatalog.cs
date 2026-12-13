using System.Collections.Generic;
using System.Linq;
using TamilNaduBusSimulator.Passengers;
using UnityEngine;

namespace TamilNaduBusSimulator.WorldData
{
    [CreateAssetMenu(
        fileName = "PassengerCatalog",
        menuName = "Tamil Nadu Bus Simulator/World Data/Passenger Catalog")]
    public sealed class PassengerCatalog : ScriptableObject
    {
        [SerializeField] private int schemaVersion = 1;
        [SerializeField] private List<PassengerArchetypeRecord> archetypes =
            new List<PassengerArchetypeRecord>();

        public int SchemaVersion { get { return schemaVersion; } }
        public IReadOnlyList<PassengerArchetypeRecord> Archetypes { get { return archetypes; } }

        public PassengerArchetypeRecord Find(PassengerType type)
        {
            return archetypes.FirstOrDefault(record => record != null && record.type == type);
        }

        public void AddIfMissing(PassengerArchetypeRecord record)
        {
            if (record != null &&
                !archetypes.Exists(existing => existing != null && existing.id == record.id))
                archetypes.Add(record);
        }
    }
}
