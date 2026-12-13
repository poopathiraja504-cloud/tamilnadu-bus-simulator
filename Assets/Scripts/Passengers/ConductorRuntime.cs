using System;
using System.Collections.Generic;
using System.Linq;
using TamilNaduBusSimulator.Core;
using TamilNaduBusSimulator.Domain;
using TamilNaduBusSimulator.Passengers;
using TamilNaduBusSimulator.WorldData;
using UnityEngine;

namespace TamilNaduBusSimulator.Services
{
    [DisallowMultipleComponent]
    public sealed class ConductorRuntime : MonoBehaviour
    {
        [SerializeField] private WorldCatalogManifest catalogManifest;
        [SerializeField] private GameSession gameSession;
        [SerializeField, Min(1)] private int busCapacity = 50;
        [SerializeField, Min(0)] private int minimumFareRupees;
        [SerializeField] private bool useTamilAnnouncements;

        private Func<PassengerRecord, float> passengerDistanceResolver;
        private bool routeEventsSubscribed;

        public ConductorController Controller { get; private set; }
        public BusStopInteractionSystem StopInteraction { get; private set; }
        public PassengerWaitingSystem WaitingSystem { get; private set; }
        public PassengerBoardingSystem BoardingSystem { get; private set; }
        public PassengerDropSystem DropSystem { get; private set; }
        public PassengerManifest PassengerManifest { get; private set; }
        public TicketingSystem Ticketing { get; private set; }
        public bool IsInitialized { get { return Controller != null; } }
        public string StatusMessage { get; private set; }
        public string CurrentDestinationName { get; private set; }
        public bool UseTamilAnnouncements { get { return useTamilAnnouncements; } }
        public bool HasFareDistanceProvider { get { return passengerDistanceResolver != null; } }
        public WorldCatalogManifest CatalogManifest { get { return catalogManifest; } }

        public event Action<string> StatusChanged;

        private void Start()
        {
            InitializeRuntime();
            if (!IsInitialized)
                return;
            SubscribeToRouteEvents();

            if (gameSession.HasActiveRoute)
                HandleRouteStarted(gameSession.ActiveRoute);
        }

        private void OnEnable()
        {
            if (IsInitialized)
                SubscribeToRouteEvents();
        }

        private void OnDisable()
        {
            UnsubscribeFromRouteEvents();
        }

        private void OnDestroy()
        {
            UnsubscribeFromRouteEvents();
            if (Controller != null)
            {
                Controller.Dispose();
                Controller = null;
            }
        }

        public void SetFareDistanceResolver(Func<PassengerRecord, float> resolver)
        {
            if (resolver == null)
                throw new ArgumentNullException(nameof(resolver));
            passengerDistanceResolver = resolver;
            SetStatus("Fare-distance provider connected.");
        }

        public void SetAnnouncementLanguage(bool useTamil)
        {
            useTamilAnnouncements = useTamil;
            if (Controller != null && Controller.ActiveRoute != null)
                CurrentDestinationName = ResolveDestinationName(Controller.ActiveRoute);
            SetStatus(useTamil ? "Announcement language: Tamil." : "Announcement language: English.");
        }

        public IReadOnlyList<PassengerRecord> GetWaitingAtCurrentStop()
        {
            EnsureReady();
            if (string.IsNullOrWhiteSpace(Controller.CurrentStopId))
                return new List<PassengerRecord>().AsReadOnly();
            return Controller.GetWaitingPassengersAtCurrentStop();
        }

        public int GetFarePreview(PassengerRecord passenger)
        {
            EnsureReady();
            if (passengerDistanceResolver == null)
                throw new InvalidOperationException(
                    "Ticketing requires a stop-to-stop distance provider. " +
                    "Connect the existing navigation/progression source before issuing fares.");

            float distanceKm = passengerDistanceResolver(passenger);
            return Controller.PreviewFare(passenger, distanceKm);
        }

        public IReadOnlyList<ConductorBoardingCheck> ValidateBoardingAtCurrentStop()
        {
            EnsureReady();
            return Controller.ValidateBoardingAtCurrentStop();
        }

        public IReadOnlyList<PassengerRecord> BoardSelectedPassenger(string passengerId)
        {
            EnsureReady();
            EnsureDoorsOpen();
            if (passengerDistanceResolver == null)
                throw new InvalidOperationException(
                    "Ticketing requires a stop-to-stop distance provider. " +
                    "Connect the existing navigation/progression source before issuing fares.");

            IReadOnlyList<PassengerRecord> boarded = Controller.BoardSelectedPassenger(
                passengerId, passengerDistanceResolver, useTamilAnnouncements);
            SetStatus(boarded.Count == 0
                ? "No passenger boarded."
                : "Passenger boarded and cash fare collected.");
            return boarded;
        }

