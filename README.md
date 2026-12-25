<p align="center">
  <img src="Docs/Art/cover_4h15_banner.png" alt="4h15 — Mekong River Lottery Banner" width="840"/>
</p>

<h1 align="center">4h15 — Mekong River Lottery</h1>

<p align="center">
  <b>2D Pixel Art Mekong Delta Lottery Kiosk Simulator · East Asian Folklore × Gritty Life-Sim</b><br/>
  Built with <b>Unity 6.7 LTS (URP 2D + IL2CPP)</b> · Targeting <b>Mobile (Android / iOS)</b> &amp; <b>itch.io (WebGL / PC)</b><br/>
  🌐 <b>English</b> · <a href="README.vi.md">Tiếng Việt (Vietnamese)</a> · <i>In-Game Live VI / EN Language Switcher Included!</i>
</p>

<p align="center">
  <img src="Docs/Art/icon_4h15.png" alt="4h15 App Icon" width="140"/>
</p>

---

## Overview

**4h15** is a 2D 16-bit pixel-art simulation game set at a rustic wooden lottery kiosk on a **Mekong Delta ferry pier** in Southern Vietnam, blending **East Asian folklore mysticism** with **gritty street-level survival** (*Papers, Please* × *Strange Horticulture* × *Mekong riverfront life*).

You inherit a waterside lottery booth along with a **25,000,000 VND family debt** due across **30 days** (with escalating weekly installments). Every day runs from **07:00** to the iconic **16:15 (4:15 PM)** Southern lottery radio draw — forcing you to juggle **Cash & Debt**, **Rival Market Share** against **Auntie Sau's Stall** across the bridge, **Police Patrol Heat**, and **Altar Karma**.

> **Disclaimer:** All six lottery stations (*Tay Do, Pink Lotus, Coconut Isle, Mangrove Cape, Nine Dragons, Seven Peaks*), characters, VIP parodies, and scenarios are purely fictional simulations inspired by Mekong Delta culture. **There is no real-money gambling.**

---

## Key Features

### 1. Authentic Riverfront Kiosk Gameplay
- **Bilingual Live Toggle (`EN` / `VI`):** Switch seamlessly between **English** and **Tiếng Việt** from the Title Screen or Pause Menu — all UI, 30 Folklore Dreams, 15 Relics, 6 Upgrades, 15 VIP Cameos, Riverfront Gazette headlines, and all 8 Endings adapt live.
- **Folklore Dream Book (30 Entries):** Decode customers' Southern Vietnamese dreams (*Earth God smiling, cobra boarding a sampan, lotus blooming under a full moon...*) filtered by the Five Elements (*Metal, Wood, Water, Fire, Earth*) to match lucky 2-digit endings and preferred stations.
- **Tactile Polymer Change Counting & Patience Bar:** Pick the requested ticket stack and count exact change (`+10k`, `+20k`, `+50k`, `+100k`) before customers lose patience and walk over to your rival **Auntie Sau's Stall**.
- **15:45 Unsold Cutoff & Live 16:15 Radio Broadcast:** Return unsold tickets safely or speculate by holding up to 3 tickets guided by morning newspaper clues, then listen live as the radio calls all **9 prize tiers (8th Prize → 2-Billion VND Grand Jackpot)** with 10% tax rules.
- **Tactile *Papers, Please*-Style Inspection:** Sweep a **2× Brass Magnifying Loupe** (with live magnified digit callout & mobile touch thumb-offset) and **UV Flashlight** (revealing glowing lotus security watermarks & polymer threads) to catch **6 fraud types**: *razor-scraped digits, glued digits, wrong station, wrong date, 30-day expired tickets, and fake paper / counterfeit 500k bills*.

