package com.studio4h15.security;

import android.content.Context;
import android.content.pm.PackageInfo;
import android.content.pm.PackageManager;
import android.content.pm.Signature;
import android.os.Build;
import android.os.Debug;

import java.io.BufferedReader;
import java.io.File;
import java.io.FileReader;
import java.security.MessageDigest;

/**
 * Native Android RASP Guard for 4h15 (com.studio4h15.mekonglottery).
 * Works alongside Google Play Integrity / PairIP App Protection (enabled via Play Console Release).
 * Requires ZERO dangerous permissions (works cleanly with ForceInternetPermission = 0).
 *
 * Return codes:
 *   0 = Clean
 *   1 = Frida / Debugger / Xposed / Substrate / Magisk detected
 *   2 = APK signing certificate mismatch (repacked / cloned APK)
 */
public final class AntiFridaGuard {

    // Populate with your Google Play App Signing SHA-256 hex digest before production Play Console upload!
    private static final String EXPECTED_RELEASE_CERT_SHA256 = "";

    private static final String[] FORBIDDEN_LIBRARIES = new String[] {
        "frida", "frida-gadget", "frida-agent", "linjector",
        "xposed", "lsposed", "edxposed", "substrate", "magisk", "zygisk"
    };

    private static final String[] FORBIDDEN_THREADS = new String[] {
        "gum-js-loop", "gmain", "pool-frida", "gdbus"
    };

    private AntiFridaGuard() {}

    public static int runAllChecks() {
        try {
            if (isDebuggerOrTracerAttached()) return 1;
            if (hasForbiddenMemoryMaps()) return 1;
            if (hasForbiddenFridaThreads()) return 1;
            if (hasSigningMismatch()) return 2;
        } catch (Throwable ignored) {
            // Fail-safe: never crash legitimate Android OEM devices on restricted /proc permissions.
        }
        return 0;
    }

    private static boolean isDebuggerOrTracerAttached() {
        if (Debug.isDebuggerConnected() || Debug.waitingForDebugger()) {
            return true;
        }
        File status = new File("/proc/self/status");
        if (!status.exists()) return false;
        try (BufferedReader br = new BufferedReader(new FileReader(status))) {
            String line;
            while ((line = br.readLine()) != null) {
                if (line.startsWith("TracerPid:")) {
                    String val = line.substring("TracerPid:".length()).trim();
                    int pid = Integer.parseInt(val);
                    if (pid != 0) return true;
                    break;
                }
            }
        } catch (Throwable ignored) {}
        return false;
    }

    private static boolean hasForbiddenMemoryMaps() {
        File maps = new File("/proc/self/maps");
        if (!maps.exists()) return false;
        try (BufferedReader br = new BufferedReader(new FileReader(maps))) {
            String line;
            while ((line = br.readLine()) != null) {
                String low = line.toLowerCase();
                for (String token : FORBIDDEN_LIBRARIES) {
                    if (low.contains(token)) return true;
                }
            }
        } catch (Throwable ignored) {}
        return false;
    }

    private static boolean hasForbiddenFridaThreads() {
        File taskDir = new File("/proc/self/task");
        if (!taskDir.isDirectory()) return false;
        File[] tasks = taskDir.listFiles();
        if (tasks == null) return false;
        for (File t : tasks) {
            File comm = new File(t, "comm");
            if (!comm.exists()) continue;
            try (BufferedReader br = new BufferedReader(new FileReader(comm))) {
                String name = br.readLine();
                if (name == null) continue;
                String low = name.trim().toLowerCase();
                for (String bad : FORBIDDEN_THREADS) {
                    if (low.equals(bad) || low.contains("frida")) return true;
                }
            } catch (Throwable ignored) {}
        }
        return false;
    }

    private static boolean hasSigningMismatch() {
        if (EXPECTED_RELEASE_CERT_SHA256 == null || EXPECTED_RELEASE_CERT_SHA256.isEmpty()) {
            return false;
        }
        try {
            Class<?> unityPlayer = Class.forName("com.unity3d.player.UnityPlayer");
            Object activity = unityPlayer.getField("currentActivity").get(null);
            if (!(activity instanceof Context)) return false;
            Context ctx = (Context) activity;
            PackageManager pm = ctx.getPackageManager();
            Signature[] sigs;
            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.P) {
                PackageInfo pi = pm.getPackageInfo(ctx.getPackageName(), PackageManager.GET_SIGNING_CERTIFICATES);
                sigs = pi.signingInfo != null ? pi.signingInfo.getApkContentsSigners() : null;
            } else {
                @SuppressWarnings("deprecation")
                PackageInfo pi = pm.getPackageInfo(ctx.getPackageName(), PackageManager.GET_SIGNATURES);
                sigs = pi.signatures;
            }
            if (sigs == null || sigs.length == 0) return true;
            MessageDigest md = MessageDigest.getInstance("SHA-256");
            byte[] digest = md.digest(sigs[0].toByteArray());
            StringBuilder sb = new StringBuilder(64);
            for (byte b : digest) sb.append(String.format("%02x", b));
            return !EXPECTED_RELEASE_CERT_SHA256.equalsIgnoreCase(sb.toString());
        } catch (Throwable ignored) {
            return false;
        }
    }
}
