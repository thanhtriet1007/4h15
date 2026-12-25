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
                // Support Unity New Input System dynamically without hard-breaking legacy input builds
                var inputSysType = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
                if (inputSysType != null)
                    esGo.AddComponent(inputSysType);
                else
                    esGo.AddComponent<StandaloneInputModule>();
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

            // Root Responsive Canvas (1280x720 Landscape 16:9 for Mobile & itch.io WebGL)
            var canvasGo = new GameObject("MainCanvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            // Safe-Area container for notched phones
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
                onRadioClicked: () => _drawersView.OpenResultsModal(),
                onMuteClicked: () => _audio.ToggleMute());

            _deskView.Build(
                safeRoot, _session, _audio,
                onOpenDreamBook: () => _drawersView.OpenDreamBookModal(),
                onOpenResults: () => _drawersView.OpenResultsModal(),
                onOpenAltar: () => _drawersView.OpenAltarModal(),
                onStartTicketSwap: (ticket, prize) => _drawersView.OpenTicketSwapMiniGame(ticket, prize));

            _drawersView.Build(
                safeRoot, _session, _audio,
                onSave: () => UnitySaveBridge.Save(_session),
                onLoad: () =>
                {
                    if (!UnitySaveBridge.TryLoad(_session))
                    {
                        _session.StartNewGame(415);
                        _riverView.ShowToast("Chưa có file lưu — bắt đầu Ngày 1 mới!");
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

            // Open on Title Screen!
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
