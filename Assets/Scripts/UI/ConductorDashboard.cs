using System;
using System.Collections.Generic;
using System.Linq;
using TamilNaduBusSimulator.Passengers;
using TamilNaduBusSimulator.Services;
using UnityEngine;

namespace TamilNaduBusSimulator.UI
{
    [DisallowMultipleComponent]
    public sealed class ConductorDashboard : MonoBehaviour
    {
        [SerializeField] private ConductorRuntime conductorRuntime;
        [SerializeField, Min(260f)] private float panelWidth = 390f;

        private ConductorController subscribedController;
        private Vector2 dashboardScroll;
        private string selectedPassengerId;
        private string statusOverride;
        private GUIStyle titleStyle;
        private GUIStyle sectionStyle;
        private GUIStyle mutedStyle;

        private void OnEnable()
        {
            BindRuntime();
        }

        private void OnDisable()
        {
            UnbindController();
        }

        private void OnGUI()
        {
            BindRuntime();
            if (conductorRuntime == null)
                return;

            float scale = Mathf.Clamp(Screen.width / 1100f, 0.75f, 1.15f);
            Matrix4x4 oldMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(
                Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));

            float logicalWidth = Screen.width / scale;
            float logicalHeight = Screen.height / scale;
            float width = Mathf.Min(panelWidth, logicalWidth - 36f);
            Rect panelRect = new Rect(
                logicalWidth - width - 18f, 18f, width, logicalHeight - 36f);
            GUILayout.BeginArea(panelRect, GUI.skin.window);
            EnsureStyles();

            GUILayout.Label("CONDUCTOR DASHBOARD  |  நடத்துநர்", titleStyle);
            DrawLanguageSelector();
            GUILayout.Space(6f);

            ConductorController controller = conductorRuntime.Controller;
            if (controller == null)
            {
                GUILayout.Label(conductorRuntime.StatusMessage ?? "Conductor initializing...");
                GUILayout.EndArea();
                GUI.matrix = oldMatrix;
                return;
            }

            dashboardScroll = GUILayout.BeginScrollView(dashboardScroll);
            DrawTripPanel(controller);
            DrawPassengerCounts(controller);
            DrawTicketPanel(controller);
            DrawRevenuePanel(controller);
            DrawAnnouncementPanel(controller);
            DrawHistoryPanel(controller);
            GUILayout.EndScrollView();
            GUILayout.EndArea();

            GUI.matrix = oldMatrix;
        }

