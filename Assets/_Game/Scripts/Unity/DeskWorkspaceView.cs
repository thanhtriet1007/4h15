using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Game4h15.Domain;

namespace Game4h15.Unity
{
    public class DeskWorkspaceView : MonoBehaviour
    {
        private RectTransform _workspaceRoot;
        private GameSessionController _session;
        private AudioController _audio;
        private Action _onOpenDreamBook;
        private Action _onOpenResults;
        private Action _onOpenAltar;
        private Action<TicketData, PrizeMatchResult> _onStartTicketSwap;

        private readonly HashSet<string> _selectedHeldIds = new HashSet<string>();
        private bool _magnifierActive;
        private bool _uvLampActive;
        private Text _inspectReadoutText;
        private Image _uvOverlayImg;
        private Image _tamperOverlayImg;
        private Image _ghostMoneyOverlayImg;
        private Image _draggableLensImg;

        // Interactive 500k Bill UV Inspection & Snatch Thief Reflex state
        private bool _billUvChecked;
        private Image _bill500kImg;
        private Text _bill500kReadout;
        private bool _thiefReflexActive;
        private float _thiefTimer;
        private float _thiefMaxTime;
        private RectTransform _thiefHandRt;
        private Text _thiefTimerText;

        public void Build(
            Transform root,
            GameSessionController session,
            AudioController audio,
            Action onOpenDreamBook,
            Action onOpenResults,
            Action onOpenAltar,
            Action<TicketData, PrizeMatchResult> onStartTicketSwap)
        {
            _session = session;
            _audio = audio;
            _onOpenDreamBook = onOpenDreamBook;
            _onOpenResults = onOpenResults;
            _onOpenAltar = onOpenAltar;
            _onStartTicketSwap = onStartTicketSwap;

            // Middle Wooden Counter (13%..50%)
            var counterBg = UIBuilder.CreatePanel("WoodenCounter", root, new Vector2(0f, 0.13f), new Vector2(1f, 0.50f), UIPalette.WoodMid);
            var topBevel = UIBuilder.CreatePanel("CounterBevel", counterBg.transform, new Vector2(0f, 0.95f), Vector2.one, UIPalette.WoodLight);
            topBevel.raycastTarget = false;

            _workspaceRoot = UIBuilder.CreateRect("WorkspaceContent", counterBg.transform, new Vector2(0.015f, 0.04f), new Vector2(0.985f, 0.93f), Vector2.zero, Vector2.zero);
        }

        public void Refresh()
        {
            if (_session == null || _workspaceRoot == null) return;
            _thiefReflexActive = false;
            ClearChildren(_workspaceRoot);

            switch (_session.Phase)
            {
                case DayPhase.MorningPrep:
                    BuildMorningPrepView();
                    break;
                case DayPhase.SellingAndEvents:
                    BuildActiveEncounterView();
                    break;
                case DayPhase.CutoffReturn1545:
                    BuildCutoff1545View();
                    break;
                case DayPhase.EveningPayout:
                    BuildActiveEncounterView();
                    break;
                default:
                    UIBuilder.CreateText("IdleMsg", _workspaceRoot, "Đang xử lý sự kiện trên màn hình...", 20, UIPalette.Paper, TextAnchor.MiddleCenter);
                    break;
            }
        }

        private void BuildMorningPrepView()
        {
            // Left: Morning Newspaper (Tin Xóm Sông) reacting to yesterday's choices + Weekly Modifier!
            var paper = _session.TodayPaper;
            var left = UIBuilder.CreatePanel("MorningPaperCard", _workspaceRoot, new Vector2(0.0f, 0.04f), new Vector2(0.62f, 0.96f), UIPalette.Paper);
            var pOut = left.gameObject.AddComponent<Outline>();
            pOut.effectColor = UIPalette.LacquerRed;
            pOut.effectDistance = new Vector2(2f, -2f);

            var stations = _session.Lottery.GetStationsForDay(_session.Stats.CurrentDay);
            string stLine = string.Join(" · ", stations.ConvertAll(s => $"<b>{s.DisplayName} ({s.Code})</b>"));
            string modLine = _session.ActiveWeeklyModifier != WeeklyModifierType.None
                ? $"\n<color=#B02026><b>⚠ LUẬT TUẦN: {MorningNewspaperEngine.GetModifierLabel(_session.ActiveWeeklyModifier)}</b></color>"
                : "";
            string occultHint = string.IsNullOrEmpty(_session.Stats.TodayOccultGuaranteedTwoDigits)
                ? ""
                : $"\n<color=#0E6B52><b>★ LỘC ÂM BÁO TRƯỚC: Đặc Biệt hôm nay về đuôi [{_session.Stats.TodayOccultGuaranteedTwoDigits}]!</b></color>";
            int nextDue = _session.Stats.GetNextDebtDueDay();
            string dueWarn = nextDue > 0
                ? $" | Mốc nợ Ngày {nextDue}: <b>{SurvivalStats.FormatVnd(_session.Stats.GetWeeklyDebtInstallmentForDay(nextDue))}</b>"
                : "";

            string paperTxt = paper != null
                ? $"<color=#B02026><b>{paper.IssueTitle} — {paper.LeadHeadline}</b></color>{modLine}\n" +
                  $"• <i>{paper.ConsequenceBlurb}</i>\n" +
                  $"• <b>Gợi ý hôm nay:</b> {paper.TodayForecastHint}\n" +
                  $"• <b>3 Đài 16:15:</b> {stLine}{dueWarn}{occultHint}"
                : $"3 Đài hôm nay: {stLine}";

            UIBuilder.CreateText("MorningInfo", left.transform, paperTxt, 14, UIPalette.Ink, TextAnchor.UpperLeft);

            // Right morning ritual buttons
            var right = UIBuilder.CreateRect("MorningActions", _workspaceRoot, new Vector2(0.64f, 0.04f), new Vector2(1f, 0.96f), Vector2.zero, Vector2.zero);
            UIBuilder.CreateButton("TearCalBtn", right,
                _session.Stats.HasTornCalendarToday ? "✓ ĐÃ XÉ LỊCH HÔM NAY" : "1. XÉ TỜ LỊCH BLOC ĐỎ",
                _session.Stats.HasTornCalendarToday ? UIPalette.WoodMid : UIPalette.LacquerRed,
                UIPalette.GoldBright, () => { _audio?.PlaySfx("sfx_calendar_tear"); _session.TearCalendar(); },
                16, new Vector2(0f, 0.68f), new Vector2(1f, 0.98f));

            UIBuilder.CreateButton("LightIncenseBtn", right,
                _session.Stats.HasOfferedIncenseToday ? "✓ ĐÃ THẮP NHANG ÔNG ĐỊA" : "2. THẮP NHANG XIN ĐIỀM ÔNG ĐỊA",
                _session.Stats.HasOfferedIncenseToday ? UIPalette.WoodMid : UIPalette.Gold,
                _session.Stats.HasOfferedIncenseToday ? UIPalette.Paper : UIPalette.Ink,
                () => { _audio?.PlaySfx("sfx_match_incense"); _session.PerformAltarOffering("incense"); },
                16, new Vector2(0f, 0.35f), new Vector2(1f, 0.64f));

            UIBuilder.CreateButton("OpenShopBtn", right, "MỞ SẠP ĐÓN KHÁCH (08:00) ▶",
                UIPalette.SafeGreen, Color.white,
                () => { _audio?.PlaySfx("sfx_drawer_open"); _selectedHeldIds.Clear(); _session.OpenKioskForDay(); },
                19, new Vector2(0f, 0.0f), new Vector2(1f, 0.31f));
        }