### 2. 15 Viral Parody VIP Cameos & Gritty Street Life
- **15 Legally Safe Satirical VIP Guests (Custom 72×84 Pixel Portraits):** Every even day, a recognizable Vietnamese internet/pop-culture parody visits your pier with unique lucky endings, reactive **Riverfront Gazette** headlines, special perks (including a border-scam survivor whose tip clears out counterfeit 500k gangs for 2 days!), and a persistent **VIP Guestbook (15/15)** inside the Trophy Cabinet.
- **5 Multi-Day Story Arcs & Escalating Street Events:** *Auntie Ba's hospitalized grandson* · *Big Brother's protection racket* · *18K wedding ring pawn & tearful wife* · *Rival stall sabotage* · *The 10-year-old Ghost Boat grudge* · *2.4-second distraction snatch-thief reflex* · *Monsoon storm blackouts by oil lamp* · *Fluent undercover cops* · *7-second Police Raid Panic Hide*.
- **Underground Temptations:** Run a secret **Under-Desk Betting Ledger**, join **Old Bay's Razor Forgery Ring** (hands-on scrub & digit alignment), haggle *Dealer's Life*-style, or attempt a sleight-of-hand **Ticket Swap** on a blind jackpot winner.

### 3. Deep Replayability & Community Competition
- **15 Roguelite Stall Relics (5 Archetypes):** Draft 1 of 3 rule-bending relics (*Dreamer, Syndicate, Forger, Occult, Grifter*) up to 5 active per run.
- **Daily Challenge (`UTC+7` Seed) + 1-Tap Result Sharing:** Identical daily seed & VIP lineup worldwide with a **`COPY RESULT`** button on the Ending screen for instant Discord/Facebook/TikTok score sharing.
- **8 Endings + Endless Agency Climb (to Day 60) + 5 Ghost Month Ascension Tiers** tracked permanently in the **Trophy Cabinet**.

