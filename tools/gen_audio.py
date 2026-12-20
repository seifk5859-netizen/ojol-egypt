#!/usr/bin/env python3
"""Procedural sound effects for دليفري مصر — numpy synthesis, no samples.

Output: Assets/Art/Audio/*.wav, 44.1 kHz, 16-bit mono, peak-normalized.
Loops (engine, city ambience) are built from integer-cycle components /
periodic spectral noise so they loop seamlessly in Unity (AudioSource.loop).
Re-run any time:  python3 tools/gen_audio.py
"""
import os
import wave
import numpy as np

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Assets", "Art", "Audio")
os.makedirs(OUT, exist_ok=True)
SR = 44100
rng = np.random.default_rng(1407)


def save(name, x, peak=0.89):
    x = np.asarray(x, dtype=np.float64)
    x = x - np.mean(x)  # kill DC
    m = np.max(np.abs(x)) or 1.0
    x = x / m * peak
    pcm = (np.clip(x, -1, 1) * 32767).astype("<i2")
    with wave.open(os.path.join(OUT, name), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())
    print(f"wrote {name}  {len(x)/SR:.2f}s  peak {peak}")


def t_axis(dur):
    return np.arange(int(SR * dur)) / SR


def env_decay(t, tau):
    return np.exp(-t / tau)


def periodic_noise(dur, lo_hz, hi_hz, rolloff=1.0):
    """Noise whose spectrum sits on integer cycles of the loop -> seamless."""
    n = int(SR * dur)
    freqs = np.fft.rfftfreq(n, 1 / SR)
    mag = np.zeros_like(freqs)
    band = (freqs >= lo_hz) & (freqs <= hi_hz)
    mag[band] = (freqs[band] / max(lo_hz, 1.0)) ** (-rolloff)
    phase = rng.uniform(0, 2 * np.pi, len(freqs))
    x = np.fft.irfft(mag * np.exp(1j * phase), n)
    return x / (np.max(np.abs(x)) or 1.0)


def tone(freq, dur, harmonics=((1, 1.0),), tau=None, attack=0.005):
    t = t_axis(dur)
    x = sum(a * np.sin(2 * np.pi * freq * h * t) for h, a in harmonics)
    e = np.minimum(1.0, t / attack)
    if tau:
        e = e * env_decay(t, tau)
    # short fade-out to avoid clicks
    fade = int(SR * 0.01)
    e[-fade:] *= np.linspace(1, 0, fade)
    return x * e


# ---------------------------------------------------------------- engine loop
def engine_loop():
    """Small Chinese-bike idle putt-putt. 2 s, firing rate 30 Hz (integer
    cycles in the loop) so pitch/looping in Unity stays clean."""
    dur, f0 = 2.0, 60.0            # 120 crank cycles in 2 s; 4-stroke putt = f0/2
    t = t_axis(dur)
    x = np.zeros_like(t)
    for h in range(1, 28):         # saw-ish harmonic stack, lowpassed by 1/h^1.3
        x += np.sin(2 * np.pi * f0 * h * t + 0.3 * h) / h ** 1.3
    putt = 0.6 + 0.4 * np.cos(2 * np.pi * (f0 / 2) * t) ** 2   # smooth AM at 30 Hz
    x = x * putt
    x += 0.35 * periodic_noise(dur, 300, 2600, rolloff=0.8) * putt   # exhaust rasp
    x += 0.5 * np.sin(2 * np.pi * f0 * t)                            # fundamental weight
    save("engine_loop.wav", x, peak=0.8)


# ---------------------------------------------------------------- one-shots
def horn():
    """Two-tone bike horn, short double-beep feel in one clip."""
    dur = 0.65
    t = t_axis(dur)
    x = (np.sin(2 * np.pi * 392 * t) + 0.8 * np.sin(2 * np.pi * 494 * t)
         + 0.35 * np.sin(2 * np.pi * 784 * t) + 0.25 * np.sin(2 * np.pi * 988 * t))
    x = np.tanh(1.6 * x)                                    # buzzy reed saturation
    gate = np.ones_like(t)
    gate[(t > 0.26) & (t < 0.34)] = 0.0                     # gap between beeps
    # smooth gate edges (5 ms)
    k = int(SR * 0.005)
    gate = np.convolve(gate, np.ones(k) / k, mode="same")
    env = np.minimum(1, t / 0.008) * np.minimum(1, (dur - t) / 0.03)
    save("horn.wav", x * gate * env)


