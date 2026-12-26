using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Game4h15.Domain;

namespace Game4h15.Unity
{
    /// <summary>
    /// DPI-Normalized Tactile Razor Scrub area for the Counterfeit Forgery Workshop.
    /// Dragging back-and-forth erases old ink cleanly at identical speed on 1x Desktop and 3x Retina iPhone!
    /// </summary>
    public class RazorScrubPad : MonoBehaviour, IDragHandler, IPointerClickHandler
    {
        public Action<float> OnScrubDelta;

        public void OnDrag(PointerEventData eventData)
        {
            float scaleNorm = Mathf.Max(1f, Screen.height / 540f);
            float mag = eventData.delta.magnitude / scaleNorm;
            OnScrubDelta?.Invoke(Mathf.Clamp(mag * 0.0055f, 0.01f, 0.20f));
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            OnScrubDelta?.Invoke(0.14f);
        }
    }

#if UNITY_6000_7_OR_NEWER
    [global::Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public class DrawersAndMiniGamesUI : MonoBehaviour
    {
        public static bool IsAnyModalOpen { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticModalFlag() => IsAnyModalOpen = false;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void Game4h15_CopyToClipboard(string text);
#endif

        private static void CopyToClipboardCrossPlatform(string text)
        {
            GUIUtility.systemCopyBuffer = text ?? "";
#if UNITY_WEBGL && !UNITY_EDITOR
            try { Game4h15_CopyToClipboard(text ?? ""); } catch { }
#endif
        }

        private enum ModalKind
        {
            None = 0,
            Title = 1,
            Pause = 2,
            Guide = 3,
            Pocket = 4,
            Underworld = 5,
            Radio1615 = 6,
            Altar = 7,
            Swap = 8,
            Raid = 9,
            NightLedger = 10,
            RelicDraft = 11,
            RelicsEquipped = 12,
            Haggle = 13,
            MetaAlbum = 14,
            Ending = 15,
            ReferenceBook = 16
        }

        private GameSessionController _session;
        private AudioController _audio;
        private Action _onSaveRequested;
        private Action _onLoadRequested;
        private Action<string> _onToast;
        private Action _onAudioToggled;
        private RectTransform _safeHost;
        private RectTransform _fullBleedHost;
        private ModalKind _activeKind = ModalKind.None;

        // Hands-On Scrub & Align Counterfeit Workshop state
        private int _counterfeitTier = 1;
        private float _inkRemaining01 = 1.0f;
        private float _paperTearStress01 = 0.0f;
        private bool _paperTorn = false;
        private int _digitOffsetPx = -6;
        private Text _forgedDigitOldText;
        private RectTransform _forgedDigitNewRt;
        private Text _forgeReadoutText;
        private Button _nudgeLeftBtn;
        private Button _nudgeRightBtn;

        // Live Step-by-Step 16:15 Radio Broadcast state (3 side-by-side station columns — zero scrollbars!)
        private bool _radioLiveActive;
        private int _radioRevealStep; // 1..9 (G8 -> G7 -> G6 -> G5 -> G4 -> G3 -> G2 -> G1 -> ĐB)
        private float _radioStepTimer;
        private Text _radioBoardText;
        private readonly List<(string code, Text txt)> _radioStationColTexts = new List<(string, Text)>();
        private Text _radioTicketCheckText;
        private GameObject _radioFinishBtnObj;
        private GameObject _radioFastFwdBtnObj;

        // Tactile Page / Tab indices (replaces all scrollbars across books, ledgers & trophy album!)
        private int _refBookPage;
        private int _loDePage;
        private int _shopPage;
        private int _albumTab;

        // Two-step confirmation for Anh Hai loan shark borrowing
        private bool _borrowSharkArmed;

        // Sleight-of-Hand Ticket Swap Mini-Game state
        private bool _swapModalActive;
        private bool _swapDistracted;
        private float _swapTimer;
        private Text _swapTimerText;
        private Button _swapGrabBtn;

        // Police Raid Panic Hide Overlay state
        private bool _raidOverlayActive;
        private Text _raidCountdownText;
        private RectTransform _raidContentRoot;

        public void Build(Transform safeRoot, Transform fullBleedLayer, GameSessionController session, AudioController audio,
            Action onSave, Action onLoad, Action<string> onToast = null, Action onAudioToggled = null)
        {
            _session = session;
            _audio = audio;
            _onSaveRequested = onSave;
            _onLoadRequested = onLoad;
            _onToast = onToast;
            _onAudioToggled = onAudioToggled;

            // Full-bleed layer holds dimmers & full-screen Title/Ending artwork under iPhone Dynamic Island!
            _fullBleedHost = UIBuilder.CreateRect("ModalBackdropHost", fullBleedLayer, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            // Safe-area host ensures modal cards & buttons NEVER clip under Dynamic Island / Home Indicator!
            _safeHost = UIBuilder.CreateRect("ModalSafeHost", fullBleedLayer, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var safeFitter = _safeHost.gameObject.AddComponent<MobileSafeAreaFitter>();
            safeFitter.SymmetricHorizontal = true;
        }

        public void SyncPhaseModals()
        {
            if (_session == null) return;
            bool raidOn = _session.PoliceRaid.CurrentRaid != null && _session.PoliceRaid.CurrentRaid.IsActive;

            if (raidOn)
            {
                if (!_raidOverlayActive) OpenPoliceRaidModal();
                return;
            }
            if (_session.Haggle.Current != null && _session.Haggle.Current.IsActive)
            {
                if (_activeKind != ModalKind.Haggle) OpenHaggleModal();
                return;
            }
            if (_session.Relics.HasPendingDraft)
            {
                if (_activeKind != ModalKind.RelicDraft) OpenRelicDraftModal();
                return;
            }

            if (_session.Phase == DayPhase.Title)
            {
                if (_activeKind != ModalKind.Title && _activeKind != ModalKind.Guide && _activeKind != ModalKind.MetaAlbum)
                    OpenTitleScreen();
            }
            else if (_session.Phase == DayPhase.RadioDraw1615)
            {
                if (!_radioLiveActive) OpenRadio1615Modal();
            }
            else if (_session.Phase == DayPhase.NightLedger)
            {
                if (_activeKind != ModalKind.NightLedger && _activeKind != ModalKind.Pause && _activeKind != ModalKind.Guide)
                    OpenNightLedgerModal();
            }
            else if (_session.Phase == DayPhase.Ending)
            {
                if (_activeKind != ModalKind.Ending) OpenEndingModal();
            }
            else if (_raidOverlayActive || _radioLiveActive || _activeKind == ModalKind.Title || _activeKind == ModalKind.NightLedger || _activeKind == ModalKind.Ending)
            {
                CloseModal();
            }
        }

        public void CloseModal()
        {
            _radioLiveActive = false;
            _swapModalActive = false;
            _raidOverlayActive = false;
            _activeKind = ModalKind.None;
            IsAnyModalOpen = false;
            _forgedDigitOldText = null;
            _forgedDigitNewRt = null;
            _forgeReadoutText = null;
            _nudgeLeftBtn = null;
            _nudgeRightBtn = null;
            _radioBoardText = null;
            _radioStationColTexts.Clear();
            _radioTicketCheckText = null;
            _radioFastFwdBtnObj = null;
            _borrowSharkArmed = false;

            if (_fullBleedHost != null)
                for (int i = _fullBleedHost.childCount - 1; i >= 0; i--)
                    Destroy(_fullBleedHost.GetChild(i).gameObject);
            if (_safeHost != null)
                for (int i = _safeHost.childCount - 1; i >= 0; i--)
                    Destroy(_safeHost.GetChild(i).gameObject);
        }

        private void CreateFullBleedDimmer(Color color)
        {
            UIBuilder.CreateDimmer("FullBleedDim", _fullBleedHost, color);
        }

        public void TogglePauseMenu()
        {
            if (_activeKind == ModalKind.Pause)
            {
                _audio?.PlaySfx("sfx_ui_click");
                CloseModal();
                SyncPhaseModals();
            }
            else if (_activeKind == ModalKind.None || _activeKind == ModalKind.NightLedger || _activeKind == ModalKind.Guide || _activeKind == ModalKind.Pocket || _activeKind == ModalKind.ReferenceBook)
            {
                _audio?.PlaySfx("sfx_ui_click");
                OpenPauseMenuModal();
            }
        }

        // --- NEW IN-GAME PAUSE / MAIN MENU (NO MORE ALT+F4!) ---
        public void OpenPauseMenuModal()
        {
            CloseModal();
            _activeKind = ModalKind.Pause;
            IsAnyModalOpen = true;

            CreateFullBleedDimmer(UIPalette.DarkOverlay);
            var card = UIBuilder.CreatePixelBox("PauseBoard", _safeHost, new Vector2(0.24f, 0.10f), new Vector2(0.76f, 0.90f), PixelBoxStyle.Wood);

            UIBuilder.CreateText("Head", card.transform, GameLocalization.T("TẠM DỪNG · SẠP 4h15", "PAUSED · 4h15 STALL"), 24, UIPalette.GoldBright, TextAnchor.MiddleCenter,
                useTitleFont: true, anchorMin: new Vector2(0.05f, 0.82f), anchorMax: new Vector2(0.95f, 0.945f), pixelShadow: true, allowVerticalOverflow: false);

            var stack = UIBuilder.CreateRect("PauseStack", card.transform, new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.80f), Vector2.zero, Vector2.zero);
            var vlg = stack.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.childControlWidth = true; vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = true;

            UIBuilder.CreatePixelButton("ResumeBtn", stack, GameLocalization.T("TIẾP TỤC TRÔNG SẠP", "RESUME SHIFT"), PixelButtonStyle.LeafGreen, Color.white, () =>
            {
                _audio?.PlaySfx("sfx_ui_click");
                CloseModal();
                SyncPhaseModals();
            }, 16);

            UIBuilder.CreatePixelButton("GuideBtn", stack, GameLocalization.T("CẨM NANG TRÔNG SẠP", "STALL HANDBOOK"), PixelButtonStyle.PaperTag, UIPalette.Ink, () =>
            {
                _audio?.PlaySfx("sfx_paper_slide");
                OpenQuickGuideModal(returnToTitle: false);
            }, 16);

            string audioLabel = (_audio != null && _audio.IsMuted)
                ? GameLocalization.T("ÂM THANH: TẮT (BẤM ĐỂ BẬT)", "AUDIO: MUTED (TAP TO UNMUTE)")
                : GameLocalization.T("ÂM THANH: BẬT (BẤM ĐỂ TẮT)", "AUDIO: ON (TAP TO MUTE)");
            UIBuilder.CreatePixelButton("AudioToggleBtn", stack, audioLabel, PixelButtonStyle.Wood, UIPalette.GoldBright, () =>
            {
                _audio?.ToggleMute();
                _onAudioToggled?.Invoke();
                OpenPauseMenuModal();
            }, 16);

            string langLabel = GameLocalization.IsEnglish ? "LANGUAGE: ENGLISH (SWITCH TO VI)" : "NGÔN NGỮ: TIẾNG VIỆT (ĐỔI SANG EN)";
            UIBuilder.CreatePixelButton("LangToggleBtn", stack, langLabel, PixelButtonStyle.Wood, UIPalette.PaperLight, () =>
            {
                _audio?.PlaySfx("sfx_ui_click");
                _session.ToggleLanguage();
                UnitySaveBridge.SaveMeta(_session.Meta);
                _onAudioToggled?.Invoke();
                OpenPauseMenuModal();
            }, 16);

            // Only save run progress cleanly at MorningPrep (auto-save already saves each new morning!)
            string backLabel = _session.Phase == DayPhase.MorningPrep
                ? GameLocalization.T("LƯU SỔ & VỀ MENU CHÍNH", "SAVE & MAIN MENU")
                : GameLocalization.T("VỀ MENU CHÍNH", "RETURN TO TITLE");
            UIBuilder.CreatePixelButton("BackToTitleBtn", stack, backLabel, PixelButtonStyle.Gold, UIPalette.Ink, () =>
            {
                _audio?.PlaySfx("sfx_paper_slide");
                if (_session.Phase == DayPhase.MorningPrep)
                    _onSaveRequested?.Invoke();
                UnitySaveBridge.SaveMeta(_session.Meta);
                CloseModal();
                _session.ReturnToTitle();
            }, 16);

#if UNITY_EDITOR || (!UNITY_WEBGL && !UNITY_IOS)
            UIBuilder.CreatePixelButton("QuitAppBtn", stack, GameLocalization.T("THOÁT TRÒ CHƠI", "QUIT GAME"), PixelButtonStyle.RedLacquer, UIPalette.GoldBright, () =>
            {
                _audio?.PlaySfx("sfx_drawer_slam");
                if (_session.Phase == DayPhase.MorningPrep)
                    _onSaveRequested?.Invoke();
                UnitySaveBridge.SaveMeta(_session.Meta);
                QuitApplicationGracefully();
            }, 16);
#endif
        }

        private void QuitApplicationGracefully()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            CloseModal();
            _session.ReturnToTitle();
#elif UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // --- REFERENCE BOOK OVERLAY (PAGED 2x5 GRID & 3-COLUMN PRINTED RESULTS — ZERO SCROLLBARS!) ---
        public void OpenReferenceBookModal(SideBookMode mode)
        {
            CloseModal();
            _activeKind = ModalKind.ReferenceBook;
            IsAnyModalOpen = true;

            CreateFullBleedDimmer(UIPalette.DarkOverlay);
            var page = UIBuilder.CreatePixelBox("RefBookModal", _safeHost, new Vector2(0.08f, 0.07f), new Vector2(0.92f, 0.93f), PixelBoxStyle.Paper);

            string title = mode == SideBookMode.DreamBook
                ? GameLocalization.T("SỔ MƠ DÂN GIAN (30 ĐIỀM)", "FOLKLORE DREAM BOOK (30 OMENS)")
                : GameLocalization.T("TỜ KẾT QUẢ XỔ SỐ 16:15", "16:15 LOTTERY DRAW RESULTS");
            UIBuilder.CreateText("Head", page.transform, title, 24, UIPalette.LacquerRed, TextAnchor.MiddleLeft,
                useTitleFont: true, anchorMin: new Vector2(0.03f, 0.855f), anchorMax: new Vector2(0.79f, 0.945f), allowVerticalOverflow: false);
            var closeBtn = UIBuilder.CreatePixelButton("Close", page.transform, GameLocalization.T("ĐÓNG", "CLOSE"), PixelButtonStyle.RedLacquer, UIPalette.GoldBright,
                () => { _audio?.PlaySfx("sfx_paper_slide"); CloseModal(); }, 12, new Vector2(0.81f, 0.86f), new Vector2(0.97f, 0.945f));
            UIBuilder.EnsureMinTouchTarget(closeBtn.GetComponent<RectTransform>(), 44f);

            if (mode == SideBookMode.DreamBook)
            {
                var all = _session.DreamBook.Entries;
                const int perPage = 10;
                int totalPages = Mathf.Max(1, Mathf.CeilToInt(all.Count / (float)perPage));
                _refBookPage = Mathf.Clamp(_refBookPage, 0, totalPages - 1);

                var gridRt = UIBuilder.CreateRect("RefDreamGrid", page.transform, new Vector2(0.03f, 0.145f), new Vector2(0.97f, 0.835f), Vector2.zero, Vector2.zero);
                var glg = gridRt.gameObject.AddComponent<GridLayoutGroup>();
                glg.spacing = new Vector2(8f, 5f);
                glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                glg.constraintCount = 2;
                var fitter = gridRt.gameObject.AddComponent<ResponsiveGridFitter>();
                fitter.Columns = 2;
                fitter.Rows = 5;
                fitter.MaxCellHeight = 56f;

                var slice = all.Skip(_refBookPage * perPage).Take(perPage).ToList();
                for (int i = 0; i < slice.Count; i++)
                {
                    var e = slice[i];
                    var row = new GameObject($"RD_{e.Id}", typeof(RectTransform));
                    row.transform.SetParent(gridRt, false);
                    row.AddComponent<Image>().color = (i % 2 == 0) ? new Color(1f, 1f, 1f, 0.38f) : new Color(0f, 0f, 0f, 0.05f);
                    var dLoc = GameLocalization.GetDreamLocalized(e);
                    UIBuilder.CreateText("T", row.transform,
                        $"<b>{dLoc.title}</b> -> <color=#9E1B22>{string.Join(", ", e.LuckyNumbers)}</color> ({e.PreferredStation}·{GameLocalization.ElementLabel(e.Element)})",
                        12, UIPalette.Ink, TextAnchor.MiddleLeft, padding: new Vector2(6f, 2f), allowVerticalOverflow: false);
                }

                UIBuilder.CreatePagerBar("RefPager", page.transform, page.transform,
                    _refBookPage, totalPages, GameLocalization.T("Trang {0} / {1}", "Page {0} / {1}"), UIPalette.Ink,
                    new Vector2(0.32f, 0.03f), new Vector2(0.68f, 0.125f),
                    step =>
                    {
                        _audio?.PlaySfx("sfx_paper_slide");
                        _refBookPage = Mathf.Clamp(_refBookPage + step, 0, totalPages - 1);
                        OpenReferenceBookModal(mode);
                    }, requireHover: false);
            }
            else
            {
                var draws = _session.TodayDraws.Count > 0 ? _session.TodayDraws : _session.YesterdayDraws;
                if (draws == null || draws.Count == 0)
                {
                    UIBuilder.CreateText("Emp", page.transform, GameLocalization.T("Chưa tới giờ xổ 16:15 hôm nay.", "Waiting for today's 16:15 draw."),
                        12, UIPalette.InkSoft, TextAnchor.MiddleCenter, anchorMin: new Vector2(0.05f, 0.10f), anchorMax: new Vector2(0.95f, 0.82f));
                    return;
                }

                var cols = UIBuilder.CreateRect("RefDrawCols", page.transform, new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.835f), Vector2.zero, Vector2.zero);
                var hlg = cols.gameObject.AddComponent<HorizontalLayoutGroup>();
                hlg.spacing = 8f;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = true;
                hlg.childForceExpandHeight = true;

                foreach (var kv in draws)
                {
                    var d = kv.Value;
                    var block = new GameObject($"RSt_{d.StationCode}", typeof(RectTransform));
                    block.transform.SetParent(cols, false);
                    block.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.45f);
                    string g4Lines = string.Join(" · ", d.Prize4.Take(3)) + "\n" +
                                     string.Join(" · ", d.Prize4.Skip(3).Take(2)) + "\n" +
                                     string.Join(" · ", d.Prize4.Skip(5));
                    string stDisp = GameLocalization.StationName(d.StationCode, d.StationName).ToUpperInvariant();
                    string dayLbl = GameLocalization.T($"Ngày {d.DrawDay}", $"Day {d.DrawDay}");
                    string jpLbl = GameLocalization.T("ĐB", "JP");
                    string txt =
                        $"<color=#9E1B22>[{d.StationCode}] {stDisp}</color>\n" +
                        $"({dayLbl})\n\n" +
                        $"G8: <b>{d.Prize8}</b>  |  G7: <b>{d.Prize7}</b>\n" +
                        $"G6: {string.Join(" · ", d.Prize6)}\n" +
                        $"G5: <b>{d.Prize5}</b>\n" +
                        $"G4: {g4Lines}\n" +
                        $"G3: {string.Join(" · ", d.Prize3)}\n" +
                        $"G2: {d.Prize2}  |  G1: <b>{d.Prize1}</b>\n\n" +
                        $"<color=#9E1B22>{jpLbl}: {d.SpecialPrize}</color>";
                    UIBuilder.CreateText("Body", block.transform, txt, 12, UIPalette.Ink, TextAnchor.UpperLeft, padding: new Vector2(8f, 6f), allowVerticalOverflow: false);
                }
            }
        }

        // --- TITLE SCREEN (FULL-BLEED SUNSET ARTWORK + SAFE-AREA BOARD + DAILY CHALLENGE + QUIT!) ---
        public void OpenTitleScreen()
        {
            CloseModal();
            _activeKind = ModalKind.Title;
            IsAnyModalOpen = true;

            // Full-bleed background stretches edge-to-edge under iPhone Dynamic Island & Home Indicator!
            var bg = UIBuilder.CreateSprite("TitleBG", _fullBleedHost, Vector2.zero, Vector2.one, "Sprites/Backgrounds/bg_sunset_415", preserveAspect: false);
            UIBuilder.CreateDimmer("Dim", bg.transform, new Color(0.06f, 0.03f, 0.04f, 0.58f));

            var card = UIBuilder.CreatePixelBox("TitleBoard", _safeHost, new Vector2(0.09f, 0.07f), new Vector2(0.91f, 0.93f), PixelBoxStyle.Wood);
            UIBuilder.CreateSprite("Icon", card.transform, new Vector2(0.04f, 0.34f), new Vector2(0.34f, 0.89f), "Sprites/UI/title_emblem_pixel");

            UIBuilder.CreateText("Logo", card.transform, "4h15", 48, UIPalette.GoldBright, TextAnchor.UpperLeft,
                useTitleFont: true, anchorMin: new Vector2(0.37f, 0.72f), anchorMax: new Vector2(0.73f, 0.945f), pixelShadow: true);

            // Crisp 1-tap Audio Mute toggle right next to Bilingual Switcher in top-right of Title Board!
            bool isMuted = _audio != null && _audio.IsMuted;
            var titleAudioBtn = UIBuilder.CreatePixelButton("TitleAudioBtn", card.transform,
                isMuted ? GameLocalization.T("IM", "MUTE") : GameLocalization.T("LOA", "SFX"),
                PixelButtonStyle.Wood, isMuted ? UIPalette.Paper : UIPalette.GoldBright, () =>
                {
                    _audio?.ToggleMute();
                    _onAudioToggled?.Invoke();
                    OpenTitleScreen();
                }, 12, new Vector2(0.745f, 0.82f), new Vector2(0.850f, 0.93f));
            var taLbl = titleAudioBtn.GetComponentInChildren<Text>();
            if (taLbl != null) taLbl.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIBuilder.EnsureMinTouchTarget(titleAudioBtn.GetComponent<RectTransform>(), 44f);

            // Crisp 1-tap Bilingual Switcher (VI <-> EN) right in top-right of Title Board!
            var langBtn = UIBuilder.CreatePixelButton("TitleLangBtn", card.transform, GameLocalization.IsEnglish ? "VI" : "EN",
                PixelButtonStyle.Wood, UIPalette.GoldBright, () =>
                {
                    _audio?.PlaySfx("sfx_ui_click");
                    _session.ToggleLanguage();
                    UnitySaveBridge.SaveMeta(_session.Meta);
                    OpenTitleScreen();
                }, 12, new Vector2(0.86f, 0.82f), new Vector2(0.96f, 0.93f));
            UIBuilder.EnsureMinTouchTarget(langBtn.GetComponent<RectTransform>(), 44f);

            UIBuilder.CreateText("SubLogo", card.transform, GameLocalization.T("LỘC ĐỜI BẾN SÔNG", "MEKONG RIVER LOTTERY"), 24, new Color(0.96f, 0.44f, 0.34f, 1f), TextAnchor.MiddleLeft,
                useTitleFont: true, anchorMin: new Vector2(0.37f, 0.625f), anchorMax: new Vector2(0.96f, 0.740f), pixelShadow: true, allowVerticalOverflow: false);

            string titleDesc = GameLocalization.IsEnglish
                ? "Run a Mekong Delta lottery stall before the 4:15 PM radio draw. Decode dreams, count exact change before rivals steal buyers, inspect forged tickets & fake 500k bills under UV light, or open the secret drawer...\n" +
                  $"<color=#44ECB8>{_session.Meta.GetCompletionSummary()}</color>"
                : "Trông sạp vé số gỗ đầu bến đò miền Tây. Lật Sổ Mơ đoán số, thối đúng tiền lẻ trước khi khách bỏ qua Sạp Bà Sáu, rọi đèn UV bắt vé cạo sửa & tờ 500 ngàn giả, hay lén mở hộc gầm bàn ghi phơi đề cùng Lão Bảy...\n" +
                  $"<color=#44ECB8>{_session.Meta.GetCompletionSummary()}</color>";

            UIBuilder.CreateText("Desc", card.transform, titleDesc,
                12, UIPalette.PaperLight, TextAnchor.UpperLeft, anchorMin: new Vector2(0.37f, 0.350f), anchorMax: new Vector2(0.96f, 0.620f), padding: new Vector2(4f, 2f), allowVerticalOverflow: false);

            // Row 1: Only show Ascension selector AFTER the player unlocks Tháng Cô Hồn (zero pointless locked button!)
            bool hasAscUnlocked = _session.Meta.MaxAscensionUnlocked > 0;
            if (hasAscUnlocked)
            {
                string ascText = _session.Meta.SelectedAscension == 0
                    ? GameLocalization.T("BẾN ĐÒ THƯỜNG", "NORMAL PIER")
                    : GameLocalization.T($"CÔ HỒN · CẤP {_session.Meta.SelectedAscension}", $"GHOST · LV {_session.Meta.SelectedAscension}");
                var ascBtn = UIBuilder.CreatePixelButton("AscToggle", card.transform, ascText, PixelButtonStyle.Wood, UIPalette.GoldBright, () =>
                {
                    _audio?.PlaySfx("sfx_ui_click");
                    int maxA = Math.Max(0, _session.Meta.MaxAscensionUnlocked);
                    _session.Meta.SelectedAscension = (_session.Meta.SelectedAscension + 1) % (maxA + 1);
                    OpenTitleScreen();
                }, 12, new Vector2(0.37f, 0.235f), new Vector2(0.575f, 0.335f));
                UIBuilder.EnsureMinTouchTarget(ascBtn.GetComponent<RectTransform>(), 44f);
            }

            var dailyBtn = UIBuilder.CreatePixelButton("DailyBtn", card.transform, GameLocalization.T("THỬ THÁCH NGÀY", "DAILY CHALLENGE"), PixelButtonStyle.PaperTag, UIPalette.Ink, () =>
            {
                _audio?.PlaySfx("sfx_calendar_tear");
                CloseModal();
                _session.StartDailyChallenge();
            }, 12, new Vector2(hasAscUnlocked ? 0.590f : 0.37f, 0.235f), new Vector2(hasAscUnlocked ? 0.780f : 0.66f, 0.335f));
            UIBuilder.EnsureMinTouchTarget(dailyBtn.GetComponent<RectTransform>(), 44f);

            var albumBtn = UIBuilder.CreatePixelButton("AlbumBtn", card.transform, GameLocalization.T("TỦ KỶ VẬT", "TROPHIES"), PixelButtonStyle.Gold, UIPalette.Ink, () =>
            {
                _audio?.PlaySfx("sfx_paper_slide");
                _albumTab = 0;
                OpenMetaAlbumModal();
            }, 12, new Vector2(hasAscUnlocked ? 0.795f : 0.68f, 0.235f), new Vector2(0.96f, 0.335f));
            UIBuilder.EnsureMinTouchTarget(albumBtn.GetComponent<RectTransform>(), 44f);

            // Row 2: Main Actions — hide "CHƠI TIẾP" when no save exists; ALWAYS show "THOÁT" on Editor, Windows/Desktop & Android!
            bool hasSave = UnitySaveBridge.HasSave();
#if UNITY_EDITOR || (!UNITY_WEBGL && !UNITY_IOS)
            bool showQuit = true;
#else
            bool showQuit = false;
#endif
            float rightEdge = showQuit ? 0.835f : 0.96f;
            float helpLeft = rightEdge - 0.068f;

            if (hasSave)
            {
                float startMaxX = helpLeft - 0.178f;
                UIBuilder.CreatePixelButton("StartBtn", card.transform, GameLocalization.T("MỞ SẠP MỚI", "NEW STALL"), PixelButtonStyle.RedLacquer, UIPalette.GoldBright, () =>
                {
                    _audio?.PlaySfx("sfx_calendar_tear");
                    CloseModal();
                    _session.StartNewGame(Environment.TickCount & 0x7FFF, _session.Meta.SelectedAscension);
                }, 12, new Vector2(0.37f, 0.10f), new Vector2(startMaxX, 0.215f));

                UIBuilder.CreatePixelButton("ContinueBtn", card.transform, GameLocalization.T("CHƠI TIẾP", "CONTINUE"), PixelButtonStyle.LeafGreen, Color.white, () =>
                {
                    _audio?.PlaySfx("sfx_ui_click");
                    CloseModal();
                    _onLoadRequested?.Invoke();
                }, 12, new Vector2(startMaxX + 0.015f, 0.10f), new Vector2(helpLeft - 0.015f, 0.215f));
            }
            else
            {
                UIBuilder.CreatePixelButton("StartBtn", card.transform, GameLocalization.T("MỞ SẠP MỚI", "OPEN NEW STALL"), PixelButtonStyle.RedLacquer, UIPalette.GoldBright, () =>
                {
                    _audio?.PlaySfx("sfx_calendar_tear");
                    CloseModal();
                    _session.StartNewGame(Environment.TickCount & 0x7FFF, _session.Meta.SelectedAscension);
                }, 12, new Vector2(0.37f, 0.10f), new Vector2(helpLeft - 0.015f, 0.215f));
            }

            var helpBtn = UIBuilder.CreatePixelButton("HelpBtn", card.transform, "?", PixelButtonStyle.PaperTag, UIPalette.Ink, () =>
            {
                _audio?.PlaySfx("sfx_paper_slide");
                OpenQuickGuideModal(returnToTitle: true);
            }, 24, new Vector2(helpLeft, 0.10f), new Vector2(rightEdge, 0.215f), useDigitStamp: true);
            UIBuilder.EnsureMinTouchTarget(helpBtn.GetComponent<RectTransform>(), 44f);

            if (showQuit)
            {
                var quitBtn = UIBuilder.CreatePixelButton("QuitTitleBtn", card.transform, GameLocalization.T("THOÁT", "QUIT"), PixelButtonStyle.Wood, UIPalette.PaperLight, () =>
                {
                    _audio?.PlaySfx("sfx_drawer_slam");
                    UnitySaveBridge.SaveMeta(_session.Meta);
                    QuitApplicationGracefully();
                }, 12, new Vector2(0.850f, 0.10f), new Vector2(0.96f, 0.215f));
                UIBuilder.EnsureMinTouchTarget(quitBtn.GetComponent<RectTransform>(), 44f);
            }

            // Left bottom corner: Daily challenge best score badge if played
            if (_session.Meta.BestDailySeedScore > 0)
            {
                UIBuilder.CreateText("DailyRec", card.transform,
                    GameLocalization.T(
                        $"Kỷ lục Thử thách ngày:\n<b>{_session.Meta.BestDailySeedScore:N0} điểm</b>",
                        $"Best Daily Score:\n<b>{_session.Meta.BestDailySeedScore:N0} pts</b>"),
                    12, UIPalette.GoldBright, TextAnchor.MiddleCenter, anchorMin: new Vector2(0.04f, 0.14f), anchorMax: new Vector2(0.34f, 0.31f), allowVerticalOverflow: false);
            }

            // Crisp single-line legal notice — fits 100% on 1 line (494px < 740px width) with zero orphan word wrap!
            var legalTxt = UIBuilder.CreateText("Legal", card.transform,
                GameLocalization.T(
                    "Trò chơi mô phỏng hư cấu văn hóa sông nước Nam Bộ · Không đánh bạc bằng tiền thật.",
                    "Fictional Mekong Delta cultural simulation · No real-money gambling."),
                12, UIPalette.Paper, TextAnchor.MiddleCenter, anchorMin: new Vector2(0.02f, 0.020f), anchorMax: new Vector2(0.98f, 0.088f), padding: new Vector2(4f, 0f), allowVerticalOverflow: false);
            legalTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        public void OpenQuickGuideModal(bool returnToTitle = true)
        {
            CloseModal();
            _activeKind = ModalKind.Guide;
            IsAnyModalOpen = true;

            CreateFullBleedDimmer(UIPalette.DarkOverlay);
            var card = UIBuilder.CreatePixelBox("GuideSheet", _safeHost, new Vector2(0.09f, 0.07f), new Vector2(0.91f, 0.93f), PixelBoxStyle.Paper);

            UIBuilder.CreateText("Head", card.transform, GameLocalization.T("CẨM NANG TRÔNG SẠP VÉ BẾN ĐÒ", "4h15 STALL KEEPER HANDBOOK"), 24, UIPalette.LacquerRed, TextAnchor.MiddleLeft,
                useTitleFont: true, anchorMin: new Vector2(0.03f, 0.855f), anchorMax: new Vector2(0.80f, 0.945f), allowVerticalOverflow: false);
            var backBtn = UIBuilder.CreatePixelButton("Back", card.transform, GameLocalization.T("ĐÓNG", "CLOSE"), PixelButtonStyle.RedLacquer, UIPalette.GoldBright, () =>
            {
                _audio?.PlaySfx("sfx_paper_slide");
                if (returnToTitle) OpenTitleScreen();
                else { CloseModal(); SyncPhaseModals(); }
            }, 12, new Vector2(0.82f, 0.86f), new Vector2(0.97f, 0.945f));
            UIBuilder.EnsureMinTouchTarget(backBtn.GetComponent<RectTransform>(), 44f);

            string[] tips = GameLocalization.IsEnglish
                ? new[]
                {
                    "<b>1. Morning (07:00):</b> Read the <b>Riverfront Gazette</b> for rival market share & daily digit clues, tear the wall calendar, and light altar incense.",
                    "<b>2. Selling & Counting Change:</b> Tap <b>DREAMS</b> on the left dock to match dreams. Pick requested tickets and count exact change (+10k..+100k) before the patience bar runs dry!",
                    "<b>3. 15:45 Cutoff & 16:15 Radio:</b> Hold up to 3 unsold tickets before 16:00, then follow all 3 stations live on the 16:15 board up to the 2B VND Jackpot!",
                    "<b>4. Prize Inspection (16:45):</b> Verify station & date against Results, sweep the <b>2x Loupe</b> [1] over all 6 digits for scrapes/glue, and use the <b>UV Lamp</b> [2] on watermarks & 500k bills!",
                    "<b>5. Secret Drawer & Menu:</b> Hide underground betting slips & razor forgeries under the desk. Tap <b>MENU</b> (or Esc) anytime to switch language (VI/EN), save, or quit."
                }
                : new[]
                {
                    "<b>1. Đầu ngày (07:00):</b> Đọc tờ <b>Tin Xóm Sông</b> coi thị phần Sạp Bà Sáu Mập & manh mối số chiều, chạm lịch để xé và thắp nhang Ông Địa.",
                    "<b>2. Bán vé & Thối tiền lẻ:</b> Bấm <b>SỔ MƠ</b> ở kệ trái để tra số ngay nửa bàn phải. Rút đủ số tờ khách hỏi và đếm chuẩn tiền lẻ (10k..100k) trước khi thanh kiên nhẫn cạn!",
                    "<b>3. 15:45 & Đài 16:15:</b> Chọn giữ tối đa 3 tờ vé ế theo manh mối trước 16:00, rồi dò trực tiếp cả 3 đài trên bảng mở thưởng 16:15 từ Giải Tám tới Độc Đắc!",
                    "<b>4. Đổi thưởng & Bắt giả (16:45):</b> Đối chiếu <b>Đài & Ngày</b> với Tờ Dò Số, cầm <b>Kính Lúp</b> [1] rê ngang 6 số tìm vết cạo/keo dán, và bật <b>Đèn UV</b> [2] soi hoa văn vé & tờ 500 ngàn!",
                    "<b>5. Hộc Gầm Bàn & Thoát game:</b> Gầm bàn cất Sổ Lô Đề và Bàn Dao Lam (cạo tối đa 1 tờ/ngày). Bấm <b>MENU</b> góc trên phải (hoặc Esc) để đổi ngôn ngữ (VI/EN), lưu sổ hoặc thoát game!"
                };

            var stack = UIBuilder.CreateRect("GuideCards", card.transform, new Vector2(0.03f, 0.045f), new Vector2(0.97f, 0.835f), Vector2.zero, Vector2.zero);
            var vlg = stack.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = true;

            for (int i = 0; i < tips.Length; i++)
            {
                var row = new GameObject($"Tip_{i}", typeof(RectTransform));
                row.transform.SetParent(stack, false);
                row.AddComponent<Image>().color = (i % 2 == 0) ? new Color(1f, 1f, 1f, 0.40f) : new Color(0f, 0f, 0f, 0.05f);
                UIBuilder.CreateText("Txt", row.transform, tips[i], 12, UIPalette.Ink, TextAnchor.MiddleLeft, padding: new Vector2(10f, 4f), allowVerticalOverflow: false);
            }
        }

        // --- DIEGETIC PERSONAL POCKET NOTEBOOK (SINGLE LINED SHEET — ZERO SCROLLBAR!) ---
        public void OpenPocketLedgerModal()
        {
            CloseModal();
            _activeKind = ModalKind.Pocket;
            IsAnyModalOpen = true;

            var st = _session.Stats;
            CreateFullBleedDimmer(UIPalette.DarkOverlay);
            var note = UIBuilder.CreatePixelBox("PocketNote", _safeHost, new Vector2(0.14f, 0.09f), new Vector2(0.86f, 0.91f), PixelBoxStyle.Paper);

            UIBuilder.CreateText("Head", note.transform, GameLocalization.T("SỔ TAY CHỦ SẠP", "STALL KEEPER'S NOTEBOOK"), 24, UIPalette.LacquerRed, TextAnchor.MiddleLeft,
                useTitleFont: true, anchorMin: new Vector2(0.04f, 0.85f), anchorMax: new Vector2(0.79f, 0.945f), allowVerticalOverflow: false);
            var closeBtn = UIBuilder.CreatePixelButton("Close", note.transform, GameLocalization.T("CẤT SỔ", "CLOSE"), PixelButtonStyle.RedLacquer, UIPalette.GoldBright, () => CloseModal(), 12, new Vector2(0.80f, 0.855f), new Vector2(0.96f, 0.945f));
            UIBuilder.EnsureMinTouchTarget(closeBtn.GetComponent<RectTransform>(), 44f);

            bool en = GameLocalization.IsEnglish;
            string repDesc = st.Reputation >= 70
                ? (en ? "Your stall's honest name echoes across the floating market!" : "Tiếng thơm vang khắp chợ nổi, khách ghé nườm nượp.")
                : (st.Reputation >= 40
                    ? (en ? "Ferry regulars trust your stall and drop by every morning." : "Khách quen bến đò tin tưởng ghé đều mỗi sáng.")
                    : (st.Reputation >= 20
                        ? (en ? "Still new on the pier — locals are sizing you up." : "Còn mới mở nên dân bến đò vẫn dò xét.")
                        : (en ? "Bad rumors spread — regulars avoid your booth!" : "Tai tiếng lan xa, khách quen né sang sạp khác!")));
            string rivalDesc = st.MarketShare >= 68
                ? (en ? "4h15 Stall dominates the pier — Auntie Sau's booth is fading!" : "Sạp 4h15 áp đảo bến đò — Sạp Bà Sáu Mập lép vế hẳn!")
                : (st.MarketShare >= 45
                    ? (en ? "Neck-and-neck tug of war against Auntie Sau across the bridge." : "Đang giằng co sát nút với Sạp Bà Sáu Mập bên kia cầu.")
                    : (en ? "Warning: Auntie Sau across the bridge is taking most ferry regulars!" : "Nguy hiểm: Sạp Bà Sáu Mập đang giành gần hết khách bến phà!"));
            string heatDesc = st.PoliceHeat >= 65
                ? (en ? "Police patrol boats circle right by the pier — extreme danger!" : "Vỏ lãi Công An lượn sát cầu tàu liên tục — cực kỳ nguy hiểm!")
                : (st.PoliceHeat >= 30
                    ? (en ? "Local patrol officers are starting to glance toward your stall." : "Dân phòng xã bắt đầu để ý ngó nghiêng quanh sạp.")
                    : (en ? "Calm riverfront — zero police suspicion." : "Bến sông yên ả, chưa ai nghi ngờ."));
            string karmaDesc = st.Karma <= -35
                ? (en ? "Incense smoke drifts inward coldly — eerie boats stir at night..." : "Khói nhang bay ngược lạnh lẽo, đêm đến dễ gặp xuồng lạ...")
                : (st.Karma >= 30
                    ? (en ? "Warm goodwill along the pier; the altar glows softly." : "Bà con xóm sông quý mến, hương đèn Ông Địa ấm cúng.")
                    : (en ? "Ordinary river stall aura." : "Bình thường như bao sạp nhỏ ven sông."));
            string sellersInfo = string.Join(" · ", _session.Sellers.Sellers.Select(s =>
            {
                string sn = GameLocalization.SellerName(s.Id, s.Name);
                return s.HasQuit ? $"{sn} ({GameLocalization.T("Đã bỏ mối", "Quit")})" :
                    (s.Loyalty >= 70 ? $"{sn} ({GameLocalization.T("Rất tin tưởng", "Loyal")})" :
                    (s.Loyalty >= 40 ? $"{sn} ({GameLocalization.T("Bình thường", "Steady")})" : $"{sn} ({GameLocalization.T("Đang bất mãn", "Upset")})"));
            }));

            int dueDay = st.GetNextDebtDueDay();
            string debtLine = dueDay > 0
                ? (st.IsEndlessMode
                    ? GameLocalization.T(
                        $"Hạng đại lý hiện tại: <b>{MorningNewspaperEngine.GetAgencyTierName(st.CurrentAgencyTier)}</b> (Mốc góp Ngày {dueDay}: <color=#9E1B22>{SurvivalStats.FormatVnd(st.GetWeeklyDebtInstallmentForDay(dueDay))}</color>)",
                        $"Current Agency Tier: <b>{MorningNewspaperEngine.GetAgencyTierName(st.CurrentAgencyTier)}</b> (Quota Day {dueDay}: <color=#9E1B22>{SurvivalStats.FormatVnd(st.GetWeeklyDebtInstallmentForDay(dueDay))}</color>)")
                    : GameLocalization.T(
                        $"Tổng nợ gia đình còn: <b>{st.TotalDebtRemaining:N0} đ</b> (Kỳ góp Ngày {dueDay}: <color=#9E1B22>{st.GetWeeklyDebtInstallmentForDay(dueDay):N0} đ</color>)",
                        $"Family Debt Left: <b>{st.TotalDebtRemaining:N0} VND</b> (Due Day {dueDay}: <color=#9E1B22>{st.GetWeeklyDebtInstallmentForDay(dueDay):N0} VND</color>)"))
                : GameLocalization.T("Đã trả dứt nợ gia đình!", "Family debt completely paid off!");

            var lines = new List<string> { $"• {debtLine}" };
            if (st.LoanSharkDebt > 0)
            {
                lines.Add(GameLocalization.T(
                    $"• Nợ nóng Anh Hai Bến Phà: <color=#9E1B22>{st.LoanSharkDebt:N0} đ</color> (lãi cộng dồn mỗi cuối tuần!)",
                    $"• Big Brother Loan Shark Debt: <color=#9E1B22>{st.LoanSharkDebt:N0} VND</color> (+25% weekly interest!)"));
            }
            lines.Add(en ? $"• <b>Pier Reputation:</b> {repDesc}" : $"• <b>Tiếng tăm bến đò:</b> {repDesc}");
            lines.Add(en ? $"• <b>Rival Competition:</b> {rivalDesc}" : $"• <b>Cạnh tranh bến phà:</b> {rivalDesc}");
            lines.Add(en ? $"• <b>Patrol Activity:</b> {heatDesc}" : $"• <b>Tình hình tuần tra:</b> {heatDesc}");
            lines.Add(en ? $"• <b>Altar & Aura:</b> {karmaDesc}" : $"• <b>Vía sạp & Khám thờ:</b> {karmaDesc}");
            lines.Add(en ? $"• <b>Street Sellers:</b> {sellersInfo}" : $"• <b>Mối bán dạo:</b> {sellersInfo}");
            lines.Add(en ? $"• <b>Season Run Score:</b> <b>{st.TotalRunScore:N0} pts</b>" : $"• <b>Điểm tích lũy mùa này:</b> <b>{st.TotalRunScore:N0} điểm</b>");

            var pageBox = UIBuilder.CreateRect("PocketLines", note.transform, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.83f), Vector2.zero, Vector2.zero);
            var vlg = pageBox.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 4f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = true;

            for (int i = 0; i < lines.Count; i++)
            {
                var r = new GameObject($"PL_{i}", typeof(RectTransform));
                r.transform.SetParent(pageBox, false);
                r.AddComponent<Image>().color = (i % 2 == 0) ? new Color(1f, 1f, 1f, 0.35f) : new Color(0f, 0f, 0f, 0.04f);
                UIBuilder.CreateText("L", r.transform, lines[i], 12, UIPalette.Ink, TextAnchor.MiddleLeft, padding: new Vector2(8f, 2f), allowVerticalOverflow: false);
            }
        }

        // --- HANDS-ON UNDERWORLD DRAWER: PAGED SỔ LÔ ĐỀ + DIRECT RAZOR SCRUB & ALIGN FORGERY ---
        public void OpenUnderworldModal()
        {
            CloseModal();
            _activeKind = ModalKind.Underworld;
            IsAnyModalOpen = true;

            CreateFullBleedDimmer(UIPalette.DarkOverlay);
            var card = UIBuilder.CreatePixelBox("UnderBox", _safeHost, new Vector2(0.05f, 0.06f), new Vector2(0.95f, 0.94f), PixelBoxStyle.Wood);

            UIBuilder.CreateText("Head", card.transform, GameLocalization.T("HỘC BÀN BÍ MẬT DƯỚI QUẦY", "SECRET UNDER-DESK DRAWER"), 24, UIPalette.GoldBright, TextAnchor.MiddleLeft,
                useTitleFont: true, anchorMin: new Vector2(0.03f, 0.875f), anchorMax: new Vector2(0.80f, 0.955f), pixelShadow: true, allowVerticalOverflow: false);
            var slamBtn = UIBuilder.CreatePixelButton("SlamBtn", card.transform, GameLocalization.T("ĐÓNG HỘC", "CLOSE"), PixelButtonStyle.RedLacquer, UIPalette.GoldBright,
                () => { _audio?.PlaySfx("sfx_drawer_slam"); CloseModal(); }, 12, new Vector2(0.82f, 0.88f), new Vector2(0.97f, 0.955f));
            UIBuilder.EnsureMinTouchTarget(slamBtn.GetComponent<RectTransform>(), 44f);

            // Left: Lined Grid Sổ Lô Đề (6 fixed rows/page — zero scrollbar!)
            var left = UIBuilder.CreatePixelBox("LoDeBook", card.transform, new Vector2(0.02f, 0.04f), new Vector2(0.47f, 0.86f), PixelBoxStyle.Paper);
            UIBuilder.CreateText("LH", left.transform, GameLocalization.T("VỞ Ô LY GHI PHƠI ĐỀ", "UNDERGROUND BETTING LEDGER"), 12, UIPalette.LacquerRed, TextAnchor.MiddleCenter,
                useTitleFont: false, anchorMin: new Vector2(0.03f, 0.87f), anchorMax: new Vector2(0.97f, 0.955f), allowVerticalOverflow: false);

            if (!_session.Stats.UnlockedLoDe)
            {
                UIBuilder.CreateText("NoLD", left.transform, GameLocalization.T("Cuốn vở còn trắng tinh.\n(Khách quen sẽ gạ ghi số ngầm từ Ngày 3.)", "Blank ledger.\n(Regulars offer secret side-bets starting Day 3.)"), 12, UIPalette.InkSoft, TextAnchor.MiddleCenter);
            }
            else if (_session.Underworld.ActiveLoDeBets.Count == 0)
            {
                UIBuilder.CreateText("Emp", left.transform, GameLocalization.T("Chưa ghi tờ phơi nào.", "No secret slips recorded yet."), 12, UIPalette.InkSoft, TextAnchor.MiddleCenter);
            }
            else
            {
                var allSlips = _session.Underworld.ActiveLoDeBets.AsEnumerable().Reverse().ToList();
                const int perPage = 6;
                int totalPages = Mathf.Max(1, Mathf.CeilToInt(allSlips.Count / (float)perPage));
                _loDePage = Mathf.Clamp(_loDePage, 0, totalPages - 1);
                bool hasPager = totalPages > 1;

                var listArea = UIBuilder.CreateRect("LoDeRows", left.transform,
                    new Vector2(0.03f, hasPager ? 0.16f : 0.04f), new Vector2(0.97f, 0.855f), Vector2.zero, Vector2.zero);
                var vlg = listArea.gameObject.AddComponent<VerticalLayoutGroup>();
                vlg.spacing = 4f;
                vlg.childControlWidth = true;
                vlg.childControlHeight = true;
                vlg.childForceExpandWidth = true;
                vlg.childForceExpandHeight = true;

                foreach (var b in allSlips.Skip(_loDePage * perPage).Take(perPage))
                {
                    var row = new GameObject($"B_{b.BetId}", typeof(RectTransform));
                    row.transform.SetParent(listArea, false);
                    row.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.06f);
                    string res = b.WasSoakedInRaid
                        ? GameLocalization.T("<color=#9E1B22>Hư do kiểm tra</color>", "<color=#9E1B22>Lost in raid</color>")
                        : (b.Settled
                            ? (b.PlayerNetDelta >= 0 ? $"<color=#236B2A>+{SurvivalStats.FormatVnd(b.PlayerNetDelta)}</color>" : $"<color=#9E1B22>{SurvivalStats.FormatVnd(b.PlayerNetDelta)}</color>")
                            : GameLocalization.T("Chờ 16:15", "Pending 16:15"));
                    UIBuilder.CreateText("T", row.transform, $"D{b.DayPlaced} · {b.StationCode} [<b>{b.TwoDigits}</b>] ({b.BetType}) · {SurvivalStats.FormatVnd(b.Stake)} -> {res}",
                        12, UIPalette.Ink, TextAnchor.MiddleLeft, padding: new Vector2(6f, 2f), allowVerticalOverflow: false);
                }

                if (hasPager)
                {
                    UIBuilder.CreatePagerBar("LoDePager", left.transform, left.transform,
                        _loDePage, totalPages, GameLocalization.T("Trang {0}/{1}", "Page {0}/{1}"), UIPalette.Ink,
                        new Vector2(0.18f, 0.03f), new Vector2(0.82f, 0.14f),
                        step =>
                        {
                            _audio?.PlaySfx("sfx_paper_slide");
                            _loDePage = Mathf.Clamp(_loDePage + step, 0, totalPages - 1);
                            OpenUnderworldModal();
                        }, requireHover: true);
                }
            }

            // Right: Tactile Scrub-to-Scrape & Align-Digit Counterfeit Workshop (Capped 1/day + Funds Guard!)
            var right = UIBuilder.CreatePixelBox("ForgeBench", card.transform, new Vector2(0.49f, 0.04f), new Vector2(0.98f, 0.86f), PixelBoxStyle.DeskMat);
            UIBuilder.CreateText("FH", right.transform, GameLocalization.T("BÀN DAO LAM CẠO SỬA VÉ CŨ (TỐI ĐA 1 TỜ/NGÀY)", "RAZOR FORGERY BENCH (MAX 1 TICKET/DAY)"), 12, UIPalette.GoldBright, TextAnchor.MiddleCenter,
                useTitleFont: false, anchorMin: new Vector2(0.03f, 0.87f), anchorMax: new Vector2(0.97f, 0.955f), allowVerticalOverflow: false);

            if (!_session.Stats.UnlockedCounterfeit)
            {
                UIBuilder.CreateText("NoCF", right.transform, GameLocalization.T("Chưa có đồ nghề.\n(Lão Bảy 'Dao Lam' ghé gạ hợp tác vào Ngày 6.)", "No tools yet.\n(Old Bay 'Razor' visits with an offer on Day 6.)"), 16, UIPalette.Paper, TextAnchor.MiddleCenter);
                return;
            }

            _inkRemaining01 = 1.0f;
            _paperTearStress01 = 0.0f;
            _paperTorn = false;
            _digitOffsetPx = -7;

            var tRow = UIBuilder.CreateRect("Tiers", right.transform, new Vector2(0.03f, 0.74f), new Vector2(0.97f, 0.86f), Vector2.zero, Vector2.zero);
            var thlg = tRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            thlg.spacing = 4f;
            thlg.childControlWidth = true; thlg.childControlHeight = true;
            thlg.childForceExpandWidth = true; thlg.childForceExpandHeight = true;

            bool craftedToday = _session.Stats.HasCraftedFakeToday;
            foreach (var ts in new[] { (0, "G6 · 325k"), (1, "G5 · 600k"), (2, "G4 · 1.1tr") })
            {
                int tier = ts.Item1;
                var tb = UIBuilder.CreatePixelButton($"Tier_{tier}", tRow, ts.Item2,
                    _counterfeitTier == tier ? PixelButtonStyle.Gold : PixelButtonStyle.Wood,
                    _counterfeitTier == tier ? UIPalette.Ink : UIPalette.PaperLight,
                    () => { _counterfeitTier = tier; OpenUnderworldModal(); }, 16);
                tb.interactable = !craftedToday;
            }
            if (_session.Relics.Has("japanese_razor"))
            {
                var tb3 = UIBuilder.CreatePixelButton("Tier_3", tRow, "G3 · 2.5tr",
                    _counterfeitTier == 3 ? PixelButtonStyle.Gold : PixelButtonStyle.RedLacquer,
                    _counterfeitTier == 3 ? UIPalette.Ink : UIPalette.GoldBright,
                    () => { _counterfeitTier = 3; OpenUnderworldModal(); }, 16);
                tb3.interactable = !craftedToday;
            }

            var zoomTicket = UIBuilder.CreatePixelBox("ZoomDigitPaper", right.transform, new Vector2(0.05f, 0.38f), new Vector2(0.95f, 0.72f), PixelBoxStyle.Paper);
            var digitRow = UIBuilder.CreateRect("SixDigitsRow", zoomTicket.transform, new Vector2(0.06f, 0.14f), new Vector2(0.94f, 0.86f), Vector2.zero, Vector2.zero);
            var dhlg = digitRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            dhlg.spacing = 6f;
            dhlg.childControlWidth = true; dhlg.childControlHeight = true;
            dhlg.childForceExpandWidth = true; dhlg.childForceExpandHeight = true;

            string[] sampleDigits = { "7", "9", "3", "SLOT", "6", "8" };
            for (int i = 0; i < 6; i++)
            {
                if (sampleDigits[i] == "SLOT")
                {
                    var slotBox = UIBuilder.CreatePixelBox("ScrapeSlot", digitRow, Vector2.zero, Vector2.one, PixelBoxStyle.SpeechBubble);
                    _forgedDigitOldText = UIBuilder.CreateText("OldDigit", slotBox.transform, "1", 32, UIPalette.LacquerDark, TextAnchor.MiddleCenter, useTitleFont: true, padding: Vector2.zero);
                    _forgedDigitNewRt = UIBuilder.CreateRect("NewDigitCutout", slotBox.transform, Vector2.zero, Vector2.one, new Vector2(_digitOffsetPx * 2f, 0f), new Vector2(_digitOffsetPx * 2f, 0f));
                    var newTxt = UIBuilder.CreateText("NewDigitTxt", _forgedDigitNewRt, "8", 32, new Color(0.55f, 0.08f, 0.10f, 0.85f), TextAnchor.MiddleCenter, useTitleFont: true, padding: Vector2.zero);
                    newTxt.raycastTarget = false;
                }
                else
                {
                    var cell = new GameObject($"Dig_{i}", typeof(RectTransform));
                    cell.transform.SetParent(digitRow, false);
                    UIBuilder.CreateText("D", cell.transform, sampleDigits[i], 32, UIPalette.LacquerDark, TextAnchor.MiddleCenter, useTitleFont: true, padding: Vector2.zero);
                }
            }

            var scrubPad = zoomTicket.gameObject.AddComponent<RazorScrubPad>();
            scrubPad.OnScrubDelta = delta =>
            {
                if (_paperTorn || _session.Stats.HasCraftedFakeToday) return;
                _audio?.PlaySfx("sfx_razor_scrape", 0.55f);
                float razorEase = _session.Relics.Has("japanese_razor") ? 0.55f : 1.0f;
                _inkRemaining01 = Mathf.Max(0f, _inkRemaining01 - delta);
                float tearAdd = (_inkRemaining01 <= 0.05f ? delta * 1.5f : delta * 0.42f) * razorEase;
                _paperTearStress01 = Mathf.Clamp01(_paperTearStress01 + tearAdd);
                if (_paperTearStress01 >= 1f) _paperTorn = true;
                RefreshForgeVisuals();
            };

            _forgeReadoutText = UIBuilder.CreateText("ForgeReadout", right.transform, "", 16, UIPalette.PaperLight, TextAnchor.MiddleCenter,
                anchorMin: new Vector2(0.03f, 0.19f), anchorMax: new Vector2(0.97f, 0.37f), padding: new Vector2(6f, 2f), allowVerticalOverflow: false);

            _nudgeLeftBtn = UIBuilder.CreatePixelButton("NudgeL", right.transform, GameLocalization.T("<< TRÁI", "<< LEFT"), PixelButtonStyle.Wood, UIPalette.PaperLight,
                () => { _digitOffsetPx = Mathf.Max(-10, _digitOffsetPx - 1); RefreshForgeVisuals(); }, 16, new Vector2(0.03f, 0.04f), new Vector2(0.25f, 0.175f));

            _nudgeRightBtn = UIBuilder.CreatePixelButton("NudgeR", right.transform, GameLocalization.T("PHẢI >>", "RIGHT >>"), PixelButtonStyle.Wood, UIPalette.PaperLight,
                () => { _digitOffsetPx = Mathf.Min(10, _digitOffsetPx + 1); RefreshForgeVisuals(); }, 16, new Vector2(0.27f, 0.04f), new Vector2(0.49f, 0.175f));

            long minCost = _counterfeitTier >= 3 ? 120000 : 50000;
            bool canCraft = !_session.Stats.HasCraftedFakeToday && _session.Stats.CanAfford(minCost);
            string sealLabel = _session.Stats.HasCraftedFakeToday
                ? GameLocalization.T("ĐÃ TUỒN HÔM NAY", "FORGED TODAY")
                : (_session.Stats.CanAfford(minCost)
                    ? GameLocalization.T("ÉP & TUỒN VÉ", "SEAL & SHIP")
                    : GameLocalization.T($"THIẾU {SurvivalStats.FormatVnd(minCost)}", $"NEED {SurvivalStats.FormatVnd(minCost)}"));

            var sealBtn = UIBuilder.CreatePixelButton("SealSendBtn", right.transform, sealLabel,
                canCraft ? PixelButtonStyle.RedLacquer : PixelButtonStyle.Wood,
                canCraft ? UIPalette.GoldBright : UIPalette.Paper, () =>
            {
                if (!canCraft) return;
                _audio?.PlaySfx("sfx_paper_slide");
                float scrapeScore = _paperTorn ? 0.05f : Mathf.Clamp01(1f - _inkRemaining01 * 1.2f) * (1f - _paperTearStress01 * 0.35f);
                float alignTolerance = _session.Relics.Has("japanese_razor") ? 7f : 4.5f;
                float alignScore = Mathf.Clamp01(1f - Mathf.Abs(_digitOffsetPx) / alignTolerance);
                string res = _session.CraftCounterfeitTicketInDrawer(scrapeScore, alignScore, _counterfeitTier);
                // Guard against mid-craft Police Raid destroying the underworld modal!
                if (_activeKind != ModalKind.Underworld || _forgeReadoutText == null) return;
                OpenUnderworldModal();
                if (_forgeReadoutText != null) UIBuilder.SetStyledText(_forgeReadoutText, res);
            }, 16, new Vector2(0.51f, 0.04f), new Vector2(0.97f, 0.175f));
            sealBtn.interactable = canCraft;

            RefreshForgeVisuals();
        }

        private void RefreshForgeVisuals()
        {
            if (_forgedDigitOldText != null)
                _forgedDigitOldText.color = new Color(0.22f, 0.06f, 0.08f, _inkRemaining01);
            bool canAlign = !_session.Stats.HasCraftedFakeToday && !_paperTorn && _inkRemaining01 < 0.35f;
            if (_nudgeLeftBtn != null) _nudgeLeftBtn.interactable = canAlign;
            if (_nudgeRightBtn != null) _nudgeRightBtn.interactable = canAlign;
            if (_forgedDigitNewRt != null)
            {
                _forgedDigitNewRt.offsetMin = new Vector2(_digitOffsetPx * 2f, 0f);
                _forgedDigitNewRt.offsetMax = new Vector2(_digitOffsetPx * 2f, 0f);
                _forgedDigitNewRt.gameObject.SetActive(_inkRemaining01 < 0.35f);
            }
            if (_forgeReadoutText != null)
            {
                if (_session.Stats.HasCraftedFakeToday)
                    UIBuilder.SetStyledText(_forgeReadoutText, "Hôm nay đã gửi đủ mối cho Lão Bảy — làm nữa dễ bị lộ, mai tính tiếp!");
                else if (_paperTorn)
                    UIBuilder.SetStyledText(_forgeReadoutText, "<color=#FF5555><b>RÁCH THỦNG GIẤY RỒI!</b> Tuồn tờ này đi chắc chắn bị phát hiện!</color>");
                else
                {
                    string inkState = _inkRemaining01 <= 0.12f ? "Đã cạo sạch mực cũ" : (_inkRemaining01 <= 0.55f ? "Đang phai mực cũ..." : "Chà/chạm ô số để cạo mực cũ");
                    string paperState = _paperTearStress01 >= 0.7f ? "<color=#FF7766>Giấy mỏng sắp rách!</color>" : (_paperTearStress01 >= 0.35f ? "Giấy hơi xơ" : "Giấy còn dày");
                    string alignState = _digitOffsetPx == 0 ? "<color=#88EE99><b>KHỚP MÉP CHUẨN</b></color>" : (_digitOffsetPx < 0 ? "Lệch sang trái" : "Lệch sang phải");
                    UIBuilder.SetStyledText(_forgeReadoutText, $"{inkState} · {paperState} · {alignState}");
                }
            }
        }

        // --- LIVE STEP-BY-STEP 16:15 RADIO DRAW TICKER (3 SIDE-BY-SIDE STATION COLUMNS — ZERO SCROLLBARS!) ---
        public void OpenRadio1615Modal()
        {
            CloseModal();
            _activeKind = ModalKind.Radio1615;
            IsAnyModalOpen = true;
            _radioLiveActive = true;
            _radioRevealStep = 1;
            _radioStepTimer = 0.80f;
            _radioStationColTexts.Clear();

            CreateFullBleedDimmer(UIPalette.DarkOverlay);
            var card = UIBuilder.CreatePixelBox("RadioBoard", _safeHost, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f), PixelBoxStyle.Wood);

            UIBuilder.CreateSprite("RadPic", card.transform, new Vector2(0.03f, 0.81f), new Vector2(0.12f, 0.95f), "Sprites/Props/radio_broadcast");
            UIBuilder.CreateText("Head", card.transform,
                GameLocalization.T($"ĐÀI PHÁT THANH 16:15 · NGÀY {_session.Stats.CurrentDay}", $"16:15 RADIO DRAW · DAY {_session.Stats.CurrentDay}"),
                24, UIPalette.GoldBright, TextAnchor.MiddleLeft,
                useTitleFont: true, anchorMin: new Vector2(0.13f, 0.825f), anchorMax: new Vector2(0.76f, 0.945f), pixelShadow: true, allowVerticalOverflow: false);

            var ffBtn = UIBuilder.CreatePixelButton("FastFwdBtn", card.transform, GameLocalization.T("TUA NHANH >>", "SKIP >>"), PixelButtonStyle.Gold, UIPalette.Ink, () =>
            {
                _audio?.PlaySfx("sfx_ui_click");
                _radioRevealStep = 9;
                RefreshRadioTickerBoard();
            }, 12, new Vector2(0.78f, 0.835f), new Vector2(0.97f, 0.945f));
            _radioFastFwdBtnObj = ffBtn.gameObject;

            var paperBoard = UIBuilder.CreatePixelBox("LiveMicaBoard", card.transform, new Vector2(0.03f, 0.36f), new Vector2(0.97f, 0.80f), PixelBoxStyle.Paper);
            _radioBoardText = UIBuilder.CreateText("RadioStatus", paperBoard.transform, "", 12, UIPalette.LacquerRed, TextAnchor.MiddleCenter,
                anchorMin: new Vector2(0.03f, 0.83f), anchorMax: new Vector2(0.97f, 0.945f), padding: Vector2.zero, allowVerticalOverflow: false);

            var colsRt = UIBuilder.CreateRect("StationCols", paperBoard.transform, new Vector2(0.025f, 0.045f), new Vector2(0.975f, 0.815f), Vector2.zero, Vector2.zero);
            var chlg = colsRt.gameObject.AddComponent<HorizontalLayoutGroup>();
            chlg.spacing = 6f;
            chlg.childControlWidth = true;
            chlg.childControlHeight = true;
            chlg.childForceExpandWidth = true;
            chlg.childForceExpandHeight = true;

            foreach (var kv in _session.TodayDraws)
            {
                var stCol = new GameObject($"Col_{kv.Key}", typeof(RectTransform));
                stCol.transform.SetParent(colsRt, false);
                stCol.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.44f);
                var colTxt = UIBuilder.CreateText("Txt", stCol.transform, "", 12, UIPalette.Ink, TextAnchor.MiddleLeft,
                    padding: new Vector2(6f, 3f), allowVerticalOverflow: false);
                _radioStationColTexts.Add((kv.Key, colTxt));
            }

