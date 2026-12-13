using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using TamilNaduBusSimulator.Passengers;
using TamilNaduBusSimulator.WorldData;

namespace TamilNaduBusSimulator.Services
{
    public enum BoardingRejectionReason
    {
        None,
        PassengerNotWaiting,
        OriginStopMismatch,
        UnknownPassengerType,
        LuggageLimitExceeded,
        TicketAlreadyAssigned,
        DestinationNotAhead,
        NoSeats
    }

    public sealed class ConductorBoardingCheck
    {
        public ConductorBoardingCheck(
            PassengerRecord passenger,
            bool canBoard,
            BoardingRejectionReason reason)
        {
            Passenger = passenger;
            CanBoard = canBoard;
            RejectionReason = reason;
        }

        public PassengerRecord Passenger { get; private set; }
        public bool CanBoard { get; private set; }
        public BoardingRejectionReason RejectionReason { get; private set; }
    }

    public sealed class ConductorController : IDisposable
    {
        private readonly PassengerCatalog passengerCatalog;
        private readonly PassengerWaitingSystem waitingSystem;
        private readonly PassengerBoardingSystem boardingSystem;
        private readonly PassengerDropSystem dropSystem;
        private readonly TicketingSystem ticketingSystem;
        private readonly PassengerManifest passengerManifest;
        private readonly BusStopCatalog busStopCatalog;
        private readonly ConductorAnnouncementCatalog announcementCatalog;
        private readonly Dictionary<string, long> stopRevenue =
            new Dictionary<string, long>(StringComparer.Ordinal);
        private readonly ReadOnlyDictionary<string, long> readOnlyStopRevenue;
        private readonly Dictionary<string, int> destinationBoardingCounts =
            new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly ReadOnlyDictionary<string, int> readOnlyDestinationBoardingCounts;
        private readonly HashSet<string> triggeredAnnouncements =
            new HashSet<string>(StringComparer.Ordinal);
        private readonly List<ConductorAnnouncementEntry> announcementHistory =
            new List<ConductorAnnouncementEntry>();
        private readonly ReadOnlyCollection<ConductorAnnouncementEntry> readOnlyAnnouncementHistory;
        private bool disposed;
        private int currentStopIndex = -1;
        private long tripRevenueRupees;
        private long totalPassengersBoarded;
        private long totalPassengersDropped;
        private long manualAnnouncementSequence;

        public ConductorController(
            PassengerCatalog passengerCatalog,
            PassengerWaitingSystem waitingSystem,
            PassengerBoardingSystem boardingSystem,
            PassengerDropSystem dropSystem,
            TicketingSystem ticketingSystem,
            PassengerManifest passengerManifest,
            BusStopCatalog busStopCatalog,
            ConductorAnnouncementCatalog announcementCatalog)
        {
            this.passengerCatalog = passengerCatalog ??
                                    throw new ArgumentNullException(nameof(passengerCatalog));
            this.waitingSystem = waitingSystem ??
                                 throw new ArgumentNullException(nameof(waitingSystem));
            this.boardingSystem = boardingSystem ??
                                  throw new ArgumentNullException(nameof(boardingSystem));
            this.dropSystem = dropSystem ??
                              throw new ArgumentNullException(nameof(dropSystem));
            this.ticketingSystem = ticketingSystem ??
                                   throw new ArgumentNullException(nameof(ticketingSystem));
            this.passengerManifest = passengerManifest ??
                                     throw new ArgumentNullException(nameof(passengerManifest));
            this.busStopCatalog = busStopCatalog ??
                                  throw new ArgumentNullException(nameof(busStopCatalog));
            this.announcementCatalog = announcementCatalog ??
                                       throw new ArgumentNullException(nameof(announcementCatalog));

            readOnlyStopRevenue = new ReadOnlyDictionary<string, long>(stopRevenue);
            readOnlyDestinationBoardingCounts =
                new ReadOnlyDictionary<string, int>(destinationBoardingCounts);
            readOnlyAnnouncementHistory = announcementHistory.AsReadOnly();
            ticketingSystem.TicketIssued += HandleTicketIssued;
            ticketingSystem.FareCollected += HandleFareCollected;
        }