### 4. Production Architecture & Anti-Reverse-Engineering Hardening
- **3-Layer `.asmdef` Isolation:** `Game4h15.Domain` (`noEngineReferences: true`, pure C#), `Game4h15.Unity`, and `Game4h15.Editor` + lean `link.xml` for IL2CPP `ManagedStrippingLevel.High`.
- **Native IL2CPP Master + R8 + ARMv9:** Pre-configured for Android ARM64 `.aab`, iOS, Standalone, and WebGL (with `webGLDecompressionFallback: 1` for itch.io).
- **2-Layer `global-metadata.dat` Protection:** Byte-for-byte matched C# build pipeline + dependency-free C++ FIPS 180-4 SHA-256 CTR & Fisher-Yates 4KB block decryptor (`Tools/Security/NativeMetadataDecryptor/il2cpp_metadata_layer2.h`).
- **RASP, Anti-Frida, PairIP & FairPlay:** Self-healing XOR RAM shadow mirrors (`ProtectedLong`/`ProtectedInt`), Encrypt-then-MAC **AES-256-CBC + HMAC-SHA256** atomic saves (`.tmp → .bak`), Beebyte Obfuscator + Decoy Honeypots config, Android `AntiFridaGuard.java` + Play App Protection (PairIP) ProGuard rules, and iOS `FairPlayAntiFrida.mm` (`LC_ENCRYPTION_INFO_64` + `dyld` + `P_TRACED`). Full details in [Docs/SECURITY_AND_ANTI_CLONE.md](Docs/SECURITY_AND_ANTI_CLONE.md).

---

## Project Structure

```text
4h15/
├── Assets/
│   ├── _Game/
│   │   ├── link.xml                        # Preserves JsonUtility DTOs & Input System under IL2CPP High
│   │   ├── Scenes/Main.unity               # Clean bootstrap scene
│   │   └── Scripts/
│   │       ├── Domain/                     # Game4h15.Domain.asmdef (pure C#, zero UnityEngine refs) + Security/
│   │       ├── Unity/                      # Game4h15.Unity.asmdef (Pixel UI, iPhone Safe Area, RASP, Audio, SaveBridge)
│   │       └── Editor/                     # Game4h15.Editor.asmdef (ProjectSetupTool & ReleaseSecurityBuildPipeline)
│   ├── Beebyte/Obfuscator/                 # Pre-configured BeebyteOptions.json (fake code + DTO/Honeypot rules)
│   ├── Plugins/
│   │   ├── Android/                        # AGP 8+ AndroidManifest.xml, proguard-user.txt (PairIP), AntiFridaGuard.java
│   │   └── iOS/                            # FairPlayAntiFrida.mm (LC_ENCRYPTION_INFO_64 + dyld + P_TRACED)
│   └── Resources/
│       ├── Sprites/                        # 94 16-bit Pixel Art & 9-Slice UI sprites (incl. 15 VIP Cameos & Pixel Emblem)
│       ├── Audio/                          # 18 procedural WAV files (River, Tin-Roof Rain, Pentatonic BGM, 16:15 Radio, SFX)
│       └── Fonts/                          # FusionPixel-12px, FusionPixel-10px (MIT) & Silkscreen-Regular (SIL OFL)
├── Docs/
│   ├── Art/                                # 16:9 Banner & 1:1 App Icon for itch.io / Mobile Stores
│   ├── GDD_4h15.md                         # Full Game Design Document
│   ├── CONTENT_BIBLE.md                    # 6 Stations, 30 Dreams, Story NPCs & 30-Day Economy
│   ├── ART_AND_AUDIO_SPEC.md               # Mekong 32 Palette & Pixel/Audio Specs
│   ├── SECURITY_AND_ANTI_CLONE.md          # IL2CPP, 2-Layer Metadata, Beebyte, PairIP & FairPlay Guide
│   ├── BUILD_AND_RELEASE_GUIDE.md          # Unity 6.7 LTS Android AAB, iOS & itch.io WebGL Release Guide
│   └── FINAL_8_AGENT_QA_REPORT.md          # Independent 8-Specialist QA Sign-Off Report
├── Tools/
│   ├── generate_pixel_art.py               # Reproducible Pixel Art pipeline (Python + Pillow)
│   ├── generate_audio.py                   # Procedural Audio & Pentatonic synth (Python + NumPy)
│   ├── generate_unity_metas.py             # Unity Point-filter & 9-slice .meta generator
│   ├── Security/NativeMetadataDecryptor/   # il2cpp_metadata_layer2.h (C++ 2-layer metadata decryptor)
│   └── Verification/
│       ├── UnityCompileCheck/              # Offline Roslyn C# compile check (Domain + Unity + Editor)
│       └── Game4h15.Tests/                 # 37 Automated Tests (8 Endings, 15 VIPs, VI/EN, Crypto, Economy)
├── Packages/manifest.json                  # Unity 6.7 LTS (URP 2D, Pixel Perfect, Input System, uGUI)
└── ProjectSettings/                        # IL2CPP, iPhone Safe Area & WebGL Fallback Settings
```

---

## Quickstart & Automated Verification

### 1. Open & Play in Unity 6.7 LTS (`6000.7.1f1`)
1. Open Unity Hub → **Add → Add project from disk** → select the `4h15` folder.
2. Open `Assets/_Game/Scenes/Main.unity` and press **Play** — `GameBootstrap` constructs the full pixel UI, audio, safe-area layout, and encrypted save repository automatically.
3. Click **`EN`** on the top-right of the Title Screen (or open **MENU → LANGUAGE**) to switch instantly between **English** and **Vietnamese**.
4. See [Docs/BUILD_AND_RELEASE_GUIDE.md](Docs/BUILD_AND_RELEASE_GUIDE.md) for **Android AAB**, **iOS**, and **itch.io WebGL** export steps.

### 2. Run Offline C# Compile & 37 Automated Tests (`.NET CLI`)
```powershell
# Verify all Domain + Unity + Editor C# scripts compile cleanly (0 Warnings, 0 Errors)
dotnet build Tools/Verification/UnityCompileCheck/UnityCompileCheck.csproj

# Run all 37 automated tests (8 Endings, 15 VIP Cameos, Bilingual EN/VI, Crypto, 30-Day Economy)
dotnet run --project Tools/Verification/Game4h15.Tests/Game4h15.Tests.csproj
```

---

## License
- Source code and pixel-art/audio assets are released under the **MIT License** ([LICENSE](LICENSE)).
- Pixel fonts **Fusion Pixel** (MIT) & **Silkscreen** (SIL Open Font License 1.1).