def pickup_chime():
    x = np.zeros(int(SR * 0.7))
    for start, f in [(0.0, 880.0), (0.13, 1318.5)]:         # A5 -> E6 ding-dong
        seg = tone(f, 0.55, harmonics=((1, 1.0), (2, 0.35), (3, 0.12)), tau=0.16)
        i = int(start * SR)
        x[i:i + len(seg)] += seg[:len(x) - i]
    save("pickup_chime.wav", x)


def delivery_success():
    x = np.zeros(int(SR * 1.15))
    notes = [523.25, 659.25, 783.99, 1046.5]                # C5 E5 G5 C6
    for i, f in enumerate(notes):
        seg = tone(f, 0.8, harmonics=((1, 1.0), (2, 0.3), (3, 0.08)), tau=0.28)
        j = int(i * 0.12 * SR)
        x[j:j + len(seg)] += seg[:len(x) - j]
    save("delivery_success.wav", x)


def cash():
    """Coin cha-ching: two metallic strikes with inharmonic partials."""
    x = np.zeros(int(SR * 0.75))
    for start, base in [(0.0, 2093.0), (0.16, 2637.0)]:
        seg_t = t_axis(0.5)
        seg = sum(a * np.sin(2 * np.pi * base * r * seg_t)
                  for r, a in [(1.0, 1.0), (1.34, 0.6), (1.98, 0.45), (2.76, 0.3), (3.9, 0.18)])
        seg *= env_decay(seg_t, 0.09)
        noise = rng.standard_normal(len(seg_t)) * env_decay(seg_t, 0.012) * 0.7
        seg = seg + noise
        i = int(start * SR)
        x[i:i + len(seg)] += seg[:len(x) - i]
    save("cash.wav", x)


def ui_click():
    t = t_axis(0.09)
    x = np.sin(2 * np.pi * (1400 - 5000 * t) * t) * env_decay(t, 0.018)  # pitch-drop tick
    x += 0.4 * rng.standard_normal(len(t)) * env_decay(t, 0.006)
    save("ui_click.wav", x, peak=0.7)


# ---------------------------------------------------------------- city ambience
def ambient_city_loop():
    """8 s seamless shaabi street bed: traffic rumble, crowd murmur band,
    two distant horn blips and a couple of bird chirps placed fully inside
    the loop so the seam stays clean."""
    dur = 8.0
    t = t_axis(dur)
    rumble = periodic_noise(dur, 40, 320, rolloff=1.2)
    swell = 0.75 + 0.25 * np.cos(2 * np.pi * 2 * t / dur) ** 2      # 2 swells / loop
    murmur = periodic_noise(dur, 500, 2400, rolloff=0.7)
    murmur *= 0.7 + 0.3 * np.cos(2 * np.pi * 3 * t / dur + 1.0) ** 2
    x = 0.85 * rumble * swell + 0.30 * murmur
    # distant horns (soft, lowpassed by using few harmonics)
    for start, f in [(1.7, 370.0), (5.4, 440.0)]:
        seg_t = t_axis(0.35)
        seg = (np.sin(2 * np.pi * f * seg_t) + 0.6 * np.sin(2 * np.pi * f * 1.26 * seg_t))
        seg *= np.sin(np.pi * seg_t / 0.35) ** 2 * 0.16
        i = int(start * SR)
        x[i:i + len(seg)] += seg
    # bird chirps
    for start, f0 in [(2.9, 3200.0), (3.15, 3600.0), (6.6, 3000.0)]:
        seg_t = t_axis(0.16)
        chirp = np.sin(2 * np.pi * (f0 + 900 * np.sin(2 * np.pi * 22 * seg_t)) * seg_t)
        chirp *= np.sin(np.pi * seg_t / 0.16) ** 2 * 0.05
        i = int(start * SR)
        x[i:i + len(chirp)] += chirp
    save("ambient_city_loop.wav", x, peak=0.65)


# ---------------------------------------------------------------- phase 7C
def horn_car():
    """Lower dual-tone car/truck horn, single firm blast (traffic, spatial)."""
    dur = 0.55
    t = t_axis(dur)
    x = (np.sin(2 * np.pi * 370 * t) + 0.85 * np.sin(2 * np.pi * 466 * t)
         + 0.3 * np.sin(2 * np.pi * 740 * t) + 0.2 * np.sin(2 * np.pi * 932 * t))
    x = np.tanh(1.4 * x)
    env = np.minimum(1, t / 0.012) * np.minimum(1, (dur - t) / 0.05)
    save("horn_car.wav", x * env)


