using System;
using System.Collections.Generic;

namespace Game4h15.Domain
{
    [Serializable]
    public class SellerSaveState
    {
        public string Id;
        public int Loyalty;
        public bool HasQuit;
    }

    [Serializable]
    public class SavePayload
    {
        public int Version = 4;
        public SurvivalStats Stats;
        public List<SellerSaveState> Sellers = new List<SellerSaveState>();
        public List<TicketData> StolenTicketsWaitingWash = new List<TicketData>();
        public string SavedTimestampUtc;
    }

    public static class SaveSerializer
    {
        /// <summary>
        /// Lightweight dependency-free serializer/validator compatible with both Unity JsonUtility and standalone .NET tests.
        /// Captures ALL progression, crime history, contraband, altar omens, market share, and seller loyalty — eliminating save/load exploits!
        /// </summary>
        public static SavePayload Capture(GameSessionController session)
        {
            session.Stats.EquippedRelics = new List<string>(session.Relics.ActiveRelicIds);
            var sellers = new List<SellerSaveState>();
            if (session.Sellers != null)
            {
                foreach (var s in session.Sellers.Sellers)
                    sellers.Add(new SellerSaveState { Id = s.Id, Loyalty = s.Loyalty, HasQuit = s.HasQuit });
            }
            var stolen = new List<TicketData>();
            if (session.Underworld != null && session.Underworld.StolenTicketsWaitingWash != null)
            {
                foreach (var t in session.Underworld.StolenTicketsWaitingWash)
                    if (t != null) stolen.Add(t.Clone());
            }
            return new SavePayload
            {
                Version = 4,
                Stats = session.Stats,
                Sellers = sellers,
                StolenTicketsWaitingWash = stolen,
                SavedTimestampUtc = DateTime.UtcNow.ToString("O")
            };
        }

        public static void RestoreStats(GameSessionController session, SavePayload payload)
        {
            if (session == null || payload == null || payload.Stats == null) return;
            var s = payload.Stats;
            session.Stats.CurrentDay = Math.Max(1, Math.Min(365, s.CurrentDay));
            session.Stats.AscensionLevel = Math.Max(0, Math.Min(5, s.AscensionLevel));
            session.Stats.IsEndlessMode = s.IsEndlessMode;
            session.Stats.IsDailyChallenge = s.IsDailyChallenge;
            session.Stats.RunSeed = s.RunSeed > 0 ? s.RunSeed : 415;
            session.Stats.CurrentAgencyTier = s.CurrentAgencyTier;
            session.Stats.Money = Math.Max(0L, Math.Min(5000000000L, s.Money));
            session.Stats.TotalDebtRemaining = Math.Max(0L, Math.Min(100000000L, s.TotalDebtRemaining));
            session.Stats.LoanSharkDebt = Math.Max(0L, Math.Min(100000000L, s.LoanSharkDebt));
            session.Stats.LoanSharkWeeksUnpaid = Math.Max(0, Math.Min(52, s.LoanSharkWeeksUnpaid));
            session.Stats.PoliceHeat = Math.Max(0, Math.Min(100, s.PoliceHeat));
            session.Stats.Karma = Math.Max(-100, Math.Min(100, s.Karma));
            session.Stats.Reputation = Math.Max(0, Math.Min(100, s.Reputation));
            session.Stats.MarketShare = payload.Version < 3 ? 50 : Math.Max(0, Math.Min(100, s.MarketShare));
            session.Stats.TotalRunScore = Math.Max(0, Math.Min(9999999, s.TotalRunScore));
            session.Stats.OccultPactCount = Math.Max(0, Math.Min(20, s.OccultPactCount));
            session.Stats.TimesCaughtCounterfeit = Math.Max(0, Math.Min(200, s.TimesCaughtCounterfeit));
            session.Stats.TimesSwappedTickets = Math.Max(0, Math.Min(200, s.TimesSwappedTickets));
            session.Stats.TimesScammedSellers = Math.Max(0, Math.Min(200, s.TimesScammedSellers));
            session.Stats.TimesBribedPolice = Math.Max(0, Math.Min(200, s.TimesBribedPolice));
            session.Stats.FakeBillProtectionDays = Math.Max(0, Math.Min(7, s.FakeBillProtectionDays));
            session.Stats.UnlockedLoDe = s.UnlockedLoDe;
            session.Stats.UnlockedCounterfeit = s.UnlockedCounterfeit;
            session.Stats.TomorrowOmenBonusChance = Math.Max(0f, Math.Min(0.45f, s.TomorrowOmenBonusChance));
            session.Stats.NextDayOccultGuaranteedTwoDigits = s.NextDayOccultGuaranteedTwoDigits ?? "";
            session.Stats.TodayOccultGuaranteedTwoDigits = s.TodayOccultGuaranteedTwoDigits ?? "";
            session.Stats.TodayOmen = s.TodayOmen;
            session.Stats.CurrentAltarState = s.CurrentAltarState;
            session.Stats.HasRolledMorningOmenToday = s.HasRolledMorningOmenToday;
            session.Stats.HasTornCalendarToday = s.HasTornCalendarToday;
            session.Stats.HasOfferedIncenseToday = s.HasOfferedIncenseToday;
            session.Stats.HasOfferedCoffeeToday = s.HasOfferedCoffeeToday;
            session.Stats.HasOfferedFruitToday = s.HasOfferedFruitToday;

            // Strict catalog validation: strip forged/unknown upgrade & relic IDs!
            var validUpgrades = new List<string>();
            if (s.OwnedUpgrades != null)
            {
                foreach (var upId in s.OwnedUpgrades)
                {
                    if (!string.IsNullOrEmpty(upId) && UpgradeDatabase.GetById(upId) != null && !validUpgrades.Contains(upId))
                        validUpgrades.Add(upId);
                }
            }
            session.Stats.OwnedUpgrades = validUpgrades;

            var validRelics = new List<string>();
            if (s.EquippedRelics != null)
            {
                foreach (var relId in s.EquippedRelics)
                {
                    if (!string.IsNullOrEmpty(relId) && RelicSynergyEngine.GetById(relId) != null && !validRelics.Contains(relId))
                        validRelics.Add(relId);
                }
            }
            session.Stats.EquippedRelics = validRelics;
            session.Stats.Blackboard = s.Blackboard ?? new StoryBlackboard();
            if (session.Stats.Blackboard.Flags == null)
                session.Stats.Blackboard.Flags = new List<string>();
            session.Stats.SyncProtectedMirrors();
            session.Relics.RestoreActive(session.Stats.EquippedRelics);
            // Clear any stale in-memory run buffers from a prior session before restoring!
            session.Underworld.ActiveLoDeBets.Clear();
            session.Underworld.StolenTicketsWaitingWash.Clear();
            if (payload.StolenTicketsWaitingWash != null)
            {
                foreach (var t in payload.StolenTicketsWaitingWash)
                    if (t != null) session.Underworld.StolenTicketsWaitingWash.Add(t.Clone());
            }
            session.Haggle.WalkAway();
            if (session.PoliceRaid.CurrentRaid != null) session.PoliceRaid.CurrentRaid.IsActive = false;

            if (payload.Sellers != null && session.Sellers != null)
            {
                foreach (var saved in payload.Sellers)
                {
                    var live = session.Sellers.GetById(saved.Id);
                    if (live != null)
                    {
                        live.Loyalty = Math.Max(0, Math.Min(100, saved.Loyalty));
                        live.HasQuit = saved.HasQuit;
                    }
                }
            }

            session.BeginDay(session.Stats.CurrentDay, isRestoredFromSave: true);
        }
    }
}