            var deskCheck = UIBuilder.CreatePixelBox("HeldTicketsCheck", card.transform, new Vector2(0.03f, 0.155f), new Vector2(0.97f, 0.345f), PixelBoxStyle.DeskMat);
            _radioTicketCheckText = UIBuilder.CreateText("CheckTxt", deskCheck.transform, "", 12, UIPalette.PaperLight, TextAnchor.MiddleLeft,
                anchorMin: new Vector2(0.02f, 0.06f), anchorMax: new Vector2(0.98f, 0.94f), padding: new Vector2(8f, 2f), allowVerticalOverflow: false);

            var finBtn = UIBuilder.CreatePixelButton("OpenEveningBtn", card.transform,
                GameLocalization.T("MỞ SẠP CHIỀU ĐỔI SỐ TRÚNG (16:45) >>", "OPEN EVENING PAYOUTS (16:45) >>"), PixelButtonStyle.LeafGreen, Color.white, () =>
            {
                _audio?.PlaySfx("sfx_ui_click");
                CloseModal();
                _session.ProceedFrom1615ToEveningPayout();
            }, 12, new Vector2(0.22f, 0.03f), new Vector2(0.78f, 0.135f));
            _radioFinishBtnObj = finBtn.gameObject;

            RefreshRadioTickerBoard();
        }

        private static int GetPrizeRevealStep(string prizeName)
        {
            if (string.IsNullOrEmpty(prizeName)) return 9;
            if (prizeName.Contains("Tám")) return 1;
            if (prizeName.Contains("Bảy")) return 2;
            if (prizeName.Contains("Sáu")) return 3;
            if (prizeName.Contains("Năm")) return 4;
            if (prizeName.Contains("Tư")) return 5;
            if (prizeName.Contains("Ba")) return 6;
            if (prizeName.Contains("Nhì")) return 7;
            if (prizeName.Contains("Nhất")) return 8;
            return 9;
        }

        private void RefreshRadioTickerBoard()
        {
            if (_radioBoardText == null) return;
            string[] tierLabels = GameLocalization.IsEnglish
                ? new[] { "", "Calling 8th Prize...", "Calling 7th Prize...", "Calling 6th Prize...", "Calling 5th Prize...", "Calling 4th Prize...", "Calling 3rd Prize...", "Calling 2nd Prize...", "Calling 1st Prize...", "JACKPOT ANNOUNCED!" }
                : new[] { "", "Đang đọc Giải Tám...", "Đang đọc Giải Bảy...", "Đang đọc Giải Sáu...", "Đang đọc Giải Năm...", "Đang đọc Giải Tư...", "Đang đọc Giải Ba...", "Đang đọc Giải Nhì...", "Đang đọc Giải Nhất...", "ĐÃ CÔNG BỐ GIẢI ĐẶC BIỆT!" };
            string status = tierLabels[Mathf.Clamp(_radioRevealStep, 1, 9)];
            string jpLbl = GameLocalization.T("ĐB", "JP");

            UIBuilder.SetStyledText(_radioBoardText, $"<color=#9E1B22>[ {status} ]</color>");

            for (int i = 0; i < _radioStationColTexts.Count; i++)
            {
                var pair = _radioStationColTexts[i];
                if (pair.txt == null || !_session.TodayDraws.TryGetValue(pair.code, out var d)) continue;
                string g8 = _radioRevealStep >= 1 ? d.Prize8 : "..";
                string g7 = _radioRevealStep >= 2 ? d.Prize7 : "...";
                string g6 = _radioRevealStep >= 3 && d.Prize6 != null ? string.Join(" · ", d.Prize6) : "....";
                string g5 = _radioRevealStep >= 4 ? d.Prize5 : "....";
                string g4 = _radioRevealStep >= 5 && d.Prize4 != null
                    ? string.Join(" · ", d.Prize4.Take(4)) + "\n    " + string.Join(" · ", d.Prize4.Skip(4))
                    : ".....";
                string g3 = _radioRevealStep >= 6 && d.Prize3 != null ? string.Join(" · ", d.Prize3) : ".....";
                string g2 = _radioRevealStep >= 7 ? d.Prize2 : ".....";
                string g1 = _radioRevealStep >= 8 ? d.Prize1 : ".....";
                string db = _radioRevealStep >= 9 ? $"<color=#9E1B22>{d.SpecialPrize}</color>" : "......";
                string stDisp = GameLocalization.StationName(d.StationCode, d.StationName).ToUpperInvariant();

                string colStr =
                    $"<color=#9E1B22>[{d.StationCode}] {stDisp}</color>\n" +
                    $"G8: <b>{g8}</b>  |  G7: {g7}  |  G5: {g5}\n" +
                    $"G6: {g6}\n" +
                    $"G4: {g4}\n" +
                    $"G3: {g3}  |  G2: {g2}\n" +
                    $"G1: <b>{g1}</b>  |  {jpLbl}: {db}";
                UIBuilder.SetStyledText(pair.txt, colStr);
            }

            string check = "";
            if (_session.PlayerHeldTickets.Count == 0)
            {
                check = GameLocalization.T(
                    "Chiều nay bạn trả sạch vé ế về Tổng đại lý, không giữ tờ nào tự dò.",
                    "You returned all unsold tickets before cutoff — none held to check.");
            }
            else
            {
                check = GameLocalization.T("<b>Vé ế giữ lại trên bàn:</b>  ", "<b>Held tickets on desk:</b>  ");
                foreach (var ht in _session.PlayerHeldTickets)
                {
                    _session.TodayDraws.TryGetValue(ht.StationCode, out var draw);
                    // Read authoritative settled result (includes ancient_censer & bienhoa_altar!) & NEVER spoil before tier step!
                    if (!_session.TodayHeldTicketResults.TryGetValue(ht.TicketId, out var p))
                        p = _session.Lottery.EvaluateTicketAgainstDraw(ht, draw);
                    int winStep = p.IsWinner ? GetPrizeRevealStep(p.PrizeName) : 9;
                    if (_radioRevealStep < winStep)
                    {
                        check += GameLocalization.T($"[{ht.StationCode} {ht.Digits}: Đang dò...]   ", $"[{ht.StationCode} {ht.Digits}: Checking...]   ");
                    }
                    else if (p.IsWinner)
                    {
                        check += GameLocalization.T(
                            $"<color=#88EE99><b>[*] [{ht.Digits} TRÚNG {p.PrizeName}!]</b></color>   ",
                            $"<color=#88EE99><b>[*] [{ht.Digits} WON {p.PrizeName}!]</b></color>   ");
                    }
                    else
                    {
                        bool offByOne = draw != null &&
                                        int.TryParse(ht.LastTwoDigits, out int a) &&
                                        int.TryParse(draw.Prize8, out int b) &&
                                        Mathf.Abs(a - b) == 1;
                        check += offByOne
                            ? GameLocalization.T($"<color=#FFE47A>[{ht.Digits}: Trật đúng 1 nút!]</color>   ", $"<color=#FFE47A>[{ht.Digits}: Off by 1!]</color>   ")
                            : GameLocalization.T($"[{ht.Digits}: Trật]   ", $"[{ht.Digits}: Miss]   ");
                    }
                }
            }

            if (_radioRevealStep >= 9)
            {
                var todayBets = _session.Underworld.ActiveLoDeBets
                    .Where(b => b.DayPlaced == _session.Stats.CurrentDay && !b.WasSoakedInRaid)
                    .ToList();
                int soakedCount = _session.Underworld.ActiveLoDeBets
                    .Count(b => b.DayPlaced == _session.Stats.CurrentDay && b.WasSoakedInRaid);
                if (todayBets.Count > 0)
                {
                    long net = todayBets.Sum(b => b.PlayerNetDelta);
                    check += net >= 0
                        ? GameLocalization.T($"\nPhơi đề gầm bàn: <color=#88EE99>Khách trật — Lời +{SurvivalStats.FormatVnd(net)}</color>", $"\nUnderground slips: <color=#88EE99>Bettors missed — +{SurvivalStats.FormatVnd(net)}</color>")
                        : GameLocalization.T($"\nPhơi đề gầm bàn: <color=#FF5555>NỔ SỐ! Phải chung {SurvivalStats.FormatVnd(net)}!</color>", $"\nUnderground slips: <color=#FF5555>HIT! Paid out {SurvivalStats.FormatVnd(net)}!</color>");
                }
                else if (soakedCount > 0)
                {
                    check += GameLocalization.T(
                        $"\nPhơi đề gầm bàn: <color=#FFE47A>{soakedCount} phơi bị ướt/tịch thu lúc kiểm tra.</color>",
                        $"\nUnderground slips: <color=#FFE47A>{soakedCount} slip(s) ruined/confiscated during raid.</color>");
                }
            }

            if (_radioTicketCheckText != null) UIBuilder.SetStyledText(_radioTicketCheckText, check);
            if (_radioFinishBtnObj != null) _radioFinishBtnObj.SetActive(_radioRevealStep >= 9);
            if (_radioFastFwdBtnObj != null) _radioFastFwdBtnObj.SetActive(_radioRevealStep < 9);
        }

        // --- ALTAR MODAL (STRICTLY GUARDED BUTTONS!) ---
        public void OpenAltarModal()
        {
            CloseModal();
            _activeKind = ModalKind.Altar;
            IsAnyModalOpen = true;

            var st = _session.Stats;
            CreateFullBleedDimmer(UIPalette.DarkOverlay);
            var card = UIBuilder.CreatePixelBox("AltarCard", _safeHost, new Vector2(0.15f, 0.11f), new Vector2(0.85f, 0.89f), PixelBoxStyle.Wood);

            UIBuilder.CreateText("Head", card.transform, GameLocalization.T("KHÁM THỜ ÔNG ĐỊA – THẦN TÀI", "EARTH GOD & WEALTH SHRINE"), 24, UIPalette.GoldBright, TextAnchor.MiddleLeft,
                useTitleFont: true, anchorMin: new Vector2(0.04f, 0.85f), anchorMax: new Vector2(0.80f, 0.945f), pixelShadow: true, allowVerticalOverflow: false);
            var closeBtn = UIBuilder.CreatePixelButton("Close", card.transform, GameLocalization.T("ĐÓNG", "CLOSE"), PixelButtonStyle.RedLacquer, UIPalette.GoldBright, () => CloseModal(), 16, new Vector2(0.82f, 0.86f), new Vector2(0.96f, 0.95f));
            UIBuilder.EnsureMinTouchTarget(closeBtn.GetComponent<RectTransform>(), 44f);

            UIBuilder.CreateSprite("Pic", card.transform, new Vector2(0.04f, 0.22f), new Vector2(0.36f, 0.82f), FolkloreAltarEngine.GetAltarSpritePath(st.CurrentAltarState));

            UIBuilder.CreateText("Omen", card.transform,
                $"{_session.Altar.DescribeOmen(st.TodayOmen, st.ClueDigitHint)}\n\n<i>{GameLocalization.T("Hương khói ấm thì sạp thuận buồm xuôi gió; dâng cà phê hoặc chuối xiêm sẽ tích vía lành cho ngày mai.", "Warm incense keeps the river calm; offering iced coffee or bananas builds luck for tomorrow.")}</i>",
                16, UIPalette.PaperLight, TextAnchor.UpperLeft, anchorMin: new Vector2(0.39f, 0.46f), anchorMax: new Vector2(0.96f, 0.83f));

            var b1 = UIBuilder.CreatePixelButton("B1", card.transform,
                st.HasOfferedIncenseToday ? GameLocalization.T("[OK] ĐÃ THẮP NHANG SÁNG NAY", "[OK] INCENSE LIT TODAY") : GameLocalization.T("THẮP BA NÉN NHANG THƠM", "LIGHT THREE INCENSE STICKS"),
                st.HasOfferedIncenseToday ? PixelButtonStyle.Wood : PixelButtonStyle.Gold,
                st.HasOfferedIncenseToday ? UIPalette.Paper : UIPalette.Ink,
                () => { _audio?.PlaySfx("sfx_match_incense"); _session.PerformAltarOffering("incense"); OpenAltarModal(); },
                16, new Vector2(0.39f, 0.31f), new Vector2(0.96f, 0.43f));
            b1.interactable = !st.HasOfferedIncenseToday;

            bool canCoffee = !st.HasOfferedCoffeeToday && st.CanAfford(15000);
            var b2 = UIBuilder.CreatePixelButton("B2", card.transform,
                st.HasOfferedCoffeeToday ? GameLocalization.T("[OK] ĐÃ CHÂM CÀ PHÊ SỮA ĐÁ", "[OK] ICED COFFEE OFFERED") : GameLocalization.T("CÀ PHÊ SỮA ĐÁ (15.000đ)", "ICED MILK COFFEE (15k)"),
                canCoffee ? PixelButtonStyle.PaperTag : PixelButtonStyle.Wood,
                canCoffee ? UIPalette.Ink : UIPalette.MutedGold,
                () => { _audio?.PlaySfx("sfx_money_clink"); _session.PerformAltarOffering("coffee"); OpenAltarModal(); },
                16, new Vector2(0.39f, 0.17f), new Vector2(0.96f, 0.29f));
            b2.interactable = canCoffee;

            bool canBanana = !st.HasOfferedFruitToday && st.CanAfford(35000);
            var b3 = UIBuilder.CreatePixelButton("B3", card.transform,
                st.HasOfferedFruitToday ? GameLocalization.T("[OK] ĐÃ DÂNG NẢI CHUỐI XIÊM", "[OK] BANANAS OFFERED") : GameLocalization.T("DÂNG NẢI CHUỐI XIÊM (35.000đ)", "OFFER BANANAS (35k)"),
                canBanana ? PixelButtonStyle.RedLacquer : PixelButtonStyle.Wood,
                canBanana ? UIPalette.GoldBright : UIPalette.Paper,
                () => { _audio?.PlaySfx("sfx_win_chime"); _session.PerformAltarOffering("banana"); OpenAltarModal(); },
                16, new Vector2(0.39f, 0.03f), new Vector2(0.96f, 0.15f));
            b3.interactable = canBanana;
        }

        public void OpenTicketSwapMiniGame(TicketData ticket, PrizeMatchResult prize)
        {
            CloseModal();
            _activeKind = ModalKind.Swap;
            IsAnyModalOpen = true;
            _swapModalActive = true;
            _swapDistracted = false;
            _swapTimer = 3.2f + _session.Relics.GetReactionBonusSeconds();

            CreateFullBleedDimmer(UIPalette.DarkOverlay);
            var card = UIBuilder.CreatePixelBox("SwapCard", _safeHost, new Vector2(0.16f, 0.15f), new Vector2(0.84f, 0.85f), PixelBoxStyle.Danger);

            UIBuilder.CreateText("Head", card.transform, GameLocalization.T("TRÁO TỜ VÉ TRÚNG DƯỚI GẦM BÀN", "SWAP WINNING TICKET UNDER DESK"), 24, UIPalette.GoldBright, TextAnchor.MiddleCenter,
                useTitleFont: true, anchorMin: new Vector2(0.04f, 0.80f), anchorMax: new Vector2(0.96f, 0.945f), allowVerticalOverflow: false);

            _swapTimerText = UIBuilder.CreateText("Txt", card.transform,
                GameLocalization.T(
                    $"Tờ [{ticket.Digits}] trúng <b>{prize.PrizeName}</b>!\nChỉ tay ra bến sông đánh lạc hướng ông lão trước, rồi nhanh tay tráo tờ vé trật lên mặt bàn!",
                    $"Ticket [{ticket.Digits}] won <b>{prize.PrizeName}</b>!\nPoint toward the river to distract him first, then quickly swap a losing ticket onto the counter!"),
                16, UIPalette.PaperLight, TextAnchor.MiddleCenter, anchorMin: new Vector2(0.05f, 0.52f), anchorMax: new Vector2(0.95f, 0.79f));

            Button distBtn = null;
            Button abortBtn = null;
            distBtn = UIBuilder.CreatePixelButton("DistBtn", card.transform, GameLocalization.T("1. CHỈ RA SÔNG: 'ỦA GHE AI TRÔI KÌA CHÚ!'", "1. POINT AT RIVER: 'WHOSE BOAT IS DRIFTING?!'"), PixelButtonStyle.Gold, UIPalette.Ink, () =>
            {
                if (_swapDistracted) return;
                _audio?.PlaySfx("sfx_ui_click");
                _swapDistracted = true;
                if (distBtn != null)
                {
                    distBtn.interactable = false;
                    var lbl = distBtn.GetComponentInChildren<Text>();
                    if (lbl != null) lbl.text = GameLocalization.T("[OK] ÔNG TƯ ĐANG NGÓ RA SÔNG!", "[OK] HE'S LOOKING AT THE RIVER!");
                }
                if (abortBtn != null) abortBtn.interactable = false;
                if (_swapGrabBtn != null) _swapGrabBtn.interactable = true;
            }, 16, new Vector2(0.07f, 0.34f), new Vector2(0.93f, 0.49f));

            _swapGrabBtn = UIBuilder.CreatePixelButton("SwapActBtn", card.transform, GameLocalization.T("2. RÚT TỜ VÉ CŨ TRÁO LÊN MẶT BÀN!!", "2. SWAP LOSING TICKET ONTO COUNTER!!"), PixelButtonStyle.RedLacquer, UIPalette.GoldBright, () =>
            {
                _audio?.PlaySfx("sfx_drawer_slam");
                float speed01 = Mathf.Clamp01(_swapTimer / 3.2f);
                bool dist = _swapDistracted;
                CloseModal();
                _session.ResolvePrizeClaim("swap", dist, speed01);
            }, 16, new Vector2(0.07f, 0.15f), new Vector2(0.93f, 0.31f));
            _swapGrabBtn.interactable = false;

            abortBtn = UIBuilder.CreatePixelButton("AbortBtn", card.transform, GameLocalization.T("Dừng tay lại...", "Back out..."), PixelButtonStyle.Wood, UIPalette.Paper, () =>
            {
                if (_swapDistracted) return;
                CloseModal();
            }, 16, new Vector2(0.32f, 0.03f), new Vector2(0.68f, 0.13f));
            UIBuilder.EnsureMinTouchTarget(abortBtn.GetComponent<RectTransform>(), 44f);
        }

        public void OpenPoliceRaidModal()
        {
            CloseModal();
            _activeKind = ModalKind.Raid;
            IsAnyModalOpen = true;
            _raidOverlayActive = true;
            _audio?.PlaySfx("sfx_police_siren");

            CreateFullBleedDimmer(new Color(0.16f, 0.02f, 0.03f, 0.86f));
            var card = UIBuilder.CreatePixelBox("RaidCard", _safeHost, new Vector2(0.10f, 0.10f), new Vector2(0.90f, 0.90f), PixelBoxStyle.Danger);

            UIBuilder.CreateSprite("Officer", card.transform, new Vector2(0.03f, 0.52f), new Vector2(0.23f, 0.94f), "Sprites/NPC/npc_trunguy");
            _raidCountdownText = UIBuilder.CreateText("RaidHead", card.transform, "", 16, UIPalette.GoldBright, TextAnchor.UpperLeft,
                anchorMin: new Vector2(0.25f, 0.55f), anchorMax: new Vector2(0.97f, 0.95f));
            _raidContentRoot = UIBuilder.CreateRect("RaidBody", card.transform, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.52f), Vector2.zero, Vector2.zero);
            RebuildRaidBody();
        }

        private void RebuildRaidBody()
        {
            if (_raidContentRoot == null) return;
            for (int i = _raidContentRoot.childCount - 1; i >= 0; i--)
                Destroy(_raidContentRoot.GetChild(i).gameObject);

            var raid = _session.PoliceRaid.CurrentRaid;
            if (raid == null) return;

            // Fresh inner container avoids 1-frame Destroy(oldVlg) layout conflict!
            var inner = UIBuilder.CreateRect("RaidInner", _raidContentRoot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var vlg = inner.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.childControlWidth = true; vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = true;

            if (raid.InPanicHidePhase)
            {
                UIBuilder.SetStyledText(_raidCountdownText, GameLocalization.T(
                    $"<b>KIỂM TRA ĐỘT XUẤT!</b>\n{raid.InspectorLine}\nCòn <b>{raid.HideTimeRemaining:0.0} giây</b> trước khi cán bộ bước vô sạp!",
                    $"<b>SURPRISE POLICE RAID!</b>\n{raid.InspectorLine}\n<b>{raid.HideTimeRemaining:0.0}s</b> left before the officer steps inside!"));

                bool hasLock = _session.Stats.HasUpgrade("secret_lock");
                foreach (var kv in raid.ContrabandLocations.ToList())
                {
                    var item = kv.Key;
                    bool exposed = kv.Value == HidingSpot.Exposed;
                    HidingSpot bestSpot = hasLock
                        ? HidingSpot.HiddenDrawer
                        : (item == ContrabandKind.LoDeNotebook ? HidingSpot.WaterBucket : HidingSpot.BehindAltar);
                    string spotName = bestSpot == HidingSpot.HiddenDrawer
                        ? GameLocalization.T("hộc khóa mật", "secret drawer")
                        : (bestSpot == HidingSpot.WaterBucket ? GameLocalization.T("thùng nước", "water bucket") : GameLocalization.T("sau khám thờ", "behind altar"));
                    string label = exposed
                        ? GameLocalization.T($"GIẤU NGAY VÀO {spotName.ToUpperInvariant()}: {PoliceRaidEngine.FormatContraband(item)}!", $"HIDE IN {spotName.ToUpperInvariant()}: {PoliceRaidEngine.FormatContraband(item)}!")
                        : GameLocalization.T($"[OK] Đã giấu {PoliceRaidEngine.FormatContraband(item)} ({spotName})", $"[OK] Hidden {PoliceRaidEngine.FormatContraband(item)} ({spotName})");
                    var hBtn = UIBuilder.CreatePixelButton($"H_{item}", inner, label,
                        exposed ? PixelButtonStyle.RedLacquer : PixelButtonStyle.LeafGreen, Color.white, () =>
                        {
                            if (!exposed) return;
                            _audio?.PlaySfx("sfx_drawer_slam");
                            _session.PoliceRaid.HideItem(item, bestSpot);
                            RebuildRaidBody();
                        }, 16);
                    hBtn.interactable = exposed;
                }

                UIBuilder.CreatePixelButton("FaceBtn", inner, GameLocalization.T("NGỒI NGAY NGẮN MỞ CỬA ĐÓN KIỂM TRA >>", "SIT CALMLY & FACE INSPECTION >>"), PixelButtonStyle.Gold, UIPalette.Ink, () =>
                {
                    _session.FinishRaidHidingAndInspect();
                    if (_session.PoliceRaid.CurrentRaid == null || !_session.PoliceRaid.CurrentRaid.IsActive) CloseModal();
                    else RebuildRaidBody();
                }, 16);
            }
            else if (raid.FoundEvidence.Count > 0)
            {
                UIBuilder.SetStyledText(_raidCountdownText, GameLocalization.T($"<b>BỊ BẮT QUẢ TANG!</b>\n{raid.InspectorLine}", $"<b>CAUGHT RED-HANDED!</b>\n{raid.InspectorLine}"));

                int severity = Math.Max(1, raid.FoundEvidence.Count);
                long bribe = (long)(1200000 * severity * _session.Relics.GetPolicePenaltyScale());
                long fine = (long)(2000000 * severity * _session.Relics.GetPolicePenaltyScale());
                bool canBribe = _session.Stats.CanAfford(bribe);

                var bribeBtn = UIBuilder.CreatePixelButton("Bribe", inner,
                    canBribe
                        ? GameLocalization.T($"Kín đáo kẹp phong bì {SurvivalStats.FormatVnd(bribe)} xin bỏ qua", $"Slip a {SurvivalStats.FormatVnd(bribe)} bribe envelope")
                        : GameLocalization.T($"Không đủ {SurvivalStats.FormatVnd(bribe)} để kẹp phong bì", $"Need {SurvivalStats.FormatVnd(bribe)} to bribe"),
                    canBribe ? PixelButtonStyle.Gold : PixelButtonStyle.Wood,
                    canBribe ? UIPalette.Ink : UIPalette.Paper,
                    () => { _audio?.PlaySfx("sfx_money_clink"); CloseModal(); _session.ResolveRaidCaughtDecision("bribe"); },
                    16, useBodyFont: true);
                bribeBtn.interactable = canBribe;

                UIBuilder.CreatePixelButton("Fine", inner, GameLocalization.T($"Ký biên bản nộp phạt hành chính {SurvivalStats.FormatVnd(fine)}", $"Pay administrative fine ({SurvivalStats.FormatVnd(fine)})"),
                    PixelButtonStyle.Wood, UIPalette.PaperLight, () => { _audio?.PlaySfx("sfx_lose_thud"); CloseModal(); _session.ResolveRaidCaughtDecision("fine"); },
                    16, useBodyFont: true);

                UIBuilder.CreatePixelButton("GiveUp", inner, GameLocalization.T("Tra tay vô còng theo vỏ lãi về đồn...", "Surrender and board the police boat..."),
                    PixelButtonStyle.RedLacquer, Color.white, () => { _audio?.PlaySfx("sfx_police_siren"); CloseModal(); _session.ResolveRaidCaughtDecision("surrender"); },
                    16, useBodyFont: true);
            }
        }

        public void OpenNightLedgerModal(bool preserveBorrowArm = false)
        {
            bool armed = preserveBorrowArm && _borrowSharkArmed;
            CloseModal();
            _borrowSharkArmed = armed;
            _activeKind = ModalKind.NightLedger;
            IsAnyModalOpen = true;
            // Note: Auto-save happens cleanly upon entering Day N+1 (prevents Night-Ledger day-duplication exploit!).

            CreateFullBleedDimmer(UIPalette.DarkOverlay);
            var card = UIBuilder.CreatePixelBox("LedgerBoard", _safeHost, new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.96f), PixelBoxStyle.Wood);
            var sum = _session.LastSummary;
            var st = _session.Stats;

            UIBuilder.CreateText("Head", card.transform,
                GameLocalization.T(
                    $"TỔNG KẾT ĐÊM NGÀY {sum.Day}  ·  HẠNG CA: {sum.ShiftGrade} (+{sum.ShiftScore} ĐIỂM)",
                    $"NIGHT LEDGER · DAY {sum.Day}  ·  GRADE: {sum.ShiftGrade} (+{sum.ShiftScore} PTS)"),
                24, UIPalette.GoldBright, TextAnchor.MiddleLeft,
                useTitleFont: true, anchorMin: new Vector2(0.03f, 0.885f), anchorMax: new Vector2(0.84f, 0.955f), pixelShadow: true, padding: new Vector2(8f, 0f), allowVerticalOverflow: false);

            var nightMenuBtn = UIBuilder.CreatePixelButton("NightMenuBtn", card.transform, "MENU", PixelButtonStyle.RedLacquer, UIPalette.GoldBright,
                () => { _audio?.PlaySfx("sfx_ui_click"); OpenPauseMenuModal(); }, 12, new Vector2(0.86f, 0.885f), new Vector2(0.97f, 0.955f));
            UIBuilder.EnsureMinTouchTarget(nightMenuBtn.GetComponent<RectTransform>(), 44f);

            var left = UIBuilder.CreatePixelBox("PaperLedger", card.transform, new Vector2(0.02f, 0.16f), new Vector2(0.49f, 0.87f), PixelBoxStyle.Paper);
            long dueTonight = st.GetWeeklyDebtInstallmentForDay(st.CurrentDay);
            int nextDueDay = st.GetNextDebtDueDay();
            string dueLine = dueTonight > 0
                ? GameLocalization.T(
                    $"\n<color=#9E1B22>[!] ĐẾN HẠN ĐÓNG GÓP NỢ TUẦN TỐI NAY: {dueTonight:N0} đ!</color>",
                    $"\n<color=#9E1B22>[!] WEEKLY DEBT INSTALLMENT DUE TONIGHT: {dueTonight:N0} VND!</color>")
                : (nextDueDay > 0
                    ? GameLocalization.T($"\nKỳ góp nợ kế tiếp: <b>Ngày {nextDueDay}</b>", $"\nNext installment due: <b>Day {nextDueDay}</b>")
                    : GameLocalization.T("\nĐã trả dứt nợ gia đình!", "\nFamily debt completely cleared!"));
            string shareDelta = sum.MarketShareDelta >= 0 ? $"+{sum.MarketShareDelta}%" : $"{sum.MarketShareDelta}%";
            string salesSign = sum.TicketSalesProfit >= 0 ? "+" : "";
            long underTotal = sum.LoDeNetProfit + sum.UnderworldNetProfit;
            string underSign = underTotal >= 0 ? "+" : "";
            string notes = sum.Highlights.Count > 0
                ? GameLocalization.T("\n\n<b>Ghi chép trong ngày:</b>\n- ", "\n\n<b>Daily Highlights:</b>\n- ") + string.Join("\n- ", sum.Highlights.Take(3))
                : "";

            string report = GameLocalization.IsEnglish
                ? $"<i>\"{sum.Headline}\"</i>\n\n" +
                  $"- Ticket sales & prizes: <b>{salesSign}{sum.TicketSalesProfit:N0} VND</b>\n" +
                  $"- Held tickets (Won / Cost): +{sum.HeldTicketWinnings:N0} / -{sum.HeldTicketLoss:N0}\n" +
                  $"- Side-bets & underworld: <b>{underSign}{underTotal:N0} VND</b>\n" +
                  $"- Losses, living & fines: -{(sum.FraudLoss + sum.ExpensesAndFines):N0} VND\n" +
                  $"- Pier market share vs Auntie Sau: <b>{st.MarketShare}%</b> ({shareDelta})\n" +
                  $"<b>CASH IN TILL:</b> <color=#9E1B22>{st.Money:N0} VND</color>" + dueLine + notes
                : $"<i>\"{sum.Headline}\"</i>\n\n" +
                  $"- Bán vé & đổi thưởng: <b>{salesSign}{sum.TicketSalesProfit:N0} đ</b>\n" +
                  $"- Ôm vé ế (Trúng / Vốn): +{sum.HeldTicketWinnings:N0} / -{sum.HeldTicketLoss:N0} đ\n" +
                  $"- Phơi đề & làm ăn ngầm: <b>{underSign}{underTotal:N0} đ</b>\n" +
                  $"- Hao hụt & sinh hoạt, tiền sạp: -{(sum.FraudLoss + sum.ExpensesAndFines):N0} đ\n" +
                  $"- Thị phần bến đò vs Sạp Bà Sáu: <b>{st.MarketShare}%</b> ({shareDelta})\n" +
                  $"<b>TIỀN MẶT TRONG KÉT:</b> <color=#9E1B22>{st.Money:N0} đ</color>" + dueLine + notes;

            UIBuilder.CreateText("RepTxt", left.transform, report, 12, UIPalette.Ink, TextAnchor.UpperLeft,
                anchorMin: new Vector2(0.03f, 0.04f), anchorMax: new Vector2(0.97f, 0.945f), padding: new Vector2(8f, 4f), allowVerticalOverflow: false);

            var right = UIBuilder.CreatePixelBox("ShopSide", card.transform, new Vector2(0.51f, 0.16f), new Vector2(0.98f, 0.87f), PixelBoxStyle.DeskMat);
            UIBuilder.CreateText("SH", right.transform, GameLocalization.T("SẮM ĐỒ NGHỀ SẠP & VAY NÓNG BẾN PHÀ", "STALL UPGRADES & LOAN SHARK"), 12, UIPalette.GoldBright, TextAnchor.MiddleCenter,
                useTitleFont: false, anchorMin: new Vector2(0.03f, 0.875f), anchorMax: new Vector2(0.97f, 0.955f), allowVerticalOverflow: false);

            var allUpgrades = UpgradeDatabase.AllUpgrades;
            const int upgPerPage = 3;
            int upgPages = Mathf.Max(1, Mathf.CeilToInt(allUpgrades.Count / (float)upgPerPage));
            _shopPage = Mathf.Clamp(_shopPage, 0, upgPages - 1);

            var shopSlots = UIBuilder.CreateRect("ShopCards", right.transform, new Vector2(0.03f, 0.305f), new Vector2(0.97f, 0.860f), Vector2.zero, Vector2.zero);
            var svlg = shopSlots.gameObject.AddComponent<VerticalLayoutGroup>();
            svlg.spacing = 6f;
            svlg.childControlWidth = true;
            svlg.childControlHeight = true;
            svlg.childForceExpandWidth = true;
            svlg.childForceExpandHeight = true;

            foreach (var upg in allUpgrades.Skip(_shopPage * upgPerPage).Take(upgPerPage))
            {
                bool owned = st.HasUpgrade(upg.Id);
                var row = new GameObject($"U_{upg.Id}", typeof(RectTransform));
                row.transform.SetParent(shopSlots, false);
                row.AddComponent<Image>().color = owned ? new Color(0.16f, 0.28f, 0.16f, 0.82f) : new Color(0f, 0f, 0f, 0.28f);

                var uLoc = GameLocalization.GetUpgradeLocalized(upg);
                UIBuilder.CreateText("UT", row.transform, $"<b>{uLoc.name}</b> ({SurvivalStats.FormatVnd(upg.Cost)})\n{uLoc.desc}", 12, UIPalette.PaperLight,
                    TextAnchor.MiddleLeft, anchorMin: new Vector2(0.02f, 0f), anchorMax: new Vector2(0.76f, 1f), padding: new Vector2(6f, 2f), allowVerticalOverflow: false);
                string uid = upg.Id;
                var b = UIBuilder.CreatePixelButton("Buy", row.transform,
                    owned ? GameLocalization.T("ĐÃ SẮM", "OWNED") : GameLocalization.T("SẮM", "BUY"),
                    owned ? PixelButtonStyle.Wood : PixelButtonStyle.Gold,
                    owned ? UIPalette.Paper : UIPalette.Ink,
                    () => { _audio?.PlaySfx("sfx_money_clink"); _session.BuyUpgrade(uid); OpenNightLedgerModal(); },
                    12, new Vector2(0.77f, 0.16f), new Vector2(0.98f, 0.84f));
                b.interactable = !owned && st.CanAfford(upg.Cost);
            }

            UIBuilder.CreatePagerBar("ShopPager", right.transform, right.transform,
                _shopPage, upgPages, GameLocalization.T("Đồ nghề {0}/{1}", "Tools {0}/{1}"), UIPalette.GoldBright,
                new Vector2(0.20f, 0.180f), new Vector2(0.80f, 0.285f),
                step =>
                {
                    _audio?.PlaySfx("sfx_paper_slide");
                    _shopPage = Mathf.Clamp(_shopPage + step, 0, upgPages - 1);
                    OpenNightLedgerModal(preserveBorrowArm: true);
                }, requireHover: true);

            if (st.LoanSharkDebt > 0)
            {
                bool canPayShark = st.CanAfford(st.LoanSharkDebt);
                var payBtn = UIBuilder.CreatePixelButton("PayShark", right.transform,
                    canPayShark
                        ? GameLocalization.T($"TRẢ DỨT NỢ ANH HAI ({SurvivalStats.FormatVnd(st.LoanSharkDebt)})", $"PAY OFF LOAN SHARK ({SurvivalStats.FormatVnd(st.LoanSharkDebt)})")
                        : GameLocalization.T($"NỢ ANH HAI: {SurvivalStats.FormatVnd(st.LoanSharkDebt)} (CHƯA ĐỦ TIỀN)", $"LOAN SHARK DEBT: {SurvivalStats.FormatVnd(st.LoanSharkDebt)} (LOW CASH)"),
                    canPayShark ? PixelButtonStyle.LeafGreen : PixelButtonStyle.Wood,
                    canPayShark ? Color.white : UIPalette.Paper,
                    () => { _audio?.PlaySfx("sfx_money_clink"); _session.PayLoanSharkDebt(); OpenNightLedgerModal(); },
                    16, new Vector2(0.04f, 0.03f), new Vector2(0.96f, 0.16f));
                payBtn.interactable = canPayShark;
            }
            else
            {
                string borrowLabel = _borrowSharkArmed
                    ? GameLocalization.T("BẤM LẦN NỮA XÁC NHẬN VAY 3TR (TRẢ 3.75TR!)", "TAP AGAIN TO BORROW 3M (REPAY 3.75M!)")
                    : GameLocalization.T("VAY NÓNG ANH HAI (+3TR · TRẢ 3.75TR)", "LOAN SHARK (+3M · REPAY 3.75M)");
                UIBuilder.CreatePixelButton("BorrowShark", right.transform, borrowLabel,
                    _borrowSharkArmed ? PixelButtonStyle.Gold : PixelButtonStyle.RedLacquer,
                    _borrowSharkArmed ? UIPalette.Ink : UIPalette.GoldBright, () =>
                {
                    if (!_borrowSharkArmed)
                    {
                        _audio?.PlaySfx("sfx_ui_click");
                        _borrowSharkArmed = true;
                        OpenNightLedgerModal(preserveBorrowArm: true);
                        return;
                    }
                    _audio?.PlaySfx("sfx_lose_thud");
                    _borrowSharkArmed = false;
                    _session.BorrowFromLoanShark(3000000);
                    OpenNightLedgerModal();
                }, 16, new Vector2(0.04f, 0.03f), new Vector2(0.96f, 0.16f));
            }

            string nextLabel = dueTonight > 0
                ? GameLocalization.T($"ĐÓNG GÓP NỢ ({SurvivalStats.FormatVnd(dueTonight)}) & QUA NGÀY MỚI >>", $"PAY DEBT ({SurvivalStats.FormatVnd(dueTonight)}) & NEXT DAY >>")
                : (!st.IsEndlessMode && st.CurrentDay >= SurvivalStats.MaxDays
                    ? GameLocalization.T("KHÉP LẠI 30 NGÀY BẾN SÔNG >>", "FINISH 30-DAY CAMPAIGN >>")
                    : GameLocalization.T($"TẮT ĐÈN NGỦ · SANG NGÀY {st.CurrentDay + 1} >>", $"SLEEP · START DAY {st.CurrentDay + 1} >>"));

            UIBuilder.CreatePixelButton("SleepBtn", card.transform, nextLabel, PixelButtonStyle.LeafGreen, Color.white, () =>
            {
                _audio?.PlaySfx("sfx_calendar_tear");
                CloseModal();
                _session.PayDebtAndAdvanceToNextDay();
            }, 16, new Vector2(0.20f, 0.03f), new Vector2(0.80f, 0.13f));
        }

        public void OpenRelicDraftModal()
        {
            CloseModal();
            var offer = _session.Relics.PendingDraftChoices;
            if (offer == null || offer.Count == 0) return;

            _activeKind = ModalKind.RelicDraft;
            IsAnyModalOpen = true;

            CreateFullBleedDimmer(UIPalette.DarkOverlay);
            var card = UIBuilder.CreatePixelBox("DraftBoard", _safeHost, new Vector2(0.04f, 0.07f), new Vector2(0.96f, 0.93f), PixelBoxStyle.Wood);

            UIBuilder.CreateText("Head", card.transform,
                GameLocalization.T(
                    $"CHỌN 1 BÙA NGHỀ / VÍA QUÁN ({_session.Relics.ActiveRelicIds.Count}/{RelicSynergyEngine.MaxEquippedRelics})",
                    $"DRAFT 1 STALL RELIC ({_session.Relics.ActiveRelicIds.Count}/{RelicSynergyEngine.MaxEquippedRelics})"),
                24, UIPalette.GoldBright, TextAnchor.MiddleCenter,
                useTitleFont: true, anchorMin: new Vector2(0.04f, 0.85f), anchorMax: new Vector2(0.96f, 0.945f), pixelShadow: true, allowVerticalOverflow: false);

            var row = UIBuilder.CreateRect("Cards", card.transform, new Vector2(0.03f, 0.14f), new Vector2(0.97f, 0.83f), Vector2.zero, Vector2.zero);
            var hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12f;
            hlg.childControlWidth = true; hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true; hlg.childForceExpandHeight = true;

            foreach (var r in offer)
            {
                var col = UIBuilder.CreatePixelBox($"R_{r.Id}", row, Vector2.zero, Vector2.one, PixelBoxStyle.Paper);
                col.gameObject.AddComponent<RectMask2D>();
                UIBuilder.CreateSprite("Charm", col.transform, new Vector2(0.36f, 0.72f), new Vector2(0.64f, 0.95f), "Sprites/Props/relic_charm");

                var rLoc = GameLocalization.GetRelicLocalized(r);
                UIBuilder.CreateText("RN", col.transform, $"{rLoc.name.ToUpperInvariant()}\n[{rLoc.tag}]", 16, UIPalette.LacquerRed, TextAnchor.UpperCenter,
                    useTitleFont: true, anchorMin: new Vector2(0.04f, 0.56f), anchorMax: new Vector2(0.96f, 0.72f), padding: new Vector2(4f, 2f));

                UIBuilder.CreateText("RE", col.transform, $"{rLoc.effect}\n<i>\"{rLoc.flavor}\"</i>", 16, UIPalette.Ink, TextAnchor.UpperCenter,
                    anchorMin: new Vector2(0.05f, 0.17f), anchorMax: new Vector2(0.95f, 0.56f), padding: new Vector2(6f, 2f));

                string rid = r.Id;
                UIBuilder.CreatePixelButton("Pick", col.transform, GameLocalization.T("THỈNH VỀ SẠP", "EQUIP RELIC"), PixelButtonStyle.RedLacquer, UIPalette.GoldBright, () =>
                {
                    _audio?.PlaySfx("sfx_win_chime");
                    CloseModal();
                    _session.PickDraftRelic(rid);
                }, 16, new Vector2(0.08f, 0.03f), new Vector2(0.92f, 0.15f));
            }

            var skipBtn = UIBuilder.CreatePixelButton("Skip", card.transform, GameLocalization.T("Không thỉnh thêm", "Skip Draft"), PixelButtonStyle.Wood, UIPalette.Paper, () =>
            {
                CloseModal();
                _session.SkipRelicDraft();
            }, 16, new Vector2(0.36f, 0.03f), new Vector2(0.64f, 0.11f));
            UIBuilder.EnsureMinTouchTarget(skipBtn.GetComponent<RectTransform>(), 44f);
        }

        public void OpenRelicsEquippedModal()
        {
            CloseModal();
            _activeKind = ModalKind.RelicsEquipped;
            IsAnyModalOpen = true;

            CreateFullBleedDimmer(UIPalette.DarkOverlay);
            var card = UIBuilder.CreatePixelBox("EqCard", _safeHost, new Vector2(0.11f, 0.09f), new Vector2(0.89f, 0.91f), PixelBoxStyle.Wood);

            UIBuilder.CreateText("Head", card.transform,
                GameLocalization.T($"VÍA QUÁN TRÊN SẠP ({_session.Relics.ActiveRelicIds.Count}/{RelicSynergyEngine.MaxEquippedRelics})", $"EQUIPPED RELICS ({_session.Relics.ActiveRelicIds.Count}/{RelicSynergyEngine.MaxEquippedRelics})"),
                24, UIPalette.GoldBright, TextAnchor.MiddleLeft,
                useTitleFont: true, anchorMin: new Vector2(0.04f, 0.85f), anchorMax: new Vector2(0.80f, 0.945f), pixelShadow: true, allowVerticalOverflow: false);
            var closeBtn = UIBuilder.CreatePixelButton("Close", card.transform, GameLocalization.T("ĐÓNG", "CLOSE"), PixelButtonStyle.RedLacquer, UIPalette.GoldBright, () => CloseModal(), 12, new Vector2(0.82f, 0.855f), new Vector2(0.96f, 0.945f));
            UIBuilder.EnsureMinTouchTarget(closeBtn.GetComponent<RectTransform>(), 44f);

            if (_session.Relics.ActiveRelicIds.Count == 0)
            {
                UIBuilder.CreateText("E", card.transform,
                    GameLocalization.T("Chưa thỉnh bùa nghề nào.\n(Cuối Ngày 3, 6, 10, 15, 22 sẽ có cơ duyên chọn 1 trong 3 vật phẩm Vía Quán.)", "No relics equipped yet.\n(Draft 1 of 3 Stall Relics on Nights 3, 6, 10, 15, and 22.)"),
                    12, UIPalette.Paper, TextAnchor.MiddleCenter, anchorMin: new Vector2(0.05f, 0.10f), anchorMax: new Vector2(0.95f, 0.82f));
                return;
            }

            var gridRt = UIBuilder.CreateRect("EqGrid", card.transform, new Vector2(0.035f, 0.05f), new Vector2(0.965f, 0.825f), Vector2.zero, Vector2.zero);
            var glg = gridRt.gameObject.AddComponent<GridLayoutGroup>();
            glg.spacing = new Vector2(8f, 8f);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 2;
            var fitter = gridRt.gameObject.AddComponent<ResponsiveGridFitter>();
            fitter.Columns = 2;
            fitter.Rows = 3;
            fitter.MaxCellHeight = 104f;

            foreach (var id in _session.Relics.ActiveRelicIds)
            {
                var r = RelicSynergyEngine.GetById(id);
                if (r == null) continue;
                var rLoc = GameLocalization.GetRelicLocalized(r);
                var row = UIBuilder.CreatePixelBox($"Row_{r.Id}", gridRt, Vector2.zero, Vector2.one, PixelBoxStyle.Paper);
                UIBuilder.CreateText("T", row.transform, $"<color=#9E1B22>{rLoc.name} [{rLoc.tag}]</color>\n{rLoc.effect}",
                    12, UIPalette.Ink, TextAnchor.MiddleLeft, padding: new Vector2(8f, 4f), allowVerticalOverflow: false);
            }
        }

        public void OpenHaggleModal()
        {
            CloseModal();
            var h = _session.Haggle.Current;
            if (h == null || !h.IsActive) return;

            _activeKind = ModalKind.Haggle;
            IsAnyModalOpen = true;

            CreateFullBleedDimmer(UIPalette.DarkOverlay);
            var card = UIBuilder.CreatePixelBox("HagCard", _safeHost, new Vector2(0.12f, 0.10f), new Vector2(0.88f, 0.90f), PixelBoxStyle.Wood);

            UIBuilder.CreateSprite("Npc", card.transform, new Vector2(0.03f, 0.44f), new Vector2(0.24f, 0.92f), h.PortraitPath);
            string haggleProp = h.Context == HaggleContext.PawnWeddingRing ? "Sprites/Props/wedding_ring" : "Sprites/Props/money_vnd";
            UIBuilder.CreateSprite("Item", card.transform, new Vector2(0.80f, 0.56f), new Vector2(0.96f, 0.92f), haggleProp);

            UIBuilder.CreateText("Head", card.transform,
                GameLocalization.T($"NGÃ GIÁ · {h.CounterpartyName.ToUpperInvariant()}", $"HAGGLE · {h.CounterpartyName.ToUpperInvariant()}"),
                20, UIPalette.GoldBright, TextAnchor.UpperLeft,
                useTitleFont: true, anchorMin: new Vector2(0.245f, 0.79f), anchorMax: new Vector2(0.795f, 0.95f), pixelShadow: true, padding: new Vector2(4f, 2f), allowVerticalOverflow: false);

            // Diegetic mood expression instead of raw Patience/MaxPatience & ratio %!
            float moodFrac = h.MaxPatience > 0 ? (float)h.Patience / h.MaxPatience : 0f;
            string moodStr = moodFrac >= 0.65f
                ? GameLocalization.T("Sắc mặt còn điềm tĩnh, dễ nói chuyện.", "Calm expression — open to bargaining.")
                : (moodFrac >= 0.35f
                    ? GameLocalization.T("<color=#FFE47A>Đang nhăn trán suy tính — ép mạnh coi chừng bể kèo!</color>", "<color=#FFE47A>Furrowed brow — push too hard and they'll walk!</color>")
                    : GameLocalization.T("<color=#FF6666>Mặt đỏ gay sắp bỏ đi rồi!</color>", "<color=#FF6666>Fuming — about to walk away!</color>"));

            long absCost = Math.Abs(h.ComputedPlayerCashDelta);
            bool canAffordDeal = h.Context != HaggleContext.PawnWeddingRing || _session.Stats.CanAfford(absCost);
            string dealStr = h.Context == HaggleContext.PawnWeddingRing
                ? GameLocalization.T(
                    $"Tiền đưa ra cầm: <color=#FFE47A><b>{SurvivalStats.FormatVnd(absCost)}</b></color>" + (canAffordDeal ? "" : " <color=#FF6666>(Két không đủ — ép giá xuống!)</color>"),
                    $"Pawn offer: <color=#FFE47A><b>{SurvivalStats.FormatVnd(absCost)}</b></color>" + (canAffordDeal ? "" : " <color=#FF6666>(Not enough cash — haggle lower!)</color>"))
                : GameLocalization.T(
                    $"Phần chia về tay: <color=#88EE99><b>+{SurvivalStats.FormatVnd(absCost)}</b></color>",
                    $"Your cut: <color=#88EE99><b>+{SurvivalStats.FormatVnd(absCost)}</b></color>");

            UIBuilder.CreateText("Body", card.transform,
                $"<i>\"{h.LastNpcLine}\"</i>\n\n{moodStr}\n{dealStr}",
                16, UIPalette.PaperLight, TextAnchor.UpperLeft, anchorMin: new Vector2(0.26f, 0.36f), anchorMax: new Vector2(0.77f, 0.77f));

            UIBuilder.CreatePixelButton("Soft", card.transform, GameLocalization.T("KỲ KÈO NHẸ", "SOFT HAGGLE"), PixelButtonStyle.Gold, UIPalette.Ink, () =>
            {
                _audio?.PlaySfx("sfx_ui_click");
                _session.Haggle.PushSoft();
                if (_session.Haggle.Current.DealFailed) { CloseModal(); _session.FinishHaggleAndContinue(false); }
                else OpenHaggleModal();
            }, 16, new Vector2(0.04f, 0.19f), new Vector2(0.34f, 0.33f));

            UIBuilder.CreatePixelButton("Hard", card.transform, GameLocalization.T("ÉP GIÁ SÁT VÁN!", "PUSH HARD!"), PixelButtonStyle.RedLacquer, UIPalette.GoldBright, () =>
            {
                _audio?.PlaySfx("sfx_stamp_reject");
                _session.Haggle.PushHard();
                if (_session.Haggle.Current.DealFailed) { CloseModal(); _session.FinishHaggleAndContinue(false); }
                else OpenHaggleModal();
            }, 16, new Vector2(0.36f, 0.19f), new Vector2(0.67f, 0.33f));

            var teaBtn = UIBuilder.CreatePixelButton("Tea", card.transform, h.TeaOffered ? GameLocalization.T("[OK] ĐÃ MỜI TRÀ", "[OK] TEA SERVED") : GameLocalization.T("RÓT TRÀ ĐÁ MỜI", "OFFER ICED TEA"),
                PixelButtonStyle.Wood, h.TeaOffered ? UIPalette.Paper : UIPalette.PaperLight, () =>
            {
                _audio?.PlaySfx("sfx_ui_click");
                _session.Haggle.OfferTeaAndSweetTalk();
                OpenHaggleModal();
            }, 16, new Vector2(0.69f, 0.19f), new Vector2(0.96f, 0.33f));
            teaBtn.interactable = !h.TeaOffered;

            var dealBtn = UIBuilder.CreatePixelButton("Deal", card.transform,
                canAffordDeal ? GameLocalization.T("GẬT ĐẦU CHỐT KÈO!", "ACCEPT & CLOSE DEAL!") : GameLocalization.T("CHƯA ĐỦ TIỀN — ÉP GIÁ TIẾP", "LOW CASH — HAGGLE LOWER"),
                canAffordDeal ? PixelButtonStyle.LeafGreen : PixelButtonStyle.Wood,
                canAffordDeal ? Color.white : UIPalette.Paper, () =>
            {
                _audio?.PlaySfx("sfx_money_clink");
                CloseModal();
                _session.FinishHaggleAndContinue(true);
            }, 16, new Vector2(0.04f, 0.04f), new Vector2(0.64f, 0.16f));
            dealBtn.interactable = canAffordDeal;

            UIBuilder.CreatePixelButton("Walk", card.transform, GameLocalization.T("BỎ KÈO", "WALK AWAY"), PixelButtonStyle.PaperTag, UIPalette.Ink, () =>
            {
                CloseModal();
                _session.FinishHaggleAndContinue(false);
            }, 16, new Vector2(0.66f, 0.04f), new Vector2(0.96f, 0.16f));
        }

        public void OpenMetaAlbumModal()
        {
            CloseModal();
            _activeKind = ModalKind.MetaAlbum;
            IsAnyModalOpen = true;

            var m = _session.Meta;
            CreateFullBleedDimmer(UIPalette.DarkOverlay);
            var card = UIBuilder.CreatePixelBox("AlbCard", _safeHost, new Vector2(0.08f, 0.07f), new Vector2(0.92f, 0.93f), PixelBoxStyle.Paper);

            UIBuilder.CreateText("Head", card.transform, GameLocalization.T("TỦ KỶ VẬT BẾN SÔNG", "RIVERFRONT TROPHY CABINET"), 24, UIPalette.LacquerRed, TextAnchor.MiddleLeft,
                useTitleFont: true, anchorMin: new Vector2(0.03f, 0.86f), anchorMax: new Vector2(0.80f, 0.945f), allowVerticalOverflow: false);
            var backBtn = UIBuilder.CreatePixelButton("Back", card.transform, GameLocalization.T("ĐÓNG", "CLOSE"), PixelButtonStyle.RedLacquer, UIPalette.GoldBright, () => OpenTitleScreen(), 12, new Vector2(0.82f, 0.865f), new Vector2(0.97f, 0.945f));
            UIBuilder.EnsureMinTouchTarget(backBtn.GetComponent<RectTransform>(), 44f);

            int metCount = m.MetCameoIds != null ? m.MetCameoIds.Count : 0;
            _albumTab = Mathf.Clamp(_albumTab, 0, 2);

            var tabBar = UIBuilder.CreateRect("AlbTabs", card.transform, new Vector2(0.03f, 0.740f), new Vector2(0.97f, 0.840f), Vector2.zero, Vector2.zero);
            var thlg = tabBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            thlg.spacing = 6f;
            thlg.childControlWidth = true;
            thlg.childControlHeight = true;
            thlg.childForceExpandWidth = true;
            thlg.childForceExpandHeight = true;

            string[] tabNames =
            {
                GameLocalization.T($"KỶ LỤC & 8 KẾT CỤC ({m.UnlockedEndingIds.Count}/8)", $"RECORDS & 8 ENDINGS ({m.UnlockedEndingIds.Count}/8)"),
                GameLocalization.T($"KHÁCH VIP · TRANG 1 ({metCount}/15)", $"VIP GUESTS · PAGE 1 ({metCount}/15)"),
                GameLocalization.T($"KHÁCH VIP · TRANG 2 ({metCount}/15)", $"VIP GUESTS · PAGE 2 ({metCount}/15)")
            };
            for (int t = 0; t < 3; t++)
            {
                int tabIdx = t;
                bool sel = _albumTab == tabIdx;
                UIBuilder.CreatePixelButton($"ATab_{tabIdx}", tabBar, tabNames[tabIdx],
                    sel ? PixelButtonStyle.RedLacquer : PixelButtonStyle.Wood,
                    sel ? UIPalette.GoldBright : UIPalette.PaperLight,
                    () => { _audio?.PlaySfx("sfx_paper_slide"); _albumTab = tabIdx; OpenMetaAlbumModal(); }, 12);
            }

            var wheel = card.gameObject.AddComponent<MouseWheelPager>();
            wheel.RequirePointerHover = false;
            wheel.OnPageStep = step =>
            {
                int next = Mathf.Clamp(_albumTab + step, 0, 2);
                if (next != _albumTab)
                {
                    _audio?.PlaySfx("sfx_paper_slide");
                    _albumTab = next;
                    OpenMetaAlbumModal();
                }
            };

            if (_albumTab == 0)
            {
                var statBox = UIBuilder.CreateRect("StatSummary", card.transform, new Vector2(0.03f, 0.545f), new Vector2(0.97f, 0.725f), Vector2.zero, Vector2.zero);
                statBox.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.42f);
                string statsSummary = GameLocalization.IsEnglish
                    ? $"Runs Played: <b>{m.TotalRunsPlayed}</b>  ·  Best Day: <b>Day {m.HighestDayReached}</b>  ·  Ghost Month: <b>Lv {m.MaxAscensionUnlocked}/5</b>\n" +
                      $"Best Score: <b>{m.BestCampaignScore:N0}</b>  ·  Best Daily: <b>{m.BestDailySeedScore:N0}</b>  ·  S-Rank Shifts: <b>{m.TotalSGrades}</b>\n" +
                      $"Dreams Solved: <b>{m.SolvedDreamIds.Count}/30</b>  ·  Relics Discovered: <b>{m.DiscoveredRelicIds.Count}/15</b>  ·  VIP Guests Met: <b>{metCount}/15</b>"
                    : $"Số lần mở sạp: <b>{m.TotalRunsPlayed}</b>  ·  Kỷ lục trụ vững: <b>Ngày {m.HighestDayReached}</b>  ·  Tháng Cô Hồn: <b>Cấp {m.MaxAscensionUnlocked}/5</b>\n" +
                      $"Điểm mùa cao nhất: <b>{m.BestCampaignScore:N0}</b>  ·  Điểm Thử Thách Ngày: <b>{m.BestDailySeedScore:N0}</b>  ·  Ca Hạng S: <b>{m.TotalSGrades}</b>\n" +
                      $"Sổ Mơ giải ứng: <b>{m.SolvedDreamIds.Count}/30</b>  ·  Vía Quán từng thỉnh: <b>{m.DiscoveredRelicIds.Count}/15</b>  ·  Khách VIP gặp: <b>{metCount}/15</b>";
                UIBuilder.CreateText("StatTxt", statBox, statsSummary, 12, UIPalette.Ink, TextAnchor.MiddleLeft, padding: new Vector2(10f, 4f), allowVerticalOverflow: false);

                var endGrid = UIBuilder.CreateRect("EndGrid", card.transform, new Vector2(0.03f, 0.045f), new Vector2(0.97f, 0.525f), Vector2.zero, Vector2.zero);
                var glg = endGrid.gameObject.AddComponent<GridLayoutGroup>();
                glg.spacing = new Vector2(8f, 5f);
                glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                glg.constraintCount = 2;
                var fitter = endGrid.gameObject.AddComponent<ResponsiveGridFitter>();
                fitter.Columns = 2;
                fitter.Rows = 4;
                fitter.MaxCellHeight = 48f;

                for (int i = 1; i <= 8; i++)
                {
                    bool got = m.UnlockedEndingIds.Contains(i);
                    string eName = GameLocalization.EndingTitle((EndingType)i);
                    var cell = new GameObject($"End_{i}", typeof(RectTransform));
                    cell.transform.SetParent(endGrid, false);
                    cell.AddComponent<Image>().color = got ? new Color(0.18f, 0.55f, 0.24f, 0.16f) : new Color(0f, 0f, 0f, 0.05f);
                    string line = got ? $"<color=#236B2A>[OK] #{i}: {eName}</color>" : $"<color=#5C5246>[?] #{i}: {eName}</color>";
                    UIBuilder.CreateText("T", cell.transform, line, 12, UIPalette.Ink, TextAnchor.MiddleLeft, padding: new Vector2(8f, 2f), allowVerticalOverflow: false);
                }
            }
            else
            {
                int skip = (_albumTab - 1) * 8;
                var vipSlice = ViralCameoEngine.Catalog.Skip(skip).Take(8).ToList();
                var vipGrid = UIBuilder.CreateRect("VipGrid", card.transform, new Vector2(0.03f, 0.045f), new Vector2(0.97f, 0.720f), Vector2.zero, Vector2.zero);
                var glg = vipGrid.gameObject.AddComponent<GridLayoutGroup>();
                glg.spacing = new Vector2(8f, 6f);
                glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                glg.constraintCount = 2;
                var fitter = vipGrid.gameObject.AddComponent<ResponsiveGridFitter>();
                fitter.Columns = 2;
                fitter.Rows = 4;
                fitter.MaxCellHeight = 68f;

                for (int i = 0; i < vipSlice.Count; i++)
                {
                    var cDef = vipSlice[i];
                    bool met = m.MetCameoIds != null && m.MetCameoIds.Contains(cDef.Id);
                    var cLoc = GameLocalization.GetCameoLocalized(cDef);
                    var cell = new GameObject($"VIP_{cDef.Id}", typeof(RectTransform));
                    cell.transform.SetParent(vipGrid, false);
                    cell.AddComponent<Image>().color = met ? new Color(0.18f, 0.55f, 0.24f, 0.16f) : new Color(0f, 0f, 0f, 0.05f);
                    string line = met
                        ? $"<color=#236B2A>[OK] {cLoc.name}</color>\n{cLoc.badge} · [{cDef.LuckyTwoDigits}]"
                        : $"<color=#5C5246>[?] {cLoc.badge}</color>\n({GameLocalization.T("chưa ghé sạp", "not met yet")})";
                    UIBuilder.CreateText("T", cell.transform, line, 12, UIPalette.Ink, TextAnchor.MiddleLeft, padding: new Vector2(8f, 3f), allowVerticalOverflow: false);
                }
            }
        }

        public void OpenEndingModal()
        {
            CloseModal();
            _activeKind = ModalKind.Ending;
            IsAnyModalOpen = true;

            bool isOccult = _session.ActiveEnding == EndingType.OccultGhostKeeper;
            string bgKey = isOccult ? "Sprites/Backgrounds/bg_night_occult" : "Sprites/Backgrounds/bg_sunset_415";

            var bg = UIBuilder.CreateSprite("EndBG", _fullBleedHost, Vector2.zero, Vector2.one, bgKey, preserveAspect: false);
            UIBuilder.CreateDimmer("Dim", bg.transform, isOccult ? UIPalette.OccultDark : UIPalette.DarkOverlay);
            var card = UIBuilder.CreatePixelBox("EndCard", _safeHost, new Vector2(0.10f, 0.10f), new Vector2(0.90f, 0.90f), PixelBoxStyle.Wood);

            UIBuilder.CreateText("Title", card.transform, _session.EndingTitle, 24,
                isOccult ? UIPalette.OccultGlow : UIPalette.GoldBright, TextAnchor.MiddleCenter,
                useTitleFont: true, anchorMin: new Vector2(0.04f, 0.78f), anchorMax: new Vector2(0.96f, 0.935f), pixelShadow: true, allowVerticalOverflow: false);

            string summaryFooter = GameLocalization.T(
                $"\n\n<b>Tổng điểm mùa sạp: {_session.Stats.TotalRunScore:N0} điểm  ·  Trụ tới Ngày {_session.Stats.CurrentDay}  ·  Thị phần cuối: {_session.Stats.MarketShare}%</b>",
                $"\n\n<b>Final Score: {_session.Stats.TotalRunScore:N0} pts  ·  Reached Day {_session.Stats.CurrentDay}  ·  Final Market Share: {_session.Stats.MarketShare}%</b>");
            UIBuilder.CreateText("Story", card.transform, _session.EndingNarrative + summaryFooter, 12, UIPalette.PaperLight, TextAnchor.MiddleCenter,
                anchorMin: new Vector2(0.06f, 0.23f), anchorMax: new Vector2(0.94f, 0.76f), padding: new Vector2(10f, 6f), allowVerticalOverflow: false);

            string shareCard = GameLocalization.IsEnglish
                ? $"[4h15 — Mekong River Lottery] {_session.EndingTitle}\n" +
                  $"• Reached: Day {_session.Stats.CurrentDay} · Score: {_session.Stats.TotalRunScore:N0} · Market Share: {_session.Stats.MarketShare}%\n" +
                  $"• VIPs Met: {(_session.Meta.MetCameoIds != null ? _session.Meta.MetCameoIds.Count : 0)}/15 · Endings: {_session.Meta.UnlockedEndingIds.Count}/8"
                : $"[4h15 — Lộc Đời Bến Sông] {_session.EndingTitle}\n" +
                  $"• Trụ tới: Ngày {_session.Stats.CurrentDay} · Điểm: {_session.Stats.TotalRunScore:N0} · Thị phần: {_session.Stats.MarketShare}%\n" +
                  $"• Khách VIP gặp: {(_session.Meta.MetCameoIds != null ? _session.Meta.MetCameoIds.Count : 0)}/15 · Kết cục mở: {_session.Meta.UnlockedEndingIds.Count}/8";

            if (_session.CanContinueIntoEndless)
            {
                UIBuilder.CreatePixelButton("EndlessBtn", card.transform, GameLocalization.T("LEO CẤP ĐẠI LÝ >>", "ENDLESS MODE >>"), PixelButtonStyle.LeafGreen, Color.white, () =>
                {
                    _audio?.PlaySfx("sfx_win_chime");
                    CloseModal();
                    _session.ContinueIntoEndlessMode();
                }, 16, new Vector2(0.04f, 0.06f), new Vector2(0.30f, 0.20f));

                UIBuilder.CreatePixelButton("ShareBtn", card.transform, GameLocalization.T("SAO CHÉP KẾT QUẢ", "COPY RESULT"), PixelButtonStyle.Gold, UIPalette.Ink, () =>
                {
                    _audio?.PlaySfx("sfx_paper_slide");
                    CopyToClipboardCrossPlatform(shareCard);
                    _onToast?.Invoke(GameLocalization.T("Đã sao chép bảng điểm 4h15 — dán ngay lên nhóm khoe bạn bè!", "Copied 4h15 run card to clipboard — share it with friends!"));
                }, 16, new Vector2(0.315f, 0.06f), new Vector2(0.54f, 0.20f));

                UIBuilder.CreatePixelButton("ReplayBtn", card.transform, GameLocalization.T("MỞ SẠP MỚI", "NEW STALL"), PixelButtonStyle.RedLacquer, UIPalette.GoldBright, () =>
                {
                    _audio?.PlaySfx("sfx_ui_click");
                    CloseModal();
                    _session.StartNewGame(Environment.TickCount & 0x7FFF, _session.Meta.SelectedAscension);
                }, 16, new Vector2(0.555f, 0.06f), new Vector2(0.76f, 0.20f));

                UIBuilder.CreatePixelButton("TitleBtn", card.transform, GameLocalization.T("MENU CHÍNH", "MAIN MENU"), PixelButtonStyle.Wood, UIPalette.PaperLight, () =>
                {
                    _audio?.PlaySfx("sfx_ui_click");
                    CloseModal();
                    _session.ReturnToTitle();
                }, 16, new Vector2(0.775f, 0.06f), new Vector2(0.96f, 0.20f));
            }
            else
            {
                UIBuilder.CreatePixelButton("ReplayBtn", card.transform, GameLocalization.T("MỞ SẠP LẠI NGÀY 1", "PLAY AGAIN (DAY 1)"), PixelButtonStyle.RedLacquer, UIPalette.GoldBright, () =>
                {
                    _audio?.PlaySfx("sfx_ui_click");
                    CloseModal();
                    _session.StartNewGame(Environment.TickCount & 0x7FFF, _session.Meta.SelectedAscension);
                }, 16, new Vector2(0.05f, 0.06f), new Vector2(0.38f, 0.20f));

                UIBuilder.CreatePixelButton("ShareBtn", card.transform, GameLocalization.T("SAO CHÉP KẾT QUẢ", "COPY RESULT"), PixelButtonStyle.Gold, UIPalette.Ink, () =>
                {
                    _audio?.PlaySfx("sfx_paper_slide");
                    CopyToClipboardCrossPlatform(shareCard);
                    _onToast?.Invoke(GameLocalization.T("Đã sao chép bảng điểm 4h15 — dán ngay lên nhóm khoe bạn bè!", "Copied 4h15 run card to clipboard — share it with friends!"));
                }, 16, new Vector2(0.40f, 0.06f), new Vector2(0.68f, 0.20f));

                UIBuilder.CreatePixelButton("TitleBtn", card.transform, GameLocalization.T("MENU CHÍNH", "MAIN MENU"), PixelButtonStyle.Wood, UIPalette.PaperLight, () =>
                {
                    _audio?.PlaySfx("sfx_ui_click");
                    CloseModal();
                    _session.ReturnToTitle();
                }, 16, new Vector2(0.70f, 0.06f), new Vector2(0.95f, 0.20f));
            }
        }

        private void Update()
        {
            if (_session == null) return;
            float dt = Time.unscaledDeltaTime;

            if (_radioLiveActive && _radioRevealStep < 9)
            {
                _radioStepTimer -= dt;
                if (_radioStepTimer <= 0f)
                {
                    _radioRevealStep++;
                    _radioStepTimer = _radioRevealStep == 8 ? 1.25f : 0.72f;
                    _audio?.PlaySfx(_radioRevealStep == 9 ? "sfx_win_chime" : "sfx_ui_click", 0.7f);
                    RefreshRadioTickerBoard();
                }
            }

            if (_swapModalActive && _swapDistracted)
            {
                _swapTimer -= dt;
                if (_swapTimerText != null)
                    UIBuilder.SetStyledText(_swapTimerText, GameLocalization.T(
                        $"ÔNG TƯ ĐANG NGÓ RA BẾN SÔNG — CÒN <b>{Mathf.Max(0f, _swapTimer):0.0}s</b>!!",
                        $"HE'S LOOKING AT THE RIVER — <b>{Mathf.Max(0f, _swapTimer):0.0}s</b> LEFT!!"));
                if (_swapTimer <= 0f)
                {
                    CloseModal();
                    _session.ResolvePrizeClaim("swap", distractionUsed: false, swapSpeed01: 0f);
                }
            }

            if (_raidOverlayActive && _session.PoliceRaid.CurrentRaid != null && _session.PoliceRaid.CurrentRaid.InPanicHidePhase)
            {
                var raid = _session.PoliceRaid.CurrentRaid;
                raid.HideTimeRemaining -= dt;
                if (_raidCountdownText != null)
                    UIBuilder.SetStyledText(_raidCountdownText, GameLocalization.T(
                        $"<b>KIỂM TRA ĐỘT XUẤT!</b>\n{raid.InspectorLine}\nCòn <b>{Mathf.Max(0f, raid.HideTimeRemaining):0.0} giây</b> trước khi cán bộ bước vô sạp!",
                        $"<b>SURPRISE POLICE RAID!</b>\n{raid.InspectorLine}\n<b>{Mathf.Max(0f, raid.HideTimeRemaining):0.0}s</b> left before the officer steps inside!"));
                if (raid.HideTimeRemaining <= 0f)
                {
                    _session.FinishRaidHidingAndInspect();
                    if (!raid.IsActive) CloseModal();
                    else RebuildRaidBody();
                }
            }
        }
    }
}
