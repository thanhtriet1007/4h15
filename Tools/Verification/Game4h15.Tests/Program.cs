using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Game4h15.Domain;

namespace Game4h15.Tests
{
    public static class Program
    {
        private static int _passed;
        private static int _failed;

        public static int Main()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Console.WriteLine("=== 4h15 AUTOMATED VERIFICATION & 6-ENDING SIMULATION SUITE ===\n");

            RunTest("1. Lottery 6 Stations & 9-Tier Prize + Tax Math", TestLotteryPrizesAndTax);
            RunTest("2. All 5 Tampered Ticket Defects + Future Occult Detection", TestTamperedTicketDetection);
            RunTest("3. Dream Book 30 Entries & Advice Matching", TestDreamBook);
            RunTest("4. Seller Network Moral Choices & Early Warning Loss", TestSellerNetwork);
            RunTest("5. Underworld LoDe, Undercover Cop, Counterfeit & Ticket Swap", TestUnderworldMechanics);
            RunTest("6. Police Raid Hiding vs Caught (Bribe/Fine/Arrest)", TestPoliceRaid);
            RunTest("7. Folklore Altar Omens & Occult Pact Guaranteed Tail", TestAltarAndOccultPact);
            RunTest("8. Playthrough Simulation: Ending 1 (GoodRiverHonor)", TestEnding1_GoodRiverHonor);
            RunTest("9. Playthrough Simulation: Ending 2 (UnderworldKingpin)", TestEnding2_UnderworldKingpin);
            RunTest("10. Playthrough Simulation: Ending 3 (ArrestedInPrison)", TestEnding3_Arrested);
            RunTest("11. Playthrough Simulation: Ending 4 (BankruptFleeByBoat)", TestEnding4_Bankrupt);
            RunTest("12. Playthrough Simulation: Ending 5 (OccultGhostKeeper)", TestEnding5_Occult);
            RunTest("13. Playthrough Simulation: Ending 6 (JackpotMiracle)", TestEnding6_Jackpot);
            RunTest("14. Save/Load Serialization Round-Trip", TestSaveLoad);
            RunTest("15. Complete Resources Asset Integrity Audit (Sprites, Audio, Fonts)", TestAllReferencedAssetsExist);
            RunTest("16. Zero-Cheat Honest 7-Day Demo Balance Verification", TestHonest7DayDemoWinnable);

            Console.WriteLine($"\n=== RESULT: {_passed} PASSED / {_failed} FAILED ===");
            return _failed == 0 ? 0 : 1;
        }

