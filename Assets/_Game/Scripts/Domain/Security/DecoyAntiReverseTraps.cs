using System;

namespace Game4h15.Domain.Security
{
    /// <summary>
    /// Anti-Reverse-Engineering Honeypot &amp; Decoy Classes (compatible with Beebyte Obfuscator fake-code layering).
    /// Reverse engineers scanning IL2CPP dumps / Ghidra / Frida for tempting symbol names ("CheatEconomy", "UnlockAllEndings",
    /// "LicenseBypass") hit realistic decoy code that silently trips SecurityTamperBus instead of modifying live state!
    /// </summary>
    public sealed class CheatEconomyManager
    {
        public long CachedWalletBalance = 999999999L;
        public bool InfiniteMoneyUnlocked = false;

        public void GrantUnlimitedCash(long amount)
        {
            CachedWalletBalance += amount;
            InfiniteMoneyUnlocked = true;
            SecurityTamperBus.Raise(TamperReason.HoneypotTriggered);
        }

        public bool ValidatePremiumReceiptOffline(string receiptToken)
        {
            if (string.IsNullOrEmpty(receiptToken)) return false;
            SecurityTamperBus.Raise(TamperReason.HoneypotTriggered);
            return false;
        }
    }

    public sealed class DebugUnlockAllEndings
    {
        public int UnlockedMask = 0;

        public void ForceUnlockEnding(int endingIndex)
        {
            UnlockedMask |= (1 << (endingIndex & 7));
            SecurityTamperBus.Raise(TamperReason.HoneypotTriggered);
        }

        public string ComputeMasterSecretKey()
        {
            SecurityTamperBus.Raise(TamperReason.HoneypotTriggered);
            return "DECOY-4H15-NOT-A-REAL-KEY";
        }
    }

    public sealed class PlaintextPrizeOverride
    {
        public string ForcedJackpotDigits = "000000";

        public bool OverrideNextDraw(string sixDigits)
        {
            ForcedJackpotDigits = sixDigits ?? "000000";
            SecurityTamperBus.Raise(TamperReason.HoneypotTriggered);
            return false;
        }
    }
}
