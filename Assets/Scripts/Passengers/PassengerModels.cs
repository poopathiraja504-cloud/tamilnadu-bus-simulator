using System;

namespace TamilNaduBusSimulator.Passengers
{
    public enum PassengerType
    {
        Student,
        OfficeWorker,
        Villager,
        Tourist
    }

    public enum PassengerTripState
    {
        Waiting,
        Aboard,
        DroppedOff,
        Cancelled
    }

    public enum PassengerTicketState
    {
        Issued,
        Redeemed,
        Voided
    }

    public enum TicketPaymentMethod
    {
        Cash
    }

    public enum ConductorAnnouncementKind
    {
        NextStop,
        PassengerDrop,
        BusStopAhead,
        BoardingOpen,
        BusDeparting,
        DestinationAnnouncement,
        CurrentStop
    }

    public enum BusStopInteractionState
    {
        Away,
        Arrived,
        DoorsOpen,
        DoorsClosed,
        Departed
    }

    [Serializable]
    public sealed class PassengerArchetypeRecord
    {
        public string id;
        public PassengerType type;
        public string displayName;
        public int maximumLuggagePieces;
        public string addressablesKey;
    }

    [Serializable]
    public sealed class PassengerSpawnRecord
    {
        public string id;
        public string routeId;
        public string originStopId;
        public string destinationStopId;
        public PassengerType passengerType;
        public int quantity;
        public int luggagePieces;
    }

    [Serializable]
    public sealed class PassengerRecord
    {
        public string id;
        public PassengerType type;
        public string originStopId;
        public string destinationStopId;
        public string boardedRouteId;
        public string ticketId;
        public int luggagePieces;
        public PassengerTripState state = PassengerTripState.Waiting;
    }

    [Serializable]
    public sealed class PassengerTicketRecord
    {
        public string id;
        public string passengerId;
        public string routeId;
        public string originStopId;
        public string destinationStopId;
        public float distanceKm;
        public int fareRupees;
        public string issuedAtUtc;
        public bool fareCollected;
        public PassengerTicketState state = PassengerTicketState.Issued;
    }

    [Serializable]
    public sealed class TicketTransactionRecord
    {
        public string id;
        public string ticketId;
        public string passengerId;
        public string routeId;
        public string stopId;
        public TicketPaymentMethod paymentMethod;
        public int amountRupees;
        public string collectedAtUtc;
    }

    [Serializable]
    public sealed class ConductorAnnouncementEntry
    {
        public string id;
        public string routeId;
        public string stopId;
        public ConductorAnnouncementKind kind;
        public string text;
        public string triggeredAtUtc;
    }

    [Serializable]
    public sealed class ConductorAnnouncementRecord
    {
        public string id;
        public ConductorAnnouncementKind kind;
        public string tamilTemplate;
        public string englishTemplate;
    }
}