        public event Action<PassengerRecord> OnPassengerBoarded;
        public event Action<PassengerRecord> OnPassengerDropped;
        public event Action<int> OnPassengerCountChanged;
        public event Action<string, int> OnWaitingCountChanged;
        public event Action<PassengerTicketRecord> OnTicketIssued;
        public event Action<TicketTransactionRecord, long> OnFareCollected;
        public event Action<ConductorAnnouncementKind, string> OnAnnouncementTriggered;
        public event Action<ConductorAnnouncementEntry> OnAnnouncementHistoryAdded;
        public event Action<string, string> OnStopChanged;
        public event Action<string> OnNextStopChanged;
        public event Action<string> OnTripCompleted;

        public RouteRecord ActiveRoute { get; private set; }
        public string CurrentStopId { get; private set; }
        public string NextStopId { get; private set; }
        public int CurrentPassengerCount { get { return passengerManifest.Count; } }
        public int PassengerCapacity { get { return passengerManifest.Capacity; } }
        public int PassengersWaitingAtCurrentStop
        {
            get
            {
                return string.IsNullOrWhiteSpace(CurrentStopId)
                    ? 0
                    : waitingSystem.GetWaitingAt(CurrentStopId).Count;
            }
        }
        public long TotalPassengersBoarded { get { return totalPassengersBoarded; } }
        public long TotalPassengersDropped { get { return totalPassengersDropped; } }
        public long TotalTicketsIssued { get { return ticketingSystem.IssuedTicketCount; } }
        public long TotalTicketRevenueRupees
        {
            get { return ticketingSystem.TotalCollectedRevenueRupees; }
        }
        public long TripRevenueRupees { get { return tripRevenueRupees; } }
        public long CollectedTicketCount { get { return ticketingSystem.CollectedTicketCount; } }
        public IReadOnlyDictionary<string, long> RevenueByStop { get { return readOnlyStopRevenue; } }
        public IReadOnlyDictionary<string, int> BoardingCountsByDestination
        {
            get { return readOnlyDestinationBoardingCounts; }
        }
        public IReadOnlyList<TicketTransactionRecord> TransactionHistory
        {
            get { return ticketingSystem.TransactionHistory; }
        }
        public IReadOnlyList<ConductorAnnouncementEntry> AnnouncementHistory
        {
            get { return readOnlyAnnouncementHistory; }
        }

        public void BeginTrip(RouteRecord route, string destinationDisplayName, bool useTamil)
        {
            ThrowIfDisposed();
            if (route == null)
                throw new ArgumentNullException(nameof(route));
            if (string.IsNullOrWhiteSpace(route.id))
                throw new ArgumentException("The route must have a stable ID.", nameof(route));
            if (route.orderedBusStopIds == null || route.orderedBusStopIds.Count == 0)
                throw new InvalidOperationException("The active route has no ordered bus stops.");
            if (string.IsNullOrWhiteSpace(destinationDisplayName))
                throw new ArgumentException(
                    "A catalog destination name is required.", nameof(destinationDisplayName));
            if (ActiveRoute != null)
                throw new InvalidOperationException(
                    "Complete the current conductor trip before assigning another route.");
            if (passengerManifest.Count > 0)
                throw new InvalidOperationException(
                    "All onboard passengers must be dropped before a new trip starts.");

            ActiveRoute = route;
            CurrentStopId = null;
            currentStopIndex = -1;
            NextStopId = route.orderedBusStopIds[0];
            tripRevenueRupees = 0;
            stopRevenue.Clear();
            destinationBoardingCounts.Clear();
            triggeredAnnouncements.Clear();
            manualAnnouncementSequence = 0;

            OnNextStopChanged?.Invoke(NextStopId);
            BusStopRecord firstStop = FindStop(NextStopId);
            EmitAnnouncement(
                ConductorAnnouncementKind.NextStop,
                firstStop.displayName,
                useTamil,
                "next:" + NextStopId);
            EmitAnnouncement(
                ConductorAnnouncementKind.DestinationAnnouncement,
                destinationDisplayName,
                useTamil,
                "trip-destination");
        }

