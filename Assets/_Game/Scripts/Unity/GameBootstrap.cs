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

            EnsureCameraAndEventSystem();
            BuildRuntimeGame();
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

            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var esGo = new GameObject("EventSystem");
                esGo.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
                var inputSysType = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
                if (inputSysType != null)
                    esGo.AddComponent(inputSysType);
                else
                    esGo.AddComponent<StandaloneInputModule>();
#else
                esGo.AddComponent<StandaloneInputModule>();
#endif
            }
        }

        private void BuildRuntimeGame()
        {
            _session = new GameSessionController(415);
            _session.SetMetaProfile(UnitySaveBridge.LoadMeta());

            var audioGo = new GameObject("AudioController");
            audioGo.transform.SetParent(transform, false);
            _audio = audioGo.AddComponent<AudioController>();
            _audio.Initialize();

            // Exact 2x integer multiple of 480x270 Pixel Art -> 960x540 crisp pixel grid!
            var canvasGo = new GameObject("MainCanvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(960f, 540f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            var safeRoot = UIBuilder.CreateRect("SafeAreaRoot", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            safeRoot.gameObject.AddComponent<MobileSafeAreaFitter>();

            _riverView = safeRoot.gameObject.AddComponent<RiverWindowView>();
            _deskView = safeRoot.gameObject.AddComponent<DeskWorkspaceView>();
            _drawersView = safeRoot.gameObject.AddComponent<DrawersAndMiniGamesUI>();

            _riverView.Build(
                safeRoot, _session, _audio,
                onAltarClicked: () => _drawersView.OpenAltarModal(),
                onCalendarClicked: () =>
                {
                    if (_session.Phase == DayPhase.MorningPrep) _session.TearCalendar();
                },
                onRadioClicked: () => _deskView.ToggleSideBook(SideBookMode.ResultsSheet),
                onLedgerNotebookClicked: () => _drawersView.OpenPocketLedgerModal(),
                onMuteClicked: () => _audio.ToggleMute());

            _deskView.Build(
                safeRoot, _session, _audio,
                onOpenUnderworldDrawer: () => _drawersView.OpenUnderworldModal(),
                onOpenAltarModal: () => _drawersView.OpenAltarModal(),
                onOpenRelicsModal: () => _drawersView.OpenRelicsEquippedModal(),
                onStartTicketSwap: (ticket, prize) => _drawersView.OpenTicketSwapMiniGame(ticket, prize));

            _drawersView.Build(
                safeRoot, _session, _audio,
                onSave: () => UnitySaveBridge.Save(_session),
                onLoad: () =>
                {
                    if (!UnitySaveBridge.TryLoad(_session))
                    {
                        _session.StartNewGame(415, _session.Meta.SelectedAscension);
                        _riverView.ShowToast("Chưa có hồ sơ lưu — mở sạp Ngày 1!");
                    }
                });

            _session.OnStateChanged += HandleStateChanged;
            _session.OnToastMessage += msg => _riverView.ShowToast(msg);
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

        private void HandleStateChanged()
        {
            _riverView.Refresh();
            _deskView.Refresh();
            _drawersView.SyncPhaseModals();
        }
    }
}
