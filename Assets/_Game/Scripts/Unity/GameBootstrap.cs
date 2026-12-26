using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Game4h15.Domain;
using Game4h15.Unity.Security;

namespace Game4h15.Unity
{
#if UNITY_6000_7_OR_NEWER
    [global::Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public class GameBootstrap : MonoBehaviour
    {
        private static bool _bootstrapped;

        private GameSessionController _session;
        private AudioController _audio;
        private RuntimeIntegrityGuard _integrityGuard;
        private RiverWindowView _riverView;
        private DeskWorkspaceView _deskView;
        private DrawersAndMiniGamesUI _drawersView;

        private Action<string> _onToastHandler;
        private Action _onAutoSaveHandler;
        private Action _onRunEndedClearSaveHandler;
        private Action<PoliceRaidState> _onPoliceRaidHandler;
        private Action<HaggleSession> _onHaggleHandler;
        private Action<List<RelicDefinition>> _onRelicDraftHandler;
        private Action<EndingType> _onEndingHandler;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _bootstrapped = false;
#if UNITY_EDITOR
            Game4h15.Domain.Security.SecurityTamperBus.ResetForTests();
#endif
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureBootstrapped()
        {
            if (_bootstrapped) return;
            var existing = FindAnyObjectByType<GameBootstrap>();
            if (existing == null)
            {
                var go = new GameObject("GameBootstrap");
                go.AddComponent<GameBootstrap>();
            }
        }

        private void Awake()
        {
            if (_bootstrapped)
            {
                Destroy(gameObject);
                return;
            }
            _bootstrapped = true;
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 60;
#if ENABLE_LEGACY_INPUT_MANAGER
            Input.multiTouchEnabled = false;
#endif
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            EnsureCameraAndEventSystem();
            BuildRuntimeGame();
        }

        private void OnDestroy()
        {
            if (_session != null)
            {
                _session.OnStateChanged -= HandleStateChanged;
                if (_onToastHandler != null) _session.OnToastMessage -= _onToastHandler;
                if (_onAutoSaveHandler != null) _session.OnAutoSaveRequested -= _onAutoSaveHandler;
                if (_onRunEndedClearSaveHandler != null) _session.OnRunEndedClearSave -= _onRunEndedClearSaveHandler;
                if (_onPoliceRaidHandler != null) _session.OnPoliceRaidTriggered -= _onPoliceRaidHandler;
                if (_onHaggleHandler != null) _session.OnHaggleStarted -= _onHaggleHandler;
                if (_onRelicDraftHandler != null) _session.OnRelicDraftOffered -= _onRelicDraftHandler;
                if (_onEndingHandler != null) _session.OnEndingTriggered -= _onEndingHandler;
            }
        }

        private void EnsureCameraAndEventSystem()
        {
            if (Camera.main == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.backgroundColor = UIPalette.WoodDark;
                cam.clearFlags = CameraClearFlags.SolidColor;
                camGo.AddComponent<AudioListener>();
            }
            else if (FindAnyObjectByType<AudioListener>() == null)
            {
                Camera.main.gameObject.AddComponent<AudioListener>();
            }

            var es = FindAnyObjectByType<EventSystem>();
            if (es == null)
            {
                var esGo = new GameObject("EventSystem");
                es = esGo.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
                var inputSysType = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
                if (inputSysType != null)
                {
                    var mod = esGo.AddComponent(inputSysType);
                    // Enforce SingleUnifiedPointer on mobile so 2 thumbs cannot dual-press conflicting buttons!
                    var pbProp = inputSysType.GetProperty("pointerBehavior");
                    if (pbProp != null && pbProp.CanWrite)
                    {
                        try { pbProp.SetValue(mod, Enum.Parse(pbProp.PropertyType, "SingleUnifiedPointer"), null); }
                        catch { /* safe fallback */ }
                    }
                }
                else
                    esGo.AddComponent<StandaloneInputModule>();
#else
                esGo.AddComponent<StandaloneInputModule>();
#endif
            }

            // DPI-scaled drag threshold so 460ppi iPhone micro-wobbles never cancel button taps!
            float dpi = Screen.dpi > 0f ? Screen.dpi : 160f;
            es.pixelDragThreshold = Mathf.Max(12, Mathf.RoundToInt(dpi * 0.09f));
        }

        private void BuildRuntimeGame()
        {
            _session = new GameSessionController(415);
            _session.SetMetaProfile(UnitySaveBridge.LoadMeta());

            var audioGo = new GameObject("AudioController");
            audioGo.transform.SetParent(transform, false);
            _audio = audioGo.AddComponent<AudioController>();
            _audio.Initialize();

            // Attach Runtime Application Self-Protection (Anti-Frida, Speedhack, FairPlay/Signing)
            var guardGo = new GameObject("RuntimeIntegrityGuard");
            guardGo.transform.SetParent(transform, false);
            _integrityGuard = guardGo.AddComponent<RuntimeIntegrityGuard>();
            _integrityGuard.Initialize();

            // Exact 2x integer base of 480x270 Pixel Art -> 960x540 with ScreenMatchMode.Expand!
            // On iPhone 15 Pro (2556x1179) Expand keeps full 540 height so zero cards clip vertically;
            // on iPad (4:3) Expand keeps full 960 width so zero columns clip horizontally!
            var canvasGo = new GameObject("MainCanvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(960f, 540f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.referencePixelsPerUnit = 32f; // 32 / 16 PPU = exact 2.0x integer 9-slice borders!

            canvasGo.AddComponent<GraphicRaycaster>();

            // FULL-BLEED BACKDROP (stretches edge-to-edge UNDER iPhone Dynamic Island, Notch & Home Indicator — zero black bars!)
            var fullBleed = UIBuilder.CreateRect("FullBleedBackdrop", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var woodBackdrop = UIBuilder.CreatePixelBox("FullBleedWoodWall", fullBleed, Vector2.zero, Vector2.one, PixelBoxStyle.Wood, new Color(0.55f, 0.44f, 0.38f, 1f));
            woodBackdrop.raycastTarget = false;

            // SAFE-AREA INTERACTIVE ROOT (all HUD, buttons, desk & modals respect iPhone Dynamic Island & Home Indicator!)
            var safeRoot = UIBuilder.CreateRect("SafeAreaRoot", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var safeFitter = safeRoot.gameObject.AddComponent<MobileSafeAreaFitter>();
            safeFitter.SymmetricHorizontal = true;

            // Dedicated full-bleed modal dimmer host behind safe-area modal cards
            var modalHostRoot = UIBuilder.CreateRect("ModalCanvasLayer", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Topmost safe-area Toast Layer ABOVE ModalCanvasLayer so Altar/Shop/Title toasts are ALWAYS visible!
            var toastLayer = UIBuilder.CreateRect("TopToastSafeLayer", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var toastFitter = toastLayer.gameObject.AddComponent<MobileSafeAreaFitter>();
            toastFitter.SymmetricHorizontal = true;

            _riverView = safeRoot.gameObject.AddComponent<RiverWindowView>();
            _deskView = safeRoot.gameObject.AddComponent<DeskWorkspaceView>();
            _drawersView = safeRoot.gameObject.AddComponent<DrawersAndMiniGamesUI>();

            _riverView.Build(
                safeRoot, toastLayer, _session, _audio,
                onAltarClicked: () => _drawersView.OpenAltarModal(),
                onCalendarClicked: () =>
                {
                    if (_session.Phase == DayPhase.MorningPrep)
                    {
                        _session.TearCalendar();
                    }
                    else
                    {
                        int dueDay = _session.Stats.GetNextDebtDueDay();
                        if (dueDay > 0)
                        {
                            long dueAmt = _session.Stats.GetWeeklyDebtInstallmentForDay(dueDay);
                            int left = Math.Max(0, dueDay - _session.Stats.CurrentDay);
                            _riverView.ShowToast(GameLocalization.T(
                                $"Còn {left} ngày tới hạn góp nợ Ngày {dueDay} ({SurvivalStats.FormatVnd(dueAmt)})!",
                                $"{left} day(s) until Day {dueDay} debt due ({SurvivalStats.FormatVnd(dueAmt)})!"));
                        }
                        else
                        {
                            _riverView.ShowToast(GameLocalization.T(
                                $"Ngày {_session.Stats.CurrentDay} — Đã trả dứt nợ gia đình, giữ vững phong độ!",
                                $"Day {_session.Stats.CurrentDay} — Family debt cleared, keep growing!"));
                        }
                    }
                },
                onRadioClicked: () =>
                {
                    bool hasDraws = _session.TodayDraws.Count > 0 || (_session.YesterdayDraws != null && _session.YesterdayDraws.Count > 0 && _session.Stats.CurrentDay > 1);
                    if (!hasDraws)
                    {
                        var stList = _session.Lottery.GetStationsForDay(_session.Stats.CurrentDay);
                        string names = string.Join(", ", System.Linq.Enumerable.Select(stList, s => GameLocalization.StationName(s.Code, s.DisplayName)));
                        _riverView.ShowToast(GameLocalization.T(
                            $"Đài 16:15 hôm nay: {names} (chưa tới giờ xổ).",
                            $"Today's 4:15 PM stations: {names} (not drawn yet)."));
                    }
                    else
                    {
                        _deskView.ToggleSideBook(SideBookMode.ResultsSheet);
                    }
                },
                onLedgerNotebookClicked: () => _drawersView.OpenPocketLedgerModal(),
                onMuteClicked: () =>
                {
                    _audio.ToggleMute();
                    _riverView.Refresh();
                },
                onMenuClicked: () => _drawersView.OpenPauseMenuModal());

            _deskView.Build(
                safeRoot, _session, _audio,
                onOpenUnderworldDrawer: () => _drawersView.OpenUnderworldModal(),
                onOpenRelicsModal: () => _drawersView.OpenRelicsEquippedModal(),
                onStartTicketSwap: (ticket, prize) => _drawersView.OpenTicketSwapMiniGame(ticket, prize),
                onOpenReferenceModal: mode => _drawersView.OpenReferenceBookModal(mode));

            _drawersView.Build(
                safeRoot, modalHostRoot, _session, _audio,
                onSave: () => UnitySaveBridge.Save(_session),
                onLoad: () =>
                {
                    if (!UnitySaveBridge.TryLoad(_session))
                    {
                        _session.StartNewGame(415, _session.Meta.SelectedAscension, suppressMorningToast: true);
                        _riverView.ShowToast(GameLocalization.T(
                            "Chưa có hồ sơ lưu — mở sạp Ngày 1!",
                            "No save found — opening Day 1 stall!"));
                    }
                },
                onToast: msg => _riverView.ShowToast(msg),
                onAudioToggled: () => _riverView.Refresh());

            _onToastHandler = msg => _riverView.ShowToast(msg);
            _onAutoSaveHandler = () =>
            {
                if (!_session.Stats.IsDailyChallenge)
                    UnitySaveBridge.Save(_session);
                else
                    UnitySaveBridge.SaveMeta(_session.Meta);
            };
            _onRunEndedClearSaveHandler = () => UnitySaveBridge.ClearRunSave();
            _onPoliceRaidHandler = _ => _drawersView.OpenPoliceRaidModal();
            _onHaggleHandler = _ => _drawersView.OpenHaggleModal();
            _onRelicDraftHandler = _ => _drawersView.OpenRelicDraftModal();
            _onEndingHandler = _ =>
            {
                UnitySaveBridge.SaveMeta(_session.Meta);
                _drawersView.OpenEndingModal();
            };

            _session.OnStateChanged += HandleStateChanged;
            _session.OnToastMessage += _onToastHandler;
            _session.OnAutoSaveRequested += _onAutoSaveHandler;
            _session.OnRunEndedClearSave += _onRunEndedClearSaveHandler;
            _session.OnPoliceRaidTriggered += _onPoliceRaidHandler;
            _session.OnHaggleStarted += _onHaggleHandler;
            _session.OnRelicDraftOffered += _onRelicDraftHandler;
            _session.OnEndingTriggered += _onEndingHandler;

            HandleStateChanged();
        }

        private void Update()
        {
            // PC Escape key or Android Back button opens/closes the Pause Menu cleanly under BOTH Input System & Legacy!
            if (WasKeyPressedThisFrame(KeyCode.Escape, "escapeKey") &&
                _drawersView != null && _session != null && _session.Phase != DayPhase.Title && _session.Phase != DayPhase.Ending)
            {
                _drawersView.TogglePauseMenu();
            }
        }

        /// <summary>
        /// Cross-backend key check that works safely under Unity 6 New Input System ONLY (activeInputHandler == 1),
        /// Both (2), and Legacy (0) with zero hard assembly dependency!
        /// </summary>
        public static bool WasKeyPressedThisFrame(KeyCode legacyKey, string newInputKeyPropName)
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(legacyKey)) return true;
#endif
#if ENABLE_INPUT_SYSTEM
            try
            {
                var kbType = Type.GetType("UnityEngine.InputSystem.Keyboard, Unity.InputSystem");
                if (kbType != null)
                {
                    var currentKb = kbType.GetProperty("current")?.GetValue(null, null);
                    if (currentKb != null)
                    {
                        var keyCtrl = kbType.GetProperty(newInputKeyPropName)?.GetValue(currentKb, null);
                        if (keyCtrl != null)
                        {
                            var pressed = keyCtrl.GetType().GetProperty("wasPressedThisFrame")?.GetValue(keyCtrl, null);
                            if (pressed is bool b && b) return true;
                        }
                    }
                }
            }
            catch { /* safe fallback */ }
#endif
            return false;
        }

        /// <summary>
        /// Reads mouse scroll-wheel vertical delta and cursor position safely across Unity 6 New Input System ONLY (1),
        /// Both (2), and Legacy (0), normalized to -1 / 0 / +1 page steps so Windows mouse wheels are never hyper-sensitive!
        /// </summary>
        public static int ReadMouseWheelDirection(out Vector2 screenPos)
        {
            screenPos = Vector2.zero;
#if ENABLE_LEGACY_INPUT_MANAGER
            screenPos = Input.mousePosition;
            float legacyY = Input.mouseScrollDelta.y;
            if (Mathf.Abs(legacyY) > 0.05f) return legacyY > 0f ? -1 : 1;
#endif
#if ENABLE_INPUT_SYSTEM
            try
            {
                var mouseType = Type.GetType("UnityEngine.InputSystem.Mouse, Unity.InputSystem");
                if (mouseType != null)
                {
                    var curMouse = mouseType.GetProperty("current")?.GetValue(null, null);
                    if (curMouse != null)
                    {
                        var posCtrl = mouseType.GetProperty("position")?.GetValue(curMouse, null);
                        if (posCtrl != null)
                        {
                            var readPos = posCtrl.GetType().GetMethod("ReadValue", Type.EmptyTypes)?.Invoke(posCtrl, null);
                            if (readPos is Vector2 p) screenPos = p;
                        }
                        var scrollCtrl = mouseType.GetProperty("scroll")?.GetValue(curMouse, null);
                        if (scrollCtrl != null)
                        {
                            var readScroll = scrollCtrl.GetType().GetMethod("ReadValue", Type.EmptyTypes)?.Invoke(scrollCtrl, null);
                            if (readScroll is Vector2 s && Mathf.Abs(s.y) > 0.05f)
                                return s.y > 0f ? -1 : 1;
                        }
                    }
                }
            }
            catch { /* safe fallback */ }
#endif
            return 0;
        }

        private void HandleStateChanged()
        {
            _riverView.Refresh();
            _deskView.Refresh();
            _drawersView.SyncPhaseModals();
        }
    }
}