        public void CompleteTrip()
        {
            ThrowIfDisposed();
            if (ActiveRoute == null)
                return;
            if (passengerManifest.Count > 0)
                throw new InvalidOperationException(
                    "A trip cannot complete while passengers remain onboard.");

            string routeId = ActiveRoute.id;
            ActiveRoute = null;
            CurrentStopId = null;
            NextStopId = null;
            currentStopIndex = -1;
            OnTripCompleted?.Invoke(routeId);
        }

        public bool HandleStopArrival(string stopId, bool useTamil)
        {
            ThrowIfDisposed();
            EnsureActiveRoute();
            if (string.IsNullOrWhiteSpace(stopId))
                throw new ArgumentException("A stop ID is required.", nameof(stopId));
            if (routeStopIndex(stopId) < 0)
                throw new InvalidOperationException(
                    "Stop " + stopId + " is not part of route " + ActiveRoute.id + ".");

            int reachedStopIndex = routeStopIndex(stopId);
            if (reachedStopIndex == currentStopIndex && CurrentStopId == stopId)
                return false;
            if (reachedStopIndex != currentStopIndex + 1)
                throw new InvalidOperationException(
                    "Route stop progression must be sequential. Expected " + NextStopId +
                    " but received " + stopId + ".");

            BusStopRecord stop = FindStop(stopId);
            CurrentStopId = stop.id;
            currentStopIndex = reachedStopIndex;

            IReadOnlyList<PassengerRecord> dropped = dropSystem.DropAtStop(stopId);
            totalPassengersDropped = checked(totalPassengersDropped + dropped.Count);
            foreach (PassengerRecord passenger in dropped)
                OnPassengerDropped?.Invoke(passenger);
            PublishPassengerCount();

            OnStopChanged?.Invoke(stop.id, stop.displayName);
            EmitAnnouncement(
                ConductorAnnouncementKind.CurrentStop,
                stop.displayName,
                useTamil,
                "current:" + stop.id);
            if (dropped.Count > 0)
                EmitAnnouncement(
                    ConductorAnnouncementKind.PassengerDrop,
                    stop.displayName,
                    useTamil,
                    "drop:" + stop.id);

            int waitingCount = waitingSystem.GetWaitingAt(stop.id).Count;
            OnWaitingCountChanged?.Invoke(stop.id, waitingCount);

            int nextIndex = currentStopIndex + 1;
            NextStopId = nextIndex < ActiveRoute.orderedBusStopIds.Count
                ? ActiveRoute.orderedBusStopIds[nextIndex]
                : null;
            OnNextStopChanged?.Invoke(NextStopId);
            if (!string.IsNullOrWhiteSpace(NextStopId))
            {
                BusStopRecord nextStop = FindStop(NextStopId);
                EmitAnnouncement(
                    ConductorAnnouncementKind.NextStop,
                    nextStop.displayName,
                    useTamil,
                    "next:" + NextStopId);
            }

            return true;
        }

        public IReadOnlyList<PassengerRecord> GetWaitingPassengersAtCurrentStop()
        {
            ThrowIfDisposed();
            EnsureCurrentStop();
            return waitingSystem.GetWaitingAt(CurrentStopId);
        }

        public int GetWaitingCount(string stopId)
        {
            ThrowIfDisposed();
            FindStop(stopId);
            return waitingSystem.GetWaitingAt(stopId).Count;
        }

        public IReadOnlyList<ConductorBoardingCheck> ValidateBoardingAtCurrentStop()
        {
            ThrowIfDisposed();
            EnsureActiveRoute();
            EnsureCurrentStop();
            return ValidateBoardingAtStop(CurrentStopId, ActiveRoute);
        }

        public IReadOnlyList<ConductorBoardingCheck> ValidateBoardingAtStop(
            string stopId, RouteRecord route)
        {
            ThrowIfDisposed();
            ValidateRouteStop(stopId, route, out int stopIndex);

            IReadOnlyList<PassengerRecord> waiting = waitingSystem.GetWaitingAt(stopId);
            var checks = new List<ConductorBoardingCheck>(waiting.Count);
            int availableSeats = passengerManifest.AvailableSeats;
            foreach (PassengerRecord passenger in waiting)
            {
                BoardingRejectionReason reason =
                    ValidatePassenger(passenger, stopId, route, stopIndex);
                if (reason == BoardingRejectionReason.None && availableSeats == 0)
                    reason = BoardingRejectionReason.NoSeats;
                else if (reason == BoardingRejectionReason.None)
                    availableSeats--;

                checks.Add(new ConductorBoardingCheck(
                    passenger, reason == BoardingRejectionReason.None, reason));
            }
            return checks.AsReadOnly();
        }

