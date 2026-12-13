using System;
using TamilNaduBusSimulator.Core;
using UnityEngine;

namespace TamilNaduBusSimulator.Garage
{
    [Serializable]
    public sealed class GarageRuntimeState
    {
        public int repairPercent = 100;
        public int cleanlinessPercent = 100;
        public int engineUpgradeLevel;
        public int brakeUpgradeLevel;
        public int suspensionUpgradeLevel;
    }

    [DisallowMultipleComponent]
    public sealed class GarageOperationsController : MonoBehaviour
    {
        [SerializeField, Min(0)] private int repairCostRupees = 500;
        [SerializeField, Min(0)] private int washCostRupees = 200;
        [SerializeField, Min(0)] private int upgradeCostRupees = 1500;

        public GarageRuntimeState State { get; private set; }
        public event Action<string> OperationCompleted;

        private void Awake()
        {
            State = new GarageRuntimeState();
        }

        public bool Repair(out string message)
        {
            if (!TrySpend(repairCostRupees, "repair", out message))
                return false;
            State.repairPercent = 100;
            message = "Bus repair completed.";
            OperationCompleted?.Invoke(message);
            return true;
        }

        public bool Wash(out string message)
        {
            if (!TrySpend(washCostRupees, "wash", out message))
                return false;
            State.cleanlinessPercent = 100;
            message = "Bus wash completed.";
            OperationCompleted?.Invoke(message);
            return true;
        }

        public bool Upgrade(string upgradeId, out string message)
        {
            if (string.IsNullOrWhiteSpace(upgradeId))
                throw new ArgumentException("An upgrade ID is required.", nameof(upgradeId));
            if (!TrySpend(upgradeCostRupees, "upgrade", out message))
                return false;

            switch (upgradeId)
            {
                case "engine":
                    State.engineUpgradeLevel++;
                    break;
                case "brakes":
                    State.brakeUpgradeLevel++;
                    break;
                case "suspension":
                    State.suspensionUpgradeLevel++;
                    break;
                default:
                    GameSession.Instance.SaveData.MoneyRupees += upgradeCostRupees;
                    message = "Unknown upgrade ID: " + upgradeId;
                    return false;
            }

            message = "Installed " + upgradeId + " upgrade.";
            OperationCompleted?.Invoke(message);
            return true;
        }

        private bool TrySpend(int amount, string operation, out string message)
        {
            if (GameSession.Instance == null || GameSession.Instance.SaveData == null)
            {
                message = "Garage operations require an initialized GameSession.";
                return false;
            }
            if (GameSession.Instance.SaveData.MoneyRupees < amount)
            {
                message = "Not enough money for " + operation + ".";
                return false;
            }

            GameSession.Instance.SaveData.MoneyRupees -= amount;
            GameSession.Instance.SaveProgress();
            message = null;
            return true;
        }
    }
}
