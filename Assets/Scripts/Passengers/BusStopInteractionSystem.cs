using System;
using System.Linq;
using TamilNaduBusSimulator.Passengers;
using TamilNaduBusSimulator.WorldData;

namespace TamilNaduBusSimulator.Services
{
    public sealed class BusStopInteractionSystem
    {
        private readonly BusStopCatalog busStops;

        public BusStopInteractionSystem(BusStopCatalog busStops)
        {
            this.busStops = busStops ?? throw new ArgumentNullException(nameof(busStops));
            State = BusStopInteractionState.Away;
        }

        public BusStopRecord CurrentStop { get; private set; }
        public BusStopInteractionState State { get; private set; }
        public event Action<BusStopInteractionSystem> StateChanged;

        public void ArriveAtStop(string stopId)
        {
            if (State != BusStopInteractionState.Away &&
                State != BusStopInteractionState.Departed)
                throw new InvalidOperationException("Finish service at the current stop before arriving again.");

            BusStopRecord stop = busStops.BusStops.FirstOrDefault(candidate =>
                candidate != null && candidate.id == stopId);
            if (stop == null)
                throw new ArgumentException("Unknown bus stop ID.", nameof(stopId));

            CurrentStop = stop;
            SetState(BusStopInteractionState.Arrived);
        }

        public void OpenDoors()
        {
            RequireState(BusStopInteractionState.Arrived);
            SetState(BusStopInteractionState.DoorsOpen);
        }

        public void CloseDoors()
        {
            RequireState(BusStopInteractionState.DoorsOpen);
            SetState(BusStopInteractionState.DoorsClosed);
        }

        public void Depart()
        {
            RequireState(BusStopInteractionState.DoorsClosed);
            SetState(BusStopInteractionState.Departed);
            CurrentStop = null;
        }

        private void RequireState(BusStopInteractionState expected)
        {
            if (State != expected)
                throw new InvalidOperationException(
                    "Bus-stop operation requires state " + expected + "; current state is " + State + ".");
        }

        private void SetState(BusStopInteractionState state)
        {
            State = state;
            Action<BusStopInteractionSystem> handler = StateChanged;
            if (handler != null)
                handler(this);
        }
    }
}
