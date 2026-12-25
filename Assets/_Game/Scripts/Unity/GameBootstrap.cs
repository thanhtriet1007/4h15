using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Game4h15.Domain;

namespace Game4h15.Unity
{
    public class GameBootstrap : MonoBehaviour
    {
        private static bool _bootstrapped;

        private GameSessionController _session;
        private AudioController _audio;
        private RiverWindowView _riverView;
        private DeskWorkspaceView _deskView;
        private DrawersAndMiniGamesUI _drawersView;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _bootstrapped = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureBootstrapped()
        {
            if (_bootstrapped) return;
            var existing = FindFirstObjectByType<GameBootstrap>();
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
                _session.OnStateChanged -= HandleStateChanged;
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

            var es = FindFirstObjectByType<EventSystem>();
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
                    if (_session.Phase == DayPhase.MorningPrep) _session.TearCalendar();
                },
                onRadioClicked: () => _deskView.ToggleSideBook(SideBookMode.ResultsSheet),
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
                onOpenAltarModal: () => _drawersView.OpenAltarModal(),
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
                        _session.StartNewGame(415, _session.Meta.SelectedAscension);
                        _riverView.ShowToast("Chưa có hồ sơ lưu — mở sạp Ngày 1!");
                    }
                },
                onToast: msg => _riverView.ShowToast(msg),
                onAudioToggled: () => _riverView.Refresh());

            _session.OnStateChanged += HandleStateChanged;
            _session.OnToastMessage += msg => _riverView.ShowToast(msg);
            _session.OnAutoSaveRequested += () => UnitySaveBridge.Save(_session);
            _session.OnPoliceRaidTriggered += _ => _drawersView.OpenPoliceRaidModal();
            _session.OnHaggleStarted += _ => _drawersView.OpenHaggleModal();
            _session.OnRelicDraftOffered += _ => _drawersView.OpenRelicDraftModal();
            _session.OnEndingTriggered += _ =>
            {
                UnitySaveBridge.SaveMeta(_session.Meta);
                _drawersView.OpenEndingModal();
            };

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

        private void HandleStateChanged()
        {
            _riverView.Refresh();
            _deskView.Refresh();
            _drawersView.SyncPhaseModals();
        }
    }
}
