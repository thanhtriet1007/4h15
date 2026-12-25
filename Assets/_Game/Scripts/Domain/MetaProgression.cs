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
        public List<int> UnlockedEndingIds = new List<int>();
        public List<int> SolvedDreamIds = new List<int>();
        public List<string> DiscoveredRelicIds = new List<string>();

        public void RecordEnding(EndingType ending, int dayReached, int runScore = 0, bool isDaily = false, bool isEndless = false)
        {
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
                    LastDailySeedDate = DateTime.Now.ToString("yyyy-MM-dd");
                }
                if (isEndless && runScore > BestEndlessScore)
                    BestEndlessScore = runScore;
                if (runScore > BestCampaignScore)
                    BestCampaignScore = runScore;
            }

            // Winning a 30-day campaign unlocks the next Ascension difficulty ("Tháng Cô Hồn")!
            if (ending == EndingType.GoodRiverHonor ||
                ending == EndingType.UnderworldKingpin ||
                ending == EndingType.SpiritAppeasedTrueGood ||
                ending == EndingType.MekongMasterTier1 ||
                ending == EndingType.JackpotMiracle)
            {
                if (SelectedAscension >= MaxAscensionUnlocked && MaxAscensionUnlocked < 5)
                    MaxAscensionUnlocked++;
            }
        }

        public void RecordShiftGrade(string grade)
        {
            if (grade == "S") TotalSGrades++;
        }

        public void RecordSolvedDream(int dreamId)
        {
            if (dreamId > 0 && !SolvedDreamIds.Contains(dreamId))
                SolvedDreamIds.Add(dreamId);
        }

        public void RecordRelic(string relicId)
        {
            if (!string.IsNullOrEmpty(relicId) && !DiscoveredRelicIds.Contains(relicId))
                DiscoveredRelicIds.Add(relicId);
        }

        public string GetCompletionSummary()
        {
            string scorePart = BestCampaignScore > 0 ? $" · Điểm cao nhất: {BestCampaignScore:N0}" : "";
            return $"Kết cục: {UnlockedEndingIds.Count}/8 · Sổ Mơ: {SolvedDreamIds.Count}/30 · Vía Quán: {DiscoveredRelicIds.Count}/15 · Kỷ lục: Ngày {HighestDayReached}{scorePart}";
        }
    }
}
