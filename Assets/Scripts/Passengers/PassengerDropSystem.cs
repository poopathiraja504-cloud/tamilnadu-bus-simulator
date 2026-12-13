using System;
using System.Collections.Generic;
using System.Linq;
using TamilNaduBusSimulator.Passengers;

namespace TamilNaduBusSimulator.Services
{
    public sealed class PassengerDropSystem
    {
        private readonly PassengerManifest manifest;
        private readonly TicketingSystem ticketingSystem;

        public PassengerDropSystem(
            PassengerManifest manifest,
            TicketingSystem ticketingSystem)
        {
            this.manifest = manifest ?? throw new ArgumentNullException(nameof(manifest));
            this.ticketingSystem = ticketingSystem ??
                                   throw new ArgumentNullException(nameof(ticketingSystem));
        }

        public IReadOnlyList<PassengerRecord> DropAtStop(string stopId)
        {
            if (string.IsNullOrWhiteSpace(stopId))
                throw new ArgumentException("A stop ID is required.", nameof(stopId));

            PassengerRecord[] passengers = manifest.Passengers
                .Where(passenger =>
                    passenger != null &&
                        passenger.destinationStopId == stopId)
                .ToArray();

            var dropped = new List<PassengerRecord>(passengers.Length);
            foreach (PassengerRecord passenger in passengers)
            {
                if (string.IsNullOrWhiteSpace(passenger.ticketId) ||
                    !ticketingSystem.TryRedeem(passenger.ticketId))
                    continue;

                passenger.state = PassengerTripState.DroppedOff;
                manifest.Remove(passenger);
                dropped.Add(passenger);
            }

            return dropped.AsReadOnly();
        }
    }
}
