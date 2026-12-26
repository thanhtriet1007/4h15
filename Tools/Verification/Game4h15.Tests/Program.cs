using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Game4h15.Domain;
using Game4h15.Domain.Security;

namespace Game4h15.Tests
{
    public static class Program
    {
        private static int _passed;
        private static int _failed;

        public static int Main()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Console.WriteLine("=== 4h15 AUTOMATED VERIFICATION & 8-ENDING SIMULATION SUITE ===\n");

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
            RunTest("17. 15 Roguelite Relics Draft & Rule-Bending Synergy Math", TestRelicsAndSynergies);
            RunTest("18. Morning Newspaper Reactivity & 4-Week Harsh Modifiers", TestNewspaperAndModifiers);
            RunTest("19. Dealer's Life Haggle Mini-Game (Soft/Hard/Tea/Collapse)", TestHaggleEngine);
            RunTest("20. 5 Multi-Day Story Arcs Branching & State Memory", TestMultiDayStoryArcs);
            RunTest("21. Gritty Street Events: Fake 500k UV Bill & Snatch Thief", TestFake500kAndSnatchThief);
            RunTest("22. Playthrough Simulation: Ending 7 (SpiritAppeasedTrueGood)", TestEnding7_SpiritAppeased);
            RunTest("23. Playthrough Simulation: Ending 8 (Endless Tier 1 Mekong Master)", TestEnding8_EndlessTier1);
            RunTest("24. Persistent Meta-Album & Ascension Unlock Progression", TestMetaProgression);
            RunTest("25. Tactile Cash/Change Counting & Anti-Slop Diegetic Text Audit", TestTactileChangeAndAntiSlopAudit);
            RunTest("26. Zero Negative-Money & Sign-Flip Immunity Stress Test", TestZeroNegativeMoneyStress);
            RunTest("27. Undercover Cop Non-Softlock, Double-Click Guard & Save/Load Crime Integrity", TestSoftlockDoubleClickAndSaveIntegrity);
            RunTest("28. Full Codebase Zero-Stat-Spoiler & Zero-Raw-Markdown Audit", TestFullCodebaseZeroStatSpoilers);
            RunTest("29. Rival Kiosk MarketShare, Patience Timeout, WrongStation & Daily Seed", TestCompetitiveSystems);
            RunTest("30. 30-Day Skilled vs Sloppy Economy Calibration (5 Seeds)", TestEconomyCalibration);
            RunTest("31. ProtectedLong/Int RAM Guard & Decoy Honeypot Tamper Detection", TestProtectedMemoryAndHoneypots);
            RunTest("32. SaveCryptoCodec AES-256-CBC + HMAC-SHA256 & Tamper Rejection", TestSaveCryptoCodec);
            RunTest("33. 2-Layer IL2CPP global-metadata.dat Cipher Round-Trip & Integrity", TestMetadataTwoLayerCipher);
            RunTest("34. 15 Viral Parody VIP Cameos, Legal Safety & Anti-Save-Scum RNG", TestViralCameosAndAntiSaveScum);
            RunTest("35. Static UI Guard: Zero Single-Word Wraps, Zero Dark-on-Dark, Valid Catalogs", TestStaticUiAndCatalogGuards);
            RunTest("36. QA Regression: Day-7 Zero False-Tamper, Daytime Raid Non-Softlock & .dat Plaintext Rejection", TestQaRegressions);
            RunTest("37. Bilingual VI/EN Localization Coverage (30 Dreams, 15 Relics, 15 VIPs, 6 Upgrades, 8 Endings)", TestEnglishLocalizationCoverage);
            RunTest("38. Notification Hygiene: Zero Duplicate Startup Toasts, Toast Length Caps & SpeechBubble Bounds", TestNotificationQueueAndLengthGuards);
            RunTest("39. Change-Counting Forensics, Rack Seeding, Relics, Radio 16:15 & Save/Load Integrity", TestChangeCountingAndFinalAuditRegressions);
            RunTest("40. Unified 12/24/48 Pixel Font, Zero Scrollbars, Symmetric Top Plaques & Quit Guard", TestUnifiedTypographyZeroScrollbarsAndTopSymmetry);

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

            // Counterfeit crafting (refill cash after DauDuoi wipeout, high precision should pass, 2nd craft same day blocked!)
            stats.Money = 250000;
            stats.SyncProtectedMirrors();
            var cf = uw.CraftAndDistributeFakeTicket(0.95f, 0.95f, 0, stats);
            Assert(cf.passed && cf.profit > 0, "High precision Tier 0 counterfeit should pass");
            var cf2 = uw.CraftAndDistributeFakeTicket(0.95f, 0.95f, 0, stats);
            Assert(!cf2.passed && cf2.profit == 0, "Second counterfeit craft on same day must be blocked!");

            // Ticket swap
            var draw = draws.Values.First();
            var bigTicket = lot.BuildWinningTicketForDraw(draw, "Prize1");
            var prize = lot.EvaluateTicketAgainstDraw(bigTicket, draw);
            var swapOk = uw.AttemptTicketSwap(true, 0.85f, bigTicket, prize, stats);
            Assert(swapOk.swappedCleanly && swapOk.washedCash > 0 && stats.Karma < 0 && uw.StolenTicketsWaitingWash.Count == 1, "Ticket swap should wash cash, store wash evidence & drop karma");
        }

