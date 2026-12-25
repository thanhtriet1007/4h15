using System;

namespace Game4h15.Domain
{
    [Serializable]
    public class SavePayload
    {
        public int Version = 1;
        public SurvivalStats Stats;
        public string SavedTimestampUtc;
    }

    public static class SaveSerializer
    {
        /// <summary>
        /// Lightweight dependency-free serializer/validator compatible with both Unity JsonUtility and standalone .NET tests.
        /// </summary>
        public static SavePayload Capture(GameSessionController session)
        {
            return new SavePayload
            {
                Version = 1,
                Stats = session.Stats,
                SavedTimestampUtc = DateTime.UtcNow.ToString("O")
            };
        }

        public static void RestoreStats(GameSessionController session, SavePayload payload)
        {
            if (session == null || payload == null || payload.Stats == null) return;
            var s = payload.Stats;
            session.Stats.CurrentDay = Math.Max(1, Math.Min(SurvivalStats.MaxDays, s.CurrentDay));
            session.Stats.Money = s.Money;
            session.Stats.TotalDebtRemaining = Math.Max(0, s.TotalDebtRemaining);
            session.Stats.LoanSharkDebt = Math.Max(0, s.LoanSharkDebt);
            session.Stats.PoliceHeat = Math.Max(0, Math.Min(100, s.PoliceHeat));
            session.Stats.Karma = Math.Max(-100, Math.Min(100, s.Karma));
            session.Stats.Reputation = Math.Max(0, Math.Min(100, s.Reputation));
            session.Stats.OccultPactCount = Math.Max(0, s.OccultPactCount);
            session.Stats.UnlockedLoDe = s.UnlockedLoDe;
            session.Stats.UnlockedCounterfeit = s.UnlockedCounterfeit;
            session.Stats.NextDayOccultGuaranteedTwoDigits = s.NextDayOccultGuaranteedTwoDigits ?? "";
            session.Stats.OwnedUpgrades = s.OwnedUpgrades != null ? new System.Collections.Generic.List<string>(s.OwnedUpgrades) : new System.Collections.Generic.List<string>();
            session.BeginDay(session.Stats.CurrentDay);
        }
    }
}
