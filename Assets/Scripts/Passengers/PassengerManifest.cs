using System;
using System.Collections.Generic;
using System.Linq;
using TamilNaduBusSimulator.Passengers;

namespace TamilNaduBusSimulator.Services
{
    public sealed class PassengerManifest
    {
        private readonly List<PassengerRecord> passengers = new List<PassengerRecord>();

        public PassengerManifest(int capacity)
        {
            if (capacity <= 0)
                throw new ArgumentOutOfRangeException(nameof(capacity));
            Capacity = capacity;
        }

        public int Capacity { get; private set; }
        public int Count { get { return passengers.Count; } }
        public int AvailableSeats { get { return Capacity - passengers.Count; } }
        public IReadOnlyList<PassengerRecord> Passengers { get { return passengers.AsReadOnly(); } }

        public bool TryAdd(PassengerRecord passenger)
        {
            if (passenger == null || passengers.Count >= Capacity ||
                passenger.state != PassengerTripState.Waiting ||
                passengers.Any(existing => existing.id == passenger.id))
                return false;

            passengers.Add(passenger);
            return true;
        }

        public bool Remove(PassengerRecord passenger)
        {
            return passenger != null && passengers.Remove(passenger);
        }
    }
}
