using System.Collections.Generic;
using UnityEngine;

namespace TamilNaduBusSimulator.Traffic
{
    public sealed class TrafficLanePath : MonoBehaviour
    {
        [SerializeField] private List<Transform> waypoints = new List<Transform>();
        [SerializeField] private bool loop;
        [SerializeField] private bool passingLane;

        public IReadOnlyList<Transform> Waypoints { get { return waypoints; } }
        public bool Loop { get { return loop; } }
        public bool IsPassingLane { get { return passingLane; } }
        public bool IsValid { get { return waypoints.Count >= 2 && waypoints.TrueForAll(point => point != null); } }
    }
}
