using System.Collections.Generic;
using System.Linq;
using TamilNaduBusSimulator.Passengers;
using UnityEngine;

namespace TamilNaduBusSimulator.WorldData
{
    [CreateAssetMenu(
        fileName = "ConductorAnnouncementCatalog",
        menuName = "Tamil Nadu Bus Simulator/World Data/Conductor Announcement Catalog")]
    public sealed class ConductorAnnouncementCatalog : ScriptableObject
    {
        [SerializeField] private int schemaVersion = 1;
        [SerializeField] private List<ConductorAnnouncementRecord> announcements =
            new List<ConductorAnnouncementRecord>();

        public int SchemaVersion { get { return schemaVersion; } }
        public IReadOnlyList<ConductorAnnouncementRecord> Announcements
        {
            get { return announcements; }
        }

        public ConductorAnnouncementRecord Find(ConductorAnnouncementKind kind)
        {
            return announcements.FirstOrDefault(record => record != null && record.kind == kind);
        }

        public void AddIfMissing(ConductorAnnouncementRecord record)
        {
            if (record != null &&
                !announcements.Exists(existing => existing != null && existing.id == record.id))
                announcements.Add(record);
        }

        public string Format(ConductorAnnouncementKind kind, string stopName, bool useTamil)
        {
            ConductorAnnouncementRecord record = Find(kind);
            if (record == null)
                return null;

            string template = useTamil &&
                              !string.IsNullOrWhiteSpace(record.tamilTemplate)
                ? record.tamilTemplate
                : record.englishTemplate;
            if (string.IsNullOrWhiteSpace(template))
                template = record.tamilTemplate;
            return (template ?? string.Empty).Replace("{stop}", stopName ?? string.Empty);
        }
    }
}