        public int PreviewFare(PassengerRecord passenger, float distanceKm)
        {
            ThrowIfDisposed();
            if (passenger == null)
                throw new ArgumentNullException(nameof(passenger));
            return ticketingSystem.CalculateFareRupees(distanceKm);
        }

        public IReadOnlyList<PassengerRecord> BoardSelectedPassenger(
            string passengerId,
            Func<PassengerRecord, float> passengerDistanceResolver,
            bool useTamil)
        {
            ThrowIfDisposed();
            EnsureActiveRoute();
            EnsureCurrentStop();
            if (string.IsNullOrWhiteSpace(passengerId))
                throw new ArgumentException("A passenger ID is required.", nameof(passengerId));
            if (passengerDistanceResolver == null)
                throw new ArgumentNullException(nameof(passengerDistanceResolver));

            ConductorBoardingCheck check = ValidateBoardingAtCurrentStop().FirstOrDefault(candidate =>
                candidate.Passenger != null && candidate.Passenger.id == passengerId);
            if (check == null)
                throw new InvalidOperationException(
                    "Passenger " + passengerId + " is not waiting at " + CurrentStopId + ".");
            if (!check.CanBoard)
                throw new InvalidOperationException(
                    "Passenger " + passengerId + " cannot board: " + check.RejectionReason + ".");

            EmitAnnouncement(
                ConductorAnnouncementKind.BoardingOpen,
                null,
                useTamil,
                "boarding:" + CurrentStopId);
            return BoardPassengers(CurrentStopId, ActiveRoute, passengerDistanceResolver, useTamil,
                passengerId);
        }

        public IReadOnlyList<PassengerRecord> BoardEligiblePassengers(
            Func<PassengerRecord, float> passengerDistanceResolver,
            bool useTamil)
        {
            ThrowIfDisposed();
            EnsureActiveRoute();
            EnsureCurrentStop();
            if (passengerDistanceResolver == null)
                throw new ArgumentNullException(nameof(passengerDistanceResolver));

            if (ValidateBoardingAtCurrentStop().Any(check => check.CanBoard))
                EmitAnnouncement(
                    ConductorAnnouncementKind.BoardingOpen,
                    null,
                    useTamil,
                    "boarding:" + CurrentStopId);

            return BoardPassengers(CurrentStopId, ActiveRoute, passengerDistanceResolver, useTamil,
                null);
        }

        public string AnnounceCurrentStop(bool useTamil)
        {
            ThrowIfDisposed();
            EnsureCurrentStop();
            return EmitAnnouncement(
                ConductorAnnouncementKind.CurrentStop,
                FindStop(CurrentStopId).displayName,
                useTamil,
                CreateManualAnnouncementKey("current:" + CurrentStopId));
        }

        public string AnnounceNextStop(bool useTamil)
        {
            ThrowIfDisposed();
            EnsureActiveRoute();
            if (string.IsNullOrWhiteSpace(NextStopId))
                return null;

            return EmitAnnouncement(
                ConductorAnnouncementKind.NextStop,
                FindStop(NextStopId).displayName,
                useTamil,
                CreateManualAnnouncementKey("next:" + NextStopId));
        }

        public string AnnounceDestination(string destinationDisplayName, bool useTamil)
        {
            ThrowIfDisposed();
            EnsureActiveRoute();
            if (string.IsNullOrWhiteSpace(destinationDisplayName))
                throw new ArgumentException(
                    "A catalog destination name is required.", nameof(destinationDisplayName));
            return EmitAnnouncement(
                ConductorAnnouncementKind.DestinationAnnouncement,
                destinationDisplayName,
                useTamil,
                CreateManualAnnouncementKey("trip-destination"));
        }

