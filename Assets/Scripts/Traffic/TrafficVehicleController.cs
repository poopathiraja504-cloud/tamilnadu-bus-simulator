using System;
using UnityEngine;

namespace TamilNaduBusSimulator.Traffic
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class TrafficVehicleController : MonoBehaviour
    {
        [SerializeField] private Rigidbody body;
        [SerializeField] private TrafficLanePath lanePath;
        [SerializeField] private TrafficSignalController nextSignal;
        [SerializeField, Min(1f)] private float accelerationMetersPerSecondSquared = 2f;
        [SerializeField, Min(1f)] private float brakingMetersPerSecondSquared = 6f;
        [SerializeField, Min(1f)] private float turnDegreesPerSecond = 90f;
        [SerializeField, Min(0.5f)] private float waypointRadiusMeters = 3f;
        [SerializeField, Min(1f)] private float signalStopDistanceMeters = 12f;

        private float desiredSpeedMetersPerSecond;
        private float currentSpeedMetersPerSecond;
        private int waypointIndex;
        private bool routeFinished;
        private TrafficLanePath originalLanePath;
        private bool stoppedForToll;

        public float SpeedKph { get { return currentSpeedMetersPerSecond * 3.6f; } }
        public TrafficLanePath LanePath { get { return lanePath; } }
        public bool IsStoppedForToll { get { return stoppedForToll; } }
        public event Action<TrafficVehicleController> RouteFinished;

        private void Awake()
        {
            if (body == null)
                body = GetComponent<Rigidbody>();
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.constraints |= RigidbodyConstraints.FreezeRotationX |
                                RigidbodyConstraints.FreezeRotationZ;
        }

        public void Configure(
            TrafficLanePath path,
            float cruiseSpeedKph,
            TrafficSignalController signal = null)
        {
            if (path == null || !path.IsValid)
                throw new ArgumentException(
                    "Traffic vehicles require a lane path with at least two valid waypoints.",
                    nameof(path));
            if (float.IsNaN(cruiseSpeedKph) || float.IsInfinity(cruiseSpeedKph) ||
                cruiseSpeedKph <= 0f)
                throw new ArgumentOutOfRangeException(nameof(cruiseSpeedKph));

            lanePath = path;
            originalLanePath = path;
            desiredSpeedMetersPerSecond = cruiseSpeedKph / 3.6f;
            nextSignal = signal;
            waypointIndex = FindNearestWaypoint(path);
            routeFinished = false;
        }

        public bool TrySwitchToPassingLane(TrafficLanePath passingLane)
        {
            if (passingLane == null || !passingLane.IsValid ||
                !passingLane.IsPassingLane || lanePath == null || routeFinished)
                return false;

            Collider[] nearby = Physics.OverlapSphere(
                transform.position + Vector3.up, 2.5f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            foreach (Collider collider in nearby)
            {
                TrafficVehicleController other =
                    collider.GetComponentInParent<TrafficVehicleController>();
                if (other != null && other != this &&
                    Vector3.Dot(transform.forward, other.transform.position - transform.position) > 0f)
                    return false;
            }

            lanePath = passingLane;
            waypointIndex = FindNearestWaypoint(passingLane);
            return true;
        }

        public bool TryReturnToOriginalLane()
        {
            if (originalLanePath == null || !originalLanePath.IsValid ||
                lanePath == originalLanePath || routeFinished)
                return false;

            lanePath = originalLanePath;
            waypointIndex = FindNearestWaypoint(originalLanePath);
            return true;
        }

        public void SetSignal(TrafficSignalController signal)
        {
            nextSignal = signal;
        }

        public void SetStoppedForToll(bool stopped)
        {
            stoppedForToll = stopped;
        }

        private void FixedUpdate()
        {
            if (body == null || lanePath == null || !lanePath.IsValid || routeFinished)
                return;

            Transform target = lanePath.Waypoints[waypointIndex];
            Vector3 offset = target.position - body.position;
            offset.y = 0f;
            if (offset.sqrMagnitude <= waypointRadiusMeters * waypointRadiusMeters)
            {
                if (!AdvanceWaypoint())
                {
                    currentSpeedMetersPerSecond = Mathf.MoveTowards(
                        currentSpeedMetersPerSecond, 0f,
                        brakingMetersPerSecondSquared * Time.fixedDeltaTime);
                    return;
                }

                target = lanePath.Waypoints[waypointIndex];
                offset = target.position - body.position;
                offset.y = 0f;
            }

            float targetSpeed = stoppedForToll || IsStoppedBySignal()
                ? 0f
                : desiredSpeedMetersPerSecond;
            float acceleration = targetSpeed < currentSpeedMetersPerSecond
                ? brakingMetersPerSecondSquared
                : accelerationMetersPerSecondSquared;
            currentSpeedMetersPerSecond = Mathf.MoveTowards(
                currentSpeedMetersPerSecond,
                targetSpeed,
                acceleration * Time.fixedDeltaTime);

            if (offset.sqrMagnitude > 0.001f)
            {
                Quaternion rotation = Quaternion.LookRotation(offset.normalized, Vector3.up);
                body.MoveRotation(Quaternion.RotateTowards(
                    body.rotation, rotation, turnDegreesPerSecond * Time.fixedDeltaTime));
            }

            body.MovePosition(
                body.position + transform.forward *
                (currentSpeedMetersPerSecond * Time.fixedDeltaTime));
        }

        private bool IsStoppedBySignal()
        {
            return nextSignal != null &&
                   !nextSignal.AllowsTraffic &&
                   Vector3.Distance(transform.position, nextSignal.transform.position) <=
                   signalStopDistanceMeters;
        }

        private bool AdvanceWaypoint()
        {
            int next = waypointIndex + 1;
            if (next < lanePath.Waypoints.Count)
            {
                waypointIndex = next;
                return true;
            }

            if (lanePath.Loop)
            {
                waypointIndex = 0;
                return true;
            }

            routeFinished = true;
            RouteFinished?.Invoke(this);
            return false;
        }

        private int FindNearestWaypoint(TrafficLanePath path)
        {
            int nearest = 0;
            float nearestDistance = float.MaxValue;
            for (int i = 0; i < path.Waypoints.Count; i++)
            {
                float distance = (path.Waypoints[i].position - transform.position).sqrMagnitude;
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearest = i;
                }
            }

            return nearest;
        }
    }
}
