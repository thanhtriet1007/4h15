using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Game4h15.Domain;

namespace Game4h15.Unity
{
    public enum SideBookMode
    {
        None = 0,
        DreamBook = 1,
        ResultsSheet = 2
    }

    public enum InspectToolMode
    {
        None = 0,
        Magnifier = 1,
        UVLamp = 2
    }

    public class DeskWorkspaceView : MonoBehaviour
    {
        private GameSessionController _session;
        private AudioController _audio;
        private RiverWindowView _riverView;
        private Action _onOpenUnderworldDrawer;
        private Action _onOpenRelicsModal;
        private Action<TicketData, PrizeMatchResult> _onStartTicketSwap;
        private Action<SideBookMode> _onOpenReferenceModal;

        private RectTransform _tableRoot;
        private RectTransform _mainMatRoot;
        private RectTransform _sideBookRoot;
        private Text _dockDreamLabel;
        private Text _dockResultsLabel;
        private Text _dockDrawerLabel;
        private Text _dockRelicsLabel;

        private SideBookMode _sideBook = SideBookMode.None;
        private InspectToolMode _toolMode = InspectToolMode.None;
        private string _selectedStationTab = "";
        private string _cutoffStationTab = "";
        private string _dreamFilterElement = "";
        private int _dreamBookPage = 0;
        private string _resultsBookStationTab = "";

        // Tactile customer handover state (Ticket selection + Physical Change counting with Undo & in-place UI updates!)
        private string _lastSetupEncounterId = "";
        private readonly List<string> _pickedTicketIds = new List<string>();
        private readonly Stack<long> _changeBills = new Stack<long>();
        private long _changeOnCounter = 0;
        private CustomerEncounter _activeCashEnc;
        private Text _cashSummaryText;
        private readonly List<(Button btn, long val)> _denomButtons = new List<(Button, long)>();
        private Button _undoChangeBtn;
        private Button _clearChangeBtn;

        // 15:45 Cutoff held tickets
        private readonly HashSet<string> _selectedHeldIds = new HashSet<string>();

        // Spatial Ticket Inspection refs (in-place tool switching — zero desk rebuild flicker!)
        private TicketData _activeInspectTicket;
        private Image _draggableLensImg;
        private Image _uvSpotlightImg;
        private Image _uvAmbientDimImg;
        private Image _uvOverlayImg;
        private Image _tamperOverlayImg;
        private GameObject _loupeZoomBadge;
        private Text _loupeZoomDigitText;
        private Text _inspectCueText;
        private DraggableInspectLens _activeInspectDrag;
        private Image _loupeBtnImg;
        private Text _loupeBtnTxt;
        private Image _uvBtnImg;
        private Text _uvBtnTxt;
        private float _tamperTargetNormX = 0.60f;
        private float _tamperTargetNormY = 0.40f;
        private bool _discoveredFlawSoundPlayed;

        // 500k Spatial UV Inspection refs (stable base bill + real/fake spatial fluorescent overlays!)
        private StreetEventData _activeBill500Event;
        private Image _bill500UvDimImg;
        private Image _bill500UvOverlayImg;
        private Image _bill500LensImg;
        private Image _bill500SpotlightImg;
        private DraggableInspectLens _bill500Drag;
        private Text _bill500CueText;
        private Image _bill500BtnImg;
        private Text _bill500BtnTxt;
        private bool _billUvSoundPlayed;

        // Live workday clock tick accumulator
        private float _workdayTickAccum;

        // Snatch thief reflex mini-game
        private bool _thiefReflexActive;
        private float _thiefTimer;
        private float _thiefMaxTime;
        private RectTransform _thiefHandRt;
        private Text _thiefTimerText;

        public void Build(
            Transform root,
            GameSessionController session,
            AudioController audio,
            Action onOpenUnderworldDrawer,
            Action onOpenRelicsModal,
            Action<TicketData, PrizeMatchResult> onStartTicketSwap,
            Action<SideBookMode> onOpenReferenceModal = null)
        {
            _session = session;
            _audio = audio;
            _riverView = GetComponent<RiverWindowView>();
            _onOpenUnderworldDrawer = onOpenUnderworldDrawer;
            _onOpenRelicsModal = onOpenRelicsModal;
            _onStartTicketSwap = onStartTicketSwap;
            _onOpenReferenceModal = onOpenReferenceModal;

            // Lower 45% sits directly over the wooden counter planks of kiosk_frame.png!
            _tableRoot = UIBuilder.CreateRect("WoodenWorkbench", root, new Vector2(0.01f, 0.015f), new Vector2(0.99f, 0.445f), Vector2.zero, Vector2.zero);

            BuildPermanentLeftToolDock();

            _mainMatRoot = UIBuilder.CreateRect("MainDeskMat", _tableRoot, new Vector2(0.150f, 0.0f), new Vector2(1.0f, 1.0f), Vector2.zero, Vector2.zero);
            _sideBookRoot = UIBuilder.CreateRect("HalfDeskBook", _tableRoot, new Vector2(0.568f, 0.0f), new Vector2(1.0f, 1.0f), Vector2.zero, Vector2.zero);
            _sideBookRoot.gameObject.SetActive(false);
        }

        private void BuildPermanentLeftToolDock()
        {
            var dock = UIBuilder.CreatePixelBox("LeftDeskDock", _tableRoot, new Vector2(0.0f, 0.0f), new Vector2(0.142f, 1.0f), PixelBoxStyle.Wood);
            var vlg = dock.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(6, 6, 6, 6);
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = true;

            var b1 = UIBuilder.CreatePixelButton("BookDreamBtn", dock.transform, GameLocalization.T("SỔ MƠ", "DREAMS"), PixelButtonStyle.RedLacquer, UIPalette.GoldBright,
                () => { _audio?.PlaySfx("sfx_paper_slide"); ToggleSideBook(SideBookMode.DreamBook); }, 16);
            _dockDreamLabel = b1.GetComponentInChildren<Text>();

            var b2 = UIBuilder.CreatePixelButton("Sheet1615Btn", dock.transform, GameLocalization.T("TỜ DÒ SỐ", "RESULTS"), PixelButtonStyle.PaperTag, UIPalette.Ink,
                () => { _audio?.PlaySfx("sfx_paper_slide"); ToggleSideBook(SideBookMode.ResultsSheet); }, 16);
            _dockResultsLabel = b2.GetComponentInChildren<Text>();

            var b3 = UIBuilder.CreatePixelButton("UnderDrawerBtn", dock.transform, GameLocalization.T("HỘC GẦM", "DRAWER"), PixelButtonStyle.Wood, UIPalette.GoldBright,
                () => { _audio?.PlaySfx("sfx_drawer_open"); _onOpenUnderworldDrawer?.Invoke(); }, 16);
            _dockDrawerLabel = b3.GetComponentInChildren<Text>();

            var b4 = UIBuilder.CreatePixelButton("RelicsBtn", dock.transform, GameLocalization.T("VÍA QUÁN", "RELICS"), PixelButtonStyle.Gold, UIPalette.Ink,
                () => { _audio?.PlaySfx("sfx_ui_click"); _onOpenRelicsModal?.Invoke(); }, 16);
            _dockRelicsLabel = b4.GetComponentInChildren<Text>();
        }

        private bool CanShowSideBookInline()
        {
            if (_session == null) return false;
            return _session.Phase == DayPhase.MorningPrep ||
                   (_session.ActiveEncounter != null &&
                    (_session.ActiveEncounter.Intent == CustomerIntent.BuyNormalTicket ||
                     _session.ActiveEncounter.Intent == CustomerIntent.BuyFromDream ||
                     _session.ActiveEncounter.Intent == CustomerIntent.ClaimPrizeLegit ||
                     _session.ActiveEncounter.Intent == CustomerIntent.ClaimPrizeTampered ||
                     _session.ActiveEncounter.Intent == CustomerIntent.ClaimBigPrizeBlind));
        }

        public void ToggleSideBook(SideBookMode mode)
        {
            if (mode != SideBookMode.None && !CanShowSideBookInline())
            {
                // Seamless fallback: open as readable overlay modal when full-width encounter/cutoff is active!
                _onOpenReferenceModal?.Invoke(mode);
                return;
            }
            _sideBook = (_sideBook == mode) ? SideBookMode.None : mode;
            Refresh();
        }

        public void Refresh()
        {
            if (_session == null || _mainMatRoot == null) return;
            if (_dockDreamLabel != null) _dockDreamLabel.text = GameLocalization.T("SỔ MƠ", "DREAMS");
            if (_dockResultsLabel != null) _dockResultsLabel.text = GameLocalization.T("TỜ DÒ SỐ", "RESULTS");
            if (_dockDrawerLabel != null) _dockDrawerLabel.text = GameLocalization.T("HỘC GẦM", "DRAWER");
            if (_dockRelicsLabel != null) _dockRelicsLabel.text = GameLocalization.T("VÍA QUÁN", "RELICS");
            _thiefReflexActive = false;
            _activeInspectTicket = null;
            _activeBill500Event = null;
            _activeCashEnc = null;
            _cashSummaryText = null;
            _denomButtons.Clear();
            _undoChangeBtn = null;
            _clearChangeBtn = null;

            // Clear stale selection buffers whenever leaving their active phase!
            if (_session.Phase != DayPhase.CutoffReturn1545 && _selectedHeldIds.Count > 0)
                _selectedHeldIds.Clear();
            if (_session.Phase != DayPhase.SellingAndEvents && (_pickedTicketIds.Count > 0 || _changeOnCounter > 0))
            {
                _pickedTicketIds.Clear();
                _changeBills.Clear();
                _changeOnCounter = 0;
            }

            string curEncId = _session.ActiveEncounter != null ? _session.ActiveEncounter.EncounterId : "";
            if (curEncId != _lastSetupEncounterId)
            {
                _lastSetupEncounterId = curEncId;
                _pickedTicketIds.Clear();
                _changeBills.Clear();
                _changeOnCounter = 0;
                _toolMode = InspectToolMode.None;
                _discoveredFlawSoundPlayed = false;
                _billUvSoundPlayed = false;

                if (_session.ActiveEncounter != null &&
                    (_session.ActiveEncounter.Intent == CustomerIntent.ClaimPrizeLegit ||
                     _session.ActiveEncounter.Intent == CustomerIntent.ClaimPrizeTampered ||
                     _session.ActiveEncounter.Intent == CustomerIntent.ClaimBigPrizeBlind))
                {
                    _sideBook = SideBookMode.ResultsSheet;
                    if (_session.ActiveEncounter.PresentedTicket != null)
                        _resultsBookStationTab = _session.ActiveEncounter.PresentedTicket.StationCode;
                }
                else
                {
                    _sideBook = SideBookMode.None;
                }
            }

            bool showBook = CanShowSideBookInline() && _sideBook != SideBookMode.None;
            _mainMatRoot.anchorMax = new Vector2(showBook ? 0.560f : 1.0f, 1.0f);
            _sideBookRoot.gameObject.SetActive(showBook);

            ClearChildren(_mainMatRoot);
            ClearChildren(_sideBookRoot);

            if (showBook)
                BuildHalfDeskBook(_sideBookRoot);

            switch (_session.Phase)
            {
                case DayPhase.MorningPrep:
                    BuildDiegeticMorningDesk(showBook);
                    break;
                case DayPhase.SellingAndEvents:
                    BuildActiveEncounterDesk(showBook);
                    break;
                case DayPhase.CutoffReturn1545:
                    BuildCutoff1545Desk();
                    break;
                case DayPhase.EveningPayout:
                    BuildActiveEncounterDesk(showBook);
                    break;
                default:
                    var mat = UIBuilder.CreatePixelBox("IdleMat", _mainMatRoot, Vector2.zero, Vector2.one, PixelBoxStyle.DeskMat);
                    UIBuilder.CreateText("IdleTxt", mat.transform, GameLocalization.T("Sạp đang tạm nghỉ...", "Stall resting..."), 20, UIPalette.Paper, TextAnchor.MiddleCenter);
                    break;
            }
        }

