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
            session.Stats.EquippedRelics = new System.Collections.Generic.List<string>(session.Relics.ActiveRelicIds);
            return new SavePayload
            {
                Version = 2,
                Stats = session.Stats,
                SavedTimestampUtc = DateTime.UtcNow.ToString("O")
            };
        }

        public static void RestoreStats(GameSessionController session, SavePayload payload)
        {
            if (session == null || payload == null || payload.Stats == null) return;
            var s = payload.Stats;
            session.Stats.CurrentDay = Math.Max(1, s.CurrentDay);
            session.Stats.AscensionLevel = Math.Max(0, Math.Min(5, s.AscensionLevel));
            session.Stats.IsEndlessMode = s.IsEndlessMode;
            session.Stats.CurrentAgencyTier = s.CurrentAgencyTier;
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
            session.Stats.EquippedRelics = s.EquippedRelics != null ? new System.Collections.Generic.List<string>(s.EquippedRelics) : new System.Collections.Generic.List<string>();
            session.Stats.Blackboard = s.Blackboard ?? new StoryBlackboard();
            session.Relics.RestoreActive(session.Stats.EquippedRelics);
            session.BeginDay(session.Stats.CurrentDay);
        }
    }
}
