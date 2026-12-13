using System;
using System.Collections.Generic;
using System.Linq;
using TamilNaduBusSimulator.Passengers;
using TamilNaduBusSimulator.WorldData;

namespace TamilNaduBusSimulator.Services
{
    public sealed class PassengerBoardingSystem
    {
        private readonly PassengerWaitingSystem waitingSystem;
        private readonly PassengerManifest manifest;
        private readonly TicketingSystem ticketingSystem;

        public PassengerBoardingSystem(
            PassengerWaitingSystem waitingSystem,
            PassengerManifest manifest,
            TicketingSystem ticketingSystem)
        {
            this.waitingSystem = waitingSystem ??
                                 throw new ArgumentNullException(nameof(waitingSystem));
            this.manifest = manifest ?? throw new ArgumentNullException(nameof(manifest));
            this.ticketingSystem = ticketingSystem ??
                                   throw new ArgumentNullException(nameof(ticketingSystem));
        }

        public IReadOnlyList<PassengerRecord> BoardAtStop(
            string stopId,
            RouteRecord route,
            Func<PassengerRecord, float> passengerDistanceResolver)
        {
            return BoardAtStop(stopId, route, passengerDistanceResolver, null);
        }

        public IReadOnlyList<PassengerRecord> BoardAtStop(
            string stopId,
            RouteRecord route,
            Func<PassengerRecord, float> passengerDistanceResolver,
            string selectedPassengerId)
        {
            if (route == null)
                throw new ArgumentNullException(nameof(route));
            if (passengerDistanceResolver == null)
                throw new ArgumentNullException(nameof(passengerDistanceResolver));
            if (string.IsNullOrWhiteSpace(stopId))
                throw new ArgumentException("A stop ID is required.", nameof(stopId));
            int currentStopIndex = route.orderedBusStopIds.IndexOf(stopId);
            if (currentStopIndex < 0)
                throw new InvalidOperationException("The stop is not part of the selected route.");
            if (manifest.AvailableSeats == 0)
                return new List<PassengerRecord>().AsReadOnly();

            var boarded = new List<PassengerRecord>();
            PassengerRecord[] waiting = waitingSystem.GetWaitingAt(stopId).ToArray();
            foreach (PassengerRecord passenger in waiting)
            {
                if (manifest.AvailableSeats == 0)
                    break;
                if (!string.IsNullOrWhiteSpace(selectedPassengerId) &&
                    passenger.id != selectedPassengerId)
                    continue;
                if (!IsDestinationAhead(passenger, route, currentStopIndex))
                    continue;

                float distanceKm = passengerDistanceResolver(passenger);
                if (float.IsNaN(distanceKm) || float.IsInfinity(distanceKm) || distanceKm <= 0f)
                    throw new InvalidOperationException(
                        "Passenger fare distance must be a positive finite value for passenger " +
                        passenger.id + ".");

                PassengerTicketRecord ticket =
                    ticketingSystem.Issue(passenger, route.id, distanceKm);
                PassengerRecord removed;
                if (!waitingSystem.TryRemovePassenger(stopId, passenger.id, out removed))
                {
                    ticketingSystem.TryVoid(ticket.id);
                    continue;
                }

                if (!manifest.TryAdd(passenger))
                {
                    waitingSystem.RestorePassenger(passenger);
                    ticketingSystem.TryVoid(ticket.id);
                    continue;
                }

                passenger.state = PassengerTripState.Aboard;
                passenger.boardedRouteId = route.id;
                passenger.ticketId = ticket.id;
                boarded.Add(passenger);
            }

            return boarded.AsReadOnly();
        }

        private static bool IsDestinationAhead(
            PassengerRecord passenger, RouteRecord route, int currentStopIndex)
        {
            if (passenger == null || passenger.state != PassengerTripState.Waiting ||
                passenger.originStopId == null ||
                passenger.destinationStopId == null)
                return false;

            int destinationIndex = route.orderedBusStopIds.IndexOf(passenger.destinationStopId);
            if (destinationIndex > currentStopIndex)
                return true;

            return route.majorBusStandIds.Count > 1 &&
                   passenger.destinationStopId == route.majorBusStandIds[route.majorBusStandIds.Count - 1];
        }
    }
}