def horn_tuktuk():
    """Thin high beep-beep for tuk-tuks / microbuses (traffic, spatial)."""
    dur = 0.5
    t = t_axis(dur)
    x = np.sin(2 * np.pi * 880 * t) + 0.4 * np.sin(2 * np.pi * 1760 * t)
    x = np.tanh(1.2 * x)
    gate = np.ones_like(t)
    gate[(t > 0.18) & (t < 0.27)] = 0.0
    k = int(SR * 0.005)
    gate = np.convolve(gate, np.ones(k) / k, mode="same")
    env = np.minimum(1, t / 0.008) * np.minimum(1, (dur - t) / 0.03)
    save("horn_tuktuk.wav", x * gate * env)


def ui_accept():
    """Two rising notes: job accepted / purchase OK."""
    x = np.zeros(int(SR * 0.45))
    for start, f in [(0.0, 659.25), (0.09, 987.77)]:        # E5 -> B5
        seg = tone(f, 0.35, harmonics=((1, 1.0), (2, 0.25)), tau=0.12)
        i = int(start * SR)
        x[i:i + len(seg)] += seg[:len(x) - i]
    save("ui_accept.wav", x, peak=0.7)


def ui_decline():
    """Soft falling buzz: can't afford / declined / error (never harsh)."""
    dur = 0.32
    t = t_axis(dur)
    f = 320 - 140 * t / dur
    x = np.sin(2 * np.pi * np.cumsum(f) / SR) + 0.3 * np.sin(4 * np.pi * np.cumsum(f) / SR)
    env = np.minimum(1, t / 0.01) * env_decay(t, 0.14)
    save("ui_decline.wav", x * env, peak=0.55)


def offer_ping():
    """Phone notification ding for a fresh job offer."""
    x = np.zeros(int(SR * 0.6))
    for start, f in [(0.0, 1567.98), (0.11, 2093.0)]:       # G6 -> C7
        seg = tone(f, 0.45, harmonics=((1, 1.0), (2, 0.18)), tau=0.1)
        i = int(start * SR)
        x[i:i + len(seg)] += seg[:len(x) - i]
    save("offer_ping.wav", x, peak=0.6)


def market_ambience_loop():
    """10 s seamless market-street bed: denser crowd murmur than the city loop,
    crate/bottle clatter, a distant vendor-call-like melodic chirp (abstract,
    no voice), scale pans and a far horn. Crossfaded in near the market column
    by AudioManager's ambience zones."""
    dur = 10.0
    t = t_axis(dur)
    murmur = periodic_noise(dur, 400, 2600, rolloff=0.55)
    murmur *= 0.65 + 0.35 * np.cos(2 * np.pi * 4 * t / dur + 0.7) ** 2
    low = periodic_noise(dur, 60, 300, rolloff=1.1)
    x = 0.55 * murmur + 0.35 * low
    # clatter: short filtered noise taps at irregular (but loop-safe) times
    for start in [0.7, 1.9, 3.3, 4.6, 6.1, 7.4, 8.8]:
        seg_t = t_axis(0.09)
        seg = rng.standard_normal(len(seg_t)) * env_decay(seg_t, 0.02)
        # crude bandpass via differencing
        seg = np.diff(np.concatenate([[0.0], seg]))
        i = int(start * SR)
        x[i:i + len(seg)] += 0.22 * seg[:len(x) - i]
    # abstract vendor chirps: two-note falling calls, soft and distant
    for start, f0 in [(2.4, 740.0), (5.8, 660.0), (8.1, 784.0)]:
        for j, f in enumerate([f0, f0 * 0.84]):
            seg_t = t_axis(0.28)
            seg = np.sin(2 * np.pi * f * seg_t) + 0.25 * np.sin(4 * np.pi * f * seg_t)
            seg *= np.sin(np.pi * seg_t / 0.28) ** 2 * 0.07
            i = int((start + j * 0.3) * SR)
            x[i:i + len(seg)] += seg[:len(x) - i]
    # one far horn
    seg_t = t_axis(0.4)
    seg = (np.sin(2 * np.pi * 392 * seg_t) + 0.6 * np.sin(2 * np.pi * 494 * seg_t))
    seg *= np.sin(np.pi * seg_t / 0.4) ** 2 * 0.1
    i = int(4.1 * SR)
    x[i:i + len(seg)] += seg
    save("market_ambience_loop.wav", x, peak=0.6)


if __name__ == "__main__":
    engine_loop()
    horn()
    pickup_chime()
    delivery_success()
    cash()
    ui_click()
    ambient_city_loop()
    horn_car()
    horn_tuktuk()
    ui_accept()
    ui_decline()
    offer_ping()
    market_ambience_loop()
    print("done ->", OUT)
