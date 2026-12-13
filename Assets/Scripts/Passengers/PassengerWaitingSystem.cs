using System;
using System.Collections.Generic;
using System.Linq;
using TamilNaduBusSimulator.Passengers;
using TamilNaduBusSimulator.WorldData;

namespace TamilNaduBusSimulator.Services
{
    public sealed class PassengerWaitingSystem
    {
        private readonly BusStopCatalog busStops;
        private readonly PassengerCatalog passengerCatalog;
        private readonly Dictionary<string, List<PassengerRecord>> waitingByStop =
            new Dictionary<string, List<PassengerRecord>>(StringComparer.Ordinal);
        private readonly HashSet<string> knownPassengerIds =
            new HashSet<string>(StringComparer.Ordinal);

        public PassengerWaitingSystem(
            BusStopCatalog busStops,
            PassengerCatalog passengerCatalog)
        {
            this.busStops = busStops ?? throw new ArgumentNullException(nameof(busStops));
            this.passengerCatalog = passengerCatalog ??
                                    throw new ArgumentNullException(nameof(passengerCatalog));
        }

        public int SeedFrom(
            PassengerSpawnCatalog spawnCatalog,
            RouteCatalog routeCatalog)
        {
            if (spawnCatalog == null)
                throw new ArgumentNullException(nameof(spawnCatalog));
            if (routeCatalog == null)
                throw new ArgumentNullException(nameof(routeCatalog));

            int added = 0;
            foreach (PassengerSpawnRecord spawn in spawnCatalog.SpawnRecords)
            {
                ValidateSpawn(spawn, routeCatalog);
                for (int i = 0; i < spawn.quantity; i++)
                {
                    var passenger = new PassengerRecord
                    {
                        id = spawn.id + "-" + (i + 1),
                        type = spawn.passengerType,
                        originStopId = spawn.originStopId,
                        destinationStopId = spawn.destinationStopId,
                        luggagePieces = spawn.luggagePieces,
                        state = PassengerTripState.Waiting
                    };
                    if (AddPassenger(passenger))
                        added++;
                }
            }

            return added;
        }

        public IReadOnlyList<PassengerRecord> GetWaitingAt(string stopId)
        {
            if (string.IsNullOrWhiteSpace(stopId))
                throw new ArgumentException("A stop ID is required.", nameof(stopId));

            List<PassengerRecord> passengers;
            return waitingByStop.TryGetValue(stopId, out passengers)
                ? passengers.AsReadOnly()
                : new List<PassengerRecord>().AsReadOnly();
        }

        public bool AddPassenger(PassengerRecord passenger)
        {
            if (passenger == null)
                throw new ArgumentNullException(nameof(passenger));
            if (string.IsNullOrWhiteSpace(passenger.id) ||
                string.IsNullOrWhiteSpace(passenger.originStopId) ||
                string.IsNullOrWhiteSpace(passenger.destinationStopId))
                throw new ArgumentException("Passenger ID and trip stops are required.", nameof(passenger));
            if (passenger.state != PassengerTripState.Waiting)
                throw new ArgumentException("Only waiting passengers can enter a stop queue.", nameof(passenger));
            if (passenger.luggagePieces < 0)
                throw new ArgumentOutOfRangeException(nameof(passenger), "Luggage count cannot be negative.");
            if (FindStop(passenger.originStopId) == null ||
                FindStop(passenger.destinationStopId) == null)
                throw new ArgumentException("Passenger trip references an unknown bus stop.", nameof(passenger));
            PassengerArchetypeRecord archetype = passengerCatalog.Find(passenger.type);
            if (archetype == null)
                throw new ArgumentException("Passenger type is not present in the passenger catalog.", nameof(passenger));
            if (passenger.luggagePieces > archetype.maximumLuggagePieces)
                throw new ArgumentException(
                    "Passenger luggage exceeds the archetype limit.", nameof(passenger));
            if (!knownPassengerIds.Add(passenger.id))
                return false;

            List<PassengerRecord> queue;
            if (!waitingByStop.TryGetValue(passenger.originStopId, out queue))
            {
                queue = new List<PassengerRecord>();
                waitingByStop.Add(passenger.originStopId, queue);
            }
            queue.Add(passenger);
            return true;
        }

        public bool TryRemovePassenger(string stopId, string passengerId, out PassengerRecord passenger)
        {
            if (string.IsNullOrWhiteSpace(stopId))
                throw new ArgumentException("A stop ID is required.", nameof(stopId));
            if (string.IsNullOrWhiteSpace(passengerId))
                throw new ArgumentException("A passenger ID is required.", nameof(passengerId));

            passenger = null;
            List<PassengerRecord> queue;
            if (!waitingByStop.TryGetValue(stopId, out queue))
                return false;

            int index = queue.FindIndex(candidate =>
                candidate != null && candidate.id == passengerId);
            if (index < 0)
                return false;

            passenger = queue[index];
            queue.RemoveAt(index);
            if (queue.Count == 0)
                waitingByStop.Remove(stopId);
            return true;
        }

        internal bool RestorePassenger(PassengerRecord passenger)
        {
            if (passenger == null || passenger.state != PassengerTripState.Waiting ||
                !knownPassengerIds.Contains(passenger.id))
                return false;

            List<PassengerRecord> queue;
            if (!waitingByStop.TryGetValue(passenger.originStopId, out queue))
            {
                queue = new List<PassengerRecord>();
                waitingByStop.Add(passenger.originStopId, queue);
            }
            if (queue.Any(existing => existing != null && existing.id == passenger.id))
                return false;

            queue.Add(passenger);
            return true;
        }

        private void ValidateSpawn(PassengerSpawnRecord spawn, RouteCatalog routes)
        {
            if (spawn == null || string.IsNullOrWhiteSpace(spawn.id) ||
                spawn.quantity < 0 || spawn.luggagePieces < 0)
                throw new ArgumentException("Passenger spawn data is incomplete or invalid.");
            PassengerArchetypeRecord archetype = passengerCatalog.Find(spawn.passengerType);
            if (archetype == null)
                throw new InvalidOperationException(
                    "Passenger spawn references an unknown passenger type: " + spawn.id);
            if (spawn.luggagePieces > archetype.maximumLuggagePieces)
                throw new InvalidOperationException(
                    "Passenger spawn luggage exceeds the archetype limit: " + spawn.id);

            RouteRecord route = routes.Routes.FirstOrDefault(candidate =>
                candidate != null && candidate.id == spawn.routeId);
            if (route == null)
                throw new InvalidOperationException(
                    "Passenger spawn references an unknown route: " + spawn.id);
            if (FindStop(spawn.originStopId) == null || FindStop(spawn.destinationStopId) == null)
                throw new InvalidOperationException(
                    "Passenger spawn references an unknown bus stop: " + spawn.id);

            int originIndex = route.orderedBusStopIds.IndexOf(spawn.originStopId);
            int destinationIndex = route.orderedBusStopIds.IndexOf(spawn.destinationStopId);
            if (originIndex < 0 || destinationIndex <= originIndex)
                throw new InvalidOperationException(
                    "Passenger spawn stops must occur in forward route order: " + spawn.id);
        }

        private BusStopRecord FindStop(string stopId)
        {
            return busStops.BusStops.FirstOrDefault(stop =>
                stop != null && stop.id == stopId);
        }
    }
}
