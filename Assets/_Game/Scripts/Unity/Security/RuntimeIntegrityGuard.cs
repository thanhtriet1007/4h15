using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;
using Game4h15.Domain.Security;

namespace Game4h15.Unity.Security
{
    /// <summary>
    /// Runtime Application Self-Protection (RASP) Guard:
    /// - Anti-Frida / Anti-Xposed / Anti-Substrate / Anti-Magisk (via native Android JNI &amp; iOS Mach-O/dyld bridge)
    /// - iOS FairPlay LC_ENCRYPTION_INFO_64 cryptid check (detects pirated decrypted IPAs)
    /// - Android PairIP / APK signing certificate verification hook
    /// - Monotonic Stopwatch vs Unity Time / Time.timeScale speedhack detector
    /// Runs quietly in production release builds (skips Editor and Debug.isDebugBuild).
    /// </summary>
    public class RuntimeIntegrityGuard : MonoBehaviour
    {
#if !UNITY_EDITOR
        private Stopwatch _monoWatch;
        private float _lastUnityTime;
        private float _lastScaledTime;
        private float _checkTimer;
        private float _nativeRecheckTimer;
        private int _speedDriftStrikes;
        private bool _active;
#endif

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern int Game4h15_CheckIosIntegrity();
#endif

        public void Initialize()
        {
#if !UNITY_EDITOR
            if (UnityEngine.Debug.isDebugBuild) return;
            _active = true;
            _monoWatch = Stopwatch.StartNew();
            _lastUnityTime = Time.unscaledTime;
            _lastScaledTime = Time.time;
            _checkTimer = 3.5f;
            _nativeRecheckTimer = 30.0f;
            RunStartupIntegrityChecks();
#endif
        }

        private void Update()
        {
#if !UNITY_EDITOR
            if (!_active) return;
            _checkTimer -= Time.unscaledDeltaTime;
            if (_checkTimer <= 0f)
            {
                _checkTimer = 6.0f;
                CheckSpeedHackAndDebugger();
            }
            _nativeRecheckTimer -= Time.unscaledDeltaTime;
            if (_nativeRecheckTimer <= 0f)
            {
                _nativeRecheckTimer = 30.0f;
                RunStartupIntegrityChecks();
            }
#endif
        }

#if !UNITY_EDITOR
        private void OnApplicationPause(bool paused)
        {
            ResetSpeedBaseline();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            ResetSpeedBaseline();
        }

        private void ResetSpeedBaseline()
        {
            if (!_active) return;
            _monoWatch?.Restart();
            _lastUnityTime = Time.unscaledTime;
            _lastScaledTime = Time.time;
            _speedDriftStrikes = 0;
        }

        private void RunStartupIntegrityChecks()
        {
            if (Debugger.IsAttached)
                SecurityTamperBus.Raise(TamperReason.DebuggerOrFridaDetected);

#if UNITY_ANDROID && !UNITY_EDITOR
            RunAndroidNativeAntiFrida();
#elif UNITY_IOS && !UNITY_EDITOR
            try
            {
                int code = Game4h15_CheckIosIntegrity();
                if (code == 1) SecurityTamperBus.Raise(TamperReason.DebuggerOrFridaDetected);
                else if (code == 2) SecurityTamperBus.Raise(TamperReason.FairPlayOrSigningMismatch);
            }
            catch { }
#endif
        }

        private void CheckSpeedHackAndDebugger()
        {
            if (Debugger.IsAttached)
                SecurityTamperBus.Raise(TamperReason.DebuggerOrFridaDetected);

#if !UNITY_WEBGL
            if (_monoWatch == null) return;
            double realSec = _monoWatch.Elapsed.TotalSeconds;
            float unityDelta = Time.unscaledTime - _lastUnityTime;
            float scaledDelta = Time.time - _lastScaledTime;
            _monoWatch.Restart();
            _lastUnityTime = Time.unscaledTime;
            _lastScaledTime = Time.time;

            // Detect Cheat Engine / GameGuardian speedhacks (require 3 consecutive strikes to prevent OS sleep false positives!)
            if (realSec >= 2.0 && (unityDelta > realSec * 2.25 || scaledDelta > realSec * 2.25))
            {
                _speedDriftStrikes++;
                if (_speedDriftStrikes >= 3)
                    SecurityTamperBus.Raise(TamperReason.SpeedHackDetected);
            }
            else if (realSec >= 2.0)
            {
                _speedDriftStrikes = 0;
            }
#endif
        }
#endif

#if UNITY_ANDROID && !UNITY_EDITOR
        private void RunAndroidNativeAntiFrida()
        {
            try
            {
                using (var cls = new AndroidJavaClass("com.studio4h15.security.AntiFridaGuard"))
                {
                    int result = cls.CallStatic<int>("runAllChecks");
                    if (result == 1) SecurityTamperBus.Raise(TamperReason.DebuggerOrFridaDetected);
                    else if (result == 2) SecurityTamperBus.Raise(TamperReason.FairPlayOrSigningMismatch);
                }
            }
            catch
            {
                // Fallback direct /proc/self/maps check if JNI class stripped
                try
                {
                    if (File.Exists("/proc/self/maps"))
                    {
                        string maps = File.ReadAllText("/proc/self/maps").ToLowerInvariant();
                        if (maps.Contains("frida") || maps.Contains("gadget") || maps.Contains("xposed") || maps.Contains("substrate"))
                            SecurityTamperBus.Raise(TamperReason.DebuggerOrFridaDetected);
                    }
                }
                catch { }
            }
        }
#endif
    }
}