        private void DrawLanguageSelector()
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("Announcements / அறிவிப்புகள்", GUILayout.Width(205f));
            bool tamil = GUILayout.Toggle(
                conductorRuntime.UseTamilAnnouncements, "தமிழ்", GUI.skin.button);
            bool english = GUILayout.Toggle(
                !conductorRuntime.UseTamilAnnouncements, "English", GUI.skin.button);
            if (tamil && !conductorRuntime.UseTamilAnnouncements)
                conductorRuntime.SetAnnouncementLanguage(true);
            else if (english && conductorRuntime.UseTamilAnnouncements)
                conductorRuntime.SetAnnouncementLanguage(false);
            GUILayout.EndHorizontal();
        }

        private void DrawTripPanel(ConductorController controller)
        {
            GUILayout.Label("TRIP & STOPS", sectionStyle);
            if (controller.ActiveRoute == null)
            {
                GUILayout.Label("No active GameSession route.");
                return;
            }

            GUILayout.Label(controller.ActiveRoute.displayName);
            GUILayout.Label("Current stop: " +
                            (DisplayStop(controller.CurrentStopId) ?? "Waiting for route progress"));
            GUILayout.Label("Next stop: " + (DisplayStop(controller.NextStopId) ?? "Route end"));
            GUILayout.Label("Destination: " +
                            (conductorRuntime.CurrentDestinationName ?? "Not configured"));

            if (controller.CurrentStopId != null &&
                conductorRuntime.StopInteraction.State == BusStopInteractionState.DoorsOpen)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Announce current"))
                    RunAction(conductorRuntime.AnnounceCurrentStop);
                bool wasEnabled = GUI.enabled;
                GUI.enabled = wasEnabled && controller.NextStopId != null;
                if (GUILayout.Button("Announce next"))
                    RunAction(conductorRuntime.AnnounceNextStop);
                GUI.enabled = wasEnabled;
                GUILayout.EndHorizontal();

                if (GUILayout.Button("Announce destination"))
                    RunAction(conductorRuntime.AnnounceDestination);
            }

            if (controller.CurrentStopId == null)
            {
                GUILayout.Label(
                    "Stop progression is supplied by the existing route system. " +
                    "Connect its reached-stop callback to ConductorRuntime.NotifyStopReached(stopId).",
                    mutedStyle);
            }
        }

        private void DrawPassengerCounts(ConductorController controller)
        {
            GUILayout.Space(6f);
            GUILayout.Label("PASSENGER COUNTS", sectionStyle);
            GUILayout.Label("On board: " + controller.CurrentPassengerCount + " / " +
                            controller.PassengerCapacity);
            GUILayout.Label("Waiting here: " + controller.PassengersWaitingAtCurrentStop);
            GUILayout.Label("Boarded this session: " + controller.TotalPassengersBoarded);
            GUILayout.Label("Dropped this session: " + controller.TotalPassengersDropped);
            if (controller.ActiveRoute != null)
            {
                GUILayout.Label("Waiting by route stop:", mutedStyle);
                foreach (string stopId in controller.ActiveRoute.orderedBusStopIds)
                {
                    int waiting = controller.GetWaitingCount(stopId);
                    GUILayout.Label(
                        (DisplayStop(stopId) ?? stopId) + ": " + waiting,
                        mutedStyle);
                }
            }
            foreach (KeyValuePair<string, int> destinationCount in
                     controller.BoardingCountsByDestination)
                GUILayout.Label(
                    "Destination " +
                    (DisplayStop(destinationCount.Key) ?? destinationCount.Key) +
                    ": " + destinationCount.Value,
                    mutedStyle);
        }

        private void DrawTicketPanel(ConductorController controller)
        {
            GUILayout.Space(6f);
            GUILayout.Label("TICKET ISSUE & CASH COLLECTION", sectionStyle);
            if (controller.CurrentStopId == null ||
                conductorRuntime.StopInteraction.State != BusStopInteractionState.DoorsOpen)
            {
                GUILayout.Label("Tickets can be issued only at an arrived stop with doors open.", mutedStyle);
                return;
            }

            IReadOnlyList<PassengerRecord> waiting =
                conductorRuntime.GetWaitingAtCurrentStop();
            if (waiting.Count == 0)
            {
                GUILayout.Label("No passengers are waiting at this stop.");
                return;
            }

            PassengerRecord selected = FindSelectedPassenger(waiting);
            for (int i = 0; i < waiting.Count; i++)
            {
                PassengerRecord passenger = waiting[i];
                string destination = DisplayStop(passenger.destinationStopId) ??
                                     passenger.destinationStopId;
                string label = passenger.id + "  |  " + passenger.type +
                               " -> " + destination;
                if (GUILayout.Toggle(
                        passenger.id == selectedPassengerId, label, GUI.skin.button))
                    selectedPassengerId = passenger.id;
            }

            selected = FindSelectedPassenger(waiting);
            if (selected == null)
                return;

            GUILayout.Label("Assigned destination: " +
                            (DisplayStop(selected.destinationStopId) ??
                             selected.destinationStopId));
            if (!conductorRuntime.HasFareDistanceProvider)
            {
                GUILayout.Label(
                    "Fare unavailable: connect a verified stop-to-stop distance provider. " +
                    "No distance or fare is fabricated.",
                    mutedStyle);
                return;
            }

            int fare;
            try
            {
                fare = conductorRuntime.GetFarePreview(selected);
            }
            catch (ArgumentOutOfRangeException exception)
            {
                GUILayout.Label("Invalid fare distance: " + exception.Message, mutedStyle);
                return;
            }
            catch (OverflowException exception)
            {
                GUILayout.Label("Fare cannot be represented: " + exception.Message, mutedStyle);
                return;
            }
            catch (InvalidOperationException exception)
            {
                GUILayout.Label("Fare preview failed: " + exception.Message, mutedStyle);
                return;
            }

            GUILayout.Label("Fare preview: Rs " + fare + " (cash)");
            GUILayout.Label("Payment type: Cash — no digital payment service exists in this project.");
            ConductorBoardingCheck check = FindBoardingCheck(selected.id);
            if (check != null && !check.CanBoard)
            {
                GUILayout.Label("Boarding blocked: " + check.RejectionReason, mutedStyle);
                return;
            }

            if (GUILayout.Button("Confirm ticket & collect Rs " + fare))
            {
                try
                {
                    IReadOnlyList<PassengerRecord> boarded =
                        conductorRuntime.BoardSelectedPassenger(selected.id);
                    statusOverride = boarded.Count == 0
                        ? "Passenger did not board."
                        : "Ticket issued; cash collected once.";
                }
                catch (InvalidOperationException exception)
                {
                    statusOverride = exception.Message;
                    Debug.LogWarning(exception.Message, this);
                }
            }
        }

        private void DrawRevenuePanel(ConductorController controller)
        {
            GUILayout.Space(6f);
            GUILayout.Label("REVENUE", sectionStyle);
            GUILayout.Label("Tickets issued: " + controller.TotalTicketsIssued);
            GUILayout.Label("Tickets collected: " + controller.CollectedTicketCount);
            GUILayout.Label("Trip revenue: Rs " + controller.TripRevenueRupees);
            GUILayout.Label("Session revenue: Rs " + controller.TotalTicketRevenueRupees);

            if (!string.IsNullOrWhiteSpace(controller.CurrentStopId))
            {
                long stopRevenue;
                controller.RevenueByStop.TryGetValue(controller.CurrentStopId, out stopRevenue);
                GUILayout.Label("Revenue at this stop: Rs " + stopRevenue);
            }

            GUILayout.Label("Revenue tracking is session-only; wallet/save integration is not configured.",
                mutedStyle);
        }

        private void DrawAnnouncementPanel(ConductorController controller)
        {
            GUILayout.Space(6f);
            GUILayout.Label("ANNOUNCEMENT HISTORY", sectionStyle);
            IReadOnlyList<ConductorAnnouncementEntry> history =
                controller.AnnouncementHistory;
            if (history.Count == 0)
            {
                GUILayout.Label("No announcements yet.");
                return;
            }

            int first = Math.Max(0, history.Count - 5);
            for (int i = history.Count - 1; i >= first; i--)
            {
                ConductorAnnouncementEntry entry = history[i];
                GUILayout.Label(entry.text, GUI.skin.GetStyle("wordWrappedLabel"));
            }
        }

        private void DrawHistoryPanel(ConductorController controller)
        {
            GUILayout.Space(6f);
            GUILayout.Label("RECENT TICKET TRANSACTIONS", sectionStyle);
            IReadOnlyList<TicketTransactionRecord> transactions =
                controller.TransactionHistory;
            int first = Math.Max(0, transactions.Count - 5);
            for (int i = transactions.Count - 1; i >= first; i--)
            {
                TicketTransactionRecord transaction = transactions[i];
                GUILayout.Label(
                    transaction.passengerId + "  Rs " + transaction.amountRupees +
                    "  " + transaction.paymentMethod,
                    GUI.skin.GetStyle("wordWrappedLabel"));
            }
            if (transactions.Count == 0)
                GUILayout.Label("No tickets collected yet.");

            string status = statusOverride ?? conductorRuntime.StatusMessage;
            if (!string.IsNullOrWhiteSpace(status))
                GUILayout.Label(status, mutedStyle);
        }

        private ConductorBoardingCheck FindBoardingCheck(string passengerId)
        {
            IReadOnlyList<ConductorBoardingCheck> checks =
                conductorRuntime.ValidateBoardingAtCurrentStop();
            return checks.FirstOrDefault(check =>
                check.Passenger != null && check.Passenger.id == passengerId);
        }

        private PassengerRecord FindSelectedPassenger(
            IReadOnlyList<PassengerRecord> waiting)
        {
            if (waiting.Count == 0)
                return null;

            for (int i = 0; i < waiting.Count; i++)
            {
                if (waiting[i] != null && waiting[i].id == selectedPassengerId)
                    return waiting[i];
            }

            PassengerRecord first = waiting.FirstOrDefault(passenger => passenger != null);
            selectedPassengerId = first == null ? null : first.id;
            return first;
        }

        private string DisplayStop(string stopId)
        {
            return string.IsNullOrWhiteSpace(stopId)
                ? null
                : conductorRuntime.GetStopDisplayName(stopId);
        }

        private void RunAction(Func<string> action)
        {
            try
            {
                statusOverride = action();
            }
            catch (InvalidOperationException exception)
            {
                statusOverride = exception.Message;
                Debug.LogWarning(exception.Message, this);
            }
        }

        private void BindRuntime()
        {
            if (conductorRuntime == null)
                conductorRuntime = GetComponent<ConductorRuntime>();
            if (conductorRuntime == null || conductorRuntime.Controller == subscribedController)
                return;

            UnbindController();
            subscribedController = conductorRuntime.Controller;
            if (subscribedController != null)
            {
                subscribedController.OnStopChanged += HandleStopChanged;
                subscribedController.OnFareCollected += HandleFareCollected;
                subscribedController.OnAnnouncementTriggered += HandleAnnouncement;
            }
        }

        private void UnbindController()
        {
            if (subscribedController == null)
                return;
            subscribedController.OnStopChanged -= HandleStopChanged;
            subscribedController.OnFareCollected -= HandleFareCollected;
            subscribedController.OnAnnouncementTriggered -= HandleAnnouncement;
            subscribedController = null;
        }

        private void HandleStopChanged(string stopId, string displayName)
        {
            selectedPassengerId = null;
            statusOverride = "Current stop: " + displayName;
        }

        private void HandleFareCollected(TicketTransactionRecord transaction, long totalRevenue)
        {
            statusOverride = "Cash collected: Rs " + transaction.amountRupees +
                             " | session total Rs " + totalRevenue;
        }

        private void HandleAnnouncement(ConductorAnnouncementKind kind, string text)
        {
            statusOverride = text;
        }

        private void EnsureStyles()
        {
            if (titleStyle == null)
            {
                titleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 17,
                    fontStyle = FontStyle.Bold,
                    wordWrap = true
                };
                sectionStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 13,
                    fontStyle = FontStyle.Bold
                };
                mutedStyle = new GUIStyle(GUI.skin.GetStyle("wordWrappedLabel"))
                {
                    fontSize = 11,
                    wordWrap = true
                };
            }
        }
    }
}
