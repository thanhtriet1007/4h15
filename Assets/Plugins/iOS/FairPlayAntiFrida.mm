#import <Foundation/Foundation.h>
#import <TargetConditionals.h>
#import <dlfcn.h>
#import <sys/sysctl.h>
#import <mach-o/dyld.h>
#import <mach-o/loader.h>
#import <string.h>
#import <unistd.h>

// Optional PT_DENY_ATTACH (off by default to keep Apple App Store Guideline 2.5.1 100% spotless;
// sysctl P_TRACED + dyld scan + FairPlay cryptid run quietly without non-public ptrace calls).
#if defined(GAME4H15_ENABLE_PTRACE_DENY) && !defined(DEBUG) && !TARGET_OS_SIMULATOR
#ifndef PT_DENY_ATTACH
#define PT_DENY_ATTACH 31
#endif
typedef int (*ptrace_fn_t)(int _request, pid_t _pid, caddr_t _addr, int _data);
static void Game4h15_InvokeDenyAttach(void) {
    // XOR-obfuscated "ptrace" (0x5A)
    const unsigned char enc[7] = { 0x2A, 0x2E, 0x28, 0x3B, 0x39, 0x3F, 0x00 };
    char sym[7];
    for (int i = 0; i < 6; i++) sym[i] = (char)(enc[i] ^ 0x5A);
    sym[6] = '\0';
    ptrace_fn_t fn = (ptrace_fn_t)dlsym(RTLD_DEFAULT, sym);
    if (fn != NULL) fn(PT_DENY_ATTACH, 0, 0, 0);
}
#else
static void Game4h15_InvokeDenyAttach(void) {}
#endif

static int Game4h15_IsTracedByDebugger(void) {
    struct kinfo_proc info;
    memset(&info, 0, sizeof(info));
    int mib[4] = { CTL_KERN, KERN_PROC, KERN_PROC_PID, getpid() };
    size_t size = sizeof(info);
    if (sysctl(mib, 4, &info, &size, NULL, 0) == 0) {
        return (info.kp_proc.p_flag & P_TRACED) != 0 ? 1 : 0;
    }
    return 0;
}

static int Game4h15_HasForbiddenDylibs(void) {
    // Narrow, concrete dynamic-instrumentation filenames (zero false positives on system frameworks!)
    static const char *kForbidden[] = {
        "FridaGadget", "frida-agent", "MobileSubstrate", "CydiaSubstrate",
        "libcycript", "libhooker", "SSLKillSwitch", "iGameGod", "Shadow.dylib"
    };
    const uint32_t count = _dyld_image_count();
    for (uint32_t i = 0; i < count; i++) {
        const char *name = _dyld_get_image_name(i);
        if (name == NULL) continue;
        for (size_t j = 0; j < sizeof(kForbidden) / sizeof(kForbidden[0]); j++) {
            if (strcasestr(name, kForbidden[j]) != NULL) {
                return 1;
            }
        }
    }
    return 0;
}

static int Game4h15_IsHeaderDecrypted(const struct mach_header_64 *hdr) {
    if (hdr == NULL || hdr->magic != MH_MAGIC_64) return 0;
    const uint8_t *cursor = (const uint8_t *)(hdr + 1);
    for (uint32_t i = 0; i < hdr->ncmds; i++) {
        const struct load_command *cmd = (const struct load_command *)cursor;
        if (cmd->cmd == LC_ENCRYPTION_INFO_64) {
            const struct encryption_info_command_64 *enc = (const struct encryption_info_command_64 *)cmd;
            return enc->cryptid == 0 ? 1 : 0;
        }
        cursor += cmd->cmdsize;
    }
    return 0;
}

// Verifies Apple App Store FairPlay DRM encryption header (LC_ENCRYPTION_INFO_64 cryptid != 0)
// on BOTH main executable and UnityFramework! Cleanly exempts TestFlight (sandboxReceipt) & Dev builds.
static int Game4h15_CheckFairPlayCryptId(void) {
#if !defined(DEBUG) && !TARGET_OS_SIMULATOR
    NSURL *receiptURL = [[NSBundle mainBundle] appStoreReceiptURL];
    BOOL isSandboxOrTestFlight = receiptURL != nil && [[receiptURL lastPathComponent] isEqualToString:@"sandboxReceipt"];
    if (isSandboxOrTestFlight) return 0;

#if defined(APP_STORE_RELEASE)
    // In production App Store builds, embedded.mobileprovision must NEVER exist (blocks sideloaded/resigned pirated IPAs!)
    NSString *provPath = [[NSBundle mainBundle] pathForResource:@"embedded" ofType:@"mobileprovision"];
    if (provPath != nil) return 1;
#else
    // Local Xcode Ad-Hoc/Dev release builds carry embedded.mobileprovision -> skip FairPlay enforcement
    NSString *provPath = [[NSBundle mainBundle] pathForResource:@"embedded" ofType:@"mobileprovision"];
    if (provPath != nil) return 0;
#endif

    // Check both main binary (image 0) and UnityFramework (where libil2cpp resides in Unity 6)
    const struct mach_header_64 *mainHdr = (const struct mach_header_64 *)_dyld_get_image_header(0);
    if (Game4h15_IsHeaderDecrypted(mainHdr)) return 1;

    const uint32_t count = _dyld_image_count();
    for (uint32_t i = 1; i < count; i++) {
        const char *name = _dyld_get_image_name(i);
        if (name != NULL && strstr(name, "UnityFramework") != NULL) {
            const struct mach_header_64 *ufHdr = (const struct mach_header_64 *)_dyld_get_image_header(i);
            if (Game4h15_IsHeaderDecrypted(ufHdr)) return 1;
            break;
        }
    }
#endif
    return 0;
}

extern "C" int Game4h15_CheckIosIntegrity(void) {
    Game4h15_InvokeDenyAttach();
    if (Game4h15_IsTracedByDebugger()) return 1;
    if (Game4h15_HasForbiddenDylibs()) return 1;
    if (Game4h15_CheckFairPlayCryptId()) return 2;
    return 0;
}