        public IReadOnlyList<PassengerRecord> BoardEligiblePassengers()
        {
            EnsureReady();
            EnsureDoorsOpen();
            if (passengerDistanceResolver == null)
                throw new InvalidOperationException(
                    "Ticketing requires a stop-to-stop distance provider. " +
                    "Connect the existing navigation/progression source before issuing fares.");

            IReadOnlyList<PassengerRecord> boarded = Controller.BoardEligiblePassengers(
                passengerDistanceResolver, useTamilAnnouncements);
            SetStatus(boarded.Count + " passenger(s) boarded; cash fares collected.");
            return boarded;
        }

        public bool NotifyStopReached(string stopId)
        {
            EnsureReady();
            EnsureActiveRoute();
            if (stopId == Controller.CurrentStopId)
                return false;
            if (stopId != Controller.NextStopId)
                throw new InvalidOperationException(
                    "Route progression reported " + stopId + " but the catalog route expects " +
                    Controller.NextStopId + ".");

            if (StopInteraction.State == BusStopInteractionState.DoorsOpen)
                DepartCurrentStop();

            StopInteraction.ArriveAtStop(stopId);
            StopInteraction.OpenDoors();
            bool arrived = Controller.HandleStopArrival(stopId, useTamilAnnouncements);
            SetStatus("Arrived at " + StopInteraction.CurrentStop.displayName + ".");
            return arrived;
        }

        public void DepartCurrentStop()
        {
            EnsureReady();
            EnsureDoorsOpen();
            Controller.AnnounceBusDeparting(useTamilAnnouncements);
            StopInteraction.CloseDoors();
            StopInteraction.Depart();
            SetStatus("Departed from the current stop.");
        }

        public string AnnounceCurrentStop()
        {
            EnsureReady();
            return Controller.AnnounceCurrentStop(useTamilAnnouncements);
        }

        public string AnnounceNextStop()
        {
            EnsureReady();
            return Controller.AnnounceNextStop(useTamilAnnouncements);
        }

        public string AnnounceDestination()
        {
            EnsureReady();
            return Controller.AnnounceDestination(
                CurrentDestinationName, useTamilAnnouncements);
        }

        public string GetStopDisplayName(string stopId)
        {
            EnsureReady();
            BusStopRecord stop = catalogManifest.BusStops.BusStops.FirstOrDefault(candidate =>
                candidate != null && candidate.id == stopId);
            return stop == null ? null : stop.displayName;
        }

        private void InitializeRuntime()
        {
            gameSession = gameSession != null ? gameSession : GetComponent<GameSession>();
            if (gameSession == null)
                gameSession = GameSession.Instance;
            if (gameSession == null)
            {
                SetStatus("Conductor disabled: GameSession is missing.");
                Debug.LogError(StatusMessage, this);
                enabled = false;
                return;
            }

            if (catalogManifest == null)
            {
                SetStatus("Conductor disabled: assign the WorldCatalogManifest asset.");
                Debug.LogError(StatusMessage, this);
                enabled = false;
                return;
            }

            if (catalogManifest.Passengers == null ||
                catalogManifest.PassengerSpawns == null ||
                catalogManifest.BusStops == null ||
                catalogManifest.Routes == null ||
                catalogManifest.ConductorAnnouncements == null ||
                catalogManifest.Settlements == null)
            {
                SetStatus("Conductor disabled: manifest is missing required passenger/world catalogs.");
                Debug.LogError(StatusMessage, this);
                enabled = false;
                return;
            }
            if (busCapacity < 1)
                throw new InvalidOperationException("Bus capacity must be at least one passenger.");

            var passengerManifest = new PassengerManifest(busCapacity);
            var waitingSystem = new PassengerWaitingSystem(
                catalogManifest.BusStops, catalogManifest.Passengers);
            int spawned = waitingSystem.SeedFrom(
                catalogManifest.PassengerSpawns, catalogManifest.Routes);
            var ticketing = new TicketingSystem(
                gameSession.FareRupeesPerKm, minimumFareRupees);
            var boardingSystem = new PassengerBoardingSystem(
                waitingSystem, passengerManifest, ticketing);
            var dropSystem = new PassengerDropSystem(passengerManifest, ticketing);
            var stopInteraction = new BusStopInteractionSystem(catalogManifest.BusStops);
            var controller = new ConductorController(
                catalogManifest.Passengers,
                waitingSystem,
                boardingSystem,
                dropSystem,
                ticketing,
                passengerManifest,
                catalogManifest.BusStops,
                catalogManifest.ConductorAnnouncements);

            PassengerManifest = passengerManifest;
            WaitingSystem = waitingSystem;
            Ticketing = ticketing;
            BoardingSystem = boardingSystem;
            DropSystem = dropSystem;
            StopInteraction = stopInteraction;
            Controller = controller;
            SetStatus("Conductor ready. " + spawned + " passenger(s) queued from catalog data.");
        }

