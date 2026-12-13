using System;
using System.Collections.Generic;
using System.Globalization;
using System.Collections.ObjectModel;
using TamilNaduBusSimulator.Passengers;

namespace TamilNaduBusSimulator.Services
{
    public sealed class TicketingSystem
    {
        private readonly Dictionary<string, PassengerTicketRecord> tickets =
            new Dictionary<string, PassengerTicketRecord>(StringComparer.Ordinal);
        private readonly List<TicketTransactionRecord> transactions =
            new List<TicketTransactionRecord>();
        private readonly ReadOnlyCollection<TicketTransactionRecord> readOnlyTransactions;
        private long issuedTicketCount;
        private long totalCollectedRevenueRupees;
        private long collectedTicketCount;

        public TicketingSystem(float fareRupeesPerKm, int minimumFareRupees)
        {
            if (float.IsNaN(fareRupeesPerKm) || float.IsInfinity(fareRupeesPerKm) ||
                fareRupeesPerKm <= 0f)
                throw new ArgumentOutOfRangeException(nameof(fareRupeesPerKm));
            if (minimumFareRupees < 0)
                throw new ArgumentOutOfRangeException(nameof(minimumFareRupees));

            FareRupeesPerKm = fareRupeesPerKm;
            MinimumFareRupees = minimumFareRupees;
            readOnlyTransactions = transactions.AsReadOnly();
        }

        public float FareRupeesPerKm { get; private set; }
        public int MinimumFareRupees { get; private set; }
        public long IssuedTicketCount { get { return issuedTicketCount; } }
        public long TotalCollectedRevenueRupees { get { return totalCollectedRevenueRupees; } }
        public long CollectedTicketCount { get { return collectedTicketCount; } }
        public IReadOnlyList<TicketTransactionRecord> TransactionHistory
        {
            get { return readOnlyTransactions; }
        }
        public event Action<PassengerTicketRecord> TicketIssued;
        public event Action<TicketTransactionRecord> FareCollected;

        public int CalculateFareRupees(float distanceKm)
        {
            if (float.IsNaN(distanceKm) || float.IsInfinity(distanceKm) || distanceKm <= 0f)
                throw new ArgumentOutOfRangeException(nameof(distanceKm));

            double calculatedFare = Math.Ceiling(distanceKm * FareRupeesPerKm);
            if (calculatedFare > int.MaxValue)
                throw new OverflowException("Calculated passenger fare exceeds the supported range.");

            return Math.Max(MinimumFareRupees, (int)calculatedFare);
        }

        public PassengerTicketRecord Issue(
            PassengerRecord passenger,
            string routeId,
            float distanceKm)
        {
            if (passenger == null)
                throw new ArgumentNullException(nameof(passenger));
            if (string.IsNullOrWhiteSpace(routeId))
                throw new ArgumentException("A route ID is required.", nameof(routeId));
            if (float.IsNaN(distanceKm) || float.IsInfinity(distanceKm) || distanceKm <= 0f)
                throw new ArgumentOutOfRangeException(nameof(distanceKm));
            if (passenger.state != PassengerTripState.Waiting)
                throw new InvalidOperationException("Tickets can only be issued to waiting passengers.");
            if (!string.IsNullOrWhiteSpace(passenger.ticketId))
                throw new InvalidOperationException("Passenger already has a ticket.");

            var ticket = new PassengerTicketRecord
            {
                id = Guid.NewGuid().ToString("N"),
                passengerId = passenger.id,
                routeId = routeId,
                originStopId = passenger.originStopId,
                destinationStopId = passenger.destinationStopId,
                distanceKm = distanceKm,
                fareRupees = CalculateFareRupees(distanceKm),
                issuedAtUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
                state = PassengerTicketState.Issued
            };
            tickets.Add(ticket.id, ticket);
            issuedTicketCount = checked(issuedTicketCount + 1);
            TicketIssued?.Invoke(ticket);
            return ticket;
        }

        public bool TryRedeem(string ticketId)
        {
            if (string.IsNullOrWhiteSpace(ticketId))
                throw new ArgumentException("A ticket ID is required.", nameof(ticketId));

            PassengerTicketRecord ticket;
            if (!tickets.TryGetValue(ticketId, out ticket) ||
                ticket.state != PassengerTicketState.Issued ||
                !ticket.fareCollected)
                return false;

            ticket.state = PassengerTicketState.Redeemed;
            return true;
        }

        public bool TryGetTicket(string ticketId, out PassengerTicketRecord ticket)
        {
            if (string.IsNullOrWhiteSpace(ticketId))
            {
                ticket = null;
                return false;
            }

            return tickets.TryGetValue(ticketId, out ticket);
        }

        public bool TryCollectFare(string ticketId, out int fareRupees)
        {
            TicketTransactionRecord transaction;
            bool collected = TryCollectFare(ticketId, null, null, out transaction);
            fareRupees = collected ? transaction.amountRupees : 0;
            return collected;
        }

        public bool TryCollectFare(
            string ticketId,
            string routeId,
            string stopId,
            out TicketTransactionRecord transaction)
        {
            if (string.IsNullOrWhiteSpace(ticketId))
                throw new ArgumentException("A ticket ID is required.", nameof(ticketId));

            transaction = null;
            PassengerTicketRecord ticket;
            if (!tickets.TryGetValue(ticketId, out ticket) ||
                ticket.state != PassengerTicketState.Issued ||
                ticket.fareCollected)
                return false;

            long updatedRevenue = checked(totalCollectedRevenueRupees + ticket.fareRupees);
            long updatedTicketCount = checked(collectedTicketCount + 1);
            TicketTransactionRecord collectedTransaction = new TicketTransactionRecord
            {
                id = Guid.NewGuid().ToString("N"),
                ticketId = ticket.id,
                passengerId = ticket.passengerId,
                routeId = string.IsNullOrWhiteSpace(routeId) ? ticket.routeId : routeId,
                stopId = string.IsNullOrWhiteSpace(stopId) ? ticket.originStopId : stopId,
                paymentMethod = TicketPaymentMethod.Cash,
                amountRupees = ticket.fareRupees,
                collectedAtUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)
            };
            ticket.fareCollected = true;
            totalCollectedRevenueRupees = updatedRevenue;
            collectedTicketCount = updatedTicketCount;
            transactions.Add(collectedTransaction);
            transaction = collectedTransaction;
            FareCollected?.Invoke(collectedTransaction);
            return true;
        }

        public bool TryVoid(string ticketId)
        {
            if (string.IsNullOrWhiteSpace(ticketId))
                throw new ArgumentException("A ticket ID is required.", nameof(ticketId));

            PassengerTicketRecord ticket;
            if (!tickets.TryGetValue(ticketId, out ticket) ||
                ticket.state != PassengerTicketState.Issued ||
                ticket.fareCollected)
                return false;

            ticket.state = PassengerTicketState.Voided;
            return true;
        }
    }
}