        private void BuildActiveEncounterView()
        {
            var enc = _session.ActiveEncounter;
            if (enc == null) return;

            switch (enc.Intent)
            {
                case CustomerIntent.BuyNormalTicket:
                case CustomerIntent.BuyFromDream:
                    BuildTicketSellingRack(enc);
                    break;
                case CustomerIntent.SellerConsignment:
                    BuildSellerMoralChoices(enc);
                    break;
                case CustomerIntent.AskLoDeBet:
                case CustomerIntent.UndercoverCopTrap:
                    BuildLoDeDecisionDesk(enc);
                    break;
                case CustomerIntent.CounterfeitRecruiter:
                    BuildCounterfeitRecruitmentDesk();
                    break;
                case CustomerIntent.ClaimPrizeLegit:
                case CustomerIntent.ClaimPrizeTampered:
                case CustomerIntent.ClaimBigPrizeBlind:
                    BuildPrizeInspectionDesk(enc);
                    break;
                case CustomerIntent.GhostBoatCustomer:
                    BuildGhostBoatDesk(enc);
                    break;
                case CustomerIntent.StoryOrStreetEvent:
                    BuildStoryOrStreetEventDesk(enc);
                    break;
            }
        }

        private void BuildStoryOrStreetEventDesk(CustomerEncounter enc)
        {
            var ev = enc.StreetEvent;
            if (ev == null) return;

            // Special tactile Event 1: Fake 500k Bill UV Inspection!
            if (ev.Kind == StreetEventKind.FakeBill500kScam)
            {
                _billUvChecked = _session.Relics.AutoDetectsCounterfeitAndFakeBill();
                var left = UIBuilder.CreatePanel("BillInspectBox", _workspaceRoot, new Vector2(0.01f, 0.06f), new Vector2(0.46f, 0.96f), UIPalette.WoodDark);
                string initSprite = (_billUvChecked && ev.BillIsFake500k) ? "Sprites/Props/money_500k_fake" : "Sprites/Props/money_500k_real";
                _bill500kImg = UIBuilder.CreatePanel("BillImg", left.transform, new Vector2(0.06f, 0.30f), new Vector2(0.94f, 0.92f), Color.white, initSprite);
                _bill500kImg.preserveAspect = true;

                UIBuilder.CreateButton("UVBillBtn", left.transform, "CHIẾU ĐÈN UV SOI TỜ 500.000đ", UIPalette.UVPurple, Color.white, () =>
                {
                    _audio?.PlaySfx("sfx_ui_click");
                    _billUvChecked = true;
                    _bill500kImg.sprite = AssetRegistry.LoadSprite(ev.BillIsFake500k ? "Sprites/Props/money_500k_fake" : "Sprites/Props/money_500k_real");
                    if (_bill500kReadout != null)
                        _bill500kReadout.text = ev.BillIsFake500k
                            ? "<color=#FF4444><b>[ĐÈN UV] TIỀN GIẢ 100%!! Không có dây bảo hiểm vàng, cửa sổ polymer đục ngầu!</b></color>"
                            : "<color=#88EE99><b>[ĐÈN UV] TIỀN POLYMER THẬT! Dây bảo hiểm phát sáng rõ nét!</b></color>";
                }, 15, new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.26f));

                var right = UIBuilder.CreatePanel("BillActions", _workspaceRoot, new Vector2(0.48f, 0.06f), new Vector2(0.99f, 0.96f), UIPalette.WoodDark);
                string autoMsg = _billUvChecked
                    ? (ev.BillIsFake500k ? "<color=#FF4444><b>[Kính Lúp Ba Tầng] PHÁT HIỆN NGAY TỜ 500K GIẢ!</b></color>" : "<color=#88EE99><b>[Kính Lúp Ba Tầng] Tờ 500k thật!</b></color>")
                    : "Khách giục thối gấp 400.000đ! Hãy chiếu Đèn UV bên trái kiểm tra kỹ tờ 500k trước khi quyết định!";
                _bill500kReadout = UIBuilder.CreateText("BillReadout", right.transform, autoMsg, 15, UIPalette.PaperLight, TextAnchor.UpperLeft, false, new Vector2(0.03f, 0.64f), new Vector2(0.97f, 0.96f));

                UIBuilder.CreateButton("BOpt0", right.transform, ev.OptionALabel, UIPalette.SafeGreen, Color.white, () => { _audio?.PlaySfx("sfx_money_clink"); _session.ResolveStoryOrStreetEvent(0); }, 14, new Vector2(0.03f, 0.42f), new Vector2(0.97f, 0.62f));
                UIBuilder.CreateButton("BOpt1", right.transform, ev.OptionBLabel, UIPalette.Gold, UIPalette.Ink, () => { _audio?.PlaySfx("sfx_stamp_reject"); _session.ResolveStoryOrStreetEvent(1); }, 14, new Vector2(0.03f, 0.22f), new Vector2(0.97f, 0.40f));
                UIBuilder.CreateButton("BOpt2", right.transform, ev.OptionCLabel, UIPalette.LacquerRed, UIPalette.GoldBright, () => { _audio?.PlaySfx("sfx_police_siren"); _session.ResolveStoryOrStreetEvent(2); }, 14, new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.20f));
                return;
            }

