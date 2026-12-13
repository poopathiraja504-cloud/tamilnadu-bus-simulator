using System.Collections.Generic;
using UnityEngine;

namespace TamilNaduBusSimulator.WorldData
{
    [CreateAssetMenu(
        fileName = "NavigationGraphCatalog",
        menuName = "Tamil Nadu Bus Simulator/World Data/Navigation Graph Catalog")]
    public sealed class NavigationGraphCatalog : ScriptableObject
    {
        [SerializeField] private int schemaVersion = 1;
        [SerializeField] private List<NavigationNodeRecord> nodes =
            new List<NavigationNodeRecord>();
        [SerializeField] private List<NavigationEdgeRecord> edges =
            new List<NavigationEdgeRecord>();

        public int SchemaVersion { get { return schemaVersion; } }
        public IReadOnlyList<NavigationNodeRecord> Nodes { get { return nodes; } }
        public IReadOnlyList<NavigationEdgeRecord> Edges { get { return edges; } }

        public NavigationNodeRecord FindNode(string nodeId)
        {
            return nodes.Find(node => node != null && node.id == nodeId);
        }

        public NavigationEdgeRecord FindEdge(string edgeId)
        {
            return edges.Find(edge => edge != null && edge.id == edgeId);
        }

        public void AddOrReplaceNode(NavigationNodeRecord record)
        {
            if (record == null)
                return;

            int index = nodes.FindIndex(existing => existing != null && existing.id == record.id);
            if (index < 0)
                nodes.Add(record);
            else
                nodes[index] = record;
        }

        public void AddOrReplaceEdge(NavigationEdgeRecord record)
        {
            if (record == null)
                return;

            int index = edges.FindIndex(existing => existing != null && existing.id == record.id);
            if (index < 0)
                edges.Add(record);
            else
                edges[index] = record;
        }
    }
}