        public string AnnounceFinalDestination(string destinationDisplayName, bool useTamil)
        {
            ThrowIfDisposed();
            EnsureActiveRoute();
            if (string.IsNullOrWhiteSpace(destinationDisplayName))
                throw new ArgumentException(
                    "A catalog destination name is required.", nameof(destinationDisplayName));
            return EmitAnnouncement(
                ConductorAnnouncementKind.DestinationAnnouncement,
                destinationDisplayName,
                useTamil,
                "trip-final-destination");
        }

        public string AnnounceBusStopAhead(string stopId, bool useTamil)
        {
            ThrowIfDisposed();
            EnsureActiveRoute();
            if (routeStopIndex(stopId) < 0)
                throw new InvalidOperationException(
                    "Stop " + stopId + " is not part of route " + ActiveRoute.id + ".");
            return EmitAnnouncement(
                ConductorAnnouncementKind.BusStopAhead,
                FindStop(stopId).displayName,
                useTamil,
                CreateManualAnnouncementKey("ahead:" + stopId));
        }

        public string AnnounceBusDeparting(bool useTamil)
        {
            ThrowIfDisposed();
            EnsureCurrentStop();
            return EmitAnnouncement(
                ConductorAnnouncementKind.BusDeparting,
                FindStop(CurrentStopId).displayName,
                useTamil,
                "depart:" + CurrentStopId);
        }

        public void Dispose()
        {
            if (disposed)
                return;

            ticketingSystem.TicketIssued -= HandleTicketIssued;
            ticketingSystem.FareCollected -= HandleFareCollected;
            disposed = true;
        }

        private IReadOnlyList<PassengerRecord> BoardPassengers(
            string stopId,
            RouteRecord route,
            Func<PassengerRecord, float> distanceResolver,
            bool useTamil,
            string selectedPassengerId)
        {
            IReadOnlyList<PassengerRecord> boarded = boardingSystem.BoardAtStop(
                stopId, route, distanceResolver, selectedPassengerId);
            foreach (PassengerRecord passenger in boarded)
            {
                TicketTransactionRecord transaction;
                if (!ticketingSystem.TryCollectFare(
                        passenger.ticketId, route.id, stopId, out transaction))
                    throw new InvalidOperationException(
                        "Could not collect the issued fare for passenger " + passenger.id + ".");

                totalPassengersBoarded = checked(totalPassengersBoarded + 1);
                int destinationCount;
                destinationBoardingCounts.TryGetValue(
                    passenger.destinationStopId, out destinationCount);
                destinationBoardingCounts[passenger.destinationStopId] =
                    checked(destinationCount + 1);

                OnPassengerBoarded?.Invoke(passenger);
            }

            PublishPassengerCount();
            OnWaitingCountChanged?.Invoke(
                stopId, waitingSystem.GetWaitingAt(stopId).Count);
            return boarded;
        }

        private BoardingRejectionReason ValidatePassenger(
            PassengerRecord passenger,
            string stopId,
            RouteRecord route,
            int stopIndex)
        {
            if (passenger == null || passenger.state != PassengerTripState.Waiting)
                return BoardingRejectionReason.PassengerNotWaiting;
            if (passenger.originStopId != stopId)
                return BoardingRejectionReason.OriginStopMismatch;

            PassengerArchetypeRecord archetype = passengerCatalog.Find(passenger.type);
            if (archetype == null)
                return BoardingRejectionReason.UnknownPassengerType;
            if (passenger.luggagePieces < 0 ||
                passenger.luggagePieces > archetype.maximumLuggagePieces)
                return BoardingRejectionReason.LuggageLimitExceeded;
            if (!string.IsNullOrWhiteSpace(passenger.ticketId))
                return BoardingRejectionReason.TicketAlreadyAssigned;

            int destinationIndex = route.orderedBusStopIds.IndexOf(passenger.destinationStopId);
            if (destinationIndex > stopIndex)
                return BoardingRejectionReason.None;

            bool destinationIsTerminalStand =
                route.majorBusStandIds.Count > 1 &&
                passenger.destinationStopId ==
                    route.majorBusStandIds[route.majorBusStandIds.Count - 1];
            return destinationIsTerminalStand
                ? BoardingRejectionReason.None
                : BoardingRejectionReason.DestinationNotAhead;
        }

