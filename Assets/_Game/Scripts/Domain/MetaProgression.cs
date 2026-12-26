using System;
using System.Collections.Generic;

namespace Game4h15.Domain
{
    /// <summary>
    /// Persistent Meta-Progression saved ACROSS runs so players chase 100% completion:
    /// - 8 Endings Album (6 original + Ending 7 True Spirit Appeased + Ending 8 Tier 1 Mekong Master)
    /// - 30 Mekong Dreams Solved Encyclopedia
    /// - 15 Relics Discovered
    /// - Ascension Difficulty Ranks 0..5 ("Tháng Cô Hồn") & Endless High Score
    /// </summary>
    [Serializable]
    public class MetaProfile
    {
        public int TotalRunsPlayed = 0;
        public int HighestDayReached = 1;
        public int MaxAscensionUnlocked = 0; // 0..5
        public int SelectedAscension = 0;
        public int BestCampaignScore = 0;
        public int BestEndlessScore = 0;
        public int BestDailySeedScore = 0;
        public string LastDailySeedDate = "";
        public int TotalSGrades = 0;
        public string Language = "vi"; // "vi" or "en"
        public List<int> UnlockedEndingIds = new List<int>();
        public List<int> SolvedDreamIds = new List<int>();
        public List<string> DiscoveredRelicIds = new List<string>();
        public List<string> MetCameoIds = new List<string>();

        public void EnsureListsNonNull()
        {
            if (UnlockedEndingIds == null) UnlockedEndingIds = new List<int>();
            if (SolvedDreamIds == null) SolvedDreamIds = new List<int>();
            if (DiscoveredRelicIds == null) DiscoveredRelicIds = new List<string>();
            if (MetCameoIds == null) MetCameoIds = new List<string>();
        }

        public void RecordEnding(EndingType ending, int dayReached, int runScore = 0, bool isDaily = false, bool isEndless = false, int runAscensionLevel = -1)
        {
            EnsureListsNonNull();
            int id = (int)ending;
            if (id > 0 && !UnlockedEndingIds.Contains(id))
                UnlockedEndingIds.Add(id);

            if (dayReached > HighestDayReached)
                HighestDayReached = dayReached;

            if (runScore > 0)
            {
                if (isDaily && runScore > BestDailySeedScore)
                {
                    BestDailySeedScore = runScore;
                    LastDailySeedDate = DateTime.UtcNow.AddHours(7).ToString("yyyy-MM-dd");
                }
                if (isEndless && runScore > BestEndlessScore)
                    BestEndlessScore = runScore;
                if (runScore > BestCampaignScore)
                    BestCampaignScore = runScore;
            }

            // Winning a 30-day non-daily campaign unlocks the next Ascension difficulty ("Tháng Cô Hồn")!
            int actualAsc = runAscensionLevel >= 0 ? runAscensionLevel : SelectedAscension;
            if (!isDaily && (
                ending == EndingType.GoodRiverHonor ||
                ending == EndingType.UnderworldKingpin ||
                ending == EndingType.SpiritAppeasedTrueGood ||
                ending == EndingType.MekongMasterTier1 ||
                ending == EndingType.JackpotMiracle))
            {
                if (actualAsc >= MaxAscensionUnlocked && MaxAscensionUnlocked < 5)
                    MaxAscensionUnlocked++;
            }
        }

        public void RecordShiftGrade(string grade)
        {
            if (grade == "S") TotalSGrades++;
        }

        public void RecordSolvedDream(int dreamId)
        {
            EnsureListsNonNull();
            if (dreamId > 0 && !SolvedDreamIds.Contains(dreamId))
                SolvedDreamIds.Add(dreamId);
        }

        public void RecordRelic(string relicId)
        {
            EnsureListsNonNull();
            if (!string.IsNullOrEmpty(relicId) && !DiscoveredRelicIds.Contains(relicId))
                DiscoveredRelicIds.Add(relicId);
        }

        public void RecordCameo(string cameoId)
        {
            EnsureListsNonNull();
            if (!string.IsNullOrEmpty(cameoId) && !MetCameoIds.Contains(cameoId))
                MetCameoIds.Add(cameoId);
        }

        public string GetCompletionSummary()
        {
            EnsureListsNonNull();
            if (GameLocalization.IsEnglish)
            {
                string scorePart = BestCampaignScore > 0 ? $" · Best Score: {BestCampaignScore:N0}" : "";
                return $"Endings: {UnlockedEndingIds.Count}/8 · Dreams: {SolvedDreamIds.Count}/30 · Relics: {DiscoveredRelicIds.Count}/15\n" +
                       $"VIP Guests: {MetCameoIds.Count}/15 · Best Day: Day {HighestDayReached}{scorePart}";
            }
            string scorePartVi = BestCampaignScore > 0 ? $" · Điểm cao nhất: {BestCampaignScore:N0}" : "";
            return $"Kết cục: {UnlockedEndingIds.Count}/8 · Sổ Mơ: {SolvedDreamIds.Count}/30 · Vía Quán: {DiscoveredRelicIds.Count}/15\n" +
                   $"Khách VIP: {MetCameoIds.Count}/15 · Kỷ lục: Ngày {HighestDayReached}{scorePartVi}";
        }
    }
}
