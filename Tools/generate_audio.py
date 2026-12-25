"""
4h15 — Procedural Mekong Delta Audio & SFX Synthesizer
Generates clean 16-bit PCM WAV files for Unity (Resources/Audio/):
- River ambient, tropical rain on tin roof, occult night drone
- Southern Vietnamese pentatonic plucked string BGM (Karplus-Strong)
- Iconic 16:15 AM radio broadcast jingle + static
- Full tactile desk SFX pack (paper, money, incense, drawer, razor, siren, chimes)
"""
import math
import os
import wave
import numpy as np

SR = 22050
OUT = r"d:\Something\4h15\Assets\Resources\Audio"


def save_wav(filename, samples, sr=SR):
    os.makedirs(OUT, exist_ok=True)
    path = os.path.join(OUT, filename)
    samples = np.asarray(samples, dtype=np.float32)
    peak = np.max(np.abs(samples))
    if peak > 0.98:
        samples = samples * (0.95 / peak)
    pcm = np.clip(samples * 32767.0, -32768, 32767).astype(np.int16)
    with wave.open(path, "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(sr)
        wf.writeframes(pcm.tobytes())


def lowpass(x, alpha=0.15):
    y = np.zeros_like(x, dtype=np.float32)
    prev = 0.0
    for i in range(len(x)):
        prev = prev + alpha * (x[i] - prev)
        y[i] = prev
    return y


def karplus_strong(freq, duration, decay=0.996, amp=0.5, rng=None):
    if rng is None:
        rng = np.random.default_rng(42)
    n_samples = int(SR * duration)
    period = max(2, int(SR / freq))
    buf = rng.uniform(-1.0, 1.0, period).astype(np.float32)
    out = np.zeros(n_samples, dtype=np.float32)
    for i in range(n_samples):
        idx = i % period
        nxt = (idx + 1) % period
        val = 0.5 * (buf[idx] + buf[nxt]) * decay
        buf[idx] = val
        out[i] = val
    # Soft attack & release envelope
    env = np.ones(n_samples, dtype=np.float32)
    atk = min(int(0.01 * SR), n_samples)
    rel = min(int(0.15 * SR), n_samples)
    env[:atk] = np.linspace(0, 1, atk)
    env[-rel:] = np.linspace(1, 0, rel)
    return out * env * amp


def generate_ambient():
    rng = np.random.default_rng(415)

    # 1. Mekong River Day Ambient (8s seamless loop)
    dur = 8.0
    n = int(SR * dur)
    t = np.linspace(0, dur, n, endpoint=False)
    noise = rng.normal(0, 0.25, n).astype(np.float32)
    water = lowpass(noise, 0.06) * (0.65 + 0.35 * np.sin(2 * math.pi * 0.25 * t))
    # Distant rhythmic putt-putt of Mekong longtail motorboat (máy đuôi tôm)
    boat_env = 0.5 + 0.5 * np.sin(2 * math.pi * 0.125 * t)
    boat = np.sin(2 * math.pi * 58 * t) * (0.5 + 0.5 * np.sin(2 * math.pi * 9 * t)) * 0.06 * boat_env
    # Occasional gentle water lap
    lap = lowpass(rng.normal(0, 0.2, n).astype(np.float32), 0.12) * np.maximum(0, np.sin(2 * math.pi * 0.5 * t)) ** 4 * 0.25
    save_wav("amb_river_day.wav", (water + boat + lap) * 0.65)

    # 2. Tropical Rain on Corrugated Tin Roof (6s seamless loop)
    dur = 6.0
    n = int(SR * dur)
    t = np.linspace(0, dur, n, endpoint=False)
    rain_bed = lowpass(rng.normal(0, 0.32, n).astype(np.float32), 0.28)
    # Distinct tin roof droplet pings
    drops = np.zeros(n, dtype=np.float32)
    for _ in range(95):
        pos = int(rng.integers(0, n - 400))
        dt = np.linspace(0, 0.018, 400)
        f = float(rng.uniform(900, 2600))
        drops[pos:pos + 400] += np.sin(2 * math.pi * f * dt) * np.exp(-dt * 240) * float(rng.uniform(0.03, 0.09))
    save_wav("amb_rain_tinroof.wav", (rain_bed * 0.6 + drops) * 0.7)

    # 3. Occult Full Moon River Night (8s loop)
    dur = 8.0
    n = int(SR * dur)
    t = np.linspace(0, dur, n, endpoint=False)
    drone = (
        0.16 * np.sin(2 * math.pi * 65.4 * t)
        + 0.10 * np.sin(2 * math.pi * 98.0 * t + 0.3 * np.sin(2 * math.pi * 0.25 * t))
        + 0.06 * np.sin(2 * math.pi * 146.8 * t)
    )
    wind = lowpass(rng.normal(0, 0.25, n).astype(np.float32), 0.04) * (0.4 + 0.6 * np.sin(2 * math.pi * 0.125 * t) ** 2)
    # Distant haunting temple bronze bell once in loop
    bell_t = np.maximum(0, t - 2.0)
    bell = np.where(t >= 2.0, (np.sin(2 * math.pi * 293.66 * bell_t) + 0.45 * np.sin(2 * math.pi * 587.3 * bell_t)) * np.exp(-bell_t * 0.75) * 0.15, 0.0)
    save_wav("amb_occult_night.wav", (drone + wind + bell) * 0.7)


def generate_music_and_radio():
    rng = np.random.default_rng(1615)

    # 1. Nostalgic Southern Vietnamese Pentatonic Melody (Đờn kìm / Đờn tranh vibe — 16s loop)
    # D minor pentatonic / Southern Nam Bộ Oán-like scale: D4, F4, G4, A4, C5, D5
    notes = {
        "D3": 146.83, "A3": 220.00, "C4": 261.63,
        "D4": 293.66, "F4": 349.23, "G4": 392.00, "A4": 440.00, "C5": 523.25, "D5": 587.33
    }
    seq = [
        (0.0, "D4", 1.2), (0.8, "A4", 1.2), (1.6, "G4", 0.9), (2.2, "F4", 1.0),
        (3.0, "D4", 1.4), (4.0, "C4", 1.2), (4.8, "D4", 1.6),
        (6.0, "F4", 1.0), (6.8, "G4", 1.0), (7.6, "A4", 1.4), (8.6, "C5", 1.2),
        (9.4, "D5", 1.6), (10.6, "C5", 0.9), (11.2, "A4", 1.2),
        (12.2, "G4", 1.0), (13.0, "F4", 1.0), (13.8, "A3", 1.2), (14.6, "D4", 1.4),
    ]
    dur = 16.0
    buf = np.zeros(int(SR * dur), dtype=np.float32)
    for start, n_name, ndur in seq:
        pluck = karplus_strong(notes[n_name], ndur, decay=0.9965, amp=0.36, rng=rng)
        idx = int(start * SR)
        end = min(len(buf), idx + len(pluck))
        buf[idx:end] += pluck[:end - idx]
    # Gentle bass drone pulse every 4s
    for b_start, bn in [(0.0, "D3"), (4.0, "A3"), (8.0, "D3"), (12.0, "A3")]:
        bass = karplus_strong(notes[bn], 2.4, decay=0.997, amp=0.22, rng=rng)
        idx = int(b_start * SR)
        end = min(len(buf), idx + len(bass))
        buf[idx:end] += bass[:end - idx]
    save_wav("bgm_mekong_pentatonic.wav", buf * 0.72)

    # 2. Iconic 16:15 AM Radio Broadcast Jingle + Crackling Static (3.6s)
    dur = 3.6
    n = int(SR * dur)
    t = np.linspace(0, dur, n, endpoint=False)
    static = lowpass(rng.normal(0, 0.14, n).astype(np.float32), 0.35)
    # Bright retro broadcast chime arpeggio: G4 -> C5 -> E5 -> G5 -> C6!
    jingle = np.zeros(n, dtype=np.float32)
    chime_notes = [(0.3, 392.0, 0.45), (0.65, 523.25, 0.45), (1.0, 659.25, 0.45), (1.35, 783.99, 0.55), (1.8, 1046.5, 1.3)]
    for st, freq, cdur in chime_notes:
        idx = int(st * SR)
        cn = min(n - idx, int(cdur * SR))
        ct = np.linspace(0, cn / SR, cn)
        tone = (np.sin(2 * math.pi * freq * ct) + 0.35 * np.sin(2 * math.pi * freq * 2 * ct)) * np.exp(-ct * 4.2) * 0.45
        jingle[idx:idx + cn] += tone
    # AM radio bandpass feel (subtle clipping warmth)
    radio = np.tanh((jingle + static) * 1.4) * 0.75
    save_wav("jingle_radio_1615.wav", radio)


def generate_sfx():
    rng = np.random.default_rng(777)

    # Paper slide / ticket grab (0.22s)
    n = int(SR * 0.22)
    t = np.linspace(0, 0.22, n)
    s = lowpass(rng.normal(0, 0.5, n).astype(np.float32), 0.45) * np.sin(math.pi * t / 0.22) ** 1.5
    save_wav("sfx_paper_slide.wav", s * 0.7)

    # Calendar tear (0.28s)
    n = int(SR * 0.28)
    t = np.linspace(0, 0.28, n)
    tear = rng.normal(0, 0.5, n).astype(np.float32) * (0.4 + 0.6 * np.sin(2 * math.pi * 24 * t) ** 2) * np.exp(-t * 7)
    save_wav("sfx_calendar_tear.wav", tear * 0.65)

    # Money / Cash clink (0.3s)
    n = int(SR * 0.30)
    t = np.linspace(0, 0.30, n)
    s = (np.sin(2 * math.pi * 1760 * t) * np.exp(-t * 18) + np.sin(2 * math.pi * 2637 * np.maximum(0, t - 0.05)) * np.where(t > 0.05, np.exp(-(t - 0.05) * 14), 0)) * 0.5
    save_wav("sfx_money_clink.wav", s)

    # Match strike & incense light (0.45s)
    n = int(SR * 0.45)
    t = np.linspace(0, 0.45, n)
    strike = rng.normal(0, 0.45, n).astype(np.float32) * np.exp(-((t - 0.08) ** 2) / 0.002)
    flame = lowpass(rng.normal(0, 0.25, n).astype(np.float32), 0.14) * np.where(t > 0.1, np.exp(-(t - 0.1) * 5.0), 0)
    save_wav("sfx_match_incense.wav", (strike + flame) * 0.8)

    # Drawer open (wood slide, 0.32s)
    n = int(SR * 0.32)
    t = np.linspace(0, 0.32, n)
    s = lowpass(rng.normal(0, 0.45, n).astype(np.float32), 0.12) * np.sin(math.pi * t / 0.32) + np.sin(2 * math.pi * (120 + 60 * t) * t) * 0.12 * np.exp(-t * 6)
    save_wav("sfx_drawer_open.wav", s * 0.8)

    # Drawer SLAM shut (panic hide! 0.25s)
    n = int(SR * 0.25)
    t = np.linspace(0, 0.25, n)
    thud = np.sin(2 * math.pi * (110 * np.exp(-t * 14)) * t) * np.exp(-t * 18) * 0.85
    crack = rng.normal(0, 0.4, n).astype(np.float32) * np.exp(-t * 35)
    save_wav("sfx_drawer_slam.wav", thud + crack)

    # Razor blade scrape on paper (0.35s)
    n = int(SR * 0.35)
    t = np.linspace(0, 0.35, n)
    scrape = (rng.normal(0, 0.35, n).astype(np.float32) - lowpass(rng.normal(0, 0.35, n).astype(np.float32), 0.25)) * np.sin(math.pi * t / 0.35)
    save_wav("sfx_razor_scrape.wav", scrape * 0.75)

    # Police boat siren / whistle alert (1.4s)
    n = int(SR * 1.4)
    t = np.linspace(0, 1.4, n)
    freq = 680 + 260 * np.sin(2 * math.pi * 2.2 * t)
    phase = 2 * math.pi * np.cumsum(freq) / SR
    siren = np.tanh(np.sin(phase) * 1.8) * 0.45 * np.minimum(1.0, t * 8) * np.minimum(1.0, (1.4 - t) * 6)
    save_wav("sfx_police_siren.wav", siren)

    # Stamp / Reject thud (0.2s)
    n = int(SR * 0.20)
    t = np.linspace(0, 0.20, n)
    s = np.sin(2 * math.pi * 95 * np.exp(-t * 10) * t) * np.exp(-t * 22) * 0.75
    save_wav("sfx_stamp_reject.wav", s)

    # Win / Lucky chime (0.75s)
    n = int(SR * 0.75)
    t = np.linspace(0, 0.75, n)
    s = np.zeros(n, dtype=np.float32)
    for st, f in [(0.0, 587.33), (0.12, 783.99), (0.24, 1174.66)]:
        idx = int(st * SR)
        dt = np.linspace(0, (n - idx) / SR, n - idx)
        s[idx:] += np.sin(2 * math.pi * f * dt) * np.exp(-dt * 6.5) * 0.4
    save_wav("sfx_win_chime.wav", s)

    # Lose / Debt thud (0.65s)
    n = int(SR * 0.65)
    t = np.linspace(0, 0.65, n)
    s = (np.sin(2 * math.pi * 220 * np.exp(-t * 2.2) * t) + 0.4 * np.sin(2 * math.pi * 165 * t)) * np.exp(-t * 4.5) * 0.5
    save_wav("sfx_lose_thud.wav", s)

    # Ghost / Occult chime whisper (1.1s)
    n = int(SR * 1.1)
    t = np.linspace(0, 1.1, n)
    whisper = lowpass(rng.normal(0, 0.3, n).astype(np.float32), 0.18) * np.sin(math.pi * t / 1.1) ** 2
    eerie = np.sin(2 * math.pi * (440 + 18 * np.sin(2 * math.pi * 5 * t)) * t) * np.exp(-t * 2.5) * 0.25
    save_wav("sfx_ghost_whisper.wav", whisper + eerie)

    # Crisp UI click (0.06s)
    n = int(SR * 0.06)
    t = np.linspace(0, 0.06, n)
    s = np.sin(2 * math.pi * 920 * t) * np.exp(-t * 90) * 0.45
    save_wav("sfx_ui_click.wav", s)


if __name__ == "__main__":
    generate_ambient()
    generate_music_and_radio()
    generate_sfx()
    print(f"Generated {len(os.listdir(OUT))} WAV audio files in {OUT}!")
