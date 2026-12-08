#!/usr/bin/env python3
"""
Procedural Game Audio Generator for Project Tram Chanh.

Synthesizes 10 clean, pleasant 44.1 kHz 16-bit mono WAV files into
Assets/TramChanh/Resources/Audio/ using only the Python standard library.

Existing files (sfx_ready.wav, sfx_served.wav, sfx_failed.wav, AM_TramChanh.mixer)
are never modified or overwritten.
"""

import math
import os
import random
import struct
import wave

SAMPLE_RATE = 44100
CHANNELS = 1
SAMPWIDTH = 2
MAX_PEAK = 0.72  # Strictly <= 0.78 headroom limit

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, "..", ".."))
OUTPUT_DIR = os.path.join(PROJECT_ROOT, "Assets", "TramChanh", "Resources", "Audio")


class Biquad:
    """Direct Form II Transposed biquad filter (Audio EQ Cookbook)."""

    def __init__(self, b0, b1, b2, a1, a2):
        self.b0 = b0
        self.b1 = b1
        self.b2 = b2
        self.a1 = a1
        self.a2 = a2
        self.z1 = 0.0
        self.z2 = 0.0

    @classmethod
    def lowpass(cls, freq, q=0.7071, sr=SAMPLE_RATE):
        w0 = 2.0 * math.pi * min(freq, 0.45 * sr) / sr
        cw = math.cos(w0)
        sw = math.sin(w0)
        alpha = sw / (2.0 * q)
        a0 = 1.0 + alpha
        return cls(
            (1.0 - cw) * 0.5 / a0,
            (1.0 - cw) / a0,
            (1.0 - cw) * 0.5 / a0,
            (-2.0 * cw) / a0,
            (1.0 - alpha) / a0,
        )

    @classmethod
    def highpass(cls, freq, q=0.7071, sr=SAMPLE_RATE):
        w0 = 2.0 * math.pi * min(freq, 0.45 * sr) / sr
        cw = math.cos(w0)
        sw = math.sin(w0)
        alpha = sw / (2.0 * q)
        a0 = 1.0 + alpha
        return cls(
            (1.0 + cw) * 0.5 / a0,
            -(1.0 + cw) / a0,
            (1.0 + cw) * 0.5 / a0,
            (-2.0 * cw) / a0,
            (1.0 - alpha) / a0,
        )

    @classmethod
    def bandpass(cls, freq, q=1.0, sr=SAMPLE_RATE):
        w0 = 2.0 * math.pi * min(freq, 0.45 * sr) / sr
        cw = math.cos(w0)
        sw = math.sin(w0)
        alpha = sw / (2.0 * q)
        a0 = 1.0 + alpha
        return cls(
            alpha / a0,
            0.0,
            -alpha / a0,
            (-2.0 * cw) / a0,
            (1.0 - alpha) / a0,
        )

    def step(self, x):
        y = self.b0 * x + self.z1
        self.z1 = self.b1 * x - self.a1 * y + self.z2
        self.z2 = self.b2 * x - self.a2 * y
        return y

    def process(self, buf):
        b0, b1, b2, a1, a2 = self.b0, self.b1, self.b2, self.a1, self.a2
        z1, z2 = self.z1, self.z2
        out = [0.0] * len(buf)
        for i, x in enumerate(buf):
            y = b0 * x + z1
            z1 = b1 * x - a1 * y + z2
            z2 = b2 * x - a2 * y
            out[i] = y
        self.z1, self.z2 = z1, z2
        return out


def remove_dc(buf):
    if not buf:
        return buf
    mean = sum(buf) / len(buf)
    if abs(mean) < 1e-12:
        return buf
    return [x - mean for x in buf]