        private void SubscribeToRouteEvents()
        {
            if (!IsInitialized || gameSession == null || routeEventsSubscribed)
                return;
            gameSession.RouteStarted += HandleRouteStarted;
            gameSession.RouteCompleted += HandleRouteCompleted;
            routeEventsSubscribed = true;
        }

        private void UnsubscribeFromRouteEvents()
        {
            if (!routeEventsSubscribed || gameSession == null)
                return;
            gameSession.RouteStarted -= HandleRouteStarted;
            gameSession.RouteCompleted -= HandleRouteCompleted;
            routeEventsSubscribed = false;
        }

        private void HandleRouteStarted(BusRoute domainRoute)
        {
            if (domainRoute == null)
                return;

            RouteRecord worldRoute = catalogManifest.Routes.Routes.FirstOrDefault(route =>
                route != null && route.id == domainRoute.Id);
            if (worldRoute == null)
            {
                SetStatus("Conductor unavailable: world route " + domainRoute.Id +
                          " is not in the RouteCatalog.");
                Debug.LogError(StatusMessage, this);
                return;
            }
            if (Controller.ActiveRoute != null)
            {
                SetStatus("Conductor still has an active trip. Complete it before starting another.");
                Debug.LogError(StatusMessage, this);
                return;
            }

            SettlementRecord destination = catalogManifest.Settlements.Settlements
                .FirstOrDefault(settlement =>
                    settlement != null &&
                    settlement.id == worldRoute.destinationSettlementId);
            if (destination == null)
            {
                SetStatus("Conductor unavailable: route destination settlement is missing.");
                Debug.LogError(StatusMessage, this);
                return;
            }

            CurrentDestinationName = ResolveDestinationName(worldRoute);
            Controller.BeginTrip(worldRoute, CurrentDestinationName, useTamilAnnouncements);
            SetStatus("Conductor assigned to " + worldRoute.displayName + ".");
        }

        private string ResolveDestinationName(RouteRecord route)
        {
            SettlementRecord destination = catalogManifest.Settlements.Settlements
                .FirstOrDefault(settlement =>
                    settlement != null &&
                    settlement.id == route.destinationSettlementId);
            if (destination == null)
                throw new InvalidOperationException(
                    "Route destination settlement is absent from the settlement catalog.");

            return useTamilAnnouncements &&
                   !string.IsNullOrWhiteSpace(destination.tamilName)
                ? destination.tamilName
                : destination.displayName;
        }

        private void HandleRouteCompleted(BusRoute domainRoute)
        {
            if (Controller == null || Controller.ActiveRoute == null || domainRoute == null ||
                Controller.ActiveRoute.id != domainRoute.Id)
                return;

            if (Controller.CurrentPassengerCount > 0)
            {
                SetStatus(
                    "Route completed with passengers still onboard. Report the final reached " +
                    "stop and drop them before starting another conductor trip.");
                Debug.LogError(StatusMessage, this);
                return;
            }

            Controller.AnnounceFinalDestination(
                CurrentDestinationName, useTamilAnnouncements);
            Controller.CompleteTrip();
            CurrentDestinationName = null;
            SetStatus("Conductor trip completed.");
        }

        private void EnsureReady()
        {
            if (!IsInitialized)
                throw new InvalidOperationException(
                    string.IsNullOrWhiteSpace(StatusMessage)
                        ? "Conductor runtime is not initialized."
                        : StatusMessage);
        }

        private void EnsureActiveRoute()
        {
            if (Controller.ActiveRoute == null)
                throw new InvalidOperationException(
                    "Start a route through GameSession before using conductor stop services.");
        }

        private void EnsureDoorsOpen()
        {
            if (StopInteraction.State != BusStopInteractionState.DoorsOpen)
                throw new InvalidOperationException(
                    "Passengers may board only while the bus is stopped with its doors open.");
        }

        private void SetStatus(string message)
        {
            StatusMessage = message;
            StatusChanged?.Invoke(message);
        }
    }
}