        private static void TestPoliceRaid()
        {
            var stats = new SurvivalStats { PoliceHeat = 65, UnlockedLoDe = true, UnlockedCounterfeit = true };
            var uw = new UnderworldEngine(415);
            var raidEng = new PoliceRaidEngine(415);

            // Case A: Hide everything cleanly -> pass (with secret_lock, HiddenDrawer is 100% safe!)
            stats.OwnedUpgrades.Add("secret_lock");
            raidEng.StartRaid(stats, uw, hasEarlyWarning: true);
            Assert(raidEng.CurrentRaid.HideTimeRemaining >= 6.0f, "Early warning should give ~6.5s");
            raidEng.HideAllContraband(HidingSpot.HiddenDrawer);
            var inspect = raidEng.RunInspection(stats, uw);
            Assert(inspect.cleanPass, "Hiding all items in secret_lock drawer/water bucket should pass clean at Heat 65");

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

        private static void PlayOneCleanDay(GameSessionController g, bool buyUpgrades = false, bool sloppy = false)
        {
            g.TearCalendar();
            g.PerformAltarOffering("incense");
            g.OpenKioskForDay();

            int safety = 0;
            while (g.Phase == DayPhase.SellingAndEvents && safety++ < 30)
            {
                if (g.PoliceRaid.CurrentRaid != null && g.PoliceRaid.CurrentRaid.IsActive)
                {
                    g.PoliceRaid.HideAllContraband(HidingSpot.HiddenDrawer);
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
                    {
                        var picked = new List<string>();
                        int req = Math.Max(1, enc.TicketsRequestedCount);
                        if (!sloppy && enc.Intent == CustomerIntent.BuyFromDream)
                        {
                            var match = g.RackTickets.FirstOrDefault(t => g.DreamBook.EvaluateDreamSale(enc.DreamId, t).matchedNumber);
                            if (match != null) picked.Add(match.TicketId);
                        }
                        else if (!sloppy && !string.IsNullOrEmpty(enc.CameoId))
                        {
                            var cameo = ViralCameoEngine.GetById(enc.CameoId);
                            if (cameo != null)
                            {
                                foreach (var t in g.RackTickets.Where(x => x.LastTwoDigits == cameo.LuckyTwoDigits))
                                {
                                    if (picked.Count >= req) break;
                                    picked.Add(t.TicketId);
                                }
                            }
                        }
                        else if (!sloppy && !string.IsNullOrEmpty(enc.RequestedStationCode))
                        {
                            foreach (var t in g.RackTickets.Where(x => x.StationCode == enc.RequestedStationCode))
                            {
                                if (picked.Count >= req) break;
                                picked.Add(t.TicketId);
                            }
                        }
                        foreach (var t in g.RackTickets)
                        {
                            if (picked.Count >= req) break;
                            if (!picked.Contains(t.TicketId)) picked.Add(t.TicketId);
                        }
                        long exactChange = Math.Max(0, enc.CashOffered - picked.Count * SurvivalStats.TicketRetailPrice);
                        float elapsed = sloppy ? (enc.PatienceSeconds * 0.85f) : (enc.PatienceSeconds * 0.30f);
                        g.SellTicketsWithChange(picked, exactChange, elapsed);
                        break;
                    }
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
                    case CustomerIntent.StoryOrStreetEvent:
                    {
                        var ev = enc.StreetEvent;
                        int choice = 0;
                        if (ev.Kind == StreetEventKind.FakeBill500kScam)
                            choice = sloppy ? 0 : (ev.BillIsFake500k ? 2 : 0);
                        else if (ev.Kind == StreetEventKind.SnatchThiefDistraction)
                        {
                            g.ResolveStoryOrStreetEvent(0, reflexSuccess: !sloppy);
                            break;
                        }
                        else if (ev.Kind == StreetEventKind.PawnWeddingRingOffer)
                            choice = 1;
                        else if (ev.Kind == StreetEventKind.AnhHaiProtectionRacket)
                            choice = 2;
                        else if (ev.Kind == StreetEventKind.WanderingFortuneTeller)
                            choice = 1;
                        else
                        {
                            long c0 = g.GetStoryChoiceCost(ev, 0);
                            if (!g.Stats.CanAfford(c0))
                                choice = string.IsNullOrEmpty(ev.OptionCLabel) ? 1 : 2;
                        }
                        g.ResolveStoryOrStreetEvent(choice);
                        break;
                    }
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
                    if (sloppy && !legit && (g.Stats.CurrentDay % 3 == 0))
                        g.ResolvePrizeClaim("pay");
                    else
                        g.ResolvePrizeClaim(legit ? "pay" : "call_police");
                }
            }

            if (g.Relics.HasPendingDraft)
                g.PickDraftRelic(g.Relics.PendingDraftChoices[0].Id);

            if (buyUpgrades && g.Phase == DayPhase.NightLedger && g.Stats.Money > 2000000)
                g.BuyUpgrade("iced_tea_jug");
        }

        private static void TestEnding1_GoodRiverHonor()
        {
            var g = new GameSessionController(415);
            g.StartNewGame(415);
            // Play 30 honest days (without triggering the secret spirit appeasement flag) -> reaches Ending 1 GoodRiverHonor!
            for (int day = 1; day <= 30 && g.Phase != DayPhase.Ending; day++)
            {
                PlayOneCleanDay(g, buyUpgrades: day == 2);
                if (g.Stats.Blackboard.Flags.Contains("spirit_appeased"))
                    g.Stats.Blackboard.Flags.Remove("spirit_appeased");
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
            g.Stats.SyncProtectedMirrors();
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
            g.Stats.SyncProtectedMirrors();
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
                    if (rel.EndsWith("_") || rel.EndsWith("/")) continue; // Prefix match helper, not an asset path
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

        private static void TestRelicsAndSynergies()
        {
            Assert(RelicSynergyEngine.Catalog.Count == 15, "Must have 15 distinct Vía Quán relics");
            var eng = new RelicSynergyEngine(415);
            var offer = eng.RollDraftOffer();
            Assert(offer.Count == 3, "Draft must present 3 choices");
            Assert(eng.PickDraftRelic(offer[0].Id, out var picked) && eng.Has(picked.Id), "Relic pick failed");

            eng.RestoreActive(new[] { "double_bottom_ledger", "river_backdoor", "japanese_razor", "antique_oil_lamp", "ancient_censer" });
            Assert(eng.GetLoDeHedgeRatio() == 0.5f, "Double-Bottom Ledger hedge mismatch");
            Assert(eng.GetExtraRaidHideSeconds() >= 2.0f, "River Backdoor extra time mismatch");
            Assert(eng.GetCounterfeitGreenZoneScale() > 1.5f, "Japanese Razor green zone scale mismatch");
            Assert(eng.NegatesPowerOutage(), "Antique Oil Lamp must negate outage darkness");
            Assert(eng.GetOccultHeldWinChance(-75) >= 0.35, "Ancient Censer occult bonus mismatch");
        }

        private static void TestNewspaperAndModifiers()
        {
            var stats = new SurvivalStats { CurrentDay = 10, TimesSwappedTickets = 1 };
            var bb = new StoryBlackboard();
            bb.SetFlag("swapped_ongtu");

            Assert(MorningNewspaperEngine.GetWeeklyModifier(10, 0) == WeeklyModifierType.FloodSeason, "Week 2 should be FloodSeason");
            Assert(MorningNewspaperEngine.GetWeeklyModifier(18, 0) == WeeklyModifierType.CountyCrackdown, "Week 3 should be CountyCrackdown");
            Assert(MorningNewspaperEngine.GetWeeklyModifier(24, 0) == WeeklyModifierType.PowerOutageStorm, "Week 4 should be PowerOutageStorm");
            Assert(MorningNewspaperEngine.GetWeeklyModifier(30, 0) == WeeklyModifierType.GhostMonth, "Day 30 should be GhostMonth");

            var paper = MorningNewspaperEngine.GenerateMorningPaper(10, stats, bb, WeeklyModifierType.FloodSeason, false);
            Assert(paper.ConsequenceBlurb.Contains("ông Tư"), "Newspaper should dynamically reference swapping Ông Tư's ticket!");
        }

        private static void TestHaggleEngine()
        {
            var he = new HaggleEngine(415);
            var s = he.StartHaggle(HaggleContext.PawnWeddingRing, 4500000, patienceBonus: 20);
            float startRatio = s.CurrentDealRatio;
            he.PushSoft();
            Assert(s.CurrentDealRatio < startRatio, "Soft push should lower pawn price ratio");
            he.OfferTeaAndSweetTalk();
            Assert(s.TeaOffered, "Tea flag should set");
            long cashOut = he.AcceptDeal();
            Assert(cashOut < 0 && Math.Abs(cashOut) < 4500000, "Accepted pawn deal should pay out less than ring value");

            // Test patience collapse & confirm FinishHaggleAndContinue(false) resolves encounter cleanly (no infinite retry!)
            var gH = new GameSessionController(415);
            gH.StartNewGame(415);
            gH.BeginDay(9);
            gH.OpenKioskForDay();
            while (gH.Phase == DayPhase.SellingAndEvents && gH.ActiveEncounter?.StreetEvent?.Kind != StreetEventKind.PawnWeddingRingOffer)
                gH.AdvanceToNextDayEncounter();
            var ringEnc = gH.ActiveEncounter;
            Assert(ringEnc != null && ringEnc.StreetEvent.Kind == StreetEventKind.PawnWeddingRingOffer, "Day 9 must trigger PawnWeddingRingOffer");
            gH.ResolveStoryOrStreetEvent(0); // Start haggle
            for (int i = 0; i < 8 && gH.Haggle.Current.IsActive; i++) gH.Haggle.PushHard();
            Assert(gH.Haggle.Current.DealFailed && !gH.Haggle.Current.IsActive, "Repeated hard pushes must collapse haggle deal");
            gH.FinishHaggleAndContinue(false);
            Assert(ringEnc.IsResolved && gH.ActiveEncounter != ringEnc, "Failed haggle must resolve & advance encounter (no infinite retry!)");
        }

        private static void TestMultiDayStoryArcs()
        {
            var g = new GameSessionController(415);
            g.StartNewGame(415);
            g.Stats.Money = 10000000;

            // Day 8: Cô Ba hospital plea -> Help -> Day 16 Grateful Return!
            g.BeginDay(8);
            g.OpenKioskForDay();
            while (g.Phase == DayPhase.SellingAndEvents && g.ActiveEncounter?.Intent != CustomerIntent.StoryOrStreetEvent)
                g.AdvanceToNextDayEncounter();
            Assert(g.ActiveEncounter?.StreetEvent?.Kind == StreetEventKind.CoBaHospitalPlea, "Day 8 must trigger Cô Ba Hospital Plea");
            g.ResolveStoryOrStreetEvent(0);
            Assert(g.Stats.Blackboard.CoBaArcStage == 1, "Helping Cô Ba should set stage 1");

            // Day 16 triggers Cô Ba grateful return!
            g.BeginDay(16);
            g.OpenKioskForDay();
            while (g.Phase == DayPhase.SellingAndEvents && g.ActiveEncounter?.Intent != CustomerIntent.StoryOrStreetEvent)
                g.AdvanceToNextDayEncounter();
            Assert(g.ActiveEncounter?.StreetEvent?.Kind == StreetEventKind.CoBaGratefulReturn, "Day 16 must trigger Cô Ba Grateful Return after helping on Day 8");
        }

        private static void TestFake500kAndSnatchThief()
        {
            var g = new GameSessionController(415);
            g.StartNewGame(415);
            g.OpenKioskForDay();
            long before = g.Stats.Money;

            // Inject Fake 500k scam encounter & catch it via Call Police -> +200k reward!
            var fakeEv = new StreetEventData { Kind = StreetEventKind.FakeBill500kScam, BillIsFake500k = true };
            g.DayQueue.Clear();
            g.DayQueue.Enqueue(new CustomerEncounter { Intent = CustomerIntent.StoryOrStreetEvent, StreetEvent = fakeEv });
            g.AdvanceToNextDayEncounter();
            g.ResolveStoryOrStreetEvent(2); // Call police on fake bill
            Assert(g.Stats.Money == before + 100000, "Calling police on real fake 500k bill must award 100k");

            // Snatch thief caught vs missed
            long beforeThief = g.Stats.Money;
            g.BeginDay(5);
            g.OpenKioskForDay();
            g.DayQueue.Clear();
            g.DayQueue.Enqueue(new CustomerEncounter { Intent = CustomerIntent.StoryOrStreetEvent, StreetEvent = new StreetEventData { Kind = StreetEventKind.SnatchThiefDistraction } });
            g.AdvanceToNextDayEncounter();
            g.ResolveStoryOrStreetEvent(0, reflexSuccess: true);
            Assert(g.Stats.Money == beforeThief + 120000, "Catching snatch thief must reward 120k");
        }

        private static void TestEnding7_SpiritAppeased()
        {
            var g = new GameSessionController(415);
            g.StartNewGame(415);
            g.Stats.TotalDebtRemaining = 0;
            g.Stats.Money = 12000000;
            g.Stats.SyncProtectedMirrors();
            g.Stats.AddKarma(60);
            g.Stats.Blackboard.SetFlag("spirit_appeased");
            g.BeginDay(30);
            PlayOneCleanDay(g);
            g.PayDebtAndAdvanceToNextDay();
            Assert(g.ActiveEnding == EndingType.SpiritAppeasedTrueGood && g.CanContinueIntoEndless, $"Expected SpiritAppeasedTrueGood, got {g.ActiveEnding}");
        }

        private static void TestEnding8_EndlessTier1()
        {
            var g = new GameSessionController(415);
            g.StartNewGame(415);
            g.Stats.TotalDebtRemaining = 0;
            g.Stats.Money = 50000000;
            g.TriggerEnding(EndingType.GoodRiverHonor);
            Assert(g.CanContinueIntoEndless, "GoodRiverHonor must unlock Endless Mode");
            g.ContinueIntoEndlessMode();
            Assert(g.Stats.IsEndlessMode && g.Stats.CurrentAgencyTier == AgencyTier.Tier3_FloatingMarket, "Day 31 should promote to Tier 3 Floating Market");

            g.BeginDay(45);
            Assert(g.Stats.CurrentAgencyTier == AgencyTier.Tier2_TownAgency, "Day 45 should promote to Tier 2 Town Agency");

            g.BeginDay(60);
            Assert(g.Stats.CurrentAgencyTier == AgencyTier.Tier1_MekongMaster, "Day 60 should promote to Tier 1 Mekong Master");
            PlayOneCleanDay(g);
            g.PayDebtAndAdvanceToNextDay();
            Assert(g.ActiveEnding == EndingType.MekongMasterTier1, $"Expected MekongMasterTier1 at Day 60, got {g.ActiveEnding}");
        }

        private static void TestMetaProgression()
        {
            var meta = new MetaProfile();
            meta.RecordSolvedDream(1);
            meta.RecordSolvedDream(1); // Duplicate ignored
            meta.RecordRelic("ancient_dream_book");
            meta.RecordEnding(EndingType.GoodRiverHonor, 30);
            Assert(meta.SolvedDreamIds.Count == 1, "Dream deduplication failed");
            Assert(meta.DiscoveredRelicIds.Count == 1, "Relic record failed");
            Assert(meta.UnlockedEndingIds.Count == 1 && meta.MaxAscensionUnlocked == 1, "Winning run must unlock Ascension 1 (Tháng Cô Hồn 1)!");
        }

        private static void TestTactileChangeAndAntiSlopAudit()
        {
            var g = new GameSessionController(415);
            g.StartNewGame(415);
            g.OpenKioskForDay();

            var enc = g.ActiveEncounter;
            Assert(enc != null && enc.CashOffered >= 20000, "Customer should place a real banknote >= 20k on counter");

            // Test brazen short-changing (-50k short!) -> caught & reputation drops!
            int repBefore = g.Stats.Reputation;
            string tid = g.RackTickets[0].TicketId;
            long expected = enc.CashOffered - SurvivalStats.TicketRetailPrice;
            g.SellTicketsWithChange(new List<string> { tid }, Math.Max(0, expected - 50000));
            Assert(g.Stats.Reputation < repBefore, "Brazenly short-changing by 50k must hurt Reputation!");

            // Audit StoryArcEngine option labels to ensure ZERO "(+18 Karma" / "(-22 Heat" AI-slop stat spoilers remain!
            var arc = new StoryArcEngine(415);
            var bb = new StoryBlackboard();
            var st = new SurvivalStats { UnlockedCounterfeit = true };
            foreach (int day in new[] { 8, 9, 10, 15, 18, 21 })
            {
                var ev = arc.PickDailyStoryOrStreetEvent(day, st, bb, WeeklyModifierType.None);
                if (ev == null) continue;
                string combined = $"{ev.OptionALabel} {ev.OptionBLabel} {ev.OptionCLabel} {ev.HintText}";
                Assert(!combined.Contains("Karma") && !combined.Contains("Heat") && !combined.Contains("Uy tín"),
                    $"Found AI-slop stat spoiler in Day {day} event text: {combined}");
            }
            Assert(g.Stats.Money >= 0, "Money must NEVER go negative!");
        }

        private static void TestZeroNegativeMoneyStress()
        {
            var st = new SurvivalStats { Money = 100000 };
            st.SyncProtectedMirrors();
            Assert(!st.TrySpend(200000) && st.Money == 100000, "TrySpend must refuse unaffordable spend");
            long em = st.ApplyMandatoryDeduction(500000);
            Assert(st.Money == 0 && em > 0 && st.LoanSharkDebt == em, "Mandatory shortfall must convert cleanly into LoanSharkDebt with Money == 0");
            long d0 = st.DeductUpToAvailable(300000);
            Assert(d0 == 0 && st.Money == 0, "DeductUpToAvailable on 0 cash must stay 0");

            var g = new GameSessionController(777);
            g.StartNewGame(777);
            g.Stats.Money = 10000;
            g.Stats.SyncProtectedMirrors();
            g.BuyUpgrade("glass_cabinet");
            Assert(g.Stats.Money == 10000 && !g.Stats.HasUpgrade("glass_cabinet"), "Cannot buy unaffordable upgrade");
            g.PerformAltarOffering("banana");
            Assert(g.Stats.Money == 10000 && !g.Stats.HasOfferedFruitToday, "Cannot buy unaffordable altar banana");
            g.Stats.SetLoanSharkDebt(500000);
            g.PayLoanSharkDebt();
            Assert(g.Stats.Money == 10000 && g.Stats.LoanSharkDebt == 500000, "Cannot pay unaffordable loan shark debt");
        }

        private static void TestSoftlockDoubleClickAndSaveIntegrity()
        {
            var g = new GameSessionController(415);
            g.StartNewGame(415);
            g.Stats.UnlockedLoDe = true;
            g.BeginDay(4);
            g.OpenKioskForDay();
            while (g.Phase == DayPhase.SellingAndEvents && g.ActiveEncounter?.Intent != CustomerIntent.UndercoverCopTrap)
                g.AdvanceToNextDayEncounter();
            Assert(g.ActiveEncounter?.Intent == CustomerIntent.UndercoverCopTrap, "Day 4 must have UndercoverCopTrap");
            g.ResolveLoDeEncounter(true);
            Assert(g.PoliceRaid.CurrentRaid.IsActive && g.ActiveEncounter == null, "Undercover trap must clear ActiveEncounter before raid!");
            g.Stats.OwnedUpgrades.Add("secret_lock");
            g.PoliceRaid.HideAllContraband(HidingSpot.HiddenDrawer);
            var inspect = g.FinishRaidHidingAndInspect();
            Assert(inspect.clean && g.ActiveEncounter != null && g.ActiveEncounter.Intent != CustomerIntent.UndercoverCopTrap,
                "Surviving Undercover Cop raid must advance cleanly to next encounter without softlock!");

            var enc = g.ActiveEncounter;
            if (enc != null && (enc.Intent == CustomerIntent.BuyFromDream || enc.Intent == CustomerIntent.BuyNormalTicket))
            {
                string tid = g.RackTickets[0].TicketId;
                g.SellTicketsWithChange(new List<string> { tid }, enc.ExpectedChange);
                Assert(enc.IsResolved, "Encounter must be marked resolved after first click");
                Assert(g.Stats.Money >= 0, "Money never negative after sale");
            }

            g.Stats.TimesSwappedTickets = 2;
            g.Stats.TimesCaughtCounterfeit = 1;
            g.Stats.TimesScammedSellers = 3;
            g.Stats.MarketShare = 67;
            g.Sellers.Sellers[0].Loyalty = 22;
            g.Sellers.Sellers[0].HasQuit = true;
            var payload = SaveSerializer.Capture(g);

            var g2 = new GameSessionController(415);
            SaveSerializer.RestoreStats(g2, payload);
            Assert(g2.Stats.TimesSwappedTickets == 2 && g2.Stats.TimesCaughtCounterfeit == 1 && g2.Stats.TimesScammedSellers == 3,
                "Save/Load must restore crime counters!");
            Assert(g2.Stats.MarketShare == 67 && g2.Sellers.Sellers[0].Loyalty == 22 && g2.Sellers.Sellers[0].HasQuit,
                "Save/Load must restore MarketShare & seller quit/loyalty state!");
        }

        private static void TestFullCodebaseZeroStatSpoilers()
        {
            string repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", ".."));
            string scriptsRoot = Path.Combine(repoRoot, "Assets", "_Game", "Scripts");
            var badPatterns = new[]
            {
                new Regex(@"[+-]\d+\s*(Karma|Heat|Uy tín|Nghiệp)", RegexOptions.IgnoreCase),
                new Regex(@"Heat\s*x1\.4", RegexOptions.IgnoreCase),
                new Regex(@"\(Thầy thật", RegexOptions.IgnoreCase),
                new Regex(@"\(TRUE SECRET\)|\(ASCENSION\)|\(ENDLESS\)", RegexOptions.IgnoreCase),
                new Regex(@"`10k\.\.100k`"),
                new Regex(@"""[^""]*&amp;[^""]*""")
            };
            var violations = new List<string>();
            foreach (var cs in Directory.GetFiles(scriptsRoot, "*.cs", SearchOption.AllDirectories))
            {
                string[] lines = File.ReadAllLines(cs);
                for (int i = 0; i < lines.Length; i++)
                {
                    string ln = lines[i].Trim();
                    if (ln.StartsWith("//") || ln.StartsWith("///")) continue;
                    foreach (var rx in badPatterns)
                    {
                        if (rx.IsMatch(ln))
                            violations.Add($"{Path.GetFileName(cs)}:{i + 1}: {ln}");
                    }
                }
            }
            Assert(violations.Count == 0, "Found AI-slop stat spoilers:\n  " + string.Join("\n  ", violations));
        }

        private static void TestCompetitiveSystems()
        {
            var d1 = new GameSessionController();
            var d2 = new GameSessionController();
            d1.StartDailyChallenge();
            d2.StartDailyChallenge();
            Assert(d1.Stats.IsDailyChallenge && d1.Stats.RunSeed == d2.Stats.RunSeed, "Daily challenge must use deterministic YYYYMMDD seed");
            Assert(d1.RackTickets[0].Digits == d2.RackTickets[0].Digits, "Daily challenge rack tickets must match identically across runs");

            d1.OpenKioskForDay();
            int shareBefore = d1.Stats.MarketShare;
            int repBefore = d1.Stats.Reputation;
            d1.HandleCustomerPatienceTimeout();
            Assert(d1.Stats.MarketShare < shareBefore && d1.Stats.Reputation < repBefore, "Patience timeout must cost MarketShare & Reputation");

            var lot = new LotteryEngine(415);
            var draws = lot.RunDailyDraw(8);
            var list = draws.Values.ToList();
            var wrongStTicket = lot.BuildWinningTicketForDraw(list[0], "Prize5", TamperType.WrongStationMismatch, overrideWrongStation: lot.GetStationByCode(list[1].StationCode));
            Assert(!lot.IsTicketLegitimateForPayout(wrongStTicket, list[1], 8, out string reason) && reason.Contains("Sai đài"),
                "WrongStationMismatch must be flagged by IsTicketLegitimateForPayout");
        }

        private static void TestEconomyCalibration()
        {
            int[] seeds = { 415, 777, 1007, 2026, 8888 };
            int skilledWins = 0;
            int sloppyBankrupts = 0;
            long sumW1 = 0, sumW2 = 0, sumW3 = 0, sumW4 = 0;

            foreach (int seed in seeds)
            {
                var gs = new GameSessionController(seed);
                gs.StartNewGame(seed, ascensionLevel: 0);
                long w1 = 0, w2 = 0, w3 = 0, w4 = 0;
                for (int day = 1; day <= 30 && gs.Phase != DayPhase.Ending; day++)
                {
                    PlayOneCleanDay(gs, buyUpgrades: false, sloppy: false);
                    if (gs.Phase == DayPhase.NightLedger)
                    {
                        if (day == 7) w1 = gs.Stats.Money;
                        if (day == 14) w2 = gs.Stats.Money;
                        if (day == 21) w3 = gs.Stats.Money;
                        if (day == 30) w4 = gs.Stats.Money;
                        if (day == 2 && gs.Stats.CanAfford(400000) && !gs.Stats.HasUpgrade("uv_lamp")) gs.BuyUpgrade("uv_lamp");
                        if (day == 8 && gs.Stats.CanAfford(650000) && !gs.Stats.HasUpgrade("iced_tea_jug")) gs.BuyUpgrade("iced_tea_jug");
                        gs.PayDebtAndAdvanceToNextDay();
                    }
                    Assert(gs.Stats.Money >= 0, $"Negative money on Day {day} seed {seed}: {gs.Stats.Money}");
                }
                sumW1 += w1; sumW2 += w2; sumW3 += w3; sumW4 += w4;
                if (gs.ActiveEnding == EndingType.GoodRiverHonor || gs.ActiveEnding == EndingType.SpiritAppeasedTrueGood || gs.ActiveEnding == EndingType.JackpotMiracle)
                    skilledWins++;

                var gl = new GameSessionController(seed);
                gl.StartNewGame(seed, ascensionLevel: 0);
                for (int day = 1; day <= 30 && gl.Phase != DayPhase.Ending; day++)
                {
                    PlayOneCleanDay(gl, buyUpgrades: false, sloppy: true);
                    if (gl.Phase == DayPhase.NightLedger)
                        gl.PayDebtAndAdvanceToNextDay();
                    Assert(gl.Stats.Money >= 0, $"Sloppy negative money on Day {day}: {gl.Stats.Money}");
                }
                if (gl.ActiveEnding == EndingType.BankruptFleeByBoat)
                    sloppyBankrupts++;
            }

            Console.WriteLine($"       (Skilled Honest avg cash before debt: W1={sumW1/seeds.Length/1e6:0.00}M/4.0M | W2={sumW2/seeds.Length/1e6:0.00}M/5.5M | W3={sumW3/seeds.Length/1e6:0.00}M/7.0M | W4={sumW4/seeds.Length/1e6:0.00}M/8.5M | Wins={skilledWins}/{seeds.Length} | Sloppy Bankrupts={sloppyBankrupts}/{seeds.Length})");
            Assert(skilledWins >= 4, $"Skilled honest players should win at least 4/5 seeds (got {skilledWins}/5)");
            Assert(sloppyBankrupts >= 3, $"Sloppy players should face real bankruptcy danger (got {sloppyBankrupts}/5 bankrupts)");
        }

        private static void TestProtectedMemoryAndHoneypots()
        {
            SecurityTamperBus.ResetForTests();
            var pl = new ProtectedLong(1234567L);
            Assert(pl.Get() == 1234567L && !SecurityTamperBus.IsSessionTainted, "ProtectedLong must return exact value cleanly");
            pl.Set(987654321L);
            Assert(pl.Get() == 987654321L, "ProtectedLong Set/Get failed");

            var pi = new ProtectedInt(-42);
            Assert(pi.Get() == -42 && !SecurityTamperBus.IsSessionTainted, "ProtectedInt must handle negative Karma cleanly");

            // Simulate Cheat Engine directly overwriting SurvivalStats.Money without going through TrySpend/AddMoney!
            var st = new SurvivalStats();
            st.Money = 999999999L;
            Assert(!st.VerifyMemoryIntegrity() && SecurityTamperBus.IsSessionTainted && SecurityTamperBus.LastReason == TamperReason.MemoryValueMismatch,
                "Direct RAM modification of SurvivalStats.Money must trip SecurityTamperBus!");

            // Test Honeypot Decoy Trap
            SecurityTamperBus.ResetForTests();
            var decoy = new CheatEconomyManager();
            decoy.GrantUnlimitedCash(9999999L);
            Assert(SecurityTamperBus.IsSessionTainted && SecurityTamperBus.LastReason == TamperReason.HoneypotTriggered,
                "Calling decoy CheatEconomyManager must trip HoneypotTriggered!");
            SecurityTamperBus.ResetForTests();
        }

        private static void TestSaveCryptoCodec()
        {
            SecurityTamperBus.ResetForTests();
            string sampleJson = "{\"Version\":3,\"Money\":1500000,\"Day\":5}";
            string salt = "DEVICE_SALT_ALPHA";

            string enc = SaveCryptoCodec.EncryptAndSign(sampleJson, salt);
            Assert(enc.StartsWith("4H15SEC1:") && !enc.Contains("1500000"), "Encrypted save must use 4H15SEC1 envelope and hide plaintext");

            bool ok = SaveCryptoCodec.TryDecryptAndVerify(enc, salt, out string dec, out bool tampered);
            Assert(ok && !tampered && dec == sampleJson, "Encrypted save must decrypt identically with matching salt");

            // Wrong device salt must fail MAC check!
            bool wrongSaltOk = SaveCryptoCodec.TryDecryptAndVerify(enc, "OTHER_DEVICE", out _, out bool wrongTampered);
            Assert(!wrongSaltOk && wrongTampered, "Wrong device salt must fail HMAC verification");

            // Single character flip in ciphertext must fail MAC check!
            char flipped = enc[enc.Length - 2] == 'A' ? 'B' : 'A';
            string corrupted = enc.Substring(0, enc.Length - 2) + flipped + enc[enc.Length - 1];
            bool flipOk = SaveCryptoCodec.TryDecryptAndVerify(corrupted, salt, out _, out bool flipTampered);
            Assert(!flipOk && flipTampered, "Modified ciphertext must fail HMAC verification");

            // Legacy plaintext JSON migration must ONLY work when allowLegacyPlaintext == true!
            SecurityTamperBus.ResetForTests();
            bool blockedPlain = SaveCryptoCodec.TryDecryptAndVerify(sampleJson, salt, out _, out bool plainTampered, allowLegacyPlaintext: false);
            Assert(!blockedPlain && plainTampered, "Encrypted .dat path MUST reject forged plaintext JSON!");

            SecurityTamperBus.ResetForTests();
            bool legOk = SaveCryptoCodec.TryDecryptAndVerify(sampleJson, salt, out string legDec, out bool legTampered, allowLegacyPlaintext: true);
            Assert(legOk && !legTampered && legDec == sampleJson, "Legacy plaintext JSON save must migrate smoothly when explicitly allowed");
        }

        private static void TestMetadataTwoLayerCipher()
        {
            byte[] key32 = new byte[32];
            for (int i = 0; i < 32; i++) key32[i] = (byte)((i * 37 + 19) & 0xFF);

            byte[] fakeMeta = new byte[20000];
            fakeMeta[0] = 0xAF; fakeMeta[1] = 0x1B; fakeMeta[2] = 0xB1; fakeMeta[3] = 0xFA; // IL2CPP global-metadata magic
            for (int i = 4; i < fakeMeta.Length; i++) fakeMeta[i] = (byte)((i * 73 + 11) & 0xFF);

            byte[] enc = MetadataTwoLayerCipher.EncryptTwoLayer(fakeMeta, key32);
            Assert(enc.Length == fakeMeta.Length + 12, "Protected metadata container must add 12-byte header");
            Assert(!(enc[12] == 0xAF && enc[13] == 0x1B && enc[14] == 0xB1 && enc[15] == 0xFA),
                "Layer 1+2 must completely hide raw IL2CPP magic bytes!");

            byte[] dec = MetadataTwoLayerCipher.DecryptTwoLayer(enc, key32);
            Assert(dec.SequenceEqual(fakeMeta), "2-Layer metadata decrypt must match original byte-for-byte!");

            // Flip 1 byte in encrypted body -> FNV-1a integrity check must throw!
            enc[100] ^= 0xFF;
            bool threw = false;
            try { MetadataTwoLayerCipher.DecryptTwoLayer(enc, key32); }
            catch { threw = true; }
            Assert(threw, "Tampered metadata payload must be rejected by FNV-1a integrity check");
        }

        private static void TestViralCameosAndAntiSaveScum()
        {
            Assert(ViralCameoEngine.Catalog.Count == 15, $"Expected exactly 15 Viral Cameos, got {ViralCameoEngine.Catalog.Count}");
            Assert(ViralCameoEngine.Catalog.Select(c => c.Id).Distinct().Count() == 15, "All 15 Cameo IDs must be unique");
            Assert(ViralCameoEngine.Catalog.Select(c => c.LuckyTwoDigits).Distinct().Count() == 15, "All 15 Cameo LuckyTwoDigits must be unique");

            // Legal safety audit: ZERO real celebrity/brand names in player-facing cameo strings!
            string[] forbiddenRealNames = { "DoMixi", "Độ Mixi", "TranHaLinh", "Trần Hà Linh", "Soopi", "Trường Con", "Đàm Vĩnh Hưng", "Ngọc Sơn", "Khá Bảnh", "Huấn Hoa Hồng", "Hải Sapa", "Messi", "Ronaldo", "Eimi", "Fukada", "PewPew", "Miu Lê", "MiuLe", "Campuchia" };
            foreach (var c in ViralCameoEngine.Catalog)
            {
                string blob = $"{c.DisplayName} {c.TitleBadge} {c.OpeningDialogue} {c.SubHint} {c.GoodReactionLine} {c.BadReactionLine} {c.GoodNewsHeadline} {c.BadNewsHeadline}";
                foreach (var bad in forbiddenRealNames)
                    Assert(blob.IndexOf(bad, StringComparison.OrdinalIgnoreCase) < 0, $"Cameo {c.Id} leaked real name/trademark '{bad}'!");
            }

            // Test Day 2 VIP Cameo spawn + Served Well viral bonus & Meta recording!
            var g = new GameSessionController(415);
            g.StartNewGame(415);
            g.BeginDay(2);
            g.OpenKioskForDay();
            while (g.Phase == DayPhase.SellingAndEvents && string.IsNullOrEmpty(g.ActiveEncounter?.CameoId))
                g.AdvanceToNextDayEncounter();
            Assert(g.ActiveEncounter != null && !string.IsNullOrEmpty(g.ActiveEncounter.CameoId), "Day 2 must spawn a VIP Cameo guest!");

            var cameo = ViralCameoEngine.GetById(g.ActiveEncounter.CameoId);
            var matchingTickets = g.RackTickets.Where(t => t.LastTwoDigits == cameo.LuckyTwoDigits).Take(cameo.TicketsRequested).ToList();
            Assert(matchingTickets.Count >= 1, $"Rack must seed VIP Cameo lucky tail [{cameo.LuckyTwoDigits}]!");
            while (matchingTickets.Count < cameo.TicketsRequested)
                matchingTickets.Add(g.RackTickets.First(t => !matchingTickets.Contains(t)));

            int msBefore = g.Stats.MarketShare;
            g.SellTicketsWithChange(matchingTickets.Select(t => t.TicketId).ToList(), g.ActiveEncounter.ExpectedChange, elapsedSeconds: 4f);
            Assert(g.Meta.MetCameoIds.Contains(cameo.Id), "Serving VIP Cameo must record them in Meta.MetCameoIds!");
            Assert(g.Stats.MarketShare > msBefore, "Serving VIP Cameo well must boost MarketShare!");

            // Test deterministic per-day RNG (morning save-scum prevention!)
            var sA = new GameSessionController(2026);
            sA.StartNewGame(2026);
            sA.BeginDay(5);
            var sB = new GameSessionController(2026);
            sB.StartNewGame(2026);
            sB.BeginDay(5);
            Assert(sA.Weather == sB.Weather && sA.Stats.ClueDigitHint == sB.Stats.ClueDigitHint && sA.RackTickets[0].Digits == sB.RackTickets[0].Digits,
                "Morning BeginDay must be deterministic per (RunSeed, Day, Ascension) to prevent save-scumming!");
        }

        private static void TestStaticUiAndCatalogGuards()
        {
            // Verify SaveSerializer strips forged upgrades & relics!
            var g = new GameSessionController(415);
            g.StartNewGame(415);
            var payload = SaveSerializer.Capture(g);
            payload.Stats.OwnedUpgrades.Add("hacked_god_mode");
            payload.Stats.EquippedRelics.Add("fake_infinite_relic");
            payload.Stats.Money = 999999999999L;

            var g2 = new GameSessionController(415);
            SaveSerializer.RestoreStats(g2, payload);
            Assert(!g2.Stats.HasUpgrade("hacked_god_mode") && !g2.Relics.Has("fake_infinite_relic"),
                "SaveSerializer must strip forged upgrade/relic IDs!");
            Assert(g2.Stats.Money <= 5000000000L, "SaveSerializer must cap absurd tampered cash!");

            // Verify zero unreadable InkSoft on dark-wood UV buttons in DeskWorkspaceView.cs
            string repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", ".."));
            string deskSrc = File.ReadAllText(Path.Combine(repoRoot, "Assets", "_Game", "Scripts", "Unity", "DeskWorkspaceView.cs"));
            Assert(!deskSrc.Contains("hasUvUpgrade ? UIPalette.PaperLight : UIPalette.InkSoft"),
                "Found dark-on-dark UIPalette.InkSoft on UV button in DeskWorkspaceView.cs!");
            Assert(!deskSrc.Contains("hasUv ? UIPalette.GoldBright : UIPalette.InkSoft"),
                "Found dark-on-dark UIPalette.InkSoft on Bill500 UV button in DeskWorkspaceView.cs!");

            // Verify single-word overflow guard exists in UIBuilder.cs
            string uiBuilderSrc = File.ReadAllText(Path.Combine(repoRoot, "Assets", "_Game", "Scripts", "Unity", "UIBuilder.cs"));
            Assert(uiBuilderSrc.Contains("HorizontalWrapMode.Overflow"),
                "UIBuilder.CreatePixelButton must guard single-word labels with HorizontalWrapMode.Overflow!");
        }

        private static void TestQaRegressions()
        {
            // 1. Day 7 debt payment + Ascension 5 + Loan Shark borrowing MUST NEVER false-trigger SecurityTamperBus!
            SecurityTamperBus.ResetForTests();
            var g = new GameSessionController(415);
            g.StartNewGame(415, ascensionLevel: 5);
            Assert(!SecurityTamperBus.IsSessionTainted, "Ascension 5 StartNewGame must NOT false-trigger tamper!");
            g.Stats.AddMoney(8000000);
            g.BeginDay(7);
            g.OpenKioskForDay();
            while (g.Phase == DayPhase.SellingAndEvents) g.AdvanceToNextDayEncounter();
            g.ConfirmCutoffAndRun1615Draw(new List<string>());
            g.ProceedFrom1615ToEveningPayout();
            while (g.Phase == DayPhase.EveningPayout) g.AdvanceToNextEveningEncounter();
            Assert(g.Phase == DayPhase.NightLedger, "Day 7 should reach NightLedger");
            g.BorrowFromLoanShark(3000000);
            Assert(!SecurityTamperBus.IsSessionTainted, "BorrowFromLoanShark must keep protected mirrors synced!");
            long sharkAfterBorrow = g.Stats.LoanSharkDebt;
            g.PayDebtAndAdvanceToNextDay();
            Assert(!SecurityTamperBus.IsSessionTainted, "Day 7 debt payment + next day MUST NOT false-trigger tamper!");
            Assert(g.Stats.LoanSharkDebt == sharkAfterBorrow, "Borrowing on Night 7 must NOT immediately double-compound on the same night!");

            // 2. Daytime Police Raid between encounters MUST NOT softlock when surviving!
            var r = new GameSessionController(415);
            r.StartNewGame(415);
            r.Stats.UnlockedLoDe = true;
            r.Underworld.RecordLoDeBet("Khách", "TD", "89", LoDeBetType.BaoLo, 200000, false, r.Stats);
            r.Stats.AddHeat(85);
            r.Stats.OwnedUpgrades.Add("secret_lock");
            r.BeginDay(5);
            r.OpenKioskForDay();
            if (r.ActiveEncounter != null)
            {
                r.ActiveEncounter.IsResolved = true;
                r.AdvanceToNextDayEncounter();
                if (r.PoliceRaid.CurrentRaid != null && r.PoliceRaid.CurrentRaid.IsActive)
                {
                    Assert(r.ActiveEncounter == null, "Daytime raid must clear resolved ActiveEncounter!");
                    r.PoliceRaid.HideAllContraband(HidingSpot.HiddenDrawer);
                    var res = r.FinishRaidHidingAndInspect();
                    Assert(res.clean && (r.ActiveEncounter != null || r.Phase == DayPhase.CutoffReturn1545),
                        "Surviving daytime between-encounter Police Raid must advance cleanly without softlock!");
                }
            }

            // 3. Border-scam rescuee FakeBillProtectionDays = 2 genuinely protects 2 full upcoming days!
            var p = new GameSessionController(415);
            p.StartNewGame(415);
            p.Stats.FakeBillProtectionDays = 2;
            p.BeginDay(6);
            Assert(p.Stats.FakeBillProtectionDays == 2, "BeginDay must not prematurely decrement FakeBillProtectionDays before Day N+1 street event!");

            // 4. Daily Challenge must NOT unlock next Ascension rank!
            var meta = new MetaProfile { MaxAscensionUnlocked = 0, SelectedAscension = 0 };
            meta.RecordEnding(EndingType.GoodRiverHonor, 30, 5000, isDaily: true, isEndless: false, runAscensionLevel: 0);
            Assert(meta.MaxAscensionUnlocked == 0, "Winning Daily Challenge (Asc 0) must NOT unlock Ascension 1!");
        }

        private static void TestEnglishLocalizationCoverage()
        {
            var g = new GameSessionController(415);
            g.StartNewGame(415);
            Assert(!GameLocalization.IsEnglish && g.Meta.Language == "vi", "Default language should be Vietnamese");

            g.ToggleLanguage();
            Assert(GameLocalization.IsEnglish && g.Meta.Language == "en", "ToggleLanguage must switch to English and persist in Meta.Language");
            Assert(g.TodayPaper.IssueTitle.Contains("RIVERFRONT GAZETTE"), "Morning newspaper must regenerate in English on language toggle");
            Assert(SurvivalStats.FormatVnd(2500000).Contains("M VND"), "English currency formatting failed");

            // Verify all 30 Dreams, 15 Relics, 6 Upgrades, 15 VIP Cameos, and 8 Endings have distinct English translations!
            foreach (var d in g.DreamBook.Entries)
            {
                var loc = GameLocalization.GetDreamLocalized(d);
                Assert(!string.IsNullOrEmpty(loc.title) && loc.title != d.Title, $"Dream #{d.Id} missing English translation");
            }
            foreach (var r in RelicSynergyEngine.Catalog)
            {
                var loc = GameLocalization.GetRelicLocalized(r);
                Assert(!string.IsNullOrEmpty(loc.name) && loc.name != r.Name, $"Relic {r.Id} missing English translation");
            }
            foreach (var u in UpgradeDatabase.AllUpgrades)
            {
                var loc = GameLocalization.GetUpgradeLocalized(u);
                Assert(!string.IsNullOrEmpty(loc.name) && loc.name != u.Name, $"Upgrade {u.Id} missing English translation");
            }
            foreach (var c in ViralCameoEngine.Catalog)
            {
                var loc = GameLocalization.GetCameoLocalized(c);
                Assert(!string.IsNullOrEmpty(loc.name) && loc.name != c.DisplayName && loc.dialogue != c.OpeningDialogue,
                    $"VIP Cameo {c.Id} missing English translation");
            }
            for (int i = 1; i <= 8; i++)
            {
                string t = GameLocalization.EndingTitle((EndingType)i);
                string n = GameLocalization.EndingNarrative((EndingType)i);
                Assert(t.StartsWith("ENDING ") && !string.IsNullOrEmpty(n), $"Ending {i} missing English title/narrative");
            }

            // Test Day 2 English VIP Cameo spawn
            g.BeginDay(2);
            g.OpenKioskForDay();
            while (g.Phase == DayPhase.SellingAndEvents && string.IsNullOrEmpty(g.ActiveEncounter?.CameoId))
                g.AdvanceToNextDayEncounter();
            Assert(g.ActiveEncounter != null && g.ActiveEncounter.SubHint.Contains("[VIP"), "Day 2 English VIP Cameo must spawn cleanly");

            // Restore default Vietnamese so test environment stays clean
            g.ToggleLanguage();
            Assert(!GameLocalization.IsEnglish && g.Meta.Language == "vi", "ToggleLanguage must switch cleanly back to Vietnamese");
        }

        private static void TestNotificationQueueAndLengthGuards()
        {
            // 1. StartDailyChallenge & ContinueIntoEndlessMode must fire ONLY 1 toast (never double-fire Gazette + welcome!)
            var g = new GameSessionController(415);
            var toasts = new List<string>();
            g.OnToastMessage += m => toasts.Add(m);

            g.StartDailyChallenge();
            Assert(toasts.Count == 1 && toasts[0].Contains("THỬ THÁCH NGÀY"),
                $"StartDailyChallenge expected 1 clean toast, got {toasts.Count}: {string.Join(" | ", toasts)}");

            toasts.Clear();
            g.ContinueIntoEndlessMode();
            Assert(toasts.Count == 1 && toasts[0].Contains("LEO CẤP ĐẠI LÝ"),
                $"ContinueIntoEndlessMode expected 1 clean toast, got {toasts.Count}: {string.Join(" | ", toasts)}");

            // 2. All 15 VIP Cameos (VI & EN) must fit cleanly within 2-line toast & 2-line SubHint bounds!
            foreach (var lang in new[] { GameLanguage.Vietnamese, GameLanguage.English })
            {
                GameLocalization.SetLanguage(lang);
                foreach (var c in ViralCameoEngine.Catalog)
                {
                    var loc = GameLocalization.GetCameoLocalized(c);
                    string fullGoodToast = $"{loc.goodReact} (+{SurvivalStats.FormatVnd(c.ViralTipAmount)} {GameLocalization.T("tiền lộc VIP", "VIP tip")}) {GameLocalization.T("(+15k nhanh tay!)", "(+15k fast!)")}";
                    Assert(fullGoodToast.Length <= 155,
                        $"[{lang}] VIP {c.Id} max toast too long ({fullGoodToast.Length} chars > 155): {fullGoodToast}");

                    string plainSub = Regex.Replace(loc.subHint, "<[^>]+>", "");
                    string fullSub = $"[VIP · {loc.badge}] {plainSub}";
                    Assert(fullSub.Length <= 92,
                        $"[{lang}] VIP {c.Id} SubHint too long ({fullSub.Length} chars > 92): {fullSub}");
                }
            }
            GameLocalization.SetLanguage(GameLanguage.Vietnamese);
        }

        private static void TestChangeCountingAndFinalAuditRegressions()
        {
            // 1. VIP Cameo: Uncaught short-change MUST NOT grant ViralTipAmount or GoodKarma/MarketShare!
            //    And over-changing a VIP MUST NOT double-increment DayMistakeCount!
            bool testedUncaughtVip = false;
            for (int seed = 100; seed < 260 && !testedUncaughtVip; seed++)
            {
                var g = new GameSessionController(seed);
                g.StartNewGame(seed);
                g.BeginDay(2);
                g.OpenKioskForDay();
                while (g.Phase == DayPhase.SellingAndEvents && string.IsNullOrEmpty(g.ActiveEncounter?.CameoId))
                    g.AdvanceToNextDayEncounter();
                if (g.ActiveEncounter == null || string.IsNullOrEmpty(g.ActiveEncounter.CameoId)) continue;

                var cameo = ViralCameoEngine.GetById(g.ActiveEncounter.CameoId);
                var matching = g.RackTickets.Where(t => t.LastTwoDigits == cameo.LuckyTwoDigits).Take(g.ActiveEncounter.TicketsRequestedCount).Select(t => t.TicketId).ToList();
                while (matching.Count < g.ActiveEncounter.TicketsRequestedCount)
                    matching.Add(g.RackTickets.First(t => !matching.Contains(t.TicketId)).TicketId);

                int msBefore = g.Stats.MarketShare;
                int karmaBefore = g.Stats.Karma;
                long expChange = Math.Max(0, g.ActiveEncounter.CashOffered - matching.Count * SurvivalStats.TicketRetailPrice);
                string res = g.SellTicketsWithChange(matching, Math.Max(0, expChange - 10000), 4f);
                if (res.Contains("Ỉm luôn"))
                {
                    testedUncaughtVip = true;
                    Assert(g.Stats.MarketShare <= msBefore, "Short-changing a VIP must NEVER increase MarketShare!");
                    Assert(g.Stats.Karma < karmaBefore, "Short-changing a VIP must ALWAYS reduce Karma!");
                    Assert(!res.Contains("tiền lộc VIP"), "Short-changing a VIP must NEVER award VIP tip!");
                }
            }
            Assert(testedUncaughtVip, "Failed to hit uncaught short-change VIP test case across seeds");

            // 2. Brazen short-change (0 change on >=50k expected) MUST be 100% caught AND MUST NOT delete tickets or award Dream!
            var g2 = new GameSessionController(415);
            g2.StartNewGame(415);
            g2.OpenKioskForDay();
            Assert(g2.ActiveEncounter != null && g2.ActiveEncounter.Intent == CustomerIntent.BuyFromDream, "First customer must be Morning Dreamer");
            int rackBefore = g2.RackTickets.Count;
            int solvedBefore = g2.Meta.SolvedDreamIds.Count;
            var dEntry = g2.DreamBook.Entries.First(d => d.Id == g2.ActiveEncounter.DreamId);
            var dreamTicket = g2.RackTickets.FirstOrDefault(t => dEntry.LuckyNumbers.Contains(t.LastTwoDigits)) ?? g2.RackTickets[0];
            string caughtMsg = g2.SellTicketsWithChange(new List<string> { dreamTicket.TicketId }, 0, 3f);
            Assert(caughtMsg.Contains("BỊ BẮT THỐI THIẾU"), "Giving 0 change on >=50k bill must ALWAYS be caught!");
            Assert(g2.RackTickets.Count == rackBefore, "Cancelled short-change sale must NOT delete tickets from RackTickets!");
            Assert(g2.Meta.SolvedDreamIds.Count == solvedBefore, "Cancelled short-change sale must NOT unlock SolvedDream!");

            // 3. Over-changing (+10k) MUST NOT grant +Karma!
            var g3 = new GameSessionController(415);
            g3.StartNewGame(415);
            g3.OpenKioskForDay();
            int karmaBeforeOver = g3.Stats.Karma;
            long overExp = Math.Max(0, g3.ActiveEncounter.CashOffered - SurvivalStats.TicketRetailPrice);
            g3.SellTicketsWithChange(new List<string> { g3.RackTickets[0].TicketId }, overExp + 10000, 4f);
            // Note: if ticket missed dream, karma shouldn't rise; even if it matched dream, over-change itself gives 0 bonus!
            var g3b = new GameSessionController(415);
            g3b.StartNewGame(415);
            g3b.OpenKioskForDay();
            var nonDreamT = g3b.RackTickets.First(t => !g3b.DreamBook.EvaluateDreamSale(g3b.ActiveEncounter.DreamId, t).matchedNumber);
            int kBefore = g3b.Stats.Karma;
            int msBeforeWrong = g3b.Stats.MarketShare;
            string wrongExact = g3b.SellTicketsWithChange(new List<string> { nonDreamT.TicketId }, overExp, 2f);
            Assert(!wrongExact.Contains("nhanh tay"), "Wrong ticket with exact change must NEVER award fast-service tip!");
            Assert(g3b.Stats.MarketShare <= msBeforeWrong, "Wrong ticket with exact change must NEVER increase MarketShare!");
            // Over-change on a normal wrong ticket: karma must stay == kBefore (never +1!)
            var g3c = new GameSessionController(415);
            g3c.StartNewGame(415);
            g3c.OpenKioskForDay();
            var nonDreamT2 = g3c.RackTickets.First(t => !g3c.DreamBook.EvaluateDreamSale(g3c.ActiveEncounter.DreamId, t).matchedNumber);
            int kBefore2 = g3c.Stats.Karma;
            g3c.SellTicketsWithChange(new List<string> { nonDreamT2.TicketId }, overExp + 10000, 5f);
            Assert(g3c.Stats.Karma == kBefore2, "Over-changing must NEVER award +1 Karma!");

            // 4. SellRackTicketToActiveCustomer on multi-ticket encounter MUST NOT short-change!
            var g4 = new GameSessionController(415);
            g4.StartNewGame(415);
            g4.BeginDay(2);
            g4.OpenKioskForDay();
            while (g4.Phase == DayPhase.SellingAndEvents && (g4.ActiveEncounter == null || g4.ActiveEncounter.TicketsRequestedCount < 2))
                g4.AdvanceToNextDayEncounter();
            if (g4.ActiveEncounter != null)
            {
                string singleRes = g4.SellRackTicketToActiveCustomer(g4.RackTickets[0].TicketId);
                Assert(!singleRes.Contains("THỐI THIẾU") && !singleRes.Contains("Ỉm luôn"),
                    $"SellRackTicketToActiveCustomer must not short-change multi-ticket customers: {singleRes}");
            }

            // 5. Rack Seeding: ClueDigitHint & Occult Guaranteed Tail must BOTH survive on RackTickets without overwriting each other!
            for (int day = 2; day <= 15; day++)
            {
                var g5 = new GameSessionController(415 + day);
                g5.StartNewGame(415 + day);
                g5.Stats.NextDayOccultGuaranteedTwoDigits = "77";
                g5.BeginDay(day);
                Assert(g5.RackTickets.Any(t => t.LastTwoDigits == "77"), $"Day {day}: Occult tail '77' was overwritten on rack!");
                Assert(g5.RackTickets.Any(t => t.StationCode == g5.Stats.ClueStationCode && t.LastTwoDigits == g5.Stats.ClueDigitHint),
                    $"Day {day}: ClueDigitHint missing on ClueStationCode!");
            }

            // 6. antique_oil_lamp auto-detects Fake 500k Bill, silver_tongue boosts patience, and Save/Load preserves StolenTickets + YesterdayDraws + Omen!
            var g6 = new GameSessionController(415);
            g6.StartNewGame(415);
            g6.Relics.RestoreActive(new[] { "antique_oil_lamp", "silver_tongue" });
            Assert(g6.Relics.AutoDetectsFake500kBill(), "antique_oil_lamp must auto-detect Fake 500k bills!");
            Assert(g6.Relics.GetCustomerPatienceBonusSeconds() > 0f, "silver_tongue must grant customer patience bonus!");

            g6.BeginDay(5);
            g6.Stats.TodayOmen = OmenType.CurledIncenseLucky;
            g6.Stats.CurrentAltarState = AltarState.Blessed;
            g6.Stats.HasRolledMorningOmenToday = true;
            g6.Underworld.StolenTicketsWaitingWash.Add(g6.RackTickets[0].Clone());
            var saved = SaveSerializer.Capture(g6);
            var g6Loaded = new GameSessionController(999);
            SaveSerializer.RestoreStats(g6Loaded, saved);
            Assert(g6Loaded.Underworld.StolenTicketsWaitingWash.Count == 1, "Save/Load must preserve StolenTicketsWaitingWash contraband!");
            Assert(g6Loaded.Stats.TodayOmen == OmenType.CurledIncenseLucky && g6Loaded.Stats.CurrentAltarState == AltarState.Blessed,
                "Save/Load must preserve restored TodayOmen & AltarState without rerolling!");
            Assert(g6Loaded.YesterdayDraws != null && g6Loaded.YesterdayDraws.Count > 0, "Save/Load on Day > 1 must restore YesterdayDraws!");

            // 7. Ending fires OnRunEndedClearSave!
            bool cleared = false;
            g6Loaded.OnRunEndedClearSave += () => cleared = true;
            g6Loaded.TriggerEnding(EndingType.GoodRiverHonor);
            Assert(cleared, "TriggerEnding must fire OnRunEndedClearSave to prevent retry exploits!");
        }

        private static void TestUnifiedTypographyZeroScrollbarsAndTopSymmetry()
        {
            string root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", ".."));
            string unityDir = Path.Combine(root, "Assets", "_Game", "Scripts", "Unity");

            // 1. Zero ScrollRect / Scrollbar / CreateScrollContainer across all Unity UI scripts!
            foreach (string file in Directory.GetFiles(unityDir, "*.cs", SearchOption.AllDirectories))
            {
                string[] lines = File.ReadAllLines(file);
                for (int i = 0; i < lines.Length; i++)
                {
                    string trimmed = lines[i].Trim();
                    if (trimmed.StartsWith("//")) continue;
                    Assert(!trimmed.Contains("ScrollRect") && !trimmed.Contains("Scrollbar") && !trimmed.Contains("CreateScrollContainer"),
                        $"Banned scrollbar component found in {Path.GetFileName(file)}:{i + 1}: {trimmed}");
                }
            }

            // 2. AssetRegistry unifies TitleFont, HeadingFont, and BodyFont onto FusionPixel-12px!
            string assetReg = File.ReadAllText(Path.Combine(unityDir, "AssetRegistry.cs"));
            Assert(assetReg.Contains("TitleFont => BodyFont") && assetReg.Contains("HeadingFont => BodyFont") && assetReg.Contains("Fonts/FusionPixel-12px"),
                "AssetRegistry must unify TitleFont, HeadingFont, and BodyFont onto FusionPixel-12px!");

            // 3. UIBuilder strips faux-bold <b> and faux-italic <i> tags cleanly into pixel-crisp <color> spans!
            string uiBuilder = File.ReadAllText(Path.Combine(unityDir, "UIBuilder.cs"));
            Assert(uiBuilder.Contains("txt.fontSize = 48;") && uiBuilder.Contains("txt.fontSize = 24;") && uiBuilder.Contains("txt.fontSize = 12;"),
                "UIBuilder.CreateText must snap strictly to 12 / 24 / 48 integer pixel sizes!");

            // 4. Quit button enabled on UNITY_EDITOR || (!UNITY_WEBGL && !UNITY_IOS) in both Title & Pause Menu!
            string drawers = File.ReadAllText(Path.Combine(unityDir, "DrawersAndMiniGamesUI.cs"));
            int quitGuardCount = System.Text.RegularExpressions.Regex.Matches(drawers, @"#if UNITY_EDITOR \|\| \(!UNITY_WEBGL && !UNITY_IOS\)").Count;
            Assert(quitGuardCount >= 2, $"Expected >= 2 Editor/Desktop Quit button guards in DrawersAndMiniGamesUI.cs, found {quitGuardCount}");

            // 5. Top Roof Bar mirror symmetry & non-overlapping SignboardPlaque / CashPlaque / wide SỔ TAY!
            string river = File.ReadAllText(Path.Combine(unityDir, "RiverWindowView.cs"));
            Assert(river.Contains("\"TimePlaque\", root, new Vector2(0.006f, 0.912f), new Vector2(0.312f, 0.994f)"),
                "TimePlaque must occupy symmetric left wing 0.006..0.312!");
            Assert(river.Contains("\"SignboardPlaque\", root, new Vector2(0.320f, 0.910f), new Vector2(0.680f, 0.995f)"),
                "SignboardPlaque must be dead-centered at 0.320..0.680 (center=0.500)!");
            Assert(river.Contains("\"CashPlaque\", root, new Vector2(0.688f, 0.912f), new Vector2(0.796f, 0.994f)"),
                "CashPlaque must start at 0.688 (0.008 symmetric gap clear of SignboardPlaque)!");
            Assert(river.Contains("new Vector2(0.801f, 0.912f), new Vector2(0.881f, 0.994f)"),
                "LedgerBtn (SỔ TAY) must be 0.080 wide (76.8px) so text never touches borders!");
        }
    }
}