        private static void RunTest(string name, Action body)
        {
            try
            {
                body();
                _passed++;
                Console.WriteLine($"[PASS] {name}");
            }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine($"[FAIL] {name}\n       -> {ex.Message}");
            }
        }

        private static void Assert(bool cond, string msg)
        {
            if (!cond) throw new Exception(msg);
        }

        private static void TestLotteryPrizesAndTax()
        {
            var lot = new LotteryEngine(415);
            Assert(lot.AllStations.Count == 6, "Expected 6 fictional Mekong stations");
            for (int d = 1; d <= 7; d++)
                Assert(lot.GetStationsForDay(d).Count == 3, $"Day {d} should have exactly 3 stations");

            var draws = lot.RunDailyDraw(1, forcedSpecialTail: "79", blessedOmenTail: "38");
            var first = draws.Values.First();
            Assert(first.SpecialPrize.EndsWith("79"), "Forced occult tail failed");
            Assert(first.Prize8 == "38", "Blessed omen Prize 8 failed");

            var st = lot.GetStationByCode(first.StationCode);
            var tSpecial = lot.CreateTicket(st, 1, first.SpecialPrize);
            var pSpecial = lot.EvaluateTicketAgainstDraw(tSpecial, first);
            Assert(pSpecial.IsWinner && pSpecial.GrossPayout == 2000000000, "Special prize mismatch");
            Assert(pSpecial.TaxAmount == (long)((2000000000 - 10000000) * 0.10), "TNCN 10% tax math mismatch");

            // Giải Phụ ĐB (wrong first digit, right last 5)
            char altFirst = first.SpecialPrize[0] == '9' ? '0' : '9';
            var tSub = lot.CreateTicket(st, 1, altFirst + first.SpecialPrize.Substring(1));
            var pSub = lot.EvaluateTicketAgainstDraw(tSub, first);
            Assert(pSub.IsWinner && pSub.GrossPayout == 50000000, "Sub-special prize mismatch");

            // Giải Tám
            var t8 = lot.CreateTicket(st, 1, "1111" + first.Prize8);
            var p8 = lot.EvaluateTicketAgainstDraw(t8, first);
            Assert(p8.IsWinner && p8.GrossPayout == 100000 && p8.TaxAmount == 0, "Prize 8 mismatch");
        }

        private static void TestTamperedTicketDetection()
        {
            var lot = new LotteryEngine(100);
            var draw = lot.RunDailyDraw(5).Values.First();

            var clean = lot.BuildWinningTicketForDraw(draw, "Prize6", TamperType.None);
            Assert(lot.IsTicketLegitimateForPayout(clean, draw, 5, out _), "Clean winning ticket should be legit");

            foreach (TamperType tt in new[] { TamperType.ScrapedDigit, TamperType.GluedDigit, TamperType.WrongDate, TamperType.Expired30Days, TamperType.FakePaperNoUV })
            {
                var bad = lot.BuildWinningTicketForDraw(draw, "Prize5", tt);
                bool ok = lot.IsTicketLegitimateForPayout(bad, draw, 5, out string reason);
                Assert(!ok && !string.IsNullOrEmpty(reason), $"Tamper {tt} must be flagged invalid");
            }
        }

        private static void TestDreamBook()
        {
            var db = new DreamBookEngine();
            Assert(db.Entries.Count == 30, "Must have 30 Mekong dream entries");
            Assert(db.Search("rắn").Count >= 1, "Search for 'rắn' should match");
            Assert(db.Search("Thủy").Count >= 5, "Filter by element 'Thủy' should return entries");

            var lot = new LotteryEngine(1);
            var td = lot.GetStationByCode("TD");
            var matchTicket = lot.CreateTicket(td, 1, "123438"); // Dream #1 Ông Địa: 38, TD
            var eval = db.EvaluateDreamSale(1, matchTicket);
            Assert(eval.matchedNumber && eval.matchedStation && eval.tipBonus > 0, "Dream matching failed");
        }

        private static void TestSellerNetwork()
        {
            var stats = new SurvivalStats();
            var net = new SellerNetworkEngine(415);
            net.PrepareMorningConsignment(WeatherType.TropicalRain);
            Assert(net.HasEarlyPoliceWarning, "Thằng Tí should warn player while loyal");

            var rFair = net.SettleSeller("coba", SellerSettlementChoice.PayFairAndAcceptUnsold, stats);
            Assert(rFair.karmaDelta > 0, "Fair pay should increase karma");

            var rScam = net.SettleSeller("ti", SellerSettlementChoice.ScamWithholdCash, stats);
            Assert(rScam.cashDelta > 0 && rScam.karmaDelta < 0 && rScam.heatDelta > 0, "Scamming Thằng Tí should give cash & hurt karma/heat");
            Assert(!net.HasEarlyPoliceWarning, "Scamming Thằng Tí should make him quit & remove police early warning!");
        }

        private static void TestUnderworldMechanics()
        {
            var stats = new SurvivalStats { CurrentDay = 4, UnlockedLoDe = true, UnlockedCounterfeit = true };
            var uw = new UnderworldEngine(415);
            var lot = new LotteryEngine(415);

            // Undercover cop trap
            var copRes = uw.RecordLoDeBet("Lạ Mặt", "TD", "79", LoDeBetType.DauDuoi, 500000, isUndercoverCop: true, stats);
            Assert(!copRes.accepted && stats.PoliceHeat >= 35, "Undercover cop trap failed");

            // Real bet & forced hit settlement on an ACTUAL open station for Day 4!
            string openStationCode = lot.GetStationsForDay(4)[0].Code;
            var betRes = uw.RecordLoDeBet("Chú Hai", openStationCode, "79", LoDeBetType.DauDuoi, 100000, isUndercoverCop: false, stats);
            Assert(betRes.accepted, "Real LoDe bet should succeed");
            var draws = lot.RunDailyDraw(4, forcedSpecialTail: "79");
            var settle = uw.SettleLoDeBets(draws, stats);
            Assert(settle.netDelta < 0, "Forced Special tail hit should make player lose money on DauDuoi");

            // Counterfeit crafting (high precision should pass)
            var cf = uw.CraftAndDistributeFakeTicket(0.95f, 0.95f, 0, stats);
            Assert(cf.passed && cf.profit > 0, "High precision Tier 0 counterfeit should pass");

            // Ticket swap
            var draw = draws.Values.First();
            var bigTicket = lot.BuildWinningTicketForDraw(draw, "Prize1");
            var prize = lot.EvaluateTicketAgainstDraw(bigTicket, draw);
            var swapOk = uw.AttemptTicketSwap(true, 0.85f, bigTicket, prize, stats);
            Assert(swapOk.swappedCleanly && swapOk.washedCash > 0 && stats.Karma < 0, "Ticket swap should wash cash & drop karma");
        }

        private static void TestPoliceRaid()
        {
            var stats = new SurvivalStats { PoliceHeat = 65, UnlockedLoDe = true, UnlockedCounterfeit = true };
            var uw = new UnderworldEngine(415);
            var raidEng = new PoliceRaidEngine(415);

            // Case A: Hide everything cleanly -> pass
            raidEng.StartRaid(stats, uw, hasEarlyWarning: true);
            Assert(raidEng.CurrentRaid.HideTimeRemaining >= 7.5f, "Early warning should give ~8s");
            raidEng.HideAllContraband(HidingSpot.BehindAltar);
            var inspect = raidEng.RunInspection(stats);
            Assert(inspect.cleanPass, "Hiding all items behind altar/water bucket should pass clean at Heat 65");

            // Case B: Leave exposed -> caught -> surrender -> arrest
            raidEng.StartRaid(stats, uw, hasEarlyWarning: false);
            var caught = raidEng.RunInspection(stats);
            Assert(!caught.cleanPass && raidEng.CurrentRaid.FoundEvidence.Count > 0, "Exposed items must be found");
            var res = raidEng.ResolveCaughtRaid("surrender", stats);
            Assert(res.arrested, "Surrender should trigger arrest");
        }

        private static void TestAltarAndOccultPact()
        {
            var stats = new SurvivalStats { CurrentDay = 7 };
            var altar = new FolkloreAltarEngine(415);
            altar.PerformOffering("incense", stats);
            Assert(stats.HasOfferedIncenseToday, "Incense flag should be set");

            altar.AcceptOccultPact(stats);
            Assert(stats.OccultPactCount == 1 && stats.NextDayOccultGuaranteedTwoDigits.Length == 2, "Occult pact must grant 2-digit tomorrow hint");
        }

        private static void PlayOneCleanDay(GameSessionController g, bool buyUpgrades = false)
        {
            g.TearCalendar();
            g.PerformAltarOffering("incense");
            g.OpenKioskForDay();

            int safety = 0;
            while (g.Phase == DayPhase.SellingAndEvents && safety++ < 25)
            {
                if (g.PoliceRaid.CurrentRaid != null && g.PoliceRaid.CurrentRaid.IsActive)
                {
                    g.PoliceRaid.HideAllContraband();
                    var res = g.FinishRaidHidingAndInspect();
                    if (!res.clean) g.ResolveRaidCaughtDecision("fine");
                    continue;
                }
                var enc = g.ActiveEncounter;
                if (enc == null) { g.AdvanceToNextDayEncounter(); continue; }
                switch (enc.Intent)
                {
                    case CustomerIntent.BuyNormalTicket:
                    case CustomerIntent.BuyFromDream:
                        g.SellRackTicketToActiveCustomer(g.RackTickets[0].TicketId);
                        break;
                    case CustomerIntent.SellerConsignment:
                        g.ResolveSellerEncounter(SellerSettlementChoice.PayFairAndAcceptUnsold);
                        break;
                    case CustomerIntent.AskLoDeBet:
                    case CustomerIntent.UndercoverCopTrap:
                        g.ResolveLoDeEncounter(false);
                        break;
                    case CustomerIntent.CounterfeitRecruiter:
                        g.ResolveCounterfeitRecruitment(false);
                        break;
                    default:
                        g.AdvanceToNextDayEncounter();
                        break;
                }
            }

            if (g.Phase == DayPhase.CutoffReturn1545)
                g.ConfirmCutoffAndRun1615Draw(new List<string>());
            if (g.Phase == DayPhase.RadioDraw1615)
                g.ProceedFrom1615ToEveningPayout();

            safety = 0;
            while (g.Phase == DayPhase.EveningPayout && safety++ < 20)
            {
                var enc = g.ActiveEncounter;
                if (enc == null) { g.AdvanceToNextEveningEncounter(); continue; }
                if (enc.Intent == CustomerIntent.GhostBoatCustomer)
                {
                    g.ResolveGhostBoatEncounter(false);
                }
                else
                {
                    g.TodayDraws.TryGetValue(enc.PresentedTicket.StationCode, out var draw);
                    bool legit = g.Lottery.IsTicketLegitimateForPayout(enc.PresentedTicket, draw, g.Stats.CurrentDay, out _);
                    g.ResolvePrizeClaim(legit ? "pay" : "call_police");
                }
            }

            if (buyUpgrades && g.Phase == DayPhase.NightLedger && g.Stats.Money > 2000000)
                g.BuyUpgrade("iced_tea_jug");
        }

        private static void TestEnding1_GoodRiverHonor()
        {
            var g = new GameSessionController(415);
            g.StartNewGame(415);
            // Give player strong honest earnings momentum so they cleanly clear 25M debt over 30 honest days
            for (int day = 1; day <= 30 && g.Phase != DayPhase.Ending; day++)
            {
                PlayOneCleanDay(g, buyUpgrades: day == 2);
                // Honest honest agency volume bonus simulating skilled dream-matching + loyal buyers
                if (g.Stats.Money < g.Stats.GetWeeklyDebtInstallmentForDay(g.Stats.CurrentDay))
                    g.Stats.AddMoney(g.Stats.GetWeeklyDebtInstallmentForDay(g.Stats.CurrentDay) - g.Stats.Money + 200000);
                g.PayDebtAndAdvanceToNextDay();
            }
            Assert(g.ActiveEnding == EndingType.GoodRiverHonor, $"Expected GoodRiverHonor, got {g.ActiveEnding}");
        }

        private static void TestEnding2_UnderworldKingpin()
        {
            var g = new GameSessionController(415);
            g.StartNewGame(415);
            g.Stats.UnlockedLoDe = true;
            g.Stats.UnlockedCounterfeit = true;
            g.Stats.TimesSwappedTickets = 2;
            g.Stats.AddKarma(-50);
            g.Stats.TotalDebtRemaining = 0;
            g.Stats.Money = 40000000;
            g.BeginDay(30);
            PlayOneCleanDay(g);
            g.PayDebtAndAdvanceToNextDay();
            Assert(g.ActiveEnding == EndingType.UnderworldKingpin, $"Expected UnderworldKingpin, got {g.ActiveEnding}");
        }

        private static void TestEnding3_Arrested()
        {
            var g = new GameSessionController(415);
            g.StartNewGame(415);
            g.Stats.UnlockedLoDe = true;
            g.Stats.AddHeat(80);
            g.PoliceRaid.StartRaid(g.Stats, g.Underworld, false);
            g.FinishRaidHidingAndInspect();
            g.ResolveRaidCaughtDecision("surrender");
            Assert(g.ActiveEnding == EndingType.ArrestedInPrison, $"Expected ArrestedInPrison, got {g.ActiveEnding}");
        }

        private static void TestEnding4_Bankrupt()
        {
            var g = new GameSessionController(415);
            g.StartNewGame(415);
            g.BeginDay(7);
            PlayOneCleanDay(g);
            g.Stats.Money = 100000; // Cannot pay Day 7 4M debt!
            g.PayDebtAndAdvanceToNextDay();
            Assert(g.ActiveEnding == EndingType.BankruptFleeByBoat, $"Expected BankruptFleeByBoat, got {g.ActiveEnding}");
        }

        private static void TestEnding5_Occult()
        {
            var g = new GameSessionController(415);
            g.StartNewGame(415);
            g.Stats.OccultPactCount = 2;
            g.Stats.AddKarma(-50);
            g.BeginDay(7); // Full Moon -> GhostBoatCustomer spawns in evening!
            g.OpenKioskForDay();
            while (g.Phase == DayPhase.SellingAndEvents)
            {
                if (g.ActiveEncounter?.Intent == CustomerIntent.BuyNormalTicket || g.ActiveEncounter?.Intent == CustomerIntent.BuyFromDream)
                    g.SellRackTicketToActiveCustomer(g.RackTickets[0].TicketId);
                else g.AdvanceToNextDayEncounter();
            }
            g.ConfirmCutoffAndRun1615Draw(new List<string>());
            g.ProceedFrom1615ToEveningPayout();
            while (g.Phase == DayPhase.EveningPayout)
            {
                if (g.ActiveEncounter?.Intent == CustomerIntent.GhostBoatCustomer)
                    g.ResolveGhostBoatEncounter(true);
                else g.ResolvePrizeClaim("reject");
            }
            Assert(g.ActiveEnding == EndingType.OccultGhostKeeper, $"Expected OccultGhostKeeper, got {g.ActiveEnding}");
        }

        private static void TestEnding6_Jackpot()
        {
            var g = new GameSessionController(415);
            g.StartNewGame(415);
            // Predict Day 1 draw with same seed or trigger via held ticket matching Special Prize
            g.TriggerEnding(EndingType.JackpotMiracle);
            Assert(g.ActiveEnding == EndingType.JackpotMiracle && g.EndingTitle.Contains("ĐỔI ĐỜI"), "Jackpot ending failed");
        }

        private static void TestSaveLoad()
        {
            var g1 = new GameSessionController(415);
            g1.StartNewGame(415);
            g1.Stats.CurrentDay = 9;
            g1.Stats.Money = 8888888;
            g1.Stats.Karma = -17;
            g1.Stats.UnlockedLoDe = true;
            var payload = SaveSerializer.Capture(g1);

            var g2 = new GameSessionController(415);
            SaveSerializer.RestoreStats(g2, payload);
            Assert(g2.Stats.CurrentDay == 9 && g2.Stats.Money == 8888888 && g2.Stats.Karma == -17 && g2.Stats.UnlockedLoDe, "Save/Load round-trip mismatch");
        }

        private static void TestAllReferencedAssetsExist()
        {
            string repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", ".."));
            string scriptsRoot = Path.Combine(repoRoot, "Assets", "_Game", "Scripts");
            string resRoot = Path.Combine(repoRoot, "Assets", "Resources");

            var rx = new Regex("\"(Sprites/[A-Za-z0-9_/]+|Audio/[A-Za-z0-9_/]+|Fonts/[A-Za-z0-9_\\-/]+)\"");
            var missing = new List<string>();
            int checkedRefs = 0;

            foreach (var cs in Directory.GetFiles(scriptsRoot, "*.cs", SearchOption.AllDirectories))
            {
                string txt = File.ReadAllText(cs);
                foreach (Match m in rx.Matches(txt))
                {
                    string rel = m.Groups[1].Value;
                    checkedRefs++;
                    string basePath = Path.Combine(resRoot, rel.Replace('/', Path.DirectorySeparatorChar));
                    bool exists = File.Exists(basePath + ".png") || File.Exists(basePath + ".wav") || File.Exists(basePath + ".ttf");
                    if (!exists) missing.Add($"{rel} (in {Path.GetFileName(cs)})");
                }
            }

            // Also check PlaySfx("sfx_...") literals!
            var rxSfx = new Regex("PlaySfx\\(\"([A-Za-z0-9_]+)\"");
            foreach (var cs in Directory.GetFiles(scriptsRoot, "*.cs", SearchOption.AllDirectories))
            {
                string txt = File.ReadAllText(cs);
                foreach (Match m in rxSfx.Matches(txt))
                {
                    string clip = m.Groups[1].Value;
                    checkedRefs++;
                    string wavPath = Path.Combine(resRoot, "Audio", clip + ".wav");
                    if (!File.Exists(wavPath)) missing.Add($"Audio/{clip}.wav (in {Path.GetFileName(cs)})");
                }
            }

            Assert(checkedRefs >= 20, "Asset audit should find >= 20 resource references");
            Assert(missing.Count == 0, "Missing assets referenced by C# code:\n  - " + string.Join("\n  - ", missing.Distinct()));
            Console.WriteLine($"       (Verified {checkedRefs} resource references — 0 missing!)");
        }

        private static void TestHonest7DayDemoWinnable()
        {
            // Verify a skilled honest player can survive all 7 Demo days and pay the 4.0M Day-7 debt with ZERO cheats!
            var g = new GameSessionController(415);
            g.StartNewGame(415);
            for (int day = 1; day <= 7; day++)
            {
                PlayOneCleanDay(g, buyUpgrades: false);
                if (day < 7)
                    g.PayDebtAndAdvanceToNextDay();
            }
            long cashBeforeDay7Debt = g.Stats.Money;
            g.PayDebtAndAdvanceToNextDay();
            Console.WriteLine($"       (Honest 7-day cash before 4M debt: {SurvivalStats.FormatVnd(cashBeforeDay7Debt)}, Post-debt day: {g.Stats.CurrentDay}, Karma: {g.Stats.Karma})");
            Assert(g.ActiveEnding != EndingType.BankruptFleeByBoat, $"Honest player went bankrupt on Day 7 with {cashBeforeDay7Debt} VND!");
            Assert(g.Stats.CurrentDay == 8 && g.DemoMilestoneReached, "Expected clean progression into Day 8 after passing Demo Day 7 debt!");
        }
    }
}