            // Special tactile Event 2: Snatch Thief 2.2s Reflex Mini-Game!
            if (ev.Kind == StreetEventKind.SnatchThiefDistraction)
            {
                _thiefReflexActive = true;
                _thiefMaxTime = 2.4f + _session.Relics.GetReactionBonusSeconds();
                _thiefTimer = _thiefMaxTime;

                var box = UIBuilder.CreatePanel("ThiefBox", _workspaceRoot, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), UIPalette.LacquerDark);
                var outl = box.gameObject.AddComponent<Outline>();
                outl.effectColor = UIPalette.DangerRed;
                outl.effectDistance = new Vector2(3f, -3f);

                var hand = UIBuilder.CreatePanel("ThiefHand", box.transform, new Vector2(0.05f, 0.24f), new Vector2(0.28f, 0.86f), Color.white, "Sprites/Props/thief_hand");
                hand.preserveAspect = true;
                _thiefHandRt = hand.rectTransform;

                _thiefTimerText = UIBuilder.CreateText("ThiefClock", box.transform,
                    $"<color=#FFE47A><b>CƯỚP GIẬT MÓC XẤP VÉ!</b></color>\nBẤM CHỤP TAY KẺ TRỘM TRONG <b>{_thiefTimer:0.0}s</b>!",
                    22, Color.white, TextAnchor.MiddleCenter, true, new Vector2(0.30f, 0.50f), new Vector2(0.96f, 0.94f));

