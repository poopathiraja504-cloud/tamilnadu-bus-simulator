using System;
using System.Collections.Generic;

namespace TamilNaduBusSimulator.Infrastructure
{
    [Serializable]
    public sealed class PlayerSaveData
    {
        public int SchemaVersion = 1;
        public int MoneyRupees = 5000;
        public int ExperiencePoints;
        public int CompletedRoutes;
        public string SelectedBusId = "starter-used";
        public List<string> OwnedBusIds = new List<string> { "starter-used" };
        public List<string> UnlockedRouteIds = new List<string> { "chennai-coimbatore" };
        public List<string> AppliedLiveryIds = new List<string>();
        public List<string> AppliedPaintBusIds = new List<string>();
        public List<string> AppliedLedBoardBusIds = new List<string>();
        public List<string> AppliedRouteBoardBusIds = new List<string>();
    }
}
