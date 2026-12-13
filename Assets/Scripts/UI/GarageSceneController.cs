using TamilNaduBusSimulator.Core;
using TamilNaduBusSimulator.Infrastructure;
using UnityEngine;

namespace TamilNaduBusSimulator.UI
{
    public sealed class GarageSceneController : MonoBehaviour
    {
        public string GetGarageStatus()
        {
            if (GameSession.Instance == null || GameSession.Instance.SaveData == null)
                return "Garage unavailable: enter from the authenticated application flow.";

            PlayerSaveData save = GameSession.Instance.SaveData;
            return "Owned buses: " + save.OwnedBusIds.Count +
                   " | Balance: Rs " + save.MoneyRupees +
                   " | Purchases and livery controls require an approved vehicle catalog, " +
                   "licensed models, and configured prices.";
        }
    }
}