        private void ValidateRouteStop(string stopId, RouteRecord route, out int stopIndex)
        {
            if (route == null)
                throw new ArgumentNullException(nameof(route));
            if (string.IsNullOrWhiteSpace(stopId))
                throw new ArgumentException("A stop ID is required.", nameof(stopId));
            if (route.orderedBusStopIds == null || route.majorBusStandIds == null)
                throw new InvalidOperationException("The route stop or bus stand data is missing.");

            stopIndex = route.orderedBusStopIds.IndexOf(stopId);
            if (stopIndex < 0)
                throw new InvalidOperationException("The stop is not part of the selected route.");
        }

        private int routeStopIndex(string stopId)
        {
            if (string.IsNullOrWhiteSpace(stopId) ||
                ActiveRoute == null ||
                ActiveRoute.orderedBusStopIds == null)
                return -1;
            return ActiveRoute.orderedBusStopIds.IndexOf(stopId);
        }

        private BusStopRecord FindStop(string stopId)
        {
            if (string.IsNullOrWhiteSpace(stopId))
                throw new ArgumentException("A stop ID is required.", nameof(stopId));

            BusStopRecord stop = busStopCatalog.BusStops.FirstOrDefault(candidate =>
                candidate != null && candidate.id == stopId);
            if (stop == null)
                throw new ArgumentException("Unknown bus stop ID: " + stopId, nameof(stopId));
            return stop;
        }

        private string EmitAnnouncement(
            ConductorAnnouncementKind kind,
            string stopName,
            bool useTamil,
            string dedupeKey)
        {
            string announcementKey = ActiveRoute == null
                ? kind + ":" + dedupeKey
                : ActiveRoute.id + ":" + kind + ":" + dedupeKey;
            string text = announcementCatalog.Format(kind, stopName, useTamil);
            if (string.IsNullOrWhiteSpace(text))
                throw new InvalidOperationException(
                    "No usable conductor announcement is configured for " + kind + ".");
            if (!triggeredAnnouncements.Add(announcementKey))
                return text;

            if (announcementHistory.Count == 100)
                announcementHistory.RemoveAt(0);
            var entry = new ConductorAnnouncementEntry
            {
                id = Guid.NewGuid().ToString("N"),
                routeId = ActiveRoute == null ? null : ActiveRoute.id,
                stopId = CurrentStopId,
                kind = kind,
                text = text,
                triggeredAtUtc = DateTime.UtcNow.ToString(
                    "o", CultureInfo.InvariantCulture)
            };
            announcementHistory.Add(entry);
            OnAnnouncementHistoryAdded?.Invoke(entry);
            OnAnnouncementTriggered?.Invoke(kind, text);
            return text;
        }

        private void HandleTicketIssued(PassengerTicketRecord ticket)
        {
            OnTicketIssued?.Invoke(ticket);
        }

        private string CreateManualAnnouncementKey(string key)
        {
            manualAnnouncementSequence = checked(manualAnnouncementSequence + 1);
            return "manual:" + manualAnnouncementSequence + ":" + key;
        }

        private void HandleFareCollected(TicketTransactionRecord transaction)
        {
            tripRevenueRupees = checked(tripRevenueRupees + transaction.amountRupees);
            long revenueForStop;
            stopRevenue.TryGetValue(transaction.stopId, out revenueForStop);
            stopRevenue[transaction.stopId] =
                checked(revenueForStop + transaction.amountRupees);
            OnFareCollected?.Invoke(transaction, TotalTicketRevenueRupees);
        }

        private void PublishPassengerCount()
        {
            OnPassengerCountChanged?.Invoke(passengerManifest.Count);
        }

        private void EnsureActiveRoute()
        {
            if (ActiveRoute == null)
                throw new InvalidOperationException("No active route is assigned to the conductor.");
        }

        private void EnsureCurrentStop()
        {
            if (string.IsNullOrWhiteSpace(CurrentStopId))
                throw new InvalidOperationException(
                    "The route progression source has not reported an arrived stop.");
        }

        private void ThrowIfDisposed()
        {
            if (disposed)
                throw new ObjectDisposedException(nameof(ConductorController));
        }
    }
}