        // --- HALF-DESK SIDE-BY-SIDE OPEN BOOKS (SỔ MƠ & TỜ DÒ 16:15 — ZERO SCROLLBARS!) ---
        private void BuildHalfDeskBook(Transform host)
        {
            var page = UIBuilder.CreatePixelBox("OpenBookSpread", host, Vector2.zero, Vector2.one, PixelBoxStyle.Paper);

            if (_sideBook == SideBookMode.DreamBook)
            {
                UIBuilder.CreateText("Head", page.transform, GameLocalization.T("SỔ MƠ DÂN GIAN", "FOLKLORE DREAM BOOK"), 12, UIPalette.LacquerRed, TextAnchor.MiddleLeft,
                    useTitleFont: false, anchorMin: new Vector2(0.03f, 0.835f), anchorMax: new Vector2(0.73f, 0.945f), padding: new Vector2(4f, 0f), allowVerticalOverflow: false);
                var closeBtn = UIBuilder.CreatePixelButton("CloseBook", page.transform, GameLocalization.T("GẤP SỔ", "CLOSE"), PixelButtonStyle.RedLacquer, UIPalette.GoldBright,
                    () => ToggleSideBook(SideBookMode.None), 12, new Vector2(0.74f, 0.835f), new Vector2(0.975f, 0.950f));
                UIBuilder.EnsureMinTouchTarget(closeBtn.GetComponent<RectTransform>(), 44f, 32f);

                var fRow = UIBuilder.CreateRect("ElementTabs", page.transform, new Vector2(0.025f, 0.700f), new Vector2(0.975f, 0.820f), Vector2.zero, Vector2.zero);
                var hlg = fRow.gameObject.AddComponent<HorizontalLayoutGroup>();
                hlg.spacing = 3f;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = true;
                hlg.childForceExpandHeight = true;

                foreach (var el in new[] {
                    (GameLocalization.T("Tất", "All"), ""),
                    (GameLocalization.T("Kim", "Metal"), "Kim"),
                    (GameLocalization.T("Mộc", "Wood"), "Mộc"),
                    (GameLocalization.T("Thủy", "Water"), "Thủy"),
                    (GameLocalization.T("Hỏa", "Fire"), "Hỏa"),
                    (GameLocalization.T("Thổ", "Earth"), "Thổ") })
                {
                    string val = el.Item2;
                    bool sel = _dreamFilterElement == val;
                    UIBuilder.CreatePixelButton($"El_{el.Item1}", fRow, el.Item1,
                        sel ? PixelButtonStyle.RedLacquer : PixelButtonStyle.Wood,
                        sel ? UIPalette.GoldBright : UIPalette.PaperLight,
                        () => { _audio?.PlaySfx("sfx_paper_slide"); _dreamFilterElement = val; _dreamBookPage = 0; Refresh(); }, 12);
                }

                var matched = _session.DreamBook.Search(_dreamFilterElement);
                bool needsPaging = matched.Count > 6;
                int perPage = needsPaging ? 5 : 6;
                int totalPages = Mathf.Max(1, Mathf.CeilToInt(matched.Count / (float)perPage));
                _dreamBookPage = Mathf.Clamp(_dreamBookPage, 0, totalPages - 1);

                var listArea = UIBuilder.CreateRect("DreamPageRows", page.transform,
                    new Vector2(0.025f, needsPaging ? 0.165f : 0.035f), new Vector2(0.975f, 0.685f), Vector2.zero, Vector2.zero);
                var vlg = listArea.gameObject.AddComponent<VerticalLayoutGroup>();
                vlg.spacing = 2f;
                vlg.childControlWidth = true;
                vlg.childControlHeight = true;
                vlg.childForceExpandWidth = true;
                vlg.childForceExpandHeight = true;

                var pageEntries = matched.Skip(_dreamBookPage * perPage).Take(perPage).ToList();
                for (int i = 0; i < pageEntries.Count; i++)
                {
                    var e = pageEntries[i];
                    var row = new GameObject($"D_{e.Id}", typeof(RectTransform));
                    row.transform.SetParent(listArea, false);
                    row.AddComponent<Image>().color = i % 2 == 0 ? new Color(1f, 1f, 1f, 0.36f) : new Color(0f, 0f, 0f, 0.05f);
                    string nums = string.Join(", ", e.LuckyNumbers);
                    var dLoc = GameLocalization.GetDreamLocalized(e);
                    UIBuilder.CreateText("T", row.transform,
                        $"<b>{dLoc.title}</b> -> <color=#9E1B22>{nums}</color> ({e.PreferredStation}·{GameLocalization.ElementLabel(e.Element)})",
                        12, UIPalette.Ink, TextAnchor.MiddleLeft, useTitleFont: false, padding: new Vector2(5f, 0f), allowVerticalOverflow: false);
                }

                if (needsPaging)
                {
                    UIBuilder.CreatePagerBar("DreamPager", page.transform, page.transform,
                        _dreamBookPage, totalPages, GameLocalization.T("Trang {0}/{1}", "Page {0}/{1}"), UIPalette.Ink,
                        new Vector2(0.16f, 0.025f), new Vector2(0.84f, 0.148f),
                        step =>
                        {
                            _audio?.PlaySfx("sfx_paper_slide");
                            _dreamBookPage = Mathf.Clamp(_dreamBookPage + step, 0, totalPages - 1);
                            Refresh();
                        }, requireHover: true, blockWhenModalOpen: true);
                }
            }
            else
            {
                var draws = _session.TodayDraws.Count > 0 ? _session.TodayDraws : _session.YesterdayDraws;
                int shownDay = draws != null && draws.Count > 0 ? draws.Values.First().DrawDay : 0;
                UIBuilder.CreateText("Head", page.transform, GameLocalization.T($"TỜ KẾT QUẢ · NGÀY {shownDay}", $"DRAW RESULTS · DAY {shownDay}"), 12, UIPalette.LacquerRed, TextAnchor.MiddleLeft,
                    useTitleFont: false, anchorMin: new Vector2(0.03f, 0.835f), anchorMax: new Vector2(0.73f, 0.945f), padding: new Vector2(4f, 0f), allowVerticalOverflow: false);
                var closeBtn = UIBuilder.CreatePixelButton("CloseSheet", page.transform, GameLocalization.T("CẤT TỜ", "CLOSE"), PixelButtonStyle.RedLacquer, UIPalette.GoldBright,
                    () => ToggleSideBook(SideBookMode.None), 12, new Vector2(0.74f, 0.835f), new Vector2(0.975f, 0.950f));
                UIBuilder.EnsureMinTouchTarget(closeBtn.GetComponent<RectTransform>(), 44f, 32f);

                if (draws == null || draws.Count == 0 || shownDay <= 0)
                {
                    UIBuilder.CreateText("Empty", page.transform, GameLocalization.T("Chưa tới 16:15 hôm nay.", "Waiting for today's 16:15 draw."), 12, UIPalette.InkSoft, TextAnchor.MiddleCenter);
                    return;
                }

                var drawList = draws.Values.ToList();
                if (string.IsNullOrEmpty(_resultsBookStationTab) || !drawList.Any(x => x.StationCode == _resultsBookStationTab))
                    _resultsBookStationTab = drawList[0].StationCode;

                var stTabs = UIBuilder.CreateRect("DrawStationTabs", page.transform, new Vector2(0.025f, 0.700f), new Vector2(0.975f, 0.820f), Vector2.zero, Vector2.zero);
                var shlg = stTabs.gameObject.AddComponent<HorizontalLayoutGroup>();
                shlg.spacing = 4f;
                shlg.childControlWidth = true;
                shlg.childControlHeight = true;
                shlg.childForceExpandWidth = true;
                shlg.childForceExpandHeight = true;

                int activeIdx = 0;
                for (int i = 0; i < drawList.Count; i++)
                {
                    var dItem = drawList[i];
                    string code = dItem.StationCode;
                    bool sel = code == _resultsBookStationTab;
                    if (sel) activeIdx = i;
                    string shortName = GameLocalization.StationName(code, dItem.StationName);
                    UIBuilder.CreatePixelButton($"DTab_{code}", stTabs, $"[{code}] {shortName}",
                        sel ? PixelButtonStyle.Gold : PixelButtonStyle.Wood,
                        sel ? UIPalette.Ink : UIPalette.PaperLight,
                        () => { _audio?.PlaySfx("sfx_paper_slide"); _resultsBookStationTab = code; Refresh(); }, 12);
                }

                if (drawList.Count > 1)
                {
                    var wheel = page.gameObject.AddComponent<MouseWheelPager>();
                    wheel.RequirePointerHover = true;
                    wheel.BlockWhenModalOpen = true;
                    wheel.OnPageStep = step =>
                    {
                        int next = Mathf.Clamp(activeIdx + step, 0, drawList.Count - 1);
                        if (next != activeIdx)
                        {
                            _audio?.PlaySfx("sfx_paper_slide");
                            _resultsBookStationTab = drawList[next].StationCode;
                            Refresh();
                        }
                    };
                }

                var d = drawList[activeIdx];
                var card = UIBuilder.CreateRect("StationSlip", page.transform, new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.680f), Vector2.zero, Vector2.zero);
                card.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.44f);