                UIBuilder.CreateButton("GrabThiefBtn", box.transform, "CHỤP CỨNG TAY KẺ TRỘM NGAY!!", UIPalette.DangerRed, UIPalette.GoldBright, () =>
                {
                    _thiefReflexActive = false;
                    _audio?.PlaySfx("sfx_drawer_slam");
                    _session.ResolveStoryOrStreetEvent(0, reflexSuccess: true);
                }, 22, new Vector2(0.30f, 0.10f), new Vector2(0.94f, 0.46f));
                return;
            }

            // General Story Arc / Street Event Choices with Contextual Prop Icon
            var card = UIBuilder.CreatePanel("StoryEventCard", _workspaceRoot, new Vector2(0.02f, 0.04f), new Vector2(0.98f, 0.96f), UIPalette.WoodDark);
            string propSprite = ev.Kind == StreetEventKind.PawnWeddingRingOffer || ev.Kind == StreetEventKind.PawnRingWifeCrying
                ? "Sprites/Props/wedding_ring"
                : (ev.Kind == StreetEventKind.RiverSpiritOldTicket || ev.Kind == StreetEventKind.RiverSpiritFinalVow ? "Sprites/Props/altar_cursed" : "Sprites/Props/newspaper_morning");

            var icon = UIBuilder.CreatePanel("EvProp", card.transform, new Vector2(0.02f, 0.18f), new Vector2(0.18f, 0.84f), Color.white, propSprite);
            icon.preserveAspect = true;

            UIBuilder.CreateText("EvTitle", card.transform, $"<color=#FFE47A><b>{ev.Title}</b></color>", 18, UIPalette.GoldBright, TextAnchor.UpperLeft, true, new Vector2(0.20f, 0.76f), new Vector2(0.98f, 0.96f));

            var btnArea = UIBuilder.CreateRect("EvButtons", card.transform, new Vector2(0.20f, 0.06f), new Vector2(0.98f, 0.74f), Vector2.zero, Vector2.zero);
            var vlg = btnArea.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = true;

            if (!string.IsNullOrEmpty(ev.OptionALabel))
                UIBuilder.CreateButton("OptA", btnArea, ev.OptionALabel, UIPalette.SafeGreen, Color.white, () => { _audio?.PlaySfx("sfx_ui_click"); _session.ResolveStoryOrStreetEvent(0); }, 15);
            if (!string.IsNullOrEmpty(ev.OptionBLabel))
                UIBuilder.CreateButton("OptB", btnArea, ev.OptionBLabel, UIPalette.LacquerRed, UIPalette.GoldBright, () => { _audio?.PlaySfx("sfx_ui_click"); _session.ResolveStoryOrStreetEvent(1); }, 15);
            if (!string.IsNullOrEmpty(ev.OptionCLabel))
                UIBuilder.CreateButton("OptC", btnArea, ev.OptionCLabel, UIPalette.WoodMid, UIPalette.PaperLight, () => { _audio?.PlaySfx("sfx_ui_click"); _session.ResolveStoryOrStreetEvent(2); }, 15);
        }

        private void Update()
        {
            if (_thiefReflexActive)
            {
                _thiefTimer -= Time.unscaledDeltaTime;
                float prog = 1f - Mathf.Clamp01(_thiefTimer / Mathf.Max(0.1f, _thiefMaxTime));
                if (_thiefHandRt != null)
                {
                    float x = Mathf.Clamp(0.04f + prog * 0.20f, 0.04f, 0.25f);
                    _thiefHandRt.anchorMin = new Vector2(x, 0.24f);
                    _thiefHandRt.anchorMax = new Vector2(x + 0.22f, 0.86f);
                }
                if (_thiefTimerText != null)
                    _thiefTimerText.text = $"<color=#FFE47A><b>CƯỚP GIẬT MÓC XẤP VÉ!</b></color>\nBẤM CHỤP TAY KẺ TRỘM TRONG <b>{Mathf.Max(0f, _thiefTimer):0.0}s</b>!";
                if (_thiefTimer <= 0f)
                {
                    _thiefReflexActive = false;
                    _audio?.PlaySfx("sfx_lose_thud");
                    _session.ResolveStoryOrStreetEvent(0, reflexSuccess: false);
                }
            }
        }

        private void BuildTicketSellingRack(CustomerEncounter enc)
        {
            // Left helper card
            var left = UIBuilder.CreatePanel("SellGuide", _workspaceRoot, new Vector2(0f, 0.02f), new Vector2(0.24f, 0.98f), UIPalette.WoodDark);
            string title = enc.Intent == CustomerIntent.BuyFromDream ? "GIẢI MỘNG SỔ MƠ" : "CHỌN VÉ BÁN LẺ";
            UIBuilder.CreateText("Title", left.transform, $"<b>{title}</b>\nChạm 1 tờ vé trên tủ kính bên phải để bán cho khách.", 15, UIPalette.GoldBright, TextAnchor.UpperLeft, false, new Vector2(0.02f, 0.38f), new Vector2(0.98f, 0.96f));
            UIBuilder.CreateButton("OpenDreamBtn", left.transform, "MỞ SỔ MƠ TRA SỐ", UIPalette.LacquerRed, UIPalette.GoldBright,
                () => { _audio?.PlaySfx("sfx_paper_slide"); _onOpenDreamBook?.Invoke(); }, 15, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.34f));

            // Right grid of available rack tickets (show up to 9 clearly clickable pixel tickets!)
            var gridRt = UIBuilder.CreateRect("TicketRackGrid", _workspaceRoot, new Vector2(0.25f, 0.02f), new Vector2(1f, 0.98f), Vector2.zero, Vector2.zero);
            var glg = gridRt.gameObject.AddComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(280f, 74f);
            glg.spacing = new Vector2(10f, 8f);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 3;

            int shown = 0;
            foreach (var ticket in _session.RackTickets)
            {
                if (shown >= 9) break;
                shown++;
                CreateTicketCardButton(gridRt, ticket, false, () =>
                {
                    _audio?.PlaySfx("sfx_money_clink");
                    _session.SellRackTicketToActiveCustomer(ticket.TicketId);
                });
            }
        }

        private void BuildSellerMoralChoices(CustomerEncounter enc)
        {
            var seller = _session.Sellers.GetById(enc.SellerId);
            string info = seller != null
                ? $"<b>{seller.Name}</b> (Trung thành: {seller.Loyalty}/100)\nNhận sáng: {seller.ConsignedToday} tờ · Ế: {seller.UnsoldToday} tờ · Đã bán: {seller.ConsignedToday - seller.UnsoldToday} tờ"
                : "Chốt vé người bán dạo";
            UIBuilder.CreateText("SellerInfo", _workspaceRoot, info, 17, UIPalette.GoldBright, TextAnchor.UpperCenter, true, new Vector2(0f, 0.72f), new Vector2(1f, 0.99f));

            // Row of 5 Gritty Real-Life Moral Choices!
            var row = UIBuilder.CreateRect("ChoiceRow", _workspaceRoot, new Vector2(0f, 0.04f), new Vector2(1f, 0.70f), Vector2.zero, Vector2.zero);
            var hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            UIBuilder.CreateButton("FairBtn", row, "TRẢ SÒNG PHẲNG\n& NHẬN VÉ Ế\n<size=13>(+Karma, +Trung thành)</size>",
                UIPalette.SafeGreen, Color.white, () => { _audio?.PlaySfx("sfx_money_clink"); _session.ResolveSellerEncounter(SellerSettlementChoice.PayFairAndAcceptUnsold); }, 15);

            UIBuilder.CreateButton("CutBtn", row, "CẮT XÉN\nHOA HỒNG\n<size=13>(+Tiền nhẹ, -7 Karma)</size>",
                UIPalette.Gold, UIPalette.Ink, () => { _audio?.PlaySfx("sfx_money_clink"); _session.ResolveSellerEncounter(SellerSettlementChoice.CutCommission); }, 15);

            UIBuilder.CreateButton("ForceBtn", row, "ÉP HỌ ÔM\nHẾT VÉ Ế!\n<size=13>(+Tiền khá, -14 Karma)</size>",
                new Color(0.75f, 0.35f, 0.14f, 1f), Color.white, () => { _audio?.PlaySfx("sfx_stamp_reject"); _session.ResolveSellerEncounter(SellerSettlementChoice.ForceUnsoldOnSeller); }, 15);

            UIBuilder.CreateButton("ScamBtn", row, "QUỴT TRẮNG\nTIỀN BÁN!\n<size=13>(+Tiền đậm, -28 Karma, +Heat)</size>",
                UIPalette.LacquerRed, UIPalette.GoldBright, () => { _audio?.PlaySfx("sfx_lose_thud"); _session.ResolveSellerEncounter(SellerSettlementChoice.ScamWithholdCash); }, 15);

            if (_session.Stats.UnlockedCounterfeit)
            {
                UIBuilder.CreateButton("ScapegoatBtn", row, "ĐẨY VÉ GIẢ\nĐI ĐỔI HỘ!\n<size=13>(+900k, -32 Karma, +22 Heat)</size>",
                    UIPalette.LacquerDark, UIPalette.DangerRed, () => { _audio?.PlaySfx("sfx_drawer_slam"); _session.ResolveSellerEncounter(SellerSettlementChoice.PushFakeTicketScapegoat); }, 15);
            }
        }

        private void BuildLoDeDecisionDesk(CustomerEncounter enc)
        {
            var card = UIBuilder.CreatePanel("LoDeDesk", _workspaceRoot, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.94f), UIPalette.WoodDark);
            string typeStr = enc.RequestedBetType == LoDeBetType.BaoLo ? "Bao Lô (trúng chung 3.5x)" : "Đầu Đuôi (trúng chung 14x)";
            UIBuilder.CreateText("BetDetails", card.transform,
                $"<color=#FFE47A><b>KÈO GHI LÔ ĐỀ DƯỚI GẦM BÀN</b></color>\nKhách: <b>{enc.SpeakerName}</b> · Đài: <b>{enc.RequestedStationCode}</b> · Số: <b>[{enc.RequestedTwoDigits}]</b> · Loại: <b>{typeStr}</b>\nTiền xác khách đưa ngay: <color=#88EE99><b>+{SurvivalStats.FormatVnd(enc.RequestedBetStake)}</b></color>",
                18, UIPalette.PaperLight, TextAnchor.UpperCenter, false, new Vector2(0.03f, 0.44f), new Vector2(0.97f, 0.95f));

            UIBuilder.CreateButton("AcceptBetBtn", card.transform, "MỞ GẦM BÀN GHI SỔ ĐỀ! (+Tiền xác, +Heat)",
                UIPalette.LacquerRed, UIPalette.GoldBright,
                () => { _audio?.PlaySfx("sfx_drawer_open"); _session.ResolveLoDeEncounter(true); },
                18, new Vector2(0.04f, 0.08f), new Vector2(0.48f, 0.40f));

            UIBuilder.CreateButton("RejectBetBtn", card.transform, "TỪ CHỐI THẲNG ('Ở ĐÂY KHÔNG GHI ĐỀ!')",
                UIPalette.SafeGreen, Color.white,
                () => { _audio?.PlaySfx("sfx_stamp_reject"); _session.ResolveLoDeEncounter(false); },
                18, new Vector2(0.52f, 0.08f), new Vector2(0.96f, 0.40f));
        }

        private void BuildCounterfeitRecruitmentDesk()
        {
            var card = UIBuilder.CreatePanel("RecruitDesk", _workspaceRoot, new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.94f), UIPalette.LacquerDark);
            UIBuilder.CreateText("Desc", card.transform,
                "<color=#FFE47A><b>LỜI MỜI GIA NHẬP ĐƯỜNG DÂY VÉ GIẢ — LÃO BẢY 'DAO LAM'</b></color>\nMở khóa Bàn Chế Vé Giả trong Gầm Bàn: Cạo số bằng dao lam, ghép keo, chia 50/50 bạc triệu — nhưng Công An sẽ rình rập!",
                18, UIPalette.PaperLight, TextAnchor.UpperCenter, false, new Vector2(0.03f, 0.44f), new Vector2(0.97f, 0.94f));

            UIBuilder.CreateButton("JoinBtn", card.transform, "BẮT TAY GIA NHẬP ĐƯỜNG DÂY! (+Bàn Chế Vé)",
                UIPalette.LacquerRed, UIPalette.GoldBright,
                () => { _audio?.PlaySfx("sfx_razor_scrape"); _session.ResolveCounterfeitRecruitment(true); },
                18, new Vector2(0.04f, 0.08f), new Vector2(0.48f, 0.40f));

            UIBuilder.CreateButton("KickBtn", card.transform, "ĐUỔI THẲNG CỔ LÃO BẢY! (+8 Karma)",
                UIPalette.SafeGreen, Color.white,
                () => { _audio?.PlaySfx("sfx_stamp_reject"); _session.ResolveCounterfeitRecruitment(false); },
                18, new Vector2(0.52f, 0.08f), new Vector2(0.96f, 0.40f));
        }

        private void BuildCutoff1545View()
        {
            string omenHint = "";
            if (_session.Stats.TodayOmen == OmenType.CurledIncenseLucky)
                omenHint = " <color=#88EE99>[★ TÀN NHANG CUỐN TRÒN — ÔM VÉ DỄ TRÚNG!]</color>";
            if (!string.IsNullOrEmpty(_session.Stats.TodayOccultGuaranteedTwoDigits))
                omenHint += $" <color=#44ECB8>[★ LỘC ÂM ĐUÔI: {_session.Stats.TodayOccultGuaranteedTwoDigits}]</color>";
            if (!string.IsNullOrEmpty(_session.Stats.FortuneTellerHintTail))
                omenHint += $" <color=#FFE47A>[★ QUẺ THẦY BÓI: {_session.Stats.FortuneTellerHintTail}]</color>";

            UIBuilder.CreateText("CutoffHead", _workspaceRoot,
                $"<color=#FFE47A><b>15:45 CHỐT SỔ TRẢ VÉ Ế</b></color> — Chạm vé để <b>ÔM CẦU MAY (-8.5k)</b> (Đang ôm: {_selectedHeldIds.Count}){omenHint}",
                15, UIPalette.PaperLight, TextAnchor.MiddleLeft, true, new Vector2(0f, 0.80f), new Vector2(0.73f, 1f));

            UIBuilder.CreateButton("Go1615Btn", _workspaceRoot, "CHỐT SỔ → MỞ RADIO 16:15 ▶",
                UIPalette.LacquerRed, UIPalette.GoldBright,
                () =>
                {
                    _audio?.PlaySfx("jingle_radio_1615");
                    _session.ConfirmCutoffAndRun1615Draw(new List<string>(_selectedHeldIds));
                },
                18, new Vector2(0.74f, 0.78f), new Vector2(1f, 0.99f));

            var gridRt = UIBuilder.CreateRect("CutoffGrid", _workspaceRoot, new Vector2(0f, 0.02f), new Vector2(1f, 0.76f), Vector2.zero, Vector2.zero);
            var glg = gridRt.gameObject.AddComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(280f, 70f);
            glg.spacing = new Vector2(10f, 6f);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 4;

            int shown = 0;
            foreach (var ticket in _session.RackTickets)
            {
                if (shown >= 8) break;
                shown++;
                bool isHeld = _selectedHeldIds.Contains(ticket.TicketId);
                CreateTicketCardButton(gridRt, ticket, isHeld, () =>
                {
                    _audio?.PlaySfx("sfx_paper_slide");
                    if (_selectedHeldIds.Contains(ticket.TicketId))
                        _selectedHeldIds.Remove(ticket.TicketId);
                    else
                        _selectedHeldIds.Add(ticket.TicketId);
                    Refresh();
                });
            }
        }

        private void BuildPrizeInspectionDesk(CustomerEncounter enc)
        {
            _magnifierActive = false;
            _uvLampActive = false;
            var ticket = enc.PresentedTicket;
            var st = _session.Lottery.GetStationByCode(ticket.StationCode);
            _session.TodayDraws.TryGetValue(ticket.StationCode, out var draw);
            var prize = _session.Lottery.EvaluateTicketAgainstDraw(ticket, draw);

            // Left: Large Interactive Zoomed Ticket with Tamper & UV Layers!
            var ticketHolder = UIBuilder.CreatePanel("PresentedTicket", _workspaceRoot, new Vector2(0.01f, 0.06f), new Vector2(0.48f, 0.96f), Color.white, st.TicketSpritePath);
            UIBuilder.CreateText("StHead", ticketHolder.transform,
                $"<b>{ticket.StationName.ToUpperInvariant()}</b>  ·  Kỳ: {ticket.SerialCode}  ·  Ngày mở thưởng: <b>NGÀY {ticket.DrawDay}</b>",
                15, UIPalette.Ink, TextAnchor.UpperCenter, true, new Vector2(0.05f, 0.72f), new Vector2(0.95f, 0.94f));

            UIBuilder.CreateText("DigitsBig", ticketHolder.transform,
                $"<b>{ticket.Digits}</b>", 40, UIPalette.LacquerDark, TextAnchor.MiddleCenter, true, new Vector2(0.26f, 0.20f), new Vector2(0.94f, 0.70f));

            // Hidden UV Watermark Layer (only shows when UV lamp active AND ticket has valid watermark)
            _uvOverlayImg = UIBuilder.CreatePanel("UVLayer", ticketHolder.transform, Vector2.zero, Vector2.one, new Color(0.7f, 0.4f, 1f, 0.85f), "Sprites/Props/ticket_uv_watermark");
            _uvOverlayImg.raycastTarget = false;
            _uvOverlayImg.gameObject.SetActive(false);

            // Hidden Tamper Scrape/Glue Mark positioned accurately over the tampered digit (0..5)!
            string tamperSprite = ticket.TamperType == TamperType.GluedDigit ? "Sprites/Props/tamper_glue" : "Sprites/Props/tamper_scrape";
            int dIdx = Mathf.Clamp(ticket.TamperedDigitIndex, 0, 5);
            float txMin = 0.34f + dIdx * 0.09f;
            _tamperOverlayImg = UIBuilder.CreatePanel("TamperLayer", ticketHolder.transform, new Vector2(txMin, 0.24f), new Vector2(txMin + 0.14f, 0.66f), Color.white, tamperSprite);
            _tamperOverlayImg.raycastTarget = false;
            _tamperOverlayImg.gameObject.SetActive(false);

            // Draggable Magnifying Glass / UV Lens with +70px Mobile Finger Offset!
            var lensRt = UIBuilder.CreateRect("DraggableLens", ticketHolder.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-56f, -56f), new Vector2(56f, 56f));
            _draggableLensImg = lensRt.gameObject.AddComponent<Image>();
            _draggableLensImg.sprite = AssetRegistry.LoadSprite("Sprites/Props/tool_magnifier");
            _draggableLensImg.preserveAspect = true;
            _draggableLensImg.raycastTarget = false;
            _draggableLensImg.gameObject.SetActive(false);

            var dragArea = ticketHolder.gameObject.AddComponent<DraggableInspectLens>();
            dragArea.LensGraphic = lensRt;
            dragArea.TicketArea = ticketHolder.rectTransform;

            // Middle: Inspection Tools & Live Readout (with Mobile Finger-Offset draggable magnifier support!)
            var mid = UIBuilder.CreatePanel("InspectPanel", _workspaceRoot, new Vector2(0.495f, 0.06f), new Vector2(0.755f, 0.96f), UIPalette.WoodDark);
            _inspectReadoutText = UIBuilder.CreateText("Readout", mid.transform,
                $"Hôm nay: <b>Ngày {_session.Stats.CurrentDay}</b>\nKhớp bảng dò: <b>{(prize.IsWinner ? prize.PrizeName + " (" + SurvivalStats.FormatVnd(prize.NetPayout) + ")" : "KHÔNG TRÚNG")}</b>\n<i>Bấm Kính Lúp / Đèn UV bên dưới để soi lỗi vé giả!</i>",
                14, UIPalette.PaperLight, TextAnchor.UpperLeft, false, new Vector2(0.03f, 0.44f), new Vector2(0.97f, 0.96f));

            UIBuilder.CreateButton("MagBtn", mid.transform, "SOI KÍNH LÚP", UIPalette.Gold, UIPalette.Ink, () =>
            {
                _audio?.PlaySfx("sfx_ui_click");
                _magnifierActive = !_magnifierActive;
                UpdateInspectionOverlay(ticket, prize);
            }, 15, new Vector2(0.04f, 0.24f), new Vector2(0.49f, 0.43f));

            UIBuilder.CreateButton("UVBtn", mid.transform, "CHIẾU ĐÈN UV", UIPalette.UVPurple, Color.white, () =>
            {
                _audio?.PlaySfx("sfx_ui_click");
                _uvLampActive = !_uvLampActive;
                UpdateInspectionOverlay(ticket, prize);
            }, 15, new Vector2(0.51f, 0.24f), new Vector2(0.96f, 0.43f));

            UIBuilder.CreateButton("CheckBoardBtn", mid.transform, "XEM BẢNG DÒ SỐ 16:15", UIPalette.WoodMid, UIPalette.GoldBright,
                () => { _audio?.PlaySfx("sfx_paper_slide"); _onOpenResults?.Invoke(); },
                14, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.21f));

            // Right: Action Decisions
            var right = UIBuilder.CreateRect("ClaimActions", _workspaceRoot, new Vector2(0.77f, 0.06f), new Vector2(0.99f, 0.96f), Vector2.zero, Vector2.zero);
            UIBuilder.CreateButton("PayBtn", right,
                enc.Intent == CustomerIntent.ClaimBigPrizeBlind ? "TRẢ THẬT CHO ÔNG TƯ\n(+30 Karma, Lộc lớn)" : "ĐỔI THƯỞNG HỢP LỆ",
                UIPalette.SafeGreen, Color.white,
                () => { _audio?.PlaySfx("sfx_money_clink"); _session.ResolvePrizeClaim("pay"); },
                15, new Vector2(0f, 0.68f), new Vector2(1f, 0.99f));

            if (enc.Intent == CustomerIntent.ClaimBigPrizeBlind)
            {
                UIBuilder.CreateButton("SwapBtn", right, "★ LÉN TRÁO VÉ TRÚNG! ★\n(Ăn tiền tỷ · -42 Karma)",
                    UIPalette.LacquerRed, UIPalette.GoldBright,
                    () => { _audio?.PlaySfx("sfx_drawer_open"); _onStartTicketSwap?.Invoke(ticket, prize); },
                    16, new Vector2(0f, 0.34f), new Vector2(1f, 0.65f));
            }
            else
            {
                UIBuilder.CreateButton("RejectBtn", right, "TỪ CHỐI (VÉ GIẢ / LỖI)",
                    UIPalette.Gold, UIPalette.Ink,
                    () => { _audio?.PlaySfx("sfx_stamp_reject"); _session.ResolvePrizeClaim("reject"); },
                    15, new Vector2(0f, 0.34f), new Vector2(1f, 0.65f));
            }

            UIBuilder.CreateButton("CallCopBtn", right, "BÁO CÔNG AN XÃ! (+100k, -Heat)",
                UIPalette.LacquerDark, UIPalette.GoldBright,
                () => { _audio?.PlaySfx("sfx_police_siren"); _session.ResolvePrizeClaim("call_police"); },
                14, new Vector2(0f, 0.0f), new Vector2(1f, 0.31f));
        }

        private void UpdateInspectionOverlay(TicketData ticket, PrizeMatchResult prize)
        {
            if (_tamperOverlayImg != null)
                _tamperOverlayImg.gameObject.SetActive(_magnifierActive && (ticket.TamperType == TamperType.ScrapedDigit || ticket.TamperType == TamperType.GluedDigit));

            if (_uvOverlayImg != null)
                _uvOverlayImg.gameObject.SetActive(_uvLampActive && ticket.HasValidUVWatermark);

            if (_draggableLensImg != null)
            {
                bool showLens = _magnifierActive || _uvLampActive;
                _draggableLensImg.gameObject.SetActive(showLens);
                if (showLens)
                    _draggableLensImg.sprite = AssetRegistry.LoadSprite(_uvLampActive ? "Sprites/Props/tool_uv_lamp" : "Sprites/Props/tool_magnifier");
            }

            string findings = $"Ngày hôm nay: <b>Ngày {_session.Stats.CurrentDay}</b> · Vé ghi: <b>Ngày {ticket.DrawDay}</b>\n";
            if (_magnifierActive)
            {
                if (ticket.TamperType == TamperType.ScrapedDigit)
                    findings += $"<color=#FF5555><b>[KÍNH LÚP] PHÁT HIỆN VẾT DAO LAM CẠO SỐ THỨ {ticket.TamperedDigitIndex + 1}!</b></color>\n";
                else if (ticket.TamperType == TamperType.GluedDigit)
                    findings += $"<color=#FF5555><b>[KÍNH LÚP] PHÁT HIỆN MÉP KEO CẮT DÁN SỐ THỨ {ticket.TamperedDigitIndex + 1}!</b></color>\n";
                else
                    findings += "<color=#88EE99>[KÍNH LÚP] Nét mực sắc nét, không có vết cạo dán.</color>\n";
            }
            if (_uvLampActive)
            {
                if (!ticket.HasValidUVWatermark)
                    findings += "<color=#FF5555><b>[ĐÈN UV] GIẤY GIẢ! KHÔNG CÓ HOA VĂN BẢO AN!</b></color>\n";
                else
                    findings += "<color=#C996FF>[ĐÈN UV] Hoa văn hoa sen bảo an phát sáng chuẩn!</color>\n";
            }
            if (ticket.DrawDay != _session.Stats.CurrentDay)
                findings += $"<color=#FF5555><b>[NGÀY] LỆCH NGÀY MỞ THƯỞNG (hoặc quá hạn 30 ngày)!</b></color>";

            if (_inspectReadoutText != null) _inspectReadoutText.text = findings;
        }

        private void BuildGhostBoatDesk(CustomerEncounter enc)
        {
            var panel = UIBuilder.CreatePanel("GhostDesk", _workspaceRoot, new Vector2(0.02f, 0.04f), new Vector2(0.98f, 0.96f), UIPalette.OccultDark);
            var outl = panel.gameObject.AddComponent<Outline>();
            outl.effectColor = UIPalette.OccultGlow;
            outl.effectDistance = new Vector2(2f, -2f);

            var moneyImg = UIBuilder.CreatePanel("GhostMoney", panel.transform, new Vector2(0.03f, 0.16f), new Vector2(0.28f, 0.84f), Color.white, "Sprites/Props/money_vnd");
            moneyImg.preserveAspect = true;
            _ghostMoneyOverlayImg = moneyImg;

            UIBuilder.CreateButton("InspectGhostBtn", panel.transform, "SOI UV TỜ TIỀN", UIPalette.UVPurple, Color.white, () =>
            {
                _audio?.PlaySfx("sfx_ghost_whisper");
                _ghostMoneyOverlayImg.sprite = AssetRegistry.LoadSprite("Sprites/Props/money_ghost");
            }, 14, new Vector2(0.05f, 0.04f), new Vector2(0.26f, 0.18f));

            UIBuilder.CreateText("GhostText", panel.transform,
                $"<color=#44ECB8><b>GIAO KÈO LỘC ÂM — NGƯỜI LÁI GHE MA</b></color>\nTờ vé ướt sũng in ngày mai (Ngày {_session.Stats.CurrentDay + 1}).\nNhận Lộc Âm: Biết chắc 2 số đuôi Giải Đặc Biệt chiều mai để ôm vé/đánh đề thắng lớn — nhưng đã lập <b>{_session.Stats.OccultPactCount}/3</b> lần (3 lần sẽ mất vía về cõi âm!).",
                16, UIPalette.PaperLight, TextAnchor.UpperLeft, false, new Vector2(0.30f, 0.42f), new Vector2(0.97f, 0.94f));

            UIBuilder.CreateButton("AcceptGhostBtn", panel.transform, "NHẬN LỘC ÂM! (Biết số ĐB ngày mai · -22 Karma)",
                UIPalette.LacquerDark, UIPalette.OccultGlow,
                () => { _audio?.PlaySfx("sfx_ghost_whisper"); _session.ResolveGhostBoatEncounter(true); },
                16, new Vector2(0.30f, 0.08f), new Vector2(0.64f, 0.38f));

            UIBuilder.CreateButton("RefuseGhostBtn", panel.transform, "CHẮP TAY TỪ CHỐI (+10 Karma)",
                UIPalette.SafeGreen, Color.white,
                () => { _audio?.PlaySfx("sfx_match_incense"); _session.ResolveGhostBoatEncounter(false); },
                16, new Vector2(0.66f, 0.08f), new Vector2(0.97f, 0.38f));
        }

        private void CreateTicketCardButton(Transform parent, TicketData ticket, bool highlighted, Action onClick)
        {
            var st = _session.Lottery.GetStationByCode(ticket.StationCode);
            var go = new GameObject($"Ticket_{ticket.TicketId}", typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var img = go.AddComponent<Image>();
            img.sprite = AssetRegistry.LoadSprite(st.TicketSpritePath);
            img.color = highlighted ? new Color(1f, 0.92f, 0.55f, 1f) : Color.white;

            var outl = go.AddComponent<Outline>();
            outl.effectColor = highlighted ? UIPalette.DangerRed : UIPalette.WoodDark;
            outl.effectDistance = highlighted ? new Vector2(3f, -3f) : new Vector2(1f, -1f);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());

            string tag = highlighted ? " <color=#B02026>[ĐANG ÔM]</color>" : "";
            UIBuilder.CreateText("St", go.transform, $"<b>{ticket.StationName}</b>{tag}", 13, UIPalette.Ink, TextAnchor.UpperCenter, true, new Vector2(0.05f, 0.62f), new Vector2(0.95f, 0.94f));
            UIBuilder.CreateText("Num", go.transform, $"<b>{ticket.Digits}</b>", 24, UIPalette.LacquerDark, TextAnchor.MiddleCenter, true, new Vector2(0.24f, 0.08f), new Vector2(0.95f, 0.64f));
        }

        private static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                Destroy(parent.GetChild(i).gameObject);
        }
    }
}