def apply_fade(buf, fade_in_sec=0.003, fade_out_sec=0.03):
    n = len(buf)
    fi = min(int(fade_in_sec * SAMPLE_RATE), n // 3)
    fo = min(int(fade_out_sec * SAMPLE_RATE), n // 2)
    out = list(buf)
    for i in range(fi):
        g = 0.5 * (1.0 - math.cos(math.pi * i / max(1, fi)))
        out[i] *= g
    for i in range(fo):
        idx = n - 1 - i
        g = 0.5 * (1.0 - math.cos(math.pi * i / max(1, fo)))
        out[idx] *= g
    if n > 0:
        out[0] = 0.0
        out[-1] = 0.0
    return out


def crossfade_loop(buf_extended, loop_len, xfade_len):
    """
    Create a seamless loop of length `loop_len` from `buf_extended` (len >= loop_len + xfade_len)
    using equal-power sin/cos crossfade of the tail into the head, then circularly rotate to
    the cleanest upward zero-crossing so loop boundary [N-1 -> 0] is click-free and crosses zero.
    """
    out = list(buf_extended[:loop_len])
    for i in range(xfade_len):
        t = i / float(xfade_len)
        w_in = math.sin(0.5 * math.pi * t)
        w_out = math.cos(0.5 * math.pi * t)
        out[i] = out[i] * w_in + buf_extended[loop_len + i] * w_out

    out = remove_dc(out)

    # Find an upward zero-crossing with smallest residual magnitude near 0
    best_idx = 0
    best_score = float("inf")
    for i in range(loop_len):
        prev_v = out[(i - 1) % loop_len]
        curr_v = out[i]
        if prev_v <= 0.0 <= curr_v:
            score = abs(curr_v) + abs(prev_v)
            if score < best_score:
                best_score = score
                best_idx = i

    if best_idx != 0:
        out = out[best_idx:] + out[:best_idx]

    # Nudge the exact boundary sample pair onto clean zero-crossing without altering audio
    if len(out) >= 2:
        out[0] = 0.0
    return out


def normalize_peak(buf, target_peak):
    peak = max((abs(x) for x in buf), default=0.0)
    if peak <= 1e-12:
        return buf
    scale = min(target_peak, MAX_PEAK) / peak
    return [x * scale for x in buf]


def write_wav(filename, samples):
    os.makedirs(OUTPUT_DIR, exist_ok=True)
    path = os.path.join(OUTPUT_DIR, filename)
    pcm = bytearray(len(samples) * 2)
    pack_into = struct.pack_into
    for i, s in enumerate(samples):
        v = int(round(s * 32767.0))
        if v > 32767:
            v = 32767
        elif v < -32767:
            v = -32767
        pack_into("<h", pcm, i * 2, v)
    with wave.open(path, "wb") as wf:
        wf.setnchannels(CHANNELS)
        wf.setsampwidth(SAMPWIDTH)
        wf.setframerate(SAMPLE_RATE)
        wf.writeframes(bytes(pcm))
    return path


def white_noise(rng, n):
    return [rng.uniform(-1.0, 1.0) for _ in range(n)]


def add_tone_burst(buf, start_sec, freqs_amps_decays, attack_sec=0.003, dur_sec=None):
    """Additive modal chime/bell/note helper."""
    n = len(buf)
    start_idx = int(start_sec * SAMPLE_RATE)
    attack_n = max(1, int(attack_sec * SAMPLE_RATE))
    if dur_sec is None:
        end_idx = n
    else:
        end_idx = min(n, start_idx + int(dur_sec * SAMPLE_RATE))

    for freq, amp, decay in freqs_amps_decays:
        w = 2.0 * math.pi * freq / SAMPLE_RATE
        for idx in range(max(0, start_idx), end_idx):
            dt = (idx - start_idx) / float(SAMPLE_RATE)
            env = math.exp(-dt / decay)
            if idx - start_idx < attack_n:
                env *= 0.5 * (1.0 - math.cos(math.pi * (idx - start_idx) / attack_n))
            buf[idx] += amp * env * math.sin(w * (idx - start_idx))


# ---------------------------------------------------------------------------
# 1. amb_street_night.wav (10.0s seamless loop)
# ---------------------------------------------------------------------------
def gen_amb_street_night():
    rng = random.Random(1001)
    dur = 10.0
    xfade_sec = 1.0
    n_loop = int(round(dur * SAMPLE_RATE))
    n_xfade = int(round(xfade_sec * SAMPLE_RATE))
    n_ext = n_loop + n_xfade

    # Bed A: Filtered wind breeze + distant warm city air murmur
    raw_wind = white_noise(rng, n_ext)
    # Warm up the filters first on a 1s warmup block so filter transient settles
    warmup = white_noise(rng, SAMPLE_RATE)
    lp1 = Biquad.lowpass(520.0, 0.7)
    lp2 = Biquad.lowpass(360.0, 0.7)
    hp1 = Biquad.highpass(65.0, 0.7)
    lp2.process(lp1.process(hp1.process(warmup)))
    wind = lp2.process(lp1.process(hp1.process(raw_wind)))

    # Mid-band soft rustle / distant traffic air
    raw_air = white_noise(rng, n_ext)
    bp_air = Biquad.bandpass(780.0, 1.1)
    bp_air.process(white_noise(rng, SAMPLE_RATE))
    air = bp_air.process(raw_air)

    # Combine wind + city murmur with periodic breeze swells (exact integer cycles in 10.0s)
    breeze_ext = [0.0] * n_ext
    for i in range(n_ext):
        t = i / float(SAMPLE_RATE)
        swell = 0.68 + 0.22 * math.sin(2.0 * math.pi * 0.1 * t) + 0.10 * math.sin(2.0 * math.pi * 0.3 * t + 0.9)
        air_mod = 0.65 + 0.35 * math.sin(2.0 * math.pi * 0.2 * t + 1.7)
        breeze_ext[i] = 1.85 * wind[i] * swell + 0.38 * air[i] * air_mod

    # Distant soft night crickets (placed inside [0.6s, 9.2s] so they never get cut by crossfade)
    crickets_ext = [0.0] * n_ext
    chirp_times = [0.85, 2.25, 3.60, 5.15, 6.50, 7.95]
    for idx_c, ct in enumerate(chirp_times):
        base_freq = 4120.0 + (idx_c % 2) * 140.0
        # 4 quick soft pulses per chirp
        for p in range(4):
            pt = ct + p * 0.042
            p_start = int(pt * SAMPLE_RATE)
            p_len = int(0.026 * SAMPLE_RATE)
            for k in range(p_len):
                pos = p_start + k
                if pos >= n_ext:
                    break
                lt = k / float(SAMPLE_RATE)
                win = math.sin(math.pi * k / p_len) ** 1.5
                sig = math.sin(2.0 * math.pi * base_freq * lt) + 0.15 * math.sin(2.0 * math.pi * base_freq * 2.0 * lt)
                crickets_ext[pos] += 0.042 * win * sig

    # Crossfade noise/cricket layers seamlessly into loop length
    loop_noise = crossfade_loop([breeze_ext[i] + crickets_ext[i] for i in range(n_ext)], n_loop, n_xfade)

    # Bed B: Warm low urban night drone (exact integer cycles in 10.0s -> phase-continuous wrap!)
    # Frequencies: 55 Hz (550 cyc), 82.5 Hz (825 cyc), 110 Hz (1100 cyc), 165 Hz (1650 cyc)
    drone = [0.0] * n_loop
    for i in range(n_loop):
        t = i / float(SAMPLE_RATE)
        lfo1 = 0.85 + 0.15 * math.sin(2.0 * math.pi * 0.1 * t)
        lfo2 = 0.82 + 0.18 * math.cos(2.0 * math.pi * 0.2 * t)
        v = (
            0.14 * math.sin(2.0 * math.pi * 55.0 * t) * lfo1
            + 0.08 * math.sin(2.0 * math.pi * 82.5 * t + 0.4) * lfo2
            + 0.06 * math.sin(2.0 * math.pi * 110.0 * t + 1.1) * lfo1
            + 0.025 * math.sin(2.0 * math.pi * 165.0 * t + 0.2) * lfo2
        )
        drone[i] = v

    # Merge and align to clean zero crossing
    combined_ext = [0.0] * n_ext
    for i in range(n_ext):
        combined_ext[i] = breeze_ext[i] + crickets_ext[i] + drone[i % n_loop]
    buf = crossfade_loop(combined_ext, n_loop, n_xfade)
    buf = normalize_peak(buf, 0.46)
    return write_wav("amb_street_night.wav", buf)


# ---------------------------------------------------------------------------
# 2. sfx_order_received.wav (0.35s: warm crisp two-note wooden/paper chime)
# ---------------------------------------------------------------------------
def gen_sfx_order_received():
    rng = random.Random(1002)
    dur = 0.35
    n = int(round(dur * SAMPLE_RATE))
    buf = [0.0] * n

    # Warm marimba/wooden chime two-note interval: G5 -> B5
    add_tone_burst(
        buf,
        0.006,
        [(783.99, 0.55, 0.11), (1567.98, 0.18, 0.05), (2351.97, 0.06, 0.025)],
        attack_sec=0.0025,
    )
    add_tone_burst(
        buf,
        0.105,
        [(987.77, 0.62, 0.14), (1975.53, 0.20, 0.06), (2963.30, 0.07, 0.03)],
        attack_sec=0.0025,
    )

    # Crisp paper/wood transient ticks at each note onset
    tick_noise = Biquad.bandpass(2600.0, 1.8).process(white_noise(rng, n))
    for onset in (0.006, 0.105):
        s_idx = int(onset * SAMPLE_RATE)
        t_len = int(0.016 * SAMPLE_RATE)
        for k in range(t_len):
            if s_idx + k < n:
                env = math.exp(-(k / float(SAMPLE_RATE)) / 0.0035)
                buf[s_idx + k] += 0.32 * env * tick_noise[s_idx + k]

    buf = remove_dc(buf)
    buf = apply_fade(buf, 0.002, 0.045)
    buf = normalize_peak(buf, 0.62)
    return write_wav("sfx_order_received.wav", buf)


# ---------------------------------------------------------------------------
# 3. sfx_grill_sizzle.wav (4.0s seamless loop)
# ---------------------------------------------------------------------------
def gen_sfx_grill_sizzle():
    rng = random.Random(1003)
    dur = 4.0
    xfade_sec = 0.40
    n_loop = int(round(dur * SAMPLE_RATE))
    n_xfade = int(round(xfade_sec * SAMPLE_RATE))
    n_ext = n_loop + n_xfade

    # Warm sizzle bed: high-passed (>1.1 kHz) & gently low-passed (<9 kHz)
    warmup = white_noise(rng, SAMPLE_RATE // 2)
    hp = Biquad.highpass(1150.0, 0.707)
    lp = Biquad.lowpass(8800.0, 0.707)
    lp.process(hp.process(warmup))
    sizzle_bed = lp.process(hp.process(white_noise(rng, n_ext)))

    # Warm pan heat body (~480 Hz soft bandpass)
    bp_warm = Biquad.bandpass(480.0, 0.9)
    bp_warm.process(white_noise(rng, SAMPLE_RATE // 2))
    pan_warmth = bp_warm.process(white_noise(rng, n_ext))

    # Sparse batter oil crackles & micro-pops
    crackles = [0.0] * n_ext
    n_pops = 420
    for _ in range(n_pops):
        pos = rng.randint(0, n_ext - 1)
        amp = rng.uniform(0.25, 1.0) ** 1.6
        freq = rng.uniform(2100.0, 6200.0)
        decay = rng.uniform(0.0018, 0.0065)
        pop_len = int(decay * 5.0 * SAMPLE_RATE)
        w = 2.0 * math.pi * freq / SAMPLE_RATE
        for k in range(pop_len):
            idx = pos + k
            if idx >= n_ext:
                break
            dt = k / float(SAMPLE_RATE)
            env = math.exp(-dt / decay)
            crackles[idx] += 0.42 * amp * env * (0.65 * math.sin(w * k) + 0.35 * rng.uniform(-1.0, 1.0))

    ext = [0.0] * n_ext
    for i in range(n_ext):
        t = i / float(SAMPLE_RATE)
        mod = 0.88 + 0.12 * math.sin(2.0 * math.pi * 0.5 * t)
        ext[i] = (0.58 * sizzle_bed[i] + 0.24 * pan_warmth[i] + 0.75 * crackles[i]) * mod

    buf = crossfade_loop(ext, n_loop, n_xfade)
    buf = normalize_peak(buf, 0.55)
    return write_wav("sfx_grill_sizzle.wav", buf)


# ---------------------------------------------------------------------------
# 4. sfx_cake_flip.wav (0.30s: soft metallic spatula flick + short sizzle burst)
# ---------------------------------------------------------------------------
def gen_sfx_cake_flip():
    rng = random.Random(1004)
    dur = 0.30
    n = int(round(dur * SAMPLE_RATE))
    buf = [0.0] * n

    # Soft metallic spatula flick
    add_tone_burst(
        buf,
        0.008,
        [(1340.0, 0.28, 0.032), (2210.0, 0.20, 0.024), (3480.0, 0.10, 0.016)],
        attack_sec=0.0015,
    )
    flick_noise = Biquad.bandpass(1900.0, 1.4).process(white_noise(rng, n))
    for k in range(int(0.025 * SAMPLE_RATE)):
        idx = int(0.008 * SAMPLE_RATE) + k
        if idx < n:
            env = math.exp(-(k / float(SAMPLE_RATE)) / 0.006)
            buf[idx] += 0.35 * env * flick_noise[idx]

    # Short sizzle burst as flipped cake lands on hot grill (~0.055s -> 0.29s)
    sizzle = Biquad.lowpass(8200.0, 0.7).process(
        Biquad.highpass(1300.0, 0.7).process(white_noise(rng, n))
    )
    burst_start = int(0.050 * SAMPLE_RATE)
    for idx in range(burst_start, n):
        dt = (idx - burst_start) / float(SAMPLE_RATE)
        # Quick rise, smooth sizzle tail
        rise = 1.0 - math.exp(-dt / 0.014)
        decay = math.exp(-dt / 0.085)
        buf[idx] += 0.42 * rise * decay * sizzle[idx]

    # A few tiny oil pops during the landing sizzle
    for pt in (0.065, 0.088, 0.115, 0.145, 0.180):
        p_idx = int(pt * SAMPLE_RATE)
        f = rng.uniform(2600.0, 5200.0)
        for k in range(int(0.015 * SAMPLE_RATE)):
            if p_idx + k < n:
                dt = k / float(SAMPLE_RATE)
                buf[p_idx + k] += 0.18 * math.exp(-dt / 0.003) * math.sin(2.0 * math.pi * f * dt)

    buf = remove_dc(buf)
    buf = apply_fade(buf, 0.002, 0.035)
    buf = normalize_peak(buf, 0.62)
    return write_wav("sfx_cake_flip.wav", buf)


# ---------------------------------------------------------------------------
# 5. sfx_pour.wav (0.55s: liquid pouring filtered noise + rising water bubbles)
# ---------------------------------------------------------------------------
def gen_sfx_pour():
    rng = random.Random(1005)
    dur = 0.55
    n = int(round(dur * SAMPLE_RATE))
    buf = [0.0] * n

    # Sweeping liquid stream (blend of lower warm body + rising resonant band as cup fills)
    noise_src = white_noise(rng, n)
    low_stream = Biquad.bandpass(680.0, 1.1).process(noise_src)
    high_stream = Biquad.bandpass(1550.0, 1.3).process(white_noise(rng, n))

    for i in range(n):
        frac = i / float(n - 1)
        # Envelope rises smoothly and tapers at the end of pour
        env = math.sin(math.pi * frac) ** 0.55
        # Shift spectral weight upward as liquid level rises
        buf[i] += env * (0.42 * (1.0 - 0.55 * frac) * low_stream[i] + 0.48 * (0.35 + 0.65 * frac) * high_stream[i])

    # Rising resonant water bubble chirps (Minnaert upward glissando)
    n_bubbles = 17
    for b in range(n_bubbles):
        frac = b / float(n_bubbles - 1)
        t_start = 0.03 + frac * 0.42 + rng.uniform(-0.012, 0.012)
        t_start = max(0.01, min(dur - 0.05, t_start))
        s_idx = int(t_start * SAMPLE_RATE)
        b_dur = rng.uniform(0.018, 0.032)
        b_len = int(b_dur * SAMPLE_RATE)
        f0 = 420.0 + frac * 880.0 + rng.uniform(-60.0, 80.0)
        f1 = f0 * rng.uniform(1.38, 1.65)
        amp = rng.uniform(0.18, 0.34)
        phase = 0.0
        for k in range(b_len):
            idx = s_idx + k
            if idx >= n:
                break
            u = k / float(max(1, b_len - 1))
            freq = f0 * ((f1 / f0) ** u)
            phase += 2.0 * math.pi * freq / SAMPLE_RATE
            win = math.sin(math.pi * u) ** 0.8 * math.exp(-2.2 * u)
            buf[idx] += amp * win * math.sin(phase)

    buf = remove_dc(buf)
    buf = apply_fade(buf, 0.012, 0.055)
    buf = normalize_peak(buf, 0.62)
    return write_wav("sfx_pour.wav", buf)


# ---------------------------------------------------------------------------
# 6. sfx_ice.wav (0.40s: 3-4 crisp high resonant ice-cube clinks into cup)
# ---------------------------------------------------------------------------
def gen_sfx_ice():
    rng = random.Random(1006)
    dur = 0.40
    n = int(round(dur * SAMPLE_RATE))
    buf = [0.0] * n

    clink_specs = [
        (0.015, 1.00, [2650.0, 3920.0, 5280.0]),
        (0.095, 0.85, [2940.0, 4310.0, 5690.0]),
        (0.190, 0.72, [2480.0, 3690.0, 4960.0]),
        (0.275, 0.58, [3150.0, 4580.0, 5920.0]),
    ]

    click_noise = Biquad.highpass(2200.0, 0.8).process(white_noise(rng, n))

    for t_on, gain, modes in clink_specs:
        # Crystalline high-Q ice/glass resonance
        partials = [
            (modes[0], 0.42 * gain, 0.048),
            (modes[1], 0.34 * gain, 0.036),
            (modes[2], 0.22 * gain, 0.025),
            (modes[0] * 0.48, 0.14 * gain, 0.022),  # subtle cup body resonance
        ]
        add_tone_burst(buf, t_on, partials, attack_sec=0.0008)

        # Sharp transient impact click
        s_idx = int(t_on * SAMPLE_RATE)
        for k in range(int(0.012 * SAMPLE_RATE)):
            if s_idx + k < n:
                dt = k / float(SAMPLE_RATE)
                buf[s_idx + k] += 0.32 * gain * math.exp(-dt / 0.0022) * click_noise[s_idx + k]

    buf = remove_dc(buf)
    buf = apply_fade(buf, 0.002, 0.040)
    buf = normalize_peak(buf, 0.65)
    return write_wav("sfx_ice.wav", buf)


# ---------------------------------------------------------------------------
# 7. sfx_wrong_action.wav (0.28s: soft low muted double wooden thud)
# ---------------------------------------------------------------------------
def gen_sfx_wrong_action():
    rng = random.Random(1007)
    dur = 0.28
    n = int(round(dur * SAMPLE_RATE))
    buf = [0.0] * n

    thud_noise = Biquad.lowpass(520.0, 0.8).process(white_noise(rng, n))

    # Two gentle downward-pitched wooden thuds
    thuds = [
        (0.010, 170.0, 112.0, 1.00),
        (0.130, 145.0, 94.0, 0.82),
    ]
    for t_on, f_start, f_end, gain in thuds:
        s_idx = int(t_on * SAMPLE_RATE)
        t_len = int(0.115 * SAMPLE_RATE)
        phase1 = 0.0
        phase2 = 0.0
        for k in range(t_len):
            idx = s_idx + k
            if idx >= n:
                break
            dt = k / float(SAMPLE_RATE)
            pitch_env = math.exp(-dt / 0.022)
            f = f_end + (f_start - f_end) * pitch_env
            phase1 += 2.0 * math.pi * f / SAMPLE_RATE
            phase2 += 2.0 * math.pi * (f * 2.38) / SAMPLE_RATE
            amp_env = math.exp(-dt / 0.036)
            if k < 88:  # ~2ms soft attack
                amp_env *= 0.5 * (1.0 - math.cos(math.pi * k / 88.0))
            buf[idx] += gain * amp_env * (0.78 * math.sin(phase1) + 0.22 * math.sin(phase2) * math.exp(-dt / 0.015))
            buf[idx] += gain * 0.22 * math.exp(-dt / 0.009) * thud_noise[idx]

    buf = remove_dc(buf)
    buf = apply_fade(buf, 0.002, 0.035)
    buf = normalize_peak(buf, 0.60)
    return write_wav("sfx_wrong_action.wav", buf)


# ---------------------------------------------------------------------------
# 8. sfx_day_start.wav (0.90s: warm ascending Vietnamese pentatonic opening chime)
# ---------------------------------------------------------------------------
def gen_sfx_day_start():
    dur = 0.90
    n = int(round(dur * SAMPLE_RATE))
    buf = [0.0] * n

    # Ascending C-major / Vietnamese pentatonic: C5, D5, F5, G5, C6
    notes = [
        (0.015, 523.25, 0.34, 0.30),
        (0.125, 587.33, 0.34, 0.28),
        (0.235, 698.46, 0.36, 0.28),
        (0.345, 783.99, 0.38, 0.30),
        (0.465, 1046.50, 0.45, 0.34),
    ]
    for t_on, freq, amp, dec in notes:
        add_tone_burst(
            buf,
            t_on,
            [
                (freq, amp, dec),
                (freq * 2.0, amp * 0.26, dec * 0.48),
                (freq * 3.0, amp * 0.09, dec * 0.25),
                (freq * 0.5, amp * 0.10, dec * 0.65),
            ],
            attack_sec=0.005,
        )

    buf = remove_dc(buf)
    buf = apply_fade(buf, 0.004, 0.140)
    buf = normalize_peak(buf, 0.66)
    return write_wav("sfx_day_start.wav", buf)


# ---------------------------------------------------------------------------
# 9. sfx_day_end.wav (1.10s: warm coin/register shimmer + mellow resolving chord)
# ---------------------------------------------------------------------------
def gen_sfx_day_end():
    dur = 1.10
    n = int(round(dur * SAMPLE_RATE))
    buf = [0.0] * n

    # Mellow resolving chord (warm Cmaj9: C4, G4, D5, E5, G5)
    chord = [
        (0.030, 261.63, 0.28, 0.52),
        (0.045, 392.00, 0.24, 0.50),
        (0.060, 587.33, 0.18, 0.46),
        (0.075, 659.25, 0.20, 0.48),
        (0.090, 783.99, 0.18, 0.45),
    ]
    for t_on, freq, amp, dec in chord:
        add_tone_burst(
            buf,
            t_on,
            [(freq, amp, dec), (freq * 2.0, amp * 0.22, dec * 0.45)],
            attack_sec=0.012,
        )

    # Warm coin / cash-register shimmer cascade
    coins = [
        (0.020, 2637.02, 0.20),
        (0.095, 3135.96, 0.22),
        (0.175, 3951.07, 0.24),
        (0.260, 5274.04, 0.18),
    ]
    for t_on, freq, amp in coins:
        add_tone_burst(
            buf,
            t_on,
            [(freq, amp, 0.15), (freq * 1.498, amp * 0.35, 0.07)],
            attack_sec=0.0015,
        )

    buf = remove_dc(buf)
    buf = apply_fade(buf, 0.005, 0.200)
    buf = normalize_peak(buf, 0.66)
    return write_wav("sfx_day_end.wav", buf)


# ---------------------------------------------------------------------------
# 10. sfx_ui_click.wav (0.09s: clean crisp glass tap click)
# ---------------------------------------------------------------------------
def gen_sfx_ui_click():
    rng = random.Random(1010)
    dur = 0.09
    n = int(round(dur * SAMPLE_RATE))
    buf = [0.0] * n

    add_tone_burst(
        buf,
        0.002,
        [(1860.0, 0.45, 0.014), (2810.0, 0.32, 0.010), (4190.0, 0.18, 0.007)],
        attack_sec=0.0008,
    )
    tap_noise = Biquad.bandpass(3200.0, 1.5).process(white_noise(rng, n))
    s_idx = int(0.002 * SAMPLE_RATE)
    for k in range(int(0.010 * SAMPLE_RATE)):
        if s_idx + k < n:
            dt = k / float(SAMPLE_RATE)
            buf[s_idx + k] += 0.35 * math.exp(-dt / 0.0018) * tap_noise[s_idx + k]

    buf = remove_dc(buf)
    buf = apply_fade(buf, 0.001, 0.018)
    buf = normalize_peak(buf, 0.56)
    return write_wav("sfx_ui_click.wav", buf)


def main():
    generators = [
        gen_amb_street_night,
        gen_sfx_order_received,
        gen_sfx_grill_sizzle,
        gen_sfx_cake_flip,
        gen_sfx_pour,
        gen_sfx_ice,
        gen_sfx_wrong_action,
        gen_sfx_day_start,
        gen_sfx_day_end,
        gen_sfx_ui_click,
    ]
    for fn in generators:
        out_path = fn()
        print(f"Generated: {os.path.relpath(out_path, PROJECT_ROOT)}")


if __name__ == "__main__":
    main()