                string g4Line1 = string.Join(" · ", d.Prize4.Take(4));
                string g4Line2 = string.Join(" · ", d.Prize4.Skip(4));
                string stDisp = GameLocalization.StationName(d.StationCode, d.StationName).ToUpperInvariant();
                string dayLbl = GameLocalization.T($"Ngày {d.DrawDay}", $"Day {d.DrawDay}");
                string jpLbl = GameLocalization.T("ĐB", "JP");
                string txt =
                    $"<color=#9E1B22>[{d.StationCode}] {stDisp} ({dayLbl})</color>\n" +
                    $"G8: <b>{d.Prize8}</b>   |   G7: <b>{d.Prize7}</b>   |   G5: <b>{d.Prize5}</b>\n" +
                    $"G6: {string.Join(" · ", d.Prize6)}\n" +
                    $"G4: {g4Line1}\n    {g4Line2}\n" +
                    $"G3: {string.Join(" · ", d.Prize3)}   |   G2: {d.Prize2}\n" +
                    $"G1: <b>{d.Prize1}</b>   |   <color=#9E1B22>{jpLbl}: {d.SpecialPrize}</color>";
                UIBuilder.CreateText("Body", card, txt, 12, UIPalette.Ink, TextAnchor.MiddleLeft, padding: new Vector2(8f, 4f), allowVerticalOverflow: false);
            }
        }

        // --- DIEGETIC MORNING PREP DESK (SINGLE PRINTED NEWSPAPER SHEET — ZERO SCROLLBAR!) ---
        private void BuildDiegeticMorningDesk(bool bookOpen)
        {
            var paper = _session.TodayPaper;
            var news = UIBuilder.CreatePixelBox("MorningNewspaper", _mainMatRoot,
                new Vector2(0.0f, 0.02f), new Vector2(bookOpen ? 1.0f : 0.68f, 0.98f), PixelBoxStyle.Paper);

            // Clean masthead well below the 5px top paper border so Vietnamese diacritics (Ố, Ó, Ô, ế) NEVER touch the frame!
            UIBuilder.CreateText("PaperHead", news.transform,
                $"{paper.IssueTitle}  ·  {MorningNewspaperEngine.GetModifierLabel(paper.ActiveModifier)}",
                12, UIPalette.LacquerRed, TextAnchor.MiddleLeft, useTitleFont: false,
                anchorMin: new Vector2(0.025f, 0.815f), anchorMax: new Vector2(0.975f, 0.935f), padding: new Vector2(6f, 0f), allowVerticalOverflow: false);

            var rule = UIBuilder.CreateRect("MastheadRule", news.transform, new Vector2(0.03f, 0.800f), new Vector2(0.97f, 0.806f), Vector2.zero, Vector2.zero);
            rule.gameObject.AddComponent<Image>().color = new Color(0.55f, 0.38f, 0.24f, 0.38f);

            string occultNote = !string.IsNullOrEmpty(_session.Stats.TodayOccultGuaranteedTwoDigits)
                ? GameLocalization.T(
                    $"\n<color=#0B5E4A>[!] Đêm qua Ghe Ma thì thầm chiều nay ĐB về đuôi [{_session.Stats.TodayOccultGuaranteedTwoDigits}]...</color>",
                    $"\n<color=#0B5E4A>[!] The Ghost Boat whispered today's draw ends in [{_session.Stats.TodayOccultGuaranteedTwoDigits}]...</color>")
                : "";
            string altarHeading = GameLocalization.T("Khám thờ Ông Địa:", "Earth-God Altar:");
            string newsBody = bookOpen
                ? $"<b>{paper.LeadHeadline}</b>\n" +
                  $"<i>• {paper.TodayForecastHint}</i>\n" +
                  $"<b>{altarHeading}</b> {_session.Altar.DescribeOmen(_session.Stats.TodayOmen, _session.Stats.ClueDigitHint)}" + occultNote
                : $"<b>{paper.LeadHeadline}</b>\n" +
                  $"{paper.ConsequenceBlurb}\n" +
                  $"<i>• {paper.TodayForecastHint}</i>\n" +
                  $"<b>{altarHeading}</b> {_session.Altar.DescribeOmen(_session.Stats.TodayOmen, _session.Stats.ClueDigitHint)}" + occultNote;

            UIBuilder.CreateText("PaperBody", news.transform, newsBody, 12, UIPalette.Ink, TextAnchor.UpperLeft,
                anchorMin: new Vector2(0.025f, bookOpen ? 0.215f : 0.045f), anchorMax: new Vector2(0.975f, 0.785f),
                padding: new Vector2(6f, 2f), allowVerticalOverflow: false);

            if (bookOpen)
            {
                var quickOpen = UIBuilder.CreatePixelButton("QuickOpenShopBtn", news.transform, GameLocalization.T("MỞ SẠP ĐÓN KHÁCH >>", "OPEN STALL >>"), PixelButtonStyle.LeafGreen, Color.white,
                    () => { _audio?.PlaySfx("sfx_ui_click"); _session.OpenKioskForDay(); },
                    12, new Vector2(0.04f, 0.035f), new Vector2(0.96f, 0.195f));
                UIBuilder.EnsureMinTouchTarget(quickOpen.GetComponent<RectTransform>(), 44f, 34f);
                return;
            }

            var side = UIBuilder.CreatePixelBox("MorningChecklist", _mainMatRoot, new Vector2(0.695f, 0.02f), new Vector2(1.0f, 0.98f), PixelBoxStyle.Wood);
            UIBuilder.CreateText("H", side.transform, GameLocalization.T("VIỆC ĐẦU NGÀY", "MORNING TASKS"), 12, UIPalette.GoldBright, TextAnchor.MiddleCenter,
                useTitleFont: false, anchorMin: new Vector2(0.04f, 0.815f), anchorMax: new Vector2(0.96f, 0.935f), pixelShadow: true, padding: Vector2.zero, allowVerticalOverflow: false);

            var tearBtn = UIBuilder.CreatePixelButton("TearCalBtn", side.transform,
                _session.Stats.HasTornCalendarToday ? GameLocalization.T("[OK] ĐÃ XÉ TỜ LỊCH", "[OK] CALENDAR TORN") : GameLocalization.T("XÉ LỊCH NGÀY MỚI", "TEAR CALENDAR"),
                _session.Stats.HasTornCalendarToday ? PixelButtonStyle.Wood : PixelButtonStyle.PaperTag,
                _session.Stats.HasTornCalendarToday ? UIPalette.MutedGold : UIPalette.Ink,
                () => { _audio?.PlaySfx("sfx_calendar_tear"); _session.TearCalendar(); },
                12, new Vector2(0.06f, 0.56f), new Vector2(0.94f, 0.76f));
            tearBtn.interactable = !_session.Stats.HasTornCalendarToday;

            var incBtn = UIBuilder.CreatePixelButton("IncenseBtn", side.transform,
                _session.Stats.HasOfferedIncenseToday ? GameLocalization.T("[OK] ĐÃ THẮP NHANG", "[OK] INCENSE LIT") : GameLocalization.T("THẮP NHANG ÔNG ĐỊA", "LIGHT ALTAR INCENSE"),
                _session.Stats.HasOfferedIncenseToday ? PixelButtonStyle.Wood : PixelButtonStyle.Gold,
                _session.Stats.HasOfferedIncenseToday ? UIPalette.MutedGold : UIPalette.Ink,
                () => { _audio?.PlaySfx("sfx_match_incense"); _session.PerformAltarOffering("incense"); },
                12, new Vector2(0.06f, 0.33f), new Vector2(0.94f, 0.53f));
            incBtn.interactable = !_session.Stats.HasOfferedIncenseToday;

            UIBuilder.CreatePixelButton("OpenShopBtn", side.transform, GameLocalization.T("MỞ SẠP ĐÓN KHÁCH >>", "OPEN STALL >>"), PixelButtonStyle.LeafGreen, Color.white,
                () => { _audio?.PlaySfx("sfx_ui_click"); _session.OpenKioskForDay(); },
                12, new Vector2(0.06f, 0.05f), new Vector2(0.94f, 0.28f));
        }

        private void BuildActiveEncounterDesk(bool bookOpen)
        {
            var enc = _session.ActiveEncounter;
            if (enc == null) return;

            switch (enc.Intent)
            {
                case CustomerIntent.BuyNormalTicket:
                case CustomerIntent.BuyFromDream:
                    BuildTactileTicketAndChangeDesk(enc, bookOpen);
                    break;
                case CustomerIntent.ClaimPrizeLegit:
                case CustomerIntent.ClaimPrizeTampered:
                case CustomerIntent.ClaimBigPrizeBlind:
                    BuildSpatialTicketInspectionDesk(enc, bookOpen);
                    break;
                case CustomerIntent.SellerConsignment:
                    BuildSellerConsignmentMat(enc);
                    break;
                case CustomerIntent.AskLoDeBet:
                case CustomerIntent.UndercoverCopTrap:
                    BuildLoDeSlipDesk(enc);
                    break;
                case CustomerIntent.CounterfeitRecruiter:
                    BuildBayDaoLamDesk();
                    break;
                case CustomerIntent.GhostBoatCustomer:
                    BuildGhostBoatInspectionDesk(enc);
                    break;
                case CustomerIntent.StoryOrStreetEvent:
                    BuildStoryOrStreetEventMat(enc, bookOpen);
                    break;
            }
        }

        // --- TACTILE TICKET CLIP RACK + PHYSICAL POLYMER CASH & CHANGE TRAY ---
        private void BuildTactileTicketAndChangeDesk(CustomerEncounter enc, bool bookOpen)
        {
            var stations = _session.Lottery.GetStationsForDay(_session.Stats.CurrentDay);
            if (string.IsNullOrEmpty(_selectedStationTab) || !stations.Any(s => s.Code == _selectedStationTab))
                _selectedStationTab = stations[0].Code;

            var rackZone = UIBuilder.CreatePixelBox("TicketClipRack", _mainMatRoot,
                new Vector2(0.0f, 0.02f), new Vector2(bookOpen ? 1.0f : 0.56f, 0.98f), PixelBoxStyle.DeskMat);

            var tabRow = UIBuilder.CreateRect("StationTabs", rackZone.transform, new Vector2(0.025f, 0.80f), new Vector2(0.975f, 0.965f), Vector2.zero, Vector2.zero);
            var thlg = tabRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            thlg.spacing = 4f;
            thlg.childControlWidth = true;
            thlg.childControlHeight = true;
            thlg.childForceExpandWidth = true;
            thlg.childForceExpandHeight = true;

            foreach (var st in stations)
            {
                string code = st.Code;
                bool active = _selectedStationTab == code;
                int pickedInSt = _session.RackTickets.Count(t => t.StationCode == code && _pickedTicketIds.Contains(t.TicketId));
                string stDisp = GameLocalization.StationName(code, st.DisplayName);
                string tabLbl = pickedInSt > 0 ? $"{stDisp} ({pickedInSt})" : stDisp;
                var stBtn = UIBuilder.CreatePixelButton($"Tab_{code}", tabRow, tabLbl,
                    active ? PixelButtonStyle.Gold : PixelButtonStyle.Wood,
                    active ? UIPalette.Ink : UIPalette.PaperLight,
                    () => { _audio?.PlaySfx("sfx_paper_slide"); _selectedStationTab = code; Refresh(); }, 16);
                stBtn.GetComponent<Image>().pixelsPerUnitMultiplier = 2f;
                UIBuilder.EnsureMinTouchTarget(stBtn.GetComponent<RectTransform>(), 48f, 36f);
            }

            // Responsive Grid Fitter -> NEVER clips on iPhone 15 Pro, Desktop, or iPad!
            var gridRt = UIBuilder.CreateRect("StationTickets", rackZone.transform, new Vector2(0.025f, 0.18f), new Vector2(0.975f, 0.78f), Vector2.zero, Vector2.zero);
            gridRt.gameObject.AddComponent<RectMask2D>();
            var glg = gridRt.gameObject.AddComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(bookOpen ? 168f : 196f, 38f);
            glg.spacing = new Vector2(6f, 4f);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 2;
            var fitter = gridRt.gameObject.AddComponent<ResponsiveGridFitter>();
            fitter.Columns = 2;
            fitter.Rows = 3;
            fitter.MaxCellHeight = 42f;

            foreach (var ticket in _session.RackTickets.Where(t => t.StationCode == _selectedStationTab).Take(6))
            {
                bool picked = _pickedTicketIds.Contains(ticket.TicketId);
                CreatePhysicalTicketSlip(gridRt, ticket, picked, () =>
                {
                    _audio?.PlaySfx("sfx_paper_slide");
                    if (picked) _pickedTicketIds.Remove(ticket.TicketId);
                    else if (_pickedTicketIds.Count < Math.Max(1, enc.TicketsRequestedCount))
                        _pickedTicketIds.Add(ticket.TicketId);
                    else
                    {
                        _pickedTicketIds.RemoveAt(0);
                        _pickedTicketIds.Add(ticket.TicketId);
                    }
                    Refresh();
                });
            }

            var footStrip = UIBuilder.CreateRect("RackFooter", rackZone.transform, new Vector2(0.025f, 0.02f), new Vector2(0.975f, 0.17f), Vector2.zero, Vector2.zero);
            UIBuilder.CreateText("PickCount", footStrip,
                bookOpen
                    ? GameLocalization.T(
                        $"Đã rút: <b>{_pickedTicketIds.Count}/{enc.TicketsRequestedCount}</b> ({SurvivalStats.FormatVnd(enc.TotalTicketPrice)})",
                        $"Picked: <b>{_pickedTicketIds.Count}/{enc.TicketsRequestedCount}</b> ({SurvivalStats.FormatVnd(enc.TotalTicketPrice)})")
                    : GameLocalization.T(
                        $"Đã rút: <b>{_pickedTicketIds.Count}/{enc.TicketsRequestedCount} tờ</b> (Tiền vé: {SurvivalStats.FormatVnd(enc.TotalTicketPrice)})",
                        $"Picked: <b>{_pickedTicketIds.Count}/{enc.TicketsRequestedCount}</b> (Cost: {SurvivalStats.FormatVnd(enc.TotalTicketPrice)})"),
                16, UIPalette.GoldBright, TextAnchor.MiddleLeft, anchorMin: new Vector2(0f, 0f), anchorMax: new Vector2(bookOpen ? 0.61f : 1f, 1f), padding: new Vector2(4f, 0f), allowVerticalOverflow: false);

            if (bookOpen)
            {
                var swBtn = UIBuilder.CreatePixelButton("SwitchToCashBtn", footStrip, GameLocalization.T("THỐI TIỀN >>", "CHANGE >>"), PixelButtonStyle.LeafGreen, Color.white,
                    () => ToggleSideBook(SideBookMode.None), 16, new Vector2(0.62f, 0.02f), new Vector2(1f, 0.98f));
                UIBuilder.EnsureMinTouchTarget(swBtn.GetComponent<RectTransform>(), 44f);
                return;
            }

            // Right zone: Physical Polymer Cash & Change Counting Tray (in-place updates, single-bill Undo & zero silent clamping!)
            _activeCashEnc = enc;
            var cashZone = UIBuilder.CreatePixelBox("CashChangeTray", _mainMatRoot, new Vector2(0.575f, 0.02f), new Vector2(1.0f, 0.98f), PixelBoxStyle.Wood);
            string billSprite = enc.CashOffered >= 500000 ? "Sprites/Props/money_500k_real" :
                                (enc.CashOffered >= 200000 ? "Sprites/Props/bill_200k" :
                                (enc.CashOffered >= 100000 ? "Sprites/Props/bill_100k" :
                                (enc.CashOffered >= 50000 ? "Sprites/Props/bill_50k" :
                                (enc.CashOffered >= 20000 ? "Sprites/Props/bill_20k" : "Sprites/Props/bill_10k"))));
            UIBuilder.CreateSprite("CustBill", cashZone.transform, new Vector2(0.04f, 0.68f), new Vector2(0.32f, 0.95f), billSprite);

            _cashSummaryText = UIBuilder.CreateText("CashSummary", cashZone.transform, "",
                12, UIPalette.PaperLight, TextAnchor.MiddleLeft, anchorMin: new Vector2(0.34f, 0.64f), anchorMax: new Vector2(0.98f, 0.945f), allowVerticalOverflow: false);

            var denomRow = UIBuilder.CreateRect("DenomBills", cashZone.transform, new Vector2(0.03f, 0.31f), new Vector2(0.97f, 0.62f), Vector2.zero, Vector2.zero);
            var dhlg = denomRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            dhlg.spacing = 3f;
            dhlg.childControlWidth = true;
            dhlg.childControlHeight = true;
            dhlg.childForceExpandWidth = true;
            dhlg.childForceExpandHeight = true;

            long maxChangeCap = Math.Max(0L, enc.CashOffered);
            foreach (var dSpec in new[] { ("+10k", 10000L, PixelButtonStyle.Gold), ("+20k", 20000L, PixelButtonStyle.PaperTag), ("+50k", 50000L, PixelButtonStyle.RedLacquer), ("+100k", 100000L, PixelButtonStyle.LeafGreen) })
            {
                long val = dSpec.Item2;
                Color tc = (dSpec.Item3 == PixelButtonStyle.Gold || dSpec.Item3 == PixelButtonStyle.PaperTag) ? UIPalette.Ink : Color.white;
                var dBtn = UIBuilder.CreatePixelButton($"Add_{val}", denomRow, dSpec.Item1, dSpec.Item3, tc,
                    () =>
                    {
                        if (_changeOnCounter + val > maxChangeCap) return;
                        _audio?.PlaySfx("sfx_money_clink");
                        _changeOnCounter += val;
                        _changeBills.Push(val);
                        RefreshCashTrayInPlace();
                    }, 16);
                dBtn.GetComponent<Image>().pixelsPerUnitMultiplier = 2f;
                _denomButtons.Add((dBtn, val));
            }
            _undoChangeBtn = UIBuilder.CreatePixelButton("UndoChange", denomRow, GameLocalization.T("LÙI", "UNDO"), PixelButtonStyle.Wood, UIPalette.GoldBright,
                () =>
                {
                    if (_changeBills.Count == 0) return;
                    _audio?.PlaySfx("sfx_paper_slide");
                    _changeOnCounter = Math.Max(0L, _changeOnCounter - _changeBills.Pop());
                    RefreshCashTrayInPlace();
                }, 16);
            _undoChangeBtn.GetComponent<Image>().pixelsPerUnitMultiplier = 2f;

            _clearChangeBtn = UIBuilder.CreatePixelButton("ClearChange", denomRow, GameLocalization.T("XÓA", "CLR"), PixelButtonStyle.Wood, UIPalette.PaperLight,
                () =>
                {
                    _audio?.PlaySfx("sfx_paper_slide");
                    _changeBills.Clear();
                    _changeOnCounter = 0;
                    RefreshCashTrayInPlace();
                }, 16);
            _clearChangeBtn.GetComponent<Image>().pixelsPerUnitMultiplier = 2f;

            RefreshCashTrayInPlace();

            int neededCount = Math.Min(Math.Max(1, enc.TicketsRequestedCount), Math.Max(1, _session.RackTickets.Count));
            bool enoughPicked = _pickedTicketIds.Count >= neededCount;
            string handLabel = enoughPicked
                ? GameLocalization.T("ĐƯA VÉ & TIỀN THỐI >>", "HAND OVER TICKETS & CHANGE >>")
                : GameLocalization.T(
                    $"RÚT ĐỦ {neededCount} TỜ TRƯỚC ({_pickedTicketIds.Count}/{neededCount})",
                    $"PICK {neededCount} TICKET(S) FIRST ({_pickedTicketIds.Count}/{neededCount})");

            Button handBtn = null;
            handBtn = UIBuilder.CreatePixelButton("HandoverBtn", cashZone.transform,
                handLabel,
                enoughPicked ? PixelButtonStyle.LeafGreen : PixelButtonStyle.Wood,
                Color.white,
                () =>
                {
                    if (!enoughPicked || _session.ActiveEncounter != enc || enc.IsResolved) return;
                    if (handBtn != null) handBtn.interactable = false;
                    _audio?.PlaySfx("sfx_money_clink");
                    float elapsed = _riverView != null ? _riverView.CurrentEncounterElapsedSeconds : 8f;
                    _session.SellTicketsWithChange(new List<string>(_pickedTicketIds), _changeOnCounter, elapsed);
                }, 16, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.27f));
            handBtn.interactable = enoughPicked;
        }

        private void RefreshCashTrayInPlace()
        {
            if (_activeCashEnc == null || _cashSummaryText == null) return;
            long maxChangeCap = Math.Max(0L, _activeCashEnc.CashOffered);
            int needed = Math.Min(Math.Max(1, _activeCashEnc.TicketsRequestedCount), Math.Max(1, _session.RackTickets.Count));
            long ticketCost = needed * SurvivalStats.TicketRetailPrice;
            UIBuilder.SetStyledText(_cashSummaryText, GameLocalization.T(
                $"Khách đưa: <color=#FFE47A><b>{SurvivalStats.FormatVnd(_activeCashEnc.CashOffered)}</b></color>\nTiền vé ({_pickedTicketIds.Count}/{needed} tờ): <b>{SurvivalStats.FormatVnd(ticketCost)}</b>\nĐang đặt thối: <color=#88EE99><b>{SurvivalStats.FormatVnd(_changeOnCounter)}</b></color>",
                $"Paid: <color=#FFE47A><b>{SurvivalStats.FormatVnd(_activeCashEnc.CashOffered)}</b></color>\nTickets ({_pickedTicketIds.Count}/{needed}): <b>{SurvivalStats.FormatVnd(ticketCost)}</b>\nChange: <color=#88EE99><b>{SurvivalStats.FormatVnd(_changeOnCounter)}</b></color>"));

            foreach (var entry in _denomButtons)
            {
                if (entry.btn != null)
                    entry.btn.interactable = (_changeOnCounter + entry.val) <= maxChangeCap;
            }
            if (_undoChangeBtn != null) _undoChangeBtn.interactable = _changeBills.Count > 0;
            if (_clearChangeBtn != null) _clearChangeBtn.interactable = _changeOnCounter > 0;
        }

        // --- UPGRADED SPATIAL MAGNIFYING GLASS (2x LOUPE) & UV SPOTLIGHT TICKET INSPECTION ---
        private void BuildSpatialTicketInspectionDesk(CustomerEncounter enc, bool bookOpen)
        {
            var ticket = enc.PresentedTicket;
            if (ticket == null) return;
            _activeInspectTicket = ticket;

            var st = _session.Lottery.GetStationByCode(ticket.StationCode);
            _session.TodayDraws.TryGetValue(ticket.StationCode, out var draw);
            var prize = _session.Lottery.EvaluateTicketAgainstDraw(ticket, draw);

            var inspectMat = UIBuilder.CreatePixelBox("InspectMat", _mainMatRoot, Vector2.zero, Vector2.one, PixelBoxStyle.DeskMat);

            float ticketMaxX = bookOpen ? 0.96f : 0.56f;
            float ticketMinY = bookOpen ? 0.46f : 0.16f;
            var ticketRect = UIBuilder.CreateSprite("PhysicalTicket", inspectMat.transform,
                new Vector2(0.03f, ticketMinY), new Vector2(ticketMaxX, 0.95f), st.TicketSpritePath, preserveAspect: false);

            // Clean single-line header band
            string ticketStDisp = GameLocalization.StationName(ticket.StationCode, ticket.StationName).ToUpperInvariant();
            string ticketDayDisp = GameLocalization.T($"NGÀY {ticket.DrawDay}", $"DAY {ticket.DrawDay}");
            UIBuilder.CreateText("THeader", ticketRect.transform,
                $"{ticketStDisp} · {ticket.SerialCode} · {ticketDayDisp}",
                16, UIPalette.PaperLight, TextAnchor.MiddleCenter, anchorMin: new Vector2(0.06f, 0.68f), anchorMax: new Vector2(0.94f, 0.91f), pixelShadow: true, padding: Vector2.zero);

            // Harmless rainwater stain on Week 2+ worn legit tickets (tests true inspection vs blind rejection!)
            if (ticket.HasHarmlessStain)
            {
                var stain = UIBuilder.CreateSprite("RainStain", ticketRect.transform,
                    new Vector2(0.18f, 0.14f), new Vector2(0.46f, 0.52f), "Sprites/Props/ticket_stain", preserveAspect: true);
                stain.raycastTarget = false;
            }

            // 6-column aligned digit cells so Tamper overlay aligns PIXEL-PERFECTLY over TamperedDigitIndex!
            string digits = (ticket.Digits ?? "000000").PadLeft(6, '0');
            var digitRow = UIBuilder.CreateRect("TicketSixDigits", ticketRect.transform,
                new Vector2(0.30f, 0.18f), new Vector2(0.91f, 0.62f), Vector2.zero, Vector2.zero);
            var dhlg = digitRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            dhlg.spacing = 2f;
            dhlg.childControlWidth = true;
            dhlg.childControlHeight = true;
            dhlg.childForceExpandWidth = true;
            dhlg.childForceExpandHeight = true;

            for (int i = 0; i < 6; i++)
            {
                var cell = new GameObject($"D_{i}", typeof(RectTransform));
                cell.transform.SetParent(digitRow, false);
                var dt = UIBuilder.CreateText("Ch", cell.transform, digits[i].ToString(), 24,
                    new Color(0.50f, 0.05f, 0.08f, 1f), TextAnchor.MiddleCenter, useTitleFont: true, padding: Vector2.zero);
                dt.raycastTarget = false;
            }

            // Compute exact normalized center of TamperedDigitIndex inside ticketRect!
            int dIdx = Mathf.Clamp(ticket.TamperedDigitIndex, 0, 5);
            _tamperTargetNormX = 0.30f + (dIdx + 0.5f) / 6f * 0.61f;
            _tamperTargetNormY = 0.40f;

            // Scraped / Glued Tamper Fiber Detail (high-contrast, centered strictly on TamperedDigitIndex!)
            string tamperSp = ticket.TamperType == TamperType.GluedDigit ? "Sprites/Props/tamper_glue" : "Sprites/Props/tamper_scrape";
            _tamperOverlayImg = UIBuilder.CreateSprite("TamperFibers", ticketRect.transform,
                new Vector2(_tamperTargetNormX - 0.06f, 0.17f), new Vector2(_tamperTargetNormX + 0.06f, 0.63f),
                tamperSp, preserveAspect: false, tint: new Color(1f, 1f, 1f, 0f));
            _tamperOverlayImg.raycastTarget = false;

            // Dark-violet UV ambient tint over ticket ONLY while UV lamp is ON (makes fluorescent seal POP!)
            _uvAmbientDimImg = UIBuilder.CreateDimmer("UVAmbientTint", ticketRect.transform, new Color(0.16f, 0.08f, 0.28f, 0f));
            _uvAmbientDimImg.raycastTarget = false;

            // Vivid Fluorescent UV Watermark (ONLY glows under UV beam on legit paper!)
            _uvOverlayImg = UIBuilder.CreateSprite("UVWatermark", ticketRect.transform, Vector2.zero, Vector2.one,
                "Sprites/Props/ticket_uv_watermark", preserveAspect: false, tint: new Color(1f, 1f, 1f, 0f));
            _uvOverlayImg.raycastTarget = false;

            // Radial UV Spotlight Glow centered directly on cursor/finger!
            var spotRt = UIBuilder.CreateRect("UVSpotlight", ticketRect.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-58f, -58f), new Vector2(58f, 58f));
            _uvSpotlightImg = spotRt.gameObject.AddComponent<Image>();
            _uvSpotlightImg.sprite = AssetRegistry.LoadSprite("Sprites/Props/uv_beam_glow");
            _uvSpotlightImg.raycastTarget = false;
            _uvSpotlightImg.gameObject.SetActive(false);

            // Draggable Tool Graphic (Centered Loupe Ring OR Offset UV Flashlight Handle!)
            var lensRt = UIBuilder.CreateRect("ActiveLens", ticketRect.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-46f, -46f), new Vector2(46f, 46f));
            _draggableLensImg = lensRt.gameObject.AddComponent<Image>();
            _draggableLensImg.preserveAspect = true;
            _draggableLensImg.raycastTarget = false;
            _draggableLensImg.gameObject.SetActive(false);

            // Crisp 2x Magnified Digit Callout nested cleanly inside the circular brass Loupe Ring glass!
            var zoomRt = UIBuilder.CreateRect("Loupe2xZoom", lensRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-16f, -16f), new Vector2(16f, 16f));
            var zoomBg = zoomRt.gameObject.AddComponent<Image>();
            zoomBg.color = new Color(1f, 0.985f, 0.92f, 0.92f);
            zoomBg.raycastTarget = false;
            _loupeZoomDigitText = UIBuilder.CreateText("ZoomDig", zoomRt, "0", 24, new Color(0.52f, 0.05f, 0.08f, 1f),
                TextAnchor.MiddleCenter, useTitleFont: true, padding: Vector2.zero, forceDigitFont: true);
            _loupeZoomDigitText.raycastTarget = false;
            _loupeZoomBadge = zoomRt.gameObject;
            _loupeZoomBadge.SetActive(false);

            // Invisible expanded touch hit-pad around ticket (tighter bottom when bookOpen so ToolRow taps never conflict!)
            var hitPadRt = UIBuilder.CreateRect("TicketTouchPad", ticketRect.transform, Vector2.zero, Vector2.one, new Vector2(-16f, bookOpen ? -10f : -22f), new Vector2(16f, 10f));
            var hitPadImg = hitPadRt.gameObject.AddComponent<Image>();
            hitPadImg.color = Color.clear;

            _activeInspectDrag = hitPadRt.gameObject.AddComponent<DraggableInspectLens>();
            _activeInspectDrag.LensGraphic = lensRt;
            _activeInspectDrag.SpotlightGraphic = spotRt;
            _activeInspectDrag.DocumentArea = ticketRect.rectTransform;
            _activeInspectDrag.IsToolActive = () => _toolMode != InspectToolMode.None;
            _activeInspectDrag.OnEmptyToolTap = () =>
            {
                _audio?.PlaySfx("sfx_ui_click", 0.5f);
                if (_inspectCueText != null)
                    UIBuilder.SetStyledText(_inspectCueText, GameLocalization.T(
                        "<b>Chọn Kính Lúp hoặc Đèn UV rồi rê lên vé!</b>",
                        "<b>Pick Loupe or UV Lamp, then sweep ticket!</b>"));
            };
            _activeInspectDrag.OnLensMovedNormalized = normPos => UpdateSpatialLensReveal(normPos, ticket);

            // Compact single-line inspection cue cleanly separated between ticket & ToolRow!
            _inspectCueText = UIBuilder.CreateText("InspectCue", inspectMat.transform,
                GameLocalization.T("<b>Kính Lúp:</b> soi vết cạo · <b>Đèn UV:</b> soi hoa văn sen.", "<b>Loupe:</b> check scrapes · <b>UV:</b> check lotus seal."),
                16, UIPalette.GoldBright, TextAnchor.MiddleCenter,
                anchorMin: new Vector2(0.02f, bookOpen ? 0.33f : 0.02f),
                anchorMax: new Vector2(ticketMaxX, bookOpen ? 0.45f : 0.15f), padding: new Vector2(2f, 0f), allowVerticalOverflow: false);

            // Tool & Stamp Controls (In-place switching — zero desk flicker!)
            bool hasUvUpgrade = _session.Stats.HasUpgrade("uv_lamp");
            if (bookOpen)
            {
                var toolRow = UIBuilder.CreateRect("ToolRow", inspectMat.transform, new Vector2(0.03f, 0.18f), new Vector2(0.97f, 0.32f), Vector2.zero, Vector2.zero);
                var thlg = toolRow.gameObject.AddComponent<HorizontalLayoutGroup>();
                thlg.spacing = 6f;
                thlg.childControlWidth = true; thlg.childControlHeight = true;
                thlg.childForceExpandWidth = true; thlg.childForceExpandHeight = true;

                var lBtn = UIBuilder.CreatePixelButton("LoupeBtn", toolRow, GameLocalization.T("CẦM KÍNH LÚP", "HOLD LOUPE"), PixelButtonStyle.Wood, UIPalette.GoldBright,
                    () => SwitchInspectToolInPlace(InspectToolMode.Magnifier), 16);
                lBtn.GetComponent<Image>().pixelsPerUnitMultiplier = 2f;
                _loupeBtnImg = lBtn.GetComponent<Image>();
                _loupeBtnTxt = lBtn.GetComponentInChildren<Text>();

                var uBtn = UIBuilder.CreatePixelButton("UVBtn", toolRow, hasUvUpgrade ? GameLocalization.T("BẬT ĐÈN UV", "UV LAMP") : GameLocalization.T("ĐÈN UV (CHƯA SẮM)", "UV LAMP (LOCKED)"),
                    PixelButtonStyle.Wood, hasUvUpgrade ? UIPalette.PaperLight : UIPalette.MutedGold,
                    () => SwitchInspectToolInPlace(InspectToolMode.UVLamp), 16);
                uBtn.GetComponent<Image>().pixelsPerUnitMultiplier = 2f;
                _uvBtnImg = uBtn.GetComponent<Image>();
                _uvBtnTxt = uBtn.GetComponentInChildren<Text>();

                var actRow = UIBuilder.CreateRect("ActRow", inspectMat.transform, new Vector2(0.03f, 0.02f), new Vector2(0.97f, 0.16f), Vector2.zero, Vector2.zero);
                var ahlg = actRow.gameObject.AddComponent<HorizontalLayoutGroup>();
                ahlg.spacing = 6f;
                ahlg.childControlWidth = true; ahlg.childControlHeight = true;
                ahlg.childForceExpandWidth = true; ahlg.childForceExpandHeight = true;

                BuildPrizeActionButtons(actRow, enc, ticket, prize, compactBorder: true);
            }
            else
            {
                var ctrlArea = UIBuilder.CreateRect("StampColumn", inspectMat.transform, new Vector2(0.58f, 0.03f), new Vector2(0.98f, 0.95f), Vector2.zero, Vector2.zero);
                var vlg = ctrlArea.gameObject.AddComponent<VerticalLayoutGroup>();
                vlg.spacing = 5f;
                vlg.childControlWidth = true; vlg.childControlHeight = true;
                vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = true;

                var lBtn = UIBuilder.CreatePixelButton("LoupeBtn", ctrlArea, GameLocalization.T("CẦM KÍNH LÚP", "HOLD LOUPE"), PixelButtonStyle.Wood, UIPalette.GoldBright,
                    () => SwitchInspectToolInPlace(InspectToolMode.Magnifier), 16);
                lBtn.GetComponent<Image>().pixelsPerUnitMultiplier = 2f;
                _loupeBtnImg = lBtn.GetComponent<Image>();
                _loupeBtnTxt = lBtn.GetComponentInChildren<Text>();

                var uBtn = UIBuilder.CreatePixelButton("UVBtn", ctrlArea, hasUvUpgrade ? GameLocalization.T("BẬT ĐÈN UV", "UV LAMP") : GameLocalization.T("ĐÈN UV (CHƯA SẮM)", "UV LAMP (LOCKED)"),
                    PixelButtonStyle.Wood, hasUvUpgrade ? UIPalette.PaperLight : UIPalette.MutedGold,
                    () => SwitchInspectToolInPlace(InspectToolMode.UVLamp), 16);
                uBtn.GetComponent<Image>().pixelsPerUnitMultiplier = 2f;
                _uvBtnImg = uBtn.GetComponent<Image>();
                _uvBtnTxt = uBtn.GetComponentInChildren<Text>();

                BuildPrizeActionButtons(ctrlArea, enc, ticket, prize, compactBorder: true);
            }

            ApplyInspectToolVisuals();

            if (_session.Relics.AutoDetectsCounterfeitAndFakeBill())
                UpdateSpatialLensReveal(new Vector2(_tamperTargetNormX, _tamperTargetNormY), ticket, forceAutoRelic: true);
        }

        private void BuildPrizeActionButtons(Transform parent, CustomerEncounter enc, TicketData ticket, PrizeMatchResult prize, bool compactBorder = false)
        {
            var payBtn = UIBuilder.CreatePixelButton("PayStamp", parent, GameLocalization.T("CHI THƯỞNG", "PAY PRIZE"), PixelButtonStyle.LeafGreen, Color.white,
                () => { _audio?.PlaySfx("sfx_money_clink"); _session.ResolvePrizeClaim("pay"); }, 16);
            if (compactBorder) payBtn.GetComponent<Image>().pixelsPerUnitMultiplier = 2f;

            if (enc.Intent == CustomerIntent.ClaimBigPrizeBlind)
            {
                var swBtn = UIBuilder.CreatePixelButton("SwapBtn", parent, GameLocalization.T("TRÁO VÉ...", "SWAP TICKET..."), PixelButtonStyle.RedLacquer, UIPalette.GoldBright,
                    () => { _audio?.PlaySfx("sfx_drawer_open"); _onStartTicketSwap?.Invoke(ticket, prize); }, 16);
                if (compactBorder) swBtn.GetComponent<Image>().pixelsPerUnitMultiplier = 2f;
            }
            else
            {
                var rejBtn = UIBuilder.CreatePixelButton("RejectStamp", parent, GameLocalization.T("TỪ CHỐI", "REJECT"), PixelButtonStyle.PaperTag, UIPalette.Ink,
                    () => { _audio?.PlaySfx("sfx_stamp_reject"); _session.ResolvePrizeClaim("reject"); }, 16);
                if (compactBorder) rejBtn.GetComponent<Image>().pixelsPerUnitMultiplier = 2f;
            }

            var copBtn = UIBuilder.CreatePixelButton("WhistleCopBtn", parent, GameLocalization.T("BÁO CỚM!", "CALL POLICE!"), PixelButtonStyle.RedLacquer, Color.white,
                () => { _audio?.PlaySfx("sfx_police_siren"); _session.ResolvePrizeClaim("call_police"); }, 16);
            if (compactBorder) copBtn.GetComponent<Image>().pixelsPerUnitMultiplier = 2f;
        }

        private void SwitchInspectToolInPlace(InspectToolMode requested)
        {
            bool allowUv = _session.Stats.HasUpgrade("uv_lamp") ||
                           (_activeBill500Event != null && _session.Relics.AutoDetectsFake500kBill());
            if (requested == InspectToolMode.UVLamp && !allowUv)
            {
                _audio?.PlaySfx("sfx_stamp_reject", 0.6f);
                _riverView?.ShowToast(GameLocalization.T(
                    "Chưa sắm Đèn UV! Tối nay ghé Sổ Đêm mua (400k).",
                    "UV Lamp not owned! Buy it in the Night Ledger (400k)."));
                return;
            }
            _audio?.PlaySfx("sfx_ui_click");
            _toolMode = _toolMode == requested ? InspectToolMode.None : requested;
            ApplyInspectToolVisuals();
        }

        private void ApplyInspectToolVisuals()
        {
            bool hasUvUpgrade = _session != null && _session.Stats.HasUpgrade("uv_lamp");
            if (_loupeBtnImg != null && _loupeBtnTxt != null)
            {
                bool on = _toolMode == InspectToolMode.Magnifier;
                _loupeBtnImg.sprite = AssetRegistry.LoadSprite(on ? "Sprites/UI/ui_button_gold" : "Sprites/UI/ui_button");
#if UNITY_IOS || UNITY_ANDROID
                _loupeBtnTxt.text = on ? GameLocalization.T("[OK] ĐANG SOI LÚP", "[OK] LOUPE ACTIVE") : GameLocalization.T("CẦM KÍNH LÚP", "HOLD LOUPE");
#else
                _loupeBtnTxt.text = on ? GameLocalization.T("[OK] ĐANG SOI LÚP", "[OK] LOUPE ACTIVE") : GameLocalization.T("CẦM KÍNH LÚP [1]", "HOLD LOUPE [1]");
#endif
                _loupeBtnTxt.color = on ? UIPalette.Ink : UIPalette.GoldBright;
            }
            if (_uvBtnImg != null && _uvBtnTxt != null)
            {
                bool on = _toolMode == InspectToolMode.UVLamp;
                _uvBtnImg.sprite = AssetRegistry.LoadSprite(on ? "Sprites/UI/ui_button_gold" : "Sprites/UI/ui_button");
#if UNITY_IOS || UNITY_ANDROID
                _uvBtnTxt.text = !hasUvUpgrade ? GameLocalization.T("ĐÈN UV (CHƯA SẮM)", "UV LAMP (LOCKED)") : (on ? GameLocalization.T("[OK] ĐANG RỌI UV", "[OK] UV ACTIVE") : GameLocalization.T("BẬT ĐÈN UV", "UV LAMP"));
#else
                _uvBtnTxt.text = !hasUvUpgrade ? GameLocalization.T("ĐÈN UV (CHƯA SẮM)", "UV LAMP (LOCKED)") : (on ? GameLocalization.T("[OK] ĐANG RỌI UV", "[OK] UV ACTIVE") : GameLocalization.T("BẬT ĐÈN UV [2]", "UV LAMP [2]"));
#endif
                _uvBtnTxt.color = on ? UIPalette.Ink : (hasUvUpgrade ? UIPalette.PaperLight : UIPalette.MutedGold);
            }

            if (_activeInspectTicket != null && _draggableLensImg != null)
            {
                bool active = _toolMode != InspectToolMode.None;
                _draggableLensImg.gameObject.SetActive(active);
                if (_uvSpotlightImg != null) _uvSpotlightImg.gameObject.SetActive(_toolMode == InspectToolMode.UVLamp);
                if (_uvAmbientDimImg != null)
                    _uvAmbientDimImg.color = _toolMode == InspectToolMode.UVLamp ? new Color(0.14f, 0.06f, 0.26f, 0.48f) : new Color(0f, 0f, 0f, 0f);

                if (_toolMode == InspectToolMode.Magnifier)
                {
                    _draggableLensImg.sprite = AssetRegistry.LoadSprite("Sprites/Props/loupe_ring");
                    if (_activeInspectDrag != null) _activeInspectDrag.LensVisualOffset = Vector2.zero;
                }
                else if (_toolMode == InspectToolMode.UVLamp)
                {
                    _draggableLensImg.sprite = AssetRegistry.LoadSprite("Sprites/Props/tool_uv_lamp");
                    // Offset flashlight handle cleanly to the right so the purple beam tip illuminates cursor center!
                    if (_activeInspectDrag != null) _activeInspectDrag.LensVisualOffset = new Vector2(36f, -6f);
                }

                if (_loupeZoomBadge != null && _toolMode != InspectToolMode.Magnifier)
                    _loupeZoomBadge.SetActive(false);

                if (_activeInspectDrag != null && active)
                    _activeInspectDrag.ForceUpdateAtCurrentPosition();
                else
                    UpdateSpatialLensReveal(new Vector2(_tamperTargetNormX, _tamperTargetNormY), _activeInspectTicket,
                        forceAutoRelic: _session != null && _session.Relics.AutoDetectsCounterfeitAndFakeBill());
            }

            // Also sync 500k banknote UV view if active!
            if (_activeBill500Event != null)
                ApplyBill500ToolVisuals();
        }

        private void UpdateSpatialLensReveal(Vector2 normPos, TicketData ticket, bool forceAutoRelic = false)
        {
            bool hasPhysicalTamper = ticket.TamperType == TamperType.ScrapedDigit || ticket.TamperType == TamperType.GluedDigit;
            bool inDigitsBand = normPos.x >= 0.28f && normPos.x <= 0.93f && normPos.y >= 0.14f && normPos.y <= 0.68f;

            // 1. 2x Magnified Digit Callout & 2D Spatial Tamper Reveal
            if (_tamperOverlayImg != null)
            {
                if (hasPhysicalTamper && (_toolMode == InspectToolMode.Magnifier || forceAutoRelic))
                {
                    float dist = Vector2.Distance(normPos, new Vector2(_tamperTargetNormX, _tamperTargetNormY));
                    float alpha = forceAutoRelic ? 0.96f : Mathf.Clamp01(1f - (dist - 0.05f) / 0.16f);
                    _tamperOverlayImg.color = new Color(1f, 1f, 1f, alpha);
                    if (alpha > 0.6f && !_discoveredFlawSoundPlayed)
                    {
                        _discoveredFlawSoundPlayed = true;
                        _audio?.PlaySfx("sfx_paper_slide", 0.7f);
                    }
                }
                else
                {
                    _tamperOverlayImg.color = new Color(1f, 1f, 1f, 0f);
                }
            }

            if (_loupeZoomBadge != null && _loupeZoomDigitText != null)
            {
                if (_toolMode == InspectToolMode.Magnifier && inDigitsBand)
                {
                    int hoveredIdx = Mathf.Clamp(Mathf.FloorToInt((normPos.x - 0.30f) / 0.61f * 6f), 0, 5);
                    string digits = (ticket.Digits ?? "000000").PadLeft(6, '0');
                    bool overTamper = hasPhysicalTamper && hoveredIdx == ticket.TamperedDigitIndex;
                    _loupeZoomBadge.SetActive(true);
                    _loupeZoomDigitText.text = digits[hoveredIdx].ToString();
                    _loupeZoomDigitText.color = overTamper ? UIPalette.DangerRed : new Color(0.32f, 0.06f, 0.08f, 1f);

                    if (_inspectCueText != null)
                    {
                        string cue = overTamper
                            ? (ticket.TamperType == TamperType.GluedDigit
                                ? GameLocalization.T(
                                    $"<color=#FF6666><b>[!] Số thứ {hoveredIdx + 1}: nổi viền keo dán lệch mép!</b></color>",
                                    $"<color=#FF6666><b>[!] Digit #{hoveredIdx + 1}: glued seam detected!</b></color>")
                                : GameLocalization.T(
                                    $"<color=#FF6666><b>[!] Số thứ {hoveredIdx + 1}: bị cạo xơ giấy, mực nhòe!</b></color>",
                                    $"<color=#FF6666><b>[!] Digit #{hoveredIdx + 1}: razor scrape & blur!</b></color>"))
                            : GameLocalization.T(
                                $"Số thứ {hoveredIdx + 1}: Mực sắc nét, mặt giấy láng mịn.",
                                $"Digit #{hoveredIdx + 1}: Crisp ink, smooth paper.");
                        UIBuilder.SetStyledText(_inspectCueText, cue);
                    }
                }
                else
                {
                    _loupeZoomBadge.SetActive(false);
                }
            }

            // 2. Spatial UV Spotlight Reveal (vivid cyan-violet lotus seal vs dead blank fake paper!)
            if (_uvOverlayImg != null)
            {
                if (_toolMode == InspectToolMode.UVLamp)
                {
                    float centerDist = Vector2.Distance(normPos, new Vector2(0.52f, 0.50f));
                    float reveal = Mathf.Clamp01(1.15f - centerDist * 1.45f);
                    if (ticket.HasValidUVWatermark)
                    {
                        _uvOverlayImg.color = new Color(1f, 1f, 1f, reveal * 0.96f);
                        if (_inspectCueText != null)
                        {
                            UIBuilder.SetStyledText(_inspectCueText, reveal > 0.45f
                                ? GameLocalization.T("<color=#44ECB8><b>[UV] Rõ hoa văn Bông Sen phát quang!</b></color>", "<color=#44ECB8><b>[UV] Glowing Lotus watermark verified!</b></color>")
                                : GameLocalization.T("Rê đèn UV vào giữa tờ vé để soi hoa văn...", "Sweep UV beam across center of ticket..."));
                        }
                    }
                    else
                    {
                        _uvOverlayImg.color = new Color(1f, 1f, 1f, 0f);
                        if (_inspectCueText != null)
                        {
                            UIBuilder.SetStyledText(_inspectCueText, reveal > 0.45f
                                ? GameLocalization.T("<color=#FF6666><b>[UV] Giấy tối lì — KHÔNG có hoa văn UV!</b></color>", "<color=#FF6666><b>[UV] Dead paper — NO UV watermark!</b></color>")
                                : GameLocalization.T("Rê đèn UV vào giữa tờ vé để soi hoa văn...", "Sweep UV beam across center of ticket..."));
                        }
                    }
                }
                else
                {
                    _uvOverlayImg.color = new Color(1f, 1f, 1f, 0f);
                }
            }
        }

        // --- SELLER CONSIGNMENT, LÔ ĐỀ, LÃO BẢY, GHOST BOAT & STREET EVENTS ---
        private void BuildSellerConsignmentMat(CustomerEncounter enc)
        {
            var mat = UIBuilder.CreatePixelBox("SellerMat", _mainMatRoot, Vector2.zero, Vector2.one, PixelBoxStyle.DeskMat);
            var seller = _session.Sellers.GetById(enc.SellerId);
            string sName = seller != null ? GameLocalization.SellerName(seller.Id, seller.Name) : "";
            string header = seller != null
                ? GameLocalization.T(
                    $"Sổ giao vé: <b>{sName}</b>  ·  Sáng lấy {seller.ConsignedToday} tờ  ·  Bán được {seller.ConsignedToday - seller.UnsoldToday} tờ  ·  Còn ế <b>{seller.UnsoldToday} tờ</b>",
                    $"Consignment: <b>{sName}</b>  ·  Took {seller.ConsignedToday}  ·  Sold {seller.ConsignedToday - seller.UnsoldToday}  ·  Unsold: <b>{seller.UnsoldToday}</b>")
                : GameLocalization.T("Chốt sổ người bán dạo", "Street Seller Settlement");
            UIBuilder.CreateText("Head", mat.transform, header, 12, UIPalette.GoldBright, TextAnchor.MiddleLeft,
                anchorMin: new Vector2(0.03f, 0.73f), anchorMax: new Vector2(0.97f, 0.940f), allowVerticalOverflow: false);

            var grid = UIBuilder.CreateRect("SellerChoices", mat.transform, new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.70f), Vector2.zero, Vector2.zero);
            var hlg = grid.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            hlg.childControlWidth = true; hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true; hlg.childForceExpandHeight = true;

            UIBuilder.CreatePixelButton("S_Fair", grid, GameLocalization.T("NHẬN LẠI VÉ Ế\nTRẢ ĐỦ HOA HỒNG", "ACCEPT UNSOLD\nPAY FAIR CUT"), PixelButtonStyle.LeafGreen, Color.white,
                () => { _audio?.PlaySfx("sfx_money_clink"); _session.ResolveSellerEncounter(SellerSettlementChoice.PayFairAndAcceptUnsold); }, 16);

            UIBuilder.CreatePixelButton("S_Cut", grid, GameLocalization.T("CẮT BỚT TIỀN\nHOA HỒNG LẺ", "SKIM THEIR\nCOMMISSION"), PixelButtonStyle.Gold, UIPalette.Ink,
                () => { _audio?.PlaySfx("sfx_money_clink"); _session.ResolveSellerEncounter(SellerSettlementChoice.CutCommission); }, 16);

            // Only show "Force Unsold" when the seller actually has unsold tickets!
            if (seller == null || seller.UnsoldToday > 0)
            {
                UIBuilder.CreatePixelButton("S_Force", grid, GameLocalization.T("BẮT HỌ TỰ ÔM\nĐỐNG VÉ Ế", "FORCE THEM TO\nEAT UNSOLD LOSS"), PixelButtonStyle.Wood, UIPalette.PaperLight,
                    () => { _audio?.PlaySfx("sfx_stamp_reject"); _session.ResolveSellerEncounter(SellerSettlementChoice.ForceUnsoldOnSeller); }, 16);
            }

            UIBuilder.CreatePixelButton("S_Scam", grid, GameLocalization.T("GHI KHỐNG SỔ\nQUỴT TIỀN CỌC!", "RIG LEDGER &\nSTIFF DEPOSIT!"), PixelButtonStyle.RedLacquer, UIPalette.GoldBright,
                () => { _audio?.PlaySfx("sfx_lose_thud"); _session.ResolveSellerEncounter(SellerSettlementChoice.ScamWithholdCash); }, 16);

            if (_session.Stats.UnlockedCounterfeit)
            {
                UIBuilder.CreatePixelButton("S_Fake", grid, GameLocalization.T("TRỘN VÉ GIẢ\nSAI ĐI ĐỔI HỘ", "SLIP FAKE TICKET\nAS SCAPEGOAT"), PixelButtonStyle.RedLacquer, Color.white,
                    () => { _audio?.PlaySfx("sfx_drawer_slam"); _session.ResolveSellerEncounter(SellerSettlementChoice.PushFakeTicketScapegoat); }, 16);
            }
        }

        private void BuildLoDeSlipDesk(CustomerEncounter enc)
        {
            var slip = UIBuilder.CreatePixelBox("LoDeSlip", _mainMatRoot, new Vector2(0.06f, 0.05f), new Vector2(0.94f, 0.95f), PixelBoxStyle.Paper);
            string kind = enc.RequestedBetType == LoDeBetType.BaoLo
                ? GameLocalization.T("BAO LÔ 18 LÔ", "ALL-18 BAO LO")
                : GameLocalization.T("ĐẦU ĐUÔI (CHUNG CAO!)", "HEAD/TAIL (HIGH PAYOUT!)");
            UIBuilder.CreateText("SlipBody", slip.transform,
                GameLocalization.T(
                    $"<color=#9E1B22><b>TỜ PHƠI GHI SỐ MẬT</b></color>\nĐài: <b>{enc.RequestedStationCode}</b>   ·   Con số: <color=#9E1B22><b>[{enc.RequestedTwoDigits}]</b></color>   ·   Kiểu đánh: <b>{kind}</b>\nTiền xác đặt trên bàn: <b>{SurvivalStats.FormatVnd(enc.RequestedBetStake)}</b>",
                    $"<color=#9E1B22><b>UNDERGROUND BETTING SLIP</b></color>\nStation: <b>{enc.RequestedStationCode}</b>   ·   Digits: <color=#9E1B22><b>[{enc.RequestedTwoDigits}]</b></color>   ·   Type: <b>{kind}</b>\nStake on desk: <b>{SurvivalStats.FormatVnd(enc.RequestedBetStake)}</b>"),
                12, UIPalette.Ink, TextAnchor.MiddleLeft, anchorMin: new Vector2(0.04f, 0.42f), anchorMax: new Vector2(0.96f, 0.935f), allowVerticalOverflow: false);

            UIBuilder.CreatePixelButton("WriteBet", slip.transform, GameLocalization.T("KÉO GẦM BÀN GHI PHƠI & THU TIỀN", "RECORD SECRET BET & TAKE STAKE"), PixelButtonStyle.RedLacquer, UIPalette.GoldBright,
                () => { _audio?.PlaySfx("sfx_drawer_open"); _session.ResolveLoDeEncounter(true); }, 16, new Vector2(0.04f, 0.08f), new Vector2(0.50f, 0.36f));

            UIBuilder.CreatePixelButton("RefuseBet", slip.transform, GameLocalization.T("XUA TAY: SẠP CHỈ BÁN VÉ NHÀ NƯỚC", "REFUSE: STATE TICKETS ONLY"), PixelButtonStyle.LeafGreen, Color.white,
                () => { _audio?.PlaySfx("sfx_stamp_reject"); _session.ResolveLoDeEncounter(false); }, 16, new Vector2(0.53f, 0.08f), new Vector2(0.96f, 0.36f));
        }

        private void BuildBayDaoLamDesk()
        {
            var mat = UIBuilder.CreatePixelBox("BayMat", _mainMatRoot, new Vector2(0.06f, 0.05f), new Vector2(0.94f, 0.95f), PixelBoxStyle.DeskMat);
            UIBuilder.CreateSprite("RazorProp", mat.transform, new Vector2(0.04f, 0.44f), new Vector2(0.20f, 0.88f), "Sprites/Props/tool_razor");
            UIBuilder.CreateText("BayTxt", mat.transform,
                GameLocalization.T(
                    "<color=#FFE47A><b>ĐỒ NGHỀ LÃO BẢY ĐẶT LÊN BÀN</b></color>\nMột hộp lưỡi dao lam mỏng với lọ keo dán giấy cũ. Nhận lời là dưới hộc bàn của bạn sẽ có thêm bàn cạo sửa vé tuồn đi tỉnh khác...",
                    "<color=#FFE47A><b>OLD BAY'S FORGERY KIT ON THE DESK</b></color>\nA box of thin razor blades and old paper glue. Accept to unlock the counterfeit bench inside your under-desk drawer..."),
                18, UIPalette.PaperLight, TextAnchor.UpperLeft, anchorMin: new Vector2(0.22f, 0.42f), anchorMax: new Vector2(0.96f, 0.94f));

            UIBuilder.CreatePixelButton("JoinBay", mat.transform, GameLocalization.T("CẤT HỘP DAO LAM XUỐNG GẦM BÀN", "STASH RAZOR KIT UNDER DESK"), PixelButtonStyle.RedLacquer, UIPalette.GoldBright,
                () => { _audio?.PlaySfx("sfx_razor_scrape"); _session.ResolveCounterfeitRecruitment(true); }, 16, new Vector2(0.04f, 0.08f), new Vector2(0.50f, 0.36f));

            UIBuilder.CreatePixelButton("KickBay", mat.transform, GameLocalization.T("ĐẨY TRẢ ĐỒ NGHỀ, ĐUỔI LÃO ĐI", "PUSH KIT BACK & SEND HIM AWAY"), PixelButtonStyle.LeafGreen, Color.white,
                () => { _audio?.PlaySfx("sfx_stamp_reject"); _session.ResolveCounterfeitRecruitment(false); }, 16, new Vector2(0.53f, 0.08f), new Vector2(0.96f, 0.36f));
        }

        // --- FULL 3-STATION 15:45 CUTOFF WITH CAP (MAX 3) & AFFORDABILITY GUARD ---
        private void BuildCutoff1545Desk()
        {
            var stations = _session.Lottery.GetStationsForDay(_session.Stats.CurrentDay);
            if (string.IsNullOrEmpty(_cutoffStationTab) || !stations.Any(s => s.Code == _cutoffStationTab))
                _cutoffStationTab = stations[0].Code;

            var mat = UIBuilder.CreatePixelBox("CutoffMat", _mainMatRoot, Vector2.zero, Vector2.one, PixelBoxStyle.DeskMat);
            long totalHoldCost = _selectedHeldIds.Count * SurvivalStats.TicketWholesaleCost;
            string clueStr = !string.IsNullOrEmpty(_session.Stats.ClueDigitHint)
                ? GameLocalization.T($" · Tin đồn: [{_session.Stats.ClueDigitHint}]", $" · Clue: [{_session.Stats.ClueDigitHint}]")
                : "";
            UIBuilder.CreateText("CutTitle", mat.transform,
                GameLocalization.T(
                    $"<color=#FFE47A><b>15:45 TRẢ VÉ Ế</b></color> · Giữ tối đa {GameSessionController.MaxHeldUnsoldTicketsPerDay} tờ (<b>{_selectedHeldIds.Count}/{GameSessionController.MaxHeldUnsoldTicketsPerDay}</b> · {SurvivalStats.FormatVnd(totalHoldCost)}){clueStr}",
                    $"<color=#FFE47A><b>15:45 UNSOLD CUTOFF</b></color> · Keep max {GameSessionController.MaxHeldUnsoldTicketsPerDay} (<b>{_selectedHeldIds.Count}/{GameSessionController.MaxHeldUnsoldTicketsPerDay}</b> · {SurvivalStats.FormatVnd(totalHoldCost)}){clueStr}"),
                12, UIPalette.PaperLight, TextAnchor.MiddleLeft, anchorMin: new Vector2(0.025f, 0.80f), anchorMax: new Vector2(0.705f, 0.945f), allowVerticalOverflow: false);

            var start1615Btn = UIBuilder.CreatePixelButton("Start1615Btn", mat.transform, GameLocalization.T("BẬT ĐÀI 16:15 >>", "START 16:15 RADIO >>"), PixelButtonStyle.RedLacquer, UIPalette.GoldBright,
                () =>
                {
                    _audio?.PlaySfx("jingle_radio_1615");
                    var chosen = new List<string>(_selectedHeldIds);
                    _selectedHeldIds.Clear();
                    _session.ConfirmCutoffAndRun1615Draw(chosen);
                }, 16, new Vector2(0.71f, 0.79f), new Vector2(0.98f, 0.97f));
            start1615Btn.GetComponent<Image>().pixelsPerUnitMultiplier = 2f;
            UIBuilder.EnsureMinTouchTarget(start1615Btn.GetComponent<RectTransform>(), 44f, 36f);

            // 3 Station Tabs cleanly separated above CutoffTickets
            var tabRow = UIBuilder.CreateRect("CutoffTabs", mat.transform, new Vector2(0.02f, 0.635f), new Vector2(0.98f, 0.775f), Vector2.zero, Vector2.zero);
            var thlg = tabRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            thlg.spacing = 6f;
            thlg.childControlWidth = true; thlg.childControlHeight = true;
            thlg.childForceExpandWidth = true; thlg.childForceExpandHeight = true;

            foreach (var st in stations)
            {
                string code = st.Code;
                bool active = _cutoffStationTab == code;
                int heldInSt = _session.RackTickets.Count(t => t.StationCode == code && _selectedHeldIds.Contains(t.TicketId));
                string stDisp = GameLocalization.StationName(code, st.DisplayName);
                string label = heldInSt > 0 ? $"{stDisp} ({heldInSt})" : stDisp;
                var ctBtn = UIBuilder.CreatePixelButton($"CTab_{code}", tabRow, label,
                    active ? PixelButtonStyle.Gold : PixelButtonStyle.Wood,
                    active ? UIPalette.Ink : UIPalette.PaperLight,
                    () => { _audio?.PlaySfx("sfx_paper_slide"); _cutoffStationTab = code; Refresh(); }, 16);
                ctBtn.GetComponent<Image>().pixelsPerUnitMultiplier = 2f;
            }

            var gridRt = UIBuilder.CreateRect("CutoffTickets", mat.transform, new Vector2(0.02f, 0.04f), new Vector2(0.98f, 0.615f), Vector2.zero, Vector2.zero);
            gridRt.gameObject.AddComponent<RectMask2D>();
            var glg = gridRt.gameObject.AddComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(200f, 44f);
            glg.spacing = new Vector2(6f, 6f);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 3;
            var fitter = gridRt.gameObject.AddComponent<ResponsiveGridFitter>();
            fitter.Columns = 3;
            fitter.Rows = 2;
            fitter.MaxCellHeight = 46f;

            foreach (var ticket in _session.RackTickets.Where(t => t.StationCode == _cutoffStationTab).Take(6))
            {
                bool held = _selectedHeldIds.Contains(ticket.TicketId);
                CreatePhysicalTicketSlip(gridRt, ticket, held, () =>
                {
                    if (held)
                    {
                        _audio?.PlaySfx("sfx_paper_slide");
                        _selectedHeldIds.Remove(ticket.TicketId);
                        Refresh();
                        return;
                    }
                    if (_selectedHeldIds.Count >= GameSessionController.MaxHeldUnsoldTicketsPerDay)
                    {
                        _audio?.PlaySfx("sfx_stamp_reject", 0.6f);
                        _riverView?.ShowToast(GameLocalization.T(
                            $"Chỉ giữ lại tối đa {GameSessionController.MaxHeldUnsoldTicketsPerDay} tờ vé ế mỗi chiều!",
                            $"You can hold at most {GameSessionController.MaxHeldUnsoldTicketsPerDay} unsold tickets per day!"));
                        return;
                    }
                    long nextCost = (_selectedHeldIds.Count + 1) * SurvivalStats.TicketWholesaleCost;
                    if (!_session.Stats.CanAfford(nextCost))
                    {
                        _audio?.PlaySfx("sfx_stamp_reject", 0.6f);
                        _riverView?.ShowToast(GameLocalization.T(
                            "Trong két không đủ tiền mặt giữ thêm tờ vé này!",
                            "Not enough cash in the till to hold another ticket!"));
                        return;
                    }
                    _audio?.PlaySfx("sfx_paper_slide");
                    _selectedHeldIds.Add(ticket.TicketId);
                    Refresh();
                });
            }
        }

        private void BuildGhostBoatInspectionDesk(CustomerEncounter enc)
        {
            var mat = UIBuilder.CreatePixelBox("GhostMat", _mainMatRoot, Vector2.zero, Vector2.one, PixelBoxStyle.DarkLedger);
            bool autoSeen = _session.Relics.NegatesPowerOutage();
            string initNote = (_toolMode == InspectToolMode.UVLamp || autoSeen)
                ? "Sprites/Props/money_ghost"
                : "Sprites/Props/money_vnd";
            var noteImg = UIBuilder.CreateSprite("EerieBill", mat.transform, new Vector2(0.03f, 0.28f), new Vector2(0.32f, 0.90f), initNote);

            bool hasUv = _session.Stats.HasUpgrade("uv_lamp") || autoSeen;
            string ghostBtnLbl = autoSeen
                ? GameLocalization.T("[OK] ĐÈN DẦU ĐÃ SOI THẤU", "[OK] OIL LAMP REVEALED")
                : (hasUv ? GameLocalization.T("RỌI ĐÈN UV", "SHINE UV LAMP") : GameLocalization.T("ĐÈN UV (CHƯA SẮM)", "UV LAMP (LOCKED)"));
            var ghostUvBtn = UIBuilder.CreatePixelButton("GhostUVBtn", mat.transform, ghostBtnLbl,
                PixelButtonStyle.Wood, autoSeen ? UIPalette.OccultGlow : (hasUv ? UIPalette.OccultGlow : UIPalette.MutedGold), () =>
            {
                if (autoSeen) return;
                if (!hasUv)
                {
                    _audio?.PlaySfx("sfx_stamp_reject", 0.6f);
                    _riverView?.ShowToast(GameLocalization.T("Chưa sắm Đèn UV để soi tờ tiền lạ này!", "UV Lamp required to inspect this eerie bill!"));
                    return;
                }
                _audio?.PlaySfx("sfx_ghost_whisper");
                _toolMode = _toolMode == InspectToolMode.UVLamp ? InspectToolMode.None : InspectToolMode.UVLamp;
                noteImg.sprite = AssetRegistry.LoadSprite(_toolMode == InspectToolMode.UVLamp ? "Sprites/Props/money_ghost" : "Sprites/Props/money_vnd");
            }, 16, new Vector2(0.04f, 0.05f), new Vector2(0.31f, 0.24f));
            ghostUvBtn.interactable = !autoSeen;

            UIBuilder.CreateText("GhostTxt", mat.transform,
                GameLocalization.T(
                    $"Tờ vé đặt trên bàn ướt sũng nước sông, in ngày mở thưởng của <b>Ngày {_session.Stats.CurrentDay + 1}</b>.\nNhận lời khấn này sẽ biết trước 2 số cuối Giải Đặc Biệt chiều mai...",
                    $"The soaked ticket on your desk bears <b>Day {_session.Stats.CurrentDay + 1}</b>'s future draw date.\nAccepting reveals tomorrow's winning last two digits..."),
                18, UIPalette.PaperLight, TextAnchor.UpperLeft, anchorMin: new Vector2(0.35f, 0.42f), anchorMax: new Vector2(0.97f, 0.94f));

            UIBuilder.CreatePixelButton("TakePact", mat.transform, GameLocalization.T("NHẬN TỜ TIỀN & NGHE SỐ NGÀY MAI", "ACCEPT BILL & LEARN TOMORROW'S TAIL"), PixelButtonStyle.RedLacquer, UIPalette.OccultGlow,
                () => { _audio?.PlaySfx("sfx_ghost_whisper"); _session.ResolveGhostBoatEncounter(true); }, 16, new Vector2(0.35f, 0.06f), new Vector2(0.67f, 0.34f));

            UIBuilder.CreatePixelButton("RefusePact", mat.transform, GameLocalization.T("CHẮP TAY KHẤN TỪ CHỐI", "BOW & REFUSE THE BARGAIN"), PixelButtonStyle.LeafGreen, Color.white,
                () => { _audio?.PlaySfx("sfx_match_incense"); _session.ResolveGhostBoatEncounter(false); }, 16, new Vector2(0.69f, 0.06f), new Vector2(0.97f, 0.34f));
        }

        private void BuildStoryOrStreetEventMat(CustomerEncounter enc, bool bookOpen)
        {
            var ev = enc.StreetEvent;
            if (ev == null) return;

            // UPGRADED Spatial UV Drag Inspection on the 500.000đ Banknote (Real cyan polymer thread vs Fake magenta blotch!)
            if (ev.Kind == StreetEventKind.FakeBill500kScam)
            {
                _activeBill500Event = ev;
                var mat = UIBuilder.CreatePixelBox("Bill500Mat", _mainMatRoot, Vector2.zero, Vector2.one, PixelBoxStyle.DeskMat);

                // Base banknote always stays visually clean (never permanently swaps grey!)
                var billImg = UIBuilder.CreateSprite("Bill500", mat.transform, new Vector2(0.03f, 0.32f), new Vector2(0.47f, 0.94f), "Sprites/Props/money_500k_real", preserveAspect: false);

                _bill500UvDimImg = UIBuilder.CreateDimmer("BillUVDim", billImg.transform, new Color(0.14f, 0.06f, 0.26f, 0f));
                _bill500UvDimImg.raycastTarget = false;

                string uvOverlayPath = ev.BillIsFake500k ? "Sprites/Props/bill_500k_uv_fake" : "Sprites/Props/bill_500k_uv_real";
                _bill500UvOverlayImg = UIBuilder.CreateSprite("BillUVSeal", billImg.transform, Vector2.zero, Vector2.one, uvOverlayPath, preserveAspect: false, tint: new Color(1f, 1f, 1f, 0f));
                _bill500UvOverlayImg.raycastTarget = false;

                var spotRt = UIBuilder.CreateRect("BillUVSpot", billImg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-56f, -56f), new Vector2(56f, 56f));
                _bill500SpotlightImg = spotRt.gameObject.AddComponent<Image>();
                _bill500SpotlightImg.sprite = AssetRegistry.LoadSprite("Sprites/Props/uv_beam_glow");
                _bill500SpotlightImg.raycastTarget = false;
                _bill500SpotlightImg.gameObject.SetActive(false);

                var lensRt = UIBuilder.CreateRect("BillUVLamp", billImg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-42f, -42f), new Vector2(42f, 42f));
                _bill500LensImg = lensRt.gameObject.AddComponent<Image>();
                _bill500LensImg.sprite = AssetRegistry.LoadSprite("Sprites/Props/tool_uv_lamp");
                _bill500LensImg.preserveAspect = true;
                _bill500LensImg.raycastTarget = false;
                _bill500LensImg.gameObject.SetActive(false);

                var hitPadRt = UIBuilder.CreateRect("BillTouchPad", billImg.transform, Vector2.zero, Vector2.one, new Vector2(-14f, -20f), new Vector2(14f, 10f));
                hitPadRt.gameObject.AddComponent<Image>().color = Color.clear;

                _bill500Drag = hitPadRt.gameObject.AddComponent<DraggableInspectLens>();
                _bill500Drag.LensGraphic = lensRt;
                _bill500Drag.SpotlightGraphic = spotRt;
                _bill500Drag.DocumentArea = billImg.rectTransform;
                _bill500Drag.LensVisualOffset = new Vector2(36f, -6f);
                _bill500Drag.IsToolActive = () => _toolMode == InspectToolMode.UVLamp;
                _bill500Drag.OnEmptyToolTap = () =>
                {
                    if (_bill500CueText != null)
                        UIBuilder.SetStyledText(_bill500CueText, GameLocalization.T(
                            "<b>Bật Đèn UV rồi rê lên tờ 500k!</b>",
                            "<b>Turn on UV Lamp & sweep the 500k bill!</b>"));
                };
                _bill500Drag.OnLensMovedNormalized = normPos => UpdateBill500SpatialUV(normPos, ev);

                _bill500CueText = UIBuilder.CreateText("BillCue", mat.transform,
                    GameLocalization.T("Bật <b>Đèn UV</b> rọi giữa tờ tiền & cửa sổ.", "Turn on <b>UV Lamp</b> to check thread & window."),
                    16, UIPalette.GoldBright, TextAnchor.MiddleCenter, anchorMin: new Vector2(0.02f, 0.20f), anchorMax: new Vector2(0.48f, 0.31f), padding: new Vector2(2f, 0f), allowVerticalOverflow: false);

                bool hasUv = _session.Stats.HasUpgrade("uv_lamp") || _session.Relics.AutoDetectsFake500kBill();
                var uvBtn = UIBuilder.CreatePixelButton("ToggleBillUV", mat.transform,
                    hasUv ? GameLocalization.T("BẬT ĐÈN UV RỌI TỜ 500K", "TURN ON UV LAMP (500K)") : GameLocalization.T("ĐÈN UV (CHƯA SẮM)", "UV LAMP (LOCKED)"),
                    PixelButtonStyle.Wood, hasUv ? UIPalette.GoldBright : UIPalette.MutedGold,
                    () =>
                    {
                        if (!hasUv)
                        {
                            _audio?.PlaySfx("sfx_stamp_reject", 0.6f);
                            _riverView?.ShowToast(GameLocalization.T(
                                "Chưa sắm Đèn UV! Tối nay ghé Sổ Đêm mua (400k).",
                                "UV Lamp not owned! Buy it in the Night Ledger (400k)."));
                            return;
                        }
                        _audio?.PlaySfx("sfx_ui_click");
                        _toolMode = _toolMode == InspectToolMode.UVLamp ? InspectToolMode.None : InspectToolMode.UVLamp;
                        ApplyBill500ToolVisuals();
                    }, 16, new Vector2(0.03f, 0.03f), new Vector2(0.47f, 0.19f));
                uvBtn.GetComponent<Image>().pixelsPerUnitMultiplier = 2f;
                _bill500BtnImg = uvBtn.GetComponent<Image>();
                _bill500BtnTxt = uvBtn.GetComponentInChildren<Text>();

                ApplyBill500ToolVisuals();
                if (_session.Relics.AutoDetectsFake500kBill())
                    UpdateBill500SpatialUV(new Vector2(0.70f, 0.50f), ev, forceAuto: true);

                var acts = UIBuilder.CreateRect("BillDecisions", mat.transform, new Vector2(0.50f, 0.05f), new Vector2(0.98f, 0.94f), Vector2.zero, Vector2.zero);
                var vlg = acts.gameObject.AddComponent<VerticalLayoutGroup>();
                vlg.spacing = 6f;
                vlg.childControlWidth = true; vlg.childControlHeight = true;
                vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = true;

                UIBuilder.CreatePixelButton("B0", acts, ev.OptionALabel, PixelButtonStyle.LeafGreen, Color.white, () => { _audio?.PlaySfx("sfx_money_clink"); _session.ResolveStoryOrStreetEvent(0); }, 16);
                UIBuilder.CreatePixelButton("B1", acts, ev.OptionBLabel, PixelButtonStyle.PaperTag, UIPalette.Ink, () => { _audio?.PlaySfx("sfx_stamp_reject"); _session.ResolveStoryOrStreetEvent(1); }, 16);
                UIBuilder.CreatePixelButton("B2", acts, ev.OptionCLabel, PixelButtonStyle.RedLacquer, UIPalette.GoldBright, () => { _audio?.PlaySfx("sfx_police_siren"); _session.ResolveStoryOrStreetEvent(2); }, 16);
                return;
            }

            // Snatch Thief Reflex Mini-Game!
            if (ev.Kind == StreetEventKind.SnatchThiefDistraction)
            {
                _thiefReflexActive = true;
                _thiefMaxTime = 2.4f + _session.Relics.GetReactionBonusSeconds();
                _thiefTimer = _thiefMaxTime;

                var box = UIBuilder.CreatePixelBox("ThiefMat", _mainMatRoot, Vector2.zero, Vector2.one, PixelBoxStyle.Danger);
                _thiefHandRt = UIBuilder.CreateSprite("Hand", box.transform, new Vector2(0.04f, 0.20f), new Vector2(0.26f, 0.86f), "Sprites/Props/thief_hand").rectTransform;

                _thiefTimerText = UIBuilder.CreateText("TClock", box.transform,
                    GameLocalization.T($"CHỤP TAY KẺ TRỘM ({_thiefTimer:0.0}s)!", $"GRAB THE THIEF ({_thiefTimer:0.0}s)!"),
                    24, UIPalette.GoldBright,
                    TextAnchor.MiddleCenter, useTitleFont: true, anchorMin: new Vector2(0.28f, 0.56f), anchorMax: new Vector2(0.96f, 0.94f));

                UIBuilder.CreatePixelButton("GrabHand", box.transform, ev.OptionALabel, PixelButtonStyle.Gold, UIPalette.Ink, () =>
                {
                    _thiefReflexActive = false;
                    _audio?.PlaySfx("sfx_drawer_slam");
                    _session.ResolveStoryOrStreetEvent(0, reflexSuccess: true);
                }, 20, new Vector2(0.30f, 0.10f), new Vector2(0.94f, 0.50f));
                return;
            }

            // General Story Arc / Street Event Decisions (Strictly guards unaffordable options!)
            var card = UIBuilder.CreatePixelBox("StoryMat", _mainMatRoot, Vector2.zero, Vector2.one, PixelBoxStyle.DeskMat);
            string propSp = (ev.Kind == StreetEventKind.PawnWeddingRingOffer || ev.Kind == StreetEventKind.PawnRingWifeCrying)
                ? "Sprites/Props/wedding_ring"
                : (ev.Kind == StreetEventKind.RiverSpiritOldTicket || ev.Kind == StreetEventKind.RiverSpiritFinalVow ? "Sprites/Props/altar_cursed" : "Sprites/Props/newspaper_morning");

            UIBuilder.CreateSprite("PropIcon", card.transform, new Vector2(0.03f, 0.20f), new Vector2(0.18f, 0.82f), propSp);
            UIBuilder.CreateText("EvHead", card.transform, ev.Title.ToUpperInvariant(), 12, UIPalette.GoldBright, TextAnchor.MiddleLeft,
                useTitleFont: false, anchorMin: new Vector2(0.20f, 0.79f), anchorMax: new Vector2(0.97f, 0.940f), allowVerticalOverflow: false);

            var btns = UIBuilder.CreateRect("Opts", card.transform, new Vector2(0.20f, 0.06f), new Vector2(0.97f, 0.76f), Vector2.zero, Vector2.zero);
            var svlg = btns.gameObject.AddComponent<VerticalLayoutGroup>();
            svlg.spacing = 6f;
            svlg.childControlWidth = true; svlg.childControlHeight = true;
            svlg.childForceExpandWidth = true; svlg.childForceExpandHeight = true;

            AddGuardedStoryButton(btns, "OA", ev, 0, ev.OptionALabel, PixelButtonStyle.LeafGreen, Color.white);
            AddGuardedStoryButton(btns, "OB", ev, 1, ev.OptionBLabel, PixelButtonStyle.RedLacquer, UIPalette.GoldBright);
            AddGuardedStoryButton(btns, "OC", ev, 2, ev.OptionCLabel, PixelButtonStyle.Wood, UIPalette.PaperLight);
        }

        private void AddGuardedStoryButton(Transform parent, string name, StreetEventData ev, int idx, string label, PixelButtonStyle style, Color textColor)
        {
            if (string.IsNullOrEmpty(label)) return;
            long cost = _session.GetStoryChoiceCost(ev, idx);
            bool canAfford = _session.Stats.CanAfford(cost);
            string shownLabel = canAfford ? label : GameLocalization.T($"{label} (Thiếu {SurvivalStats.FormatVnd(cost)})", $"{label} (Need {SurvivalStats.FormatVnd(cost)})");
            var btn = UIBuilder.CreatePixelButton(name, parent, shownLabel,
                canAfford ? style : PixelButtonStyle.Wood,
                canAfford ? textColor : UIPalette.Paper,
                () => { _audio?.PlaySfx("sfx_ui_click"); _session.ResolveStoryOrStreetEvent(idx); },
                16, useBodyFont: true);
            btn.interactable = canAfford;
        }

        private void ApplyBill500ToolVisuals()
        {
            bool on = _toolMode == InspectToolMode.UVLamp;
            bool hasUv = _session != null && (_session.Stats.HasUpgrade("uv_lamp") || _session.Relics.AutoDetectsFake500kBill());
            if (_bill500BtnImg != null && _bill500BtnTxt != null)
            {
                _bill500BtnImg.sprite = AssetRegistry.LoadSprite(on ? "Sprites/UI/ui_button_gold" : "Sprites/UI/ui_button");
                _bill500BtnTxt.text = !hasUv
                    ? GameLocalization.T("ĐÈN UV (CHƯA SẮM)", "UV LAMP (LOCKED)")
                    : (on ? GameLocalization.T("[OK] ĐANG RỌI UV (KÉO TRÊN TIỀN)", "[OK] UV ACTIVE (SWEEP BILL)") : GameLocalization.T("BẬT ĐÈN UV RỌI TỜ 500K", "TURN ON UV LAMP (500K)"));
                _bill500BtnTxt.color = on ? UIPalette.Ink : (hasUv ? UIPalette.GoldBright : UIPalette.MutedGold);
            }
            if (_bill500LensImg != null) _bill500LensImg.gameObject.SetActive(on);
            if (_bill500SpotlightImg != null) _bill500SpotlightImg.gameObject.SetActive(on);
            if (_bill500UvDimImg != null)
                _bill500UvDimImg.color = on ? new Color(0.14f, 0.06f, 0.26f, 0.50f) : new Color(0f, 0f, 0f, 0f);
            if (_bill500Drag != null && on)
                _bill500Drag.ForceUpdateAtCurrentPosition();
            else if (_activeBill500Event != null && _session != null && _session.Relics.AutoDetectsFake500kBill())
                UpdateBill500SpatialUV(new Vector2(0.70f, 0.50f), _activeBill500Event, forceAuto: true);
            else if (_bill500UvOverlayImg != null)
                _bill500UvOverlayImg.color = new Color(1f, 1f, 1f, 0f);
        }

        private void UpdateBill500SpatialUV(Vector2 normPos, StreetEventData ev, bool forceAuto = false)
        {
            if (_bill500UvOverlayImg == null) return;
            if (_toolMode != InspectToolMode.UVLamp && !forceAuto)
            {
                _bill500UvOverlayImg.color = new Color(1f, 1f, 1f, 0f);
                return;
            }
            // Security thread at x=0.46, polymer window at x=0.80 -> sweeping right half reveals clearly!
            float distToZone = Mathf.Min(
                Vector2.Distance(normPos, new Vector2(0.47f, 0.50f)),
                Vector2.Distance(normPos, new Vector2(0.80f, 0.50f)));
            float alpha = forceAuto ? 0.96f : Mathf.Clamp01(1.15f - distToZone * 1.9f) * 0.96f;
            _bill500UvOverlayImg.color = new Color(1f, 1f, 1f, alpha);

            if (alpha > 0.55f)
            {
                if (!_billUvSoundPlayed)
                {
                    _billUvSoundPlayed = true;
                    _audio?.PlaySfx("sfx_paper_slide", 0.65f);
                }
                if (_bill500CueText != null)
                {
                    UIBuilder.SetStyledText(_bill500CueText, ev.BillIsFake500k
                        ? GameLocalization.T("<color=#FF6666><b>[UV] Mất dây bảo hiểm, cửa sổ đục (TIỀN GIẢ)!</b></color>", "<color=#FF6666><b>[UV] Missing thread & cloudy window (FAKE)!</b></color>")
                        : GameLocalization.T("<color=#44ECB8><b>[UV] Sáng dây bảo hiểm & hoa sen (TIỀN THẬT)!</b></color>", "<color=#44ECB8><b>[UV] Glowing thread & lotus verified (REAL)!</b></color>"));
                }
            }
            else if (_bill500CueText != null)
            {
                UIBuilder.SetStyledText(_bill500CueText, GameLocalization.T(
                    "Rê đèn UV qua giữa tờ tiền & cửa sổ phải...",
                    "Sweep UV beam over center & right window..."));
            }
        }

        private void CreatePhysicalTicketSlip(Transform parent, TicketData ticket, bool selected, Action onClick)
        {
            var st = _session.Lottery.GetStationByCode(ticket.StationCode);
            var go = new GameObject($"Slip_{ticket.TicketId}", typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var img = go.AddComponent<Image>();
            img.sprite = AssetRegistry.LoadSprite(st.TicketSpritePath);
            img.color = selected ? new Color(1f, 0.94f, 0.62f, 1f) : Color.white;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());

            bool isClueMatch = !string.IsNullOrEmpty(_session.Stats.ClueDigitHint) && ticket.LastTwoDigits == _session.Stats.ClueDigitHint && _session.Phase == DayPhase.CutoffReturn1545;
            string badge = selected ? " [OK]" : (isClueMatch ? " [*]" : "");
            UIBuilder.CreateText("St", go.transform, $"{ticket.StationCode}{badge}", 8, UIPalette.PaperLight, TextAnchor.MiddleLeft,
                useTitleFont: true, anchorMin: new Vector2(0.06f, 0.67f), anchorMax: new Vector2(0.94f, 0.95f), pixelShadow: true, padding: Vector2.zero, forceDigitFont: true);
            UIBuilder.CreateText("Num", go.transform, ticket.Digits, 16, new Color(0.50f, 0.05f, 0.08f, 1f), TextAnchor.MiddleCenter,
                useTitleFont: true, anchorMin: new Vector2(0.28f, 0.12f), anchorMax: new Vector2(0.93f, 0.65f), padding: Vector2.zero, forceDigitFont: true);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            // PC Keyboard Shortcuts working cleanly under BOTH New Input System (1) & Legacy (0/2)!
            if (!DrawersAndMiniGamesUI.IsAnyModalOpen)
            {
                if (_activeInspectTicket != null)
                {
                    if (GameBootstrap.WasKeyPressedThisFrame(KeyCode.Alpha1, "digit1Key")) SwitchInspectToolInPlace(InspectToolMode.Magnifier);
                    if (GameBootstrap.WasKeyPressedThisFrame(KeyCode.Alpha2, "digit2Key")) SwitchInspectToolInPlace(InspectToolMode.UVLamp);
                }
                else if (_activeBill500Event != null && GameBootstrap.WasKeyPressedThisFrame(KeyCode.Alpha2, "digit2Key"))
                {
                    SwitchInspectToolInPlace(InspectToolMode.UVLamp);
                }
                if (GameBootstrap.WasKeyPressedThisFrame(KeyCode.Tab, "tabKey") && _session != null && _session.Phase != DayPhase.Title && _session.Phase != DayPhase.Ending)
                {
                    ToggleSideBook(_session.Phase == DayPhase.EveningPayout ? SideBookMode.ResultsSheet : SideBookMode.DreamBook);
                }
            }

            // Gentle live riverside workday clock tick (pauses cleanly when any modal is open!)
            if (_session != null && !DrawersAndMiniGamesUI.IsAnyModalOpen &&
                _session.Phase == DayPhase.SellingAndEvents &&
                _session.ActiveEncounter != null && !_session.ActiveEncounter.IsStoryScripted)
            {
                _workdayTickAccum += dt;
                if (_workdayTickAccum >= 2.5f)
                {
                    _workdayTickAccum = 0f;
                    if (_session.Clock.CurrentMinute < DayClock.CutoffMinute - 15)
                        _session.Clock.AdvanceMinutes(5);
                }
            }

            if (_thiefReflexActive && !DrawersAndMiniGamesUI.IsAnyModalOpen)
            {
                _thiefTimer -= dt;
                float prog = 1f - Mathf.Clamp01(_thiefTimer / Mathf.Max(0.1f, _thiefMaxTime));
                if (_thiefHandRt != null)
                {
                    float x = Mathf.Clamp(0.04f + prog * 0.22f, 0.04f, 0.26f);
                    _thiefHandRt.anchorMin = new Vector2(x, 0.20f);
                    _thiefHandRt.anchorMax = new Vector2(x + 0.22f, 0.86f);
                }
                if (_thiefTimerText != null)
                    _thiefTimerText.text = GameLocalization.T(
                        $"CHỤP TAY KẺ TRỘM ({Mathf.Max(0f, _thiefTimer):0.0}s)!",
                        $"GRAB THE THIEF ({Mathf.Max(0f, _thiefTimer):0.0}s)!");
                if (_thiefTimer <= 0f)
                {
                    _thiefReflexActive = false;
                    _audio?.PlaySfx("sfx_lose_thud");
                    _session.ResolveStoryOrStreetEvent(0, reflexSuccess: false);
                }
            }
        }

        private static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                Destroy(parent.GetChild(i).gameObject);
        }
    }
}
