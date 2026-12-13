using System;
using TamilNaduBusSimulator.Domain;
using TamilNaduBusSimulator.Infrastructure;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace TamilNaduBusSimulator.Core
{
    public sealed partial class GameSession : MonoBehaviour
    {
        [SerializeField, Min(0)] private int passengersPerRoute = 32;
        [SerializeField, Min(0f)] private float fareRupeesPerKm = 0.9f;
        [SerializeField, Min(0)] private int routeCompletionBonusRupees = 250;

        private PlayerSaveStore saveStore;
        private PlayerSaveData save;

        [AutoStaticsCleanup]
        public static GameSession Instance { get; private set; }
        public BusRoute ActiveRoute { get; private set; }
        public PlayerSaveData SaveData { get { return save; } }
        public string LastMessage { get; private set; }
        public bool HasActiveRoute { get { return ActiveRoute != null; } }
        public float FareRupeesPerKm { get { return fareRupeesPerKm; } }
        public event Action<BusRoute> RouteStarted;
        public event Action<BusRoute> RouteCompleted;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            saveStore = new PlayerSaveStore();
            save = saveStore.LoadOrCreate();
            LastMessage = "Welcome, driver. Starting balance: Rs " + save.MoneyRupees;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public bool StartRoute(string routeId)
        {
            BusRoute route = TamilNaduRouteCatalog.Find(routeId);
            if (route == null)
            {
                LastMessage = "Route not found.";
                return false;
            }

            if (!save.UnlockedRouteIds.Contains(route.Id))
            {
                LastMessage = "Complete an available route to unlock this route.";
                return false;
            }

            ActiveRoute = route;
            LastMessage = "Route started: " + route.Origin + " to " + route.Destination;
            Action<BusRoute> routeStarted = RouteStarted;
            if (routeStarted != null)
                routeStarted(route);
            return true;
        }

        public bool CompleteActiveRoute()
        {
            if (ActiveRoute == null)
            {
                LastMessage = "Start a route before completing one.";
                return false;
            }

            BusRoute completedRoute = ActiveRoute;
            int fare = Mathf.RoundToInt(completedRoute.DistanceKm * fareRupeesPerKm * passengersPerRoute);
            int payout = fare + routeCompletionBonusRupees;
            save.MoneyRupees = checked(save.MoneyRupees + payout);
            save.ExperiencePoints = checked(save.ExperiencePoints + Mathf.RoundToInt(completedRoute.DistanceKm));
            save.CompletedRoutes++;

            int completedIndex = -1;
            for (int i = 0; i < TamilNaduRouteCatalog.All.Count; i++)
            {
                if (TamilNaduRouteCatalog.All[i].Id == completedRoute.Id)
                {
                    completedIndex = i;
                    break;
                }
            }

            int nextIndex = completedIndex + 1;
            if (nextIndex < TamilNaduRouteCatalog.All.Count)
            {
                string nextRouteId = TamilNaduRouteCatalog.All[nextIndex].Id;
                if (!save.UnlockedRouteIds.Contains(nextRouteId))
                    save.UnlockedRouteIds.Add(nextRouteId);
            }

            string completedName = completedRoute.Origin + " to " + completedRoute.Destination;
            ActiveRoute = null;
            saveStore.Save(save);
            LastMessage = "Route complete: " + completedName + ". Earned Rs " + payout + ".";
            Action<BusRoute> routeCompleted = RouteCompleted;
            if (routeCompleted != null)
                routeCompleted(completedRoute);
            return true;
        }

        public bool PayToll(int amountRupees)
        {
            if (amountRupees < 0)
                throw new ArgumentOutOfRangeException(nameof(amountRupees));
            if (save.MoneyRupees < amountRupees)
            {
                LastMessage = "Not enough money to pay this toll.";
                return false;
            }

            save.MoneyRupees -= amountRupees;
            saveStore.Save(save);
            LastMessage = "Toll paid: Rs " + amountRupees;
            return true;
        }

        public bool PurchaseBus(string busId, int priceRupees)
        {
            if (string.IsNullOrWhiteSpace(busId))
                throw new ArgumentException("A bus ID is required.", nameof(busId));
            if (priceRupees < 0)
                throw new ArgumentOutOfRangeException(nameof(priceRupees));
            if (save.OwnedBusIds.Contains(busId))
            {
                LastMessage = "You already own this bus.";
                return false;
            }
            if (save.MoneyRupees < priceRupees)
            {
                LastMessage = "Not enough money to buy this bus.";
                return false;
            }

            save.MoneyRupees -= priceRupees;
            save.OwnedBusIds.Add(busId);
            save.SelectedBusId = busId;
            saveStore.Save(save);
            LastMessage = "Bus purchased: " + busId;
            return true;
        }

        public void SaveProgress()
        {
            saveStore.Save(save);
            LastMessage = "Progress saved on this device.";
        }
    }
}
