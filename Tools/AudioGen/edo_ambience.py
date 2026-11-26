#!/usr/bin/env python3
"""Sinh nhạc nền + âm thanh môi trường (ambience) phong cách Edo cho SecretMission.

Mọi âm thanh được tổng hợp bằng numpy (không dùng sample ngoài) và **lặp liền mạch**:
nhiễu được lọc trong miền tần số (FFT vòng), LFO có số chu kỳ nguyên trên cả đoạn,
sự kiện (chuông, tiếng gõ, nốt nhạc) cộng "vòng" — đuôi tràn qua cuối đoạn quay về đầu,
reverb là tích chập vòng. Nhờ vậy mẫu cuối nối khít mẫu đầu, AudioSource.loop không bị "tạch".

Kết quả: Assets/_Project/Audio/{BGM,Ambience}/<Tên>.ogg (+ .meta GUID cố định).
Chạy lại: python3 Tools/AudioGen/edo_ambience.py   (cần numpy + ffmpeg có libvorbis)
Seed cố định → chạy lại ra cùng âm thanh; GUID cố định → không mất tham chiếu trong Unity.
"""

from __future__ import annotations

import argparse
import shutil
import subprocess
import sys
import tempfile
import wave
from dataclasses import dataclass
from pathlib import Path
from typing import Callable

import numpy as np

SR = 44100
ROOT = Path(__file__).resolve().parents[2]
AUDIO_DIR = ROOT / "Assets" / "_Project" / "Audio"

# ----------------------------------------------------------------------------------------------
# Thang âm: miyako-bushi (in) trên D — D Eb G A Bb, âm hưởng koto/shakuhachi cổ điển.
# ----------------------------------------------------------------------------------------------
IN_SCALE = [0, 1, 5, 7, 8]  # bán cung so với gốc


def midi_hz(m: float) -> float:
    return 440.0 * 2.0 ** ((m - 69) / 12.0)


def in_note(degree: int, base_midi: int = 62) -> float:
    """Bậc thứ `degree` của thang in (âm = xuống quãng 8)."""
    octave, idx = divmod(degree, len(IN_SCALE))
    return midi_hz(base_midi + 12 * octave + IN_SCALE[idx])


# ----------------------------------------------------------------------------------------------
# Công cụ chung — tất cả "vòng" để lặp liền mạch
# ----------------------------------------------------------------------------------------------
class Loop:
    """Bộ đệm stereo dài đúng một vòng lặp; mọi thứ cộng vào đều quấn vòng."""

    def __init__(self, seconds: float, seed: int):
        self.n = int(round(seconds * SR))
        self.buf = np.zeros((2, self.n))
        self.rng = np.random.default_rng(seed)

    @property
    def t(self) -> np.ndarray:
        return np.arange(self.n) / SR

    def add(self, mono: np.ndarray, start_s: float, gain: float = 1.0, pan: float = 0.0) -> None:
        """Cộng 1 sự kiện mono tại `start_s` (giây), pan -1..1 (equal power), tràn cuối → quay đầu."""
        if mono.size == 0:
            return
        start = int(round(start_s * SR)) % self.n
        idx = (start + np.arange(mono.size)) % self.n
        theta = (pan + 1.0) * np.pi / 4.0
        np.add.at(self.buf[0], idx, mono * gain * np.cos(theta))
        np.add.at(self.buf[1], idx, mono * gain * np.sin(theta))

    def add_bed(self, stereo: np.ndarray, gain: float = 1.0) -> None:
        self.buf += stereo * gain

    def lfo(self, cycles: int, phase: float = 0.0) -> np.ndarray:
        """LFO 0..1 có số chu kỳ nguyên trên cả vòng → liền mạch."""
        return 0.5 + 0.5 * np.sin(2 * np.pi * cycles * np.arange(self.n) / self.n + phase)

    def smooth_random(self, max_hz: float) -> np.ndarray:
        """Đường cong ngẫu nhiên mượt (0..1), tuần hoàn theo vòng."""
        x = band_noise(self.n, self.rng, 0.0, max_hz)
        x -= x.min()
        return x / max(x.max(), 1e-9)


def band_noise(n: int, rng: np.random.Generator, lo: float, hi: float, tilt: float = 0.0) -> np.ndarray:
    """Nhiễu lọc dải [lo, hi] Hz trong miền FFT (vòng). tilt < 0 → tối hơn (dB/octave)."""
    spec = np.fft.rfft(rng.standard_normal(n))
    f = np.fft.rfftfreq(n, 1.0 / SR)
    mask = np.ones_like(f)
    if lo > 0:
        mask *= 1.0 / (1.0 + (lo / np.maximum(f, 1e-3)) ** 4)
    if hi < SR / 2:
        mask *= 1.0 / (1.0 + (f / hi) ** 4)
    if tilt:
        mask *= (np.maximum(f, 20.0) / 1000.0) ** (tilt / 6.02)
    out = np.fft.irfft(spec * mask, n)
    return out / (np.std(out) + 1e-12)


def fft_filter(x: np.ndarray, lo: float, hi: float) -> np.ndarray:
    """Lọc dải 1 đoạn ngắn (không vòng — đệm 0 hai đầu)."""
    pad = 2048
    n = x.size + 2 * pad
    spec = np.fft.rfft(np.pad(x, pad), n)
    f = np.fft.rfftfreq(n, 1.0 / SR)
    mask = np.ones_like(f)
    if lo > 0:
        mask *= 1.0 / (1.0 + (lo / np.maximum(f, 1e-3)) ** 4)
    if hi < SR / 2:
        mask *= 1.0 / (1.0 + (f / hi) ** 4)
    return np.fft.irfft(spec * mask, n)[pad:pad + x.size]


def env_ad(n: int, attack: float, decay: float) -> np.ndarray:
    t = np.arange(n) / SR
    a = np.clip(t / max(attack, 1e-4), 0, 1)
    return a * np.exp(-np.maximum(t - attack, 0) / decay)


def reverb(loop: Loop, seconds: float, wet: float, damp_hz: float = 5000.0, seed: int = 7) -> None:
    """Reverb vòng: IR nhiễu suy giảm mũ (L/R khác nhau), tích chập FFT trên cả vòng."""
    rng = np.random.default_rng(seed)
    m = int(seconds * SR)
    t = np.arange(m) / SR
    decay = np.exp(-6.9 * t / seconds)  # -60 dB tại `seconds`
    for ch in range(2):
        ir = rng.standard_normal(m) * decay
        ir = fft_filter(ir, 120.0, damp_hz)
        ir[: int(0.012 * SR)] = 0.0  # pre-delay
        ir /= np.sqrt(np.sum(ir ** 2)) + 1e-12
        full = np.zeros(loop.n)
        full[: min(m, loop.n)] = ir[: loop.n]
        wet_sig = np.fft.irfft(np.fft.rfft(loop.buf[ch]) * np.fft.rfft(full), loop.n)
        loop.buf[ch] = loop.buf[ch] + wet * wet_sig


# ----------------------------------------------------------------------------------------------
# Nhạc cụ / sự kiện
# ----------------------------------------------------------------------------------------------
def karplus(freq: float, dur: float, rng: np.random.Generator, bright: float = 0.6,
            decay: float = 0.996, pluck_pos: float = 0.18) -> np.ndarray:
    """Dây gảy Karplus-Strong (koto/shamisen), tính theo khối độ dài chu kỳ cho nhanh.
    Delay nguyên → chỉnh cao độ chính xác bằng nội suy lại."""
    period = max(int(SR / freq), 4)
    n = int(dur * SR * (SR / period) / freq) + period + 2
    y = np.zeros(n)
    exc = rng.uniform(-1, 1, period)
    # Gảy ở vị trí pluck_pos → khử họa âm (comb), bright → độ sáng excitation.
    shift = max(1, int(period * pluck_pos))
    exc = exc - np.roll(exc, shift)
    for _ in range(int((1 - bright) * 6)):
        exc = 0.5 * (exc + np.roll(exc, 1))
    y[:period] = exc
    s = period
    while s < n:
        e = min(s + period, n)
        a = y[s - period:e - period]
        b = y[s - period - 1:e - period - 1] if s - period - 1 >= 0 else np.concatenate(([0.0], y[: e - period - 1]))
        y[s:e] = decay * 0.5 * (a + b)
        s = e
    # Nội suy để đúng cao độ (period nguyên lệch vài cent).
    ratio = freq / (SR / period)
    src = np.arange(int(dur * SR)) * ratio
    src = src[src < n - 1]
    out = np.interp(src, np.arange(n), y)
    out *= env_ad(out.size, 0.002, dur * 0.45)
    fade = min(out.size, int(0.05 * SR))
    out[-fade:] *= np.linspace(1, 0, fade)
    return out / (np.max(np.abs(out)) + 1e-9)


def koto(freq: float, dur: float, rng: np.random.Generator) -> np.ndarray:
    tone = karplus(freq, dur, rng, bright=0.55, decay=0.9975, pluck_pos=0.2)
    # Thân đàn gỗ: thêm chút họa âm 2 làm tròn tiếng.
    return tone


def shamisen(freq: float, dur: float, rng: np.random.Generator) -> np.ndarray:
    tone = karplus(freq, dur, rng, bright=0.9, decay=0.992, pluck_pos=0.08)
    # "Sawari" — tiếng rè đặc trưng: bão hòa nhẹ + gõ bachi (plectrum) ở đầu nốt.
    tone = np.tanh(2.2 * tone) / np.tanh(2.2)
    click = fft_filter(rng.standard_normal(int(0.012 * SR)), 1500, 7000) * env_ad(int(0.012 * SR), 0.0005, 0.003)
    tone[: click.size] += 0.35 * click / (np.max(np.abs(click)) + 1e-9)
    return tone


def shakuhachi(freq: float, dur: float, rng: np.random.Generator, bend: float = -0.6,
               breath: float = 0.35, vib_depth: float = 0.012) -> np.ndarray:
    """Sáo trúc shakuhachi: tiếng gió + họa âm lẻ, vào nốt bằng 'meri' (trượt từ dưới lên),
    vibrato tăng dần (yuri), đầu nốt có hơi thổi mạnh (muraiki)."""
    n = int(dur * SR)
    t = np.arange(n) / SR
    glide = bend * np.exp(-t / 0.09)  # bán cung
    vib = vib_depth * np.clip((t - 0.35 * dur) / (0.4 * dur), 0, 1) * np.sin(2 * np.pi * 5.2 * t)
    f = freq * 2.0 ** (glide / 12.0) * (1.0 + vib)
    phase = 2 * np.pi * np.cumsum(f) / SR
    tone = np.sin(phase) + 0.28 * np.sin(2 * phase + 0.3) + 0.16 * np.sin(3 * phase + 1.1) + 0.05 * np.sin(5 * phase)
    amp = np.clip(t / 0.12, 0, 1) ** 1.5 * np.clip((dur - t) / 0.35, 0, 1)
    swell = 0.85 + 0.15 * np.sin(np.pi * np.clip(t / dur, 0, 1))
    air = fft_filter(rng.standard_normal(n), freq * 0.8, freq * 4.0)
    air /= np.std(air) + 1e-9
    attack_air = np.exp(-t / 0.15)
    sig = tone * amp * swell + breath * air * amp * (0.25 + 0.9 * attack_air)
    return sig / (np.max(np.abs(sig)) + 1e-9)


def taiko(freq: float, rng: np.random.Generator, decay: float = 0.55, slap: float = 0.4) -> np.ndarray:
    """Trống taiko: màng trống trầm (cao độ rơi), họa âm màng không hài, tiếng dùi bachi."""
    n = int((decay * 4 + 0.05) * SR)
    t = np.arange(n) / SR
    f = freq * (1.0 + 0.6 * np.exp(-t / 0.03))
    phase = 2 * np.pi * np.cumsum(f) / SR
    body = np.sin(phase) * np.exp(-t / decay)
    body += 0.35 * np.sin(1.59 * phase + 0.4) * np.exp(-t / (decay * 0.45))
    body += 0.18 * np.sin(2.14 * phase + 1.3) * np.exp(-t / (decay * 0.3))
    hit = fft_filter(rng.standard_normal(n), 80, 1800) * np.exp(-t / 0.018)
    hit /= np.max(np.abs(hit)) + 1e-9
    sig = body + slap * hit
    return sig / (np.max(np.abs(sig)) + 1e-9)


def shime(rng: np.random.Generator, accent: float = 1.0) -> np.ndarray:
    """Shime-daiko: trống nhỏ căng, tiếng 'tsu/ten' khô và cao."""
    n = int(0.25 * SR)
    t = np.arange(n) / SR
    tone = np.sin(2 * np.pi * 410 * t) * np.exp(-t / 0.05) + 0.4 * np.sin(2 * np.pi * 690 * t) * np.exp(-t / 0.03)
    hit = fft_filter(rng.standard_normal(n), 900, 6000) * np.exp(-t / 0.008)
    sig = tone + 0.6 * hit / (np.max(np.abs(hit)) + 1e-9)
    return accent * sig / (np.max(np.abs(sig)) + 1e-9)


def temple_bell(freq: float, rng: np.random.Generator, length: float = 14.0, distance: float = 0.7) -> np.ndarray:
    """Chuông chùa bonshō ở xa: partial không hài, mỗi cặp lệch nhẹ → 'ngân' (beating)."""
    n = int(length * SR)
    t = np.arange(n) / SR
    partials = [(0.5, 1.0, 11.0), (1.0, 0.8, 8.0), (1.19, 0.45, 6.0), (1.56, 0.35, 4.5),
                (2.0, 0.3, 3.5), (2.51, 0.2, 2.5), (2.66, 0.18, 2.2), (3.01, 0.12, 1.6), (4.1, 0.08, 1.0)]
    sig = np.zeros(n)
    for ratio, amp, dec in partials:
        a = amp * (1.0 - distance) ** (ratio - 0.5)  # xa → mất partial cao
        for det in (-0.35, 0.35):
            sig += a * np.sin(2 * np.pi * (freq * ratio + det) * t + rng.uniform(0, 6.28)) * np.exp(-t / dec)
    strike = fft_filter(rng.standard_normal(n), 60, 600) * np.exp(-t / 0.04)
    sig += 0.25 * strike / (np.max(np.abs(strike)) + 1e-9)
    sig *= np.clip(t / 0.01, 0, 1)
    return sig / (np.max(np.abs(sig)) + 1e-9)


def wood_clack(rng: np.random.Generator, pitch: float = 1.0) -> np.ndarray:
    """Hyōshigi — hai thanh gỗ gõ vào nhau của người tuần đêm."""
    n = int(0.4 * SR)
    t = np.arange(n) / SR
    sig = np.zeros(n)
    for f, a, d in ((2150, 1.0, 0.06), (3320, 0.6, 0.04), (5240, 0.3, 0.025), (1180, 0.4, 0.05)):
        sig += a * np.sin(2 * np.pi * f * pitch * t + rng.uniform(0, 6.28)) * np.exp(-t / d)
    hit = rng.standard_normal(n) * np.exp(-t / 0.003)
    sig += 0.6 * hit
    return sig / (np.max(np.abs(sig)) + 1e-9)


def bamboo_knock(rng: np.random.Generator, pitch: float = 1.0) -> np.ndarray:
    """Thân tre rỗng va nhau trong gió: cộng hưởng ống ~600 Hz, ngắn và 'cốc'."""
    n = int(0.35 * SR)
    t = np.arange(n) / SR
    sig = np.zeros(n)
    for f, a, d in ((620, 1.0, 0.07), (1690, 0.45, 0.04), (2870, 0.2, 0.025)):
        sig += a * np.sin(2 * np.pi * f * pitch * t + rng.uniform(0, 6.28)) * np.exp(-t / d)
    sig += 0.3 * fft_filter(rng.standard_normal(n), 300, 3000) * np.exp(-t / 0.005)
    return sig / (np.max(np.abs(sig)) + 1e-9)


def shishi_odoshi(rng: np.random.Generator) -> np.ndarray:
    """Ống tre shishi-odoshi gõ xuống đá: 'cốc' rỗng + vang nhẹ, rồi nước chảy ra."""
    knock = bamboo_knock(rng, pitch=0.72)
    splash_n = int(0.8 * SR)
    t = np.arange(splash_n) / SR
    splash = fft_filter(rng.standard_normal(splash_n), 800, 6000) * np.exp(-t / 0.18) * np.clip(t / 0.05, 0, 1)
    splash /= np.max(np.abs(splash)) + 1e-9
    out = np.zeros(splash_n + int(0.05 * SR))
    out[: knock.size] += knock
    out[int(0.05 * SR):] += 0.25 * splash
    return out


def water_bubble(rng: np.random.Generator) -> np.ndarray:
    """Bọt nước (Minnaert): sine cao độ tăng nhanh, tắt trong vài chục ms."""
    f0 = rng.uniform(700, 2400)
    d = rng.uniform(0.012, 0.035)
    n = int(d * 5 * SR)
    t = np.arange(n) / SR
    f = f0 * (1 + 2.5 * t / (d * 5))
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / d)


def cricket_chirp(rng: np.random.Generator, freq: float, syllables: int, rate: float) -> np.ndarray:
    """Một tràng kêu của dế/suzumushi: sóng mang cao, điều biên thành các âm tiết ngắn."""
    syl = 1.0 / rate
    n = int(syllables * syl * SR)
    t = np.arange(n) / SR
    gate = np.clip(np.sin(np.pi * (t % syl) / (syl * 0.7)), 0, 1) ** 2 * ((t % syl) < syl * 0.7)
    shape = np.sin(np.pi * t / (n / SR)) ** 0.4
    carrier = np.sin(2 * np.pi * freq * t) + 0.15 * np.sin(2 * np.pi * freq * 2 * t)
    return carrier * gate * shape


def owl_hoot(rng: np.random.Generator) -> np.ndarray:
    """Cú (fukurō) 'hô... hô-hô' — sine trầm, trượt xuống nhẹ, có hơi."""
    out = []
    for dur, f0 in ((0.45, 390.0), (0.25, 0.0), (0.28, 370.0), (0.08, 0.0), (0.5, 360.0)):
        n = int(dur * SR)
        if f0 == 0.0:
            out.append(np.zeros(n))
            continue
        t = np.arange(n) / SR
        f = f0 * (1.0 - 0.06 * t / dur)
        tone = np.sin(2 * np.pi * np.cumsum(f) / SR) + 0.1 * np.sin(4 * np.pi * np.cumsum(f) / SR)
        env = np.sin(np.pi * t / dur) ** 1.2
        out.append(tone * env)
    sig = np.concatenate(out)
    sig += 0.08 * fft_filter(rng.standard_normal(sig.size), 200, 900) * (np.abs(sig) > 0.05)
    return sig / (np.max(np.abs(sig)) + 1e-9)


def fire_crackle(loop: Loop, density: float, gain: float) -> None:
    """Lửa đèn lồng: tiếng 'tách' ngẫu nhiên + tiếng lửa ù trầm."""
    rng = loop.rng
    count = int(density * loop.n / SR)
    for _ in range(count):
        n = int(rng.uniform(0.002, 0.012) * SR)
        click = rng.standard_normal(n) * np.exp(-np.arange(n) / (n / 4))
        click = fft_filter(click, 1500, 9000)
        loop.add(click / (np.max(np.abs(click)) + 1e-9), rng.uniform(0, loop.n / SR),
                 gain * rng.uniform(0.2, 1.0) ** 2, rng.uniform(-0.6, 0.6))
    roar = band_noise(loop.n, rng, 60, 500, tilt=-3) * (0.4 + 0.6 * loop.smooth_random(3.0))
    loop.add_bed(np.vstack([roar, np.roll(roar, 911)]), gain * 0.08)


def thunder(rng: np.random.Generator, length: float = 7.0) -> np.ndarray:
    """Sấm rền xa: nhiễu trầm, nhiều 'đợt' điều biên chậm."""
    n = int(length * SR)
    t = np.arange(n) / SR
    rumble = fft_filter(rng.standard_normal(n), 25, 260)
    bursts = np.zeros(n)
    for _ in range(6):
        c = rng.uniform(0.3, length * 0.6)
        bursts += rng.uniform(0.4, 1.0) * np.exp(-((t - c) / rng.uniform(0.2, 0.9)) ** 2)
    env = (bursts + 0.3 * np.exp(-t / 2.0)) * np.clip(t / 0.4, 0, 1) * np.exp(-t / (length * 0.4))
    sig = rumble * env
    return sig / (np.max(np.abs(sig)) + 1e-9)


def wind_bed(loop: Loop, strength: float, whistle: float, seed_offset: int = 0) -> None:
    """Gió: thân gió trầm + dải trung theo cơn (gust) + vài dải hẹp 'hú' qua khe tường đá."""
    rng = loop.rng
    gust = 0.25 + 0.75 * (0.6 * loop.lfo(3, 0.4 + seed_offset) + 0.4 * loop.smooth_random(0.12)) ** 1.6
    for ch, lag in ((0, 0), (1, int(0.37 * SR))):
        low = band_noise(loop.n, rng, 40, 380, tilt=-2)
        mid = band_noise(loop.n, rng, 300, 1600, tilt=-3)
        g = np.roll(gust, lag)
        sig = 0.55 * low * (0.5 + 0.5 * g) + 0.35 * mid * g ** 1.5
        for i, fc in enumerate((520.0, 780.0, 1150.0)):
            band = band_noise(loop.n, rng, fc * 0.94, fc * 1.06)
            sw = loop.lfo(2 + i, 1.7 * i + ch + seed_offset) ** 3
            sig += whistle * 0.12 * band * sw * g ** 2
        loop.buf[ch] += strength * sig


def leaves_bed(loop: Loop, strength: float) -> None:
    """Lá tre xào xạc: nhiễu cao theo cơn gió + 'hạt' ngẫu nhiên."""
    rng = loop.rng
    gust = (0.55 * loop.lfo(4, 2.1) + 0.45 * loop.smooth_random(0.15)) ** 2
    for ch in range(2):
        hiss = band_noise(loop.n, rng, 2200, 9000, tilt=-2)
        grain = loop.smooth_random(18.0) ** 3
        loop.buf[ch] += strength * hiss * (0.15 + gust) * (0.4 + grain) * 0.4


def crickets_bed(loop: Loop, voices: int, gain: float, freq_range=(3800, 5200)) -> None:
    """Đàn dế/suzumushi: mỗi con một cao độ, nhịp, vị trí; im lặng từng quãng như thật."""
    rng = loop.rng
    length = loop.n / SR
    for _ in range(voices):
        freq = rng.uniform(*freq_range)
        rate = rng.uniform(22, 38)
        syll = int(rng.integers(5, 14))
        period = rng.uniform(0.6, 1.4)
        pan = rng.uniform(-0.9, 0.9)
        g = gain * rng.uniform(0.3, 1.0)
        chirp = cricket_chirp(rng, freq, syll, rate)
        # Chu kỳ nghỉ: 1 vài quãng im lặng trong vòng.
        t0 = rng.uniform(0, period)
        while t0 < length:
            if loop.smooth_random(0.05)[int(t0 * SR) % loop.n] > 0.25 or rng.random() < 0.3:
                loop.add(chirp, t0, g * rng.uniform(0.7, 1.0), pan)
            t0 += period * rng.uniform(0.9, 1.1)


def water_bed(loop: Loop, rate: float, gain: float) -> None:
    rng = loop.rng
    for _ in range(int(rate * loop.n / SR)):
        loop.add(water_bubble(rng), rng.uniform(0, loop.n / SR), gain * rng.uniform(0.2, 1.0), rng.uniform(-0.3, 0.3))
    flow = band_noise(loop.n, rng, 400, 3000, tilt=-4) * (0.7 + 0.3 * loop.smooth_random(1.5))
    loop.add_bed(np.vstack([flow, np.roll(flow, 1777)]), gain * 0.05)


def drone(loop: Loop, freqs, gain: float) -> None:
    """Nền trầm kiểu shō/đàn: các sine lệch nhẹ, 'thở' theo LFO dài."""
    t = loop.t
    for i, f in enumerate(freqs):
        # Làm tròn tần số để số chu kỳ trên vòng là số nguyên → liền mạch.
        cyc = round(f * loop.n / SR)
        f = cyc * SR / loop.n
        breathe = 0.6 + 0.4 * loop.lfo(1 + i, i * 1.3)
        for ch, det in ((0, -1), (1, 1)):
            fd = (cyc + det) * SR / loop.n
            loop.buf[ch] += gain * breathe * (np.sin(2 * np.pi * fd * t) + 0.2 * np.sin(4 * np.pi * fd * t + i))


# ----------------------------------------------------------------------------------------------
# Các track
# ----------------------------------------------------------------------------------------------
def amb_main_menu() -> Loop:
    """Sân vườn đêm trăng: gió nhẹ, suzumushi, nước chảy, shishi-odoshi, chuông chùa xa."""
    loop = Loop(48.0, seed=101)
    wind_bed(loop, 0.18, 0.2)
    crickets_bed(loop, voices=6, gain=0.05, freq_range=(4000, 4800))
    water_bed(loop, rate=14, gain=0.05)
    for t0 in (6.0, 30.0):
        loop.add(shishi_odoshi(loop.rng), t0, 0.55, -0.35)
    loop.add(temple_bell(98.0, loop.rng, distance=0.75), 15.0, 0.4, 0.25)
    reverb(loop, 2.2, 0.25)
    return loop


def bgm_main_menu() -> Loop:
    """Shakuhachi chậm trên nền trầm D, koto rải thưa. Không nhịp cố định (kiểu honkyoku)."""
    loop = Loop(48.0, seed=102)
    rng = loop.rng
    drone(loop, [midi_hz(38), midi_hz(45), midi_hz(50)], 0.05)
    phrase = [  # (thời điểm, bậc, độ dài)
        (1.0, 5, 3.2), (4.6, 6, 1.4), (6.2, 7, 4.0), (11.0, 6, 1.2), (12.4, 5, 2.4), (15.2, 3, 4.5),
        (24.0, 5, 2.0), (26.2, 8, 3.6), (30.2, 7, 1.3), (31.6, 6, 1.3), (33.1, 5, 2.2), (35.6, 4, 1.5),
        (37.3, 5, 6.0),
    ]
    for t0, deg, dur in phrase:
        loop.add(shakuhachi(in_note(deg, 50), dur, rng, bend=-rng.uniform(0.4, 1.0)), t0, 0.32, -0.15)
    koto_hits = [(0.0, 0), (0.25, 2), (8.0, 4), (20.0, 0), (20.3, 3), (20.6, 5), (28.0, 2), (40.0, 0), (40.3, 4)]
    for t0, deg in koto_hits:
        loop.add(koto(in_note(deg, 50), 4.0, rng), t0, 0.22, 0.3)
    reverb(loop, 3.2, 0.42, damp_hz=4500)
    return loop


def amb_stage01() -> Loop:
    """Cổng thành đêm: gió hú qua tường đá ishigaki, dế, người tuần đêm gõ hyōshigi, chuông xa."""
    loop = Loop(40.0, seed=201)
    rng = loop.rng
    wind_bed(loop, 0.28, 0.9)
    crickets_bed(loop, voices=5, gain=0.04)
    for t0 in (9.0, 27.5):
        loop.add(wood_clack(rng), t0, 0.35, 0.55)
        loop.add(wood_clack(rng, 1.02), t0 + 0.42, 0.3, 0.55)
    loop.add(temple_bell(92.0, rng, distance=0.82), 18.0, 0.3, -0.4)
    reverb(loop, 1.8, 0.3)
    return loop


def bgm_stage01() -> Loop:
    """84 BPM, 16 ô nhịp: koto ostinato + taiko trầm nhẹ, shakuhachi nửa sau."""
    bpm, bars = 84, 16
    beat = 60.0 / bpm
    loop = Loop(bars * 4 * beat, seed=202)
    rng = loop.rng
    drone(loop, [midi_hz(38), midi_hz(45)], 0.03)
    ostinato = [0, 2, 3, 2, 5, 3, 2, 1]  # mỗi 1/2 phách
    for bar in range(bars):
        root_shift = 0 if (bar // 4) % 2 == 0 else -1
        for i, deg in enumerate(ostinato):
            t0 = bar * 4 * beat + i * beat / 2
            accent = 1.0 if i % 4 == 0 else 0.7
            loop.add(koto(in_note(deg + root_shift, 50), 1.6, rng), t0, 0.12 * accent, 0.25 if i % 2 else -0.1)
        loop.add(taiko(70.0, rng, decay=0.5), bar * 4 * beat, 0.32, 0.0)
        loop.add(taiko(70.0, rng, decay=0.35), bar * 4 * beat + 2.5 * beat, 0.18, 0.0)
        loop.add(shime(rng, 0.6), bar * 4 * beat + 3 * beat, 0.08, 0.3)
    melody = [(0, 7, 3), (3, 8, 1), (4, 7, 2), (6, 6, 2), (8, 5, 4), (12, 7, 2), (14, 9, 2), (16, 8, 6),
              (22, 7, 2), (24, 5, 3), (27, 6, 1), (28, 5, 4)]
    start = 8 * 4 * beat
    for b, deg, length in melody:
        loop.add(shakuhachi(in_note(deg, 50), length * beat * 0.95, rng), start + b * beat, 0.2, -0.2)
    reverb(loop, 2.4, 0.3)
    return loop


def amb_stage02() -> Loop:
    """Rừng tre đêm: lá xào xạc theo cơn, thân tre gõ nhau, cú kêu, suối nhỏ."""
    loop = Loop(40.0, seed=301)
    rng = loop.rng
    wind_bed(loop, 0.16, 0.25, seed_offset=2)
    leaves_bed(loop, 0.22)
    for _ in range(9):
        t0 = rng.uniform(0, 40)
        for k in range(int(rng.integers(1, 4))):
            loop.add(bamboo_knock(rng, rng.uniform(0.85, 1.25)), t0 + k * rng.uniform(0.12, 0.3), 0.12 * rng.uniform(0.5, 1), rng.uniform(-0.8, 0.8))
    loop.add(owl_hoot(rng), 7.0, 0.18, -0.6)
    loop.add(owl_hoot(rng), 29.0, 0.12, -0.5)
    crickets_bed(loop, voices=3, gain=0.025, freq_range=(3500, 4200))
    water_bed(loop, rate=8, gain=0.03)
    reverb(loop, 1.4, 0.22)
    return loop


def bgm_stage02() -> Loop:
    """72 BPM, 12 ô nhịp: shakuhachi dẫn, koto rải hợp âm, trống tay nhẹ."""
    bpm, bars = 72, 12
    beat = 60.0 / bpm
    loop = Loop(bars * 4 * beat, seed=302)
    rng = loop.rng
    drone(loop, [midi_hz(38), midi_hz(50)], 0.035)
    arps = [[0, 2, 4, 5], [-1, 1, 3, 5], [0, 3, 4, 6], [-2, 0, 2, 4]]
    for bar in range(bars):
        chord = arps[bar % 4]
        for i in range(8):
            deg = chord[i % 4] + (5 if i >= 4 else 0)
            loop.add(koto(in_note(deg, 50), 2.2, rng), bar * 4 * beat + i * beat / 2, 0.1, 0.35)
        loop.add(taiko(140.0, rng, decay=0.18, slap=0.7), bar * 4 * beat, 0.12, -0.2)
        loop.add(taiko(160.0, rng, decay=0.12, slap=0.8), bar * 4 * beat + 2 * beat, 0.08, -0.2)
    melody = [(0, 5, 2), (2, 7, 2), (4, 8, 3), (7, 7, 1), (8, 5, 4), (14, 4, 2), (16, 5, 3), (19, 6, 1),
              (20, 7, 4), (24, 9, 2), (26, 8, 2), (28, 7, 2), (30, 5, 6), (38, 3, 2), (40, 5, 6)]
    for b, deg, length in melody:
        loop.add(shakuhachi(in_note(deg, 50), length * beat * 0.95, rng, vib_depth=0.016), b * beat, 0.24, -0.15)
    reverb(loop, 3.0, 0.38)
    return loop


def amb_stage03() -> Loop:
    """Sân Kagemusha đêm: gió giật mạnh, lửa đèn lồng, sấm rền xa, chuông chùa."""
    loop = Loop(40.0, seed=401)
    rng = loop.rng
    wind_bed(loop, 0.36, 0.7, seed_offset=5)
    leaves_bed(loop, 0.08)
    fire_crackle(loop, density=9.0, gain=0.12)
    loop.add(thunder(rng), 12.0, 0.45, -0.2)
    loop.add(thunder(rng, 6.0), 31.0, 0.3, 0.4)
    loop.add(temple_bell(82.0, rng, distance=0.7), 2.0, 0.3, 0.3)
    reverb(loop, 2.0, 0.25)
    return loop


def bgm_stage03_boss() -> Loop:
    """Trận boss — 132 BPM, 24 ô nhịp: taiko dồn dập, shime giữ nhịp, shamisen riff, shakuhachi gào."""
    bpm, bars = 132, 24
    beat = 60.0 / bpm
    loop = Loop(bars * 4 * beat, seed=402)
    rng = loop.rng
    drone(loop, [midi_hz(26), midi_hz(38)], 0.035)
    sixteenth = beat / 4
    # Odaiko (trống lớn) + chudaiko: mẫu 1 ô nhịp, 16 nốt móc kép (độ mạnh 0 = nghỉ).
    odaiko = [1, 0, 0, 0, 0, 0, 0, 0.6, 0, 0, 1, 0, 0, 0, 0, 0]
    chu_a = [0, 0, 0.7, 0, 1, 0, 0.6, 0, 0, 0.5, 0, 0, 1, 0, 0.7, 0.5]
    chu_b = [0, 0, 0.7, 0, 1, 0, 0.6, 0, 0.8, 0.6, 0.8, 0.6, 1, 0.8, 1, 0.9]
    riff = [(0, 0), (0.75, 0), (1.5, 1), (2, 0), (2.5, -2), (3, 0), (3.5, 2)]
    for bar in range(bars):
        t_bar = bar * 4 * beat
        section = bar // 8  # 0: nhập, 1: dồn, 2: cao trào
        chu = chu_b if bar % 4 == 3 else chu_a
        for i in range(16):
            if odaiko[i]:
                loop.add(taiko(52.0, rng, decay=0.7, slap=0.3), t_bar + i * sixteenth, 0.4 * odaiko[i], 0.0)
            if chu[i] and section >= 1 or (chu[i] and i in (4, 12)):
                loop.add(taiko(95.0, rng, decay=0.28, slap=0.5), t_bar + i * sixteenth, 0.22 * chu[i], -0.25 if i % 2 else 0.25)
        for i in range(8):
            loop.add(shime(rng, 1.0 if i % 2 == 0 else 0.55), t_bar + i * beat / 2, 0.07, 0.35)
        shift = [0, 0, -1, 1][(bar // 2) % 4]
        for b, deg in riff:
            loop.add(shamisen(in_note(deg + shift, 50), 0.9, rng), t_bar + b * beat, 0.13, -0.3)
    cries = [(0, 10, 3.5), (4, 9, 1.5), (6, 8, 2), (12, 10, 2), (14, 11, 2), (16, 10, 6), (24, 8, 4), (28, 7, 4)]
    for rep, start_bar in enumerate((8, 16)):
        for b, deg, length in cries:
            loop.add(shakuhachi(in_note(deg, 50), length * beat, rng, bend=-1.5, breath=0.5, vib_depth=0.02),
                     start_bar * 4 * beat + b * beat, 0.17 + 0.03 * rep, 0.1)
    reverb(loop, 1.6, 0.22)
    return loop


# ----------------------------------------------------------------------------------------------
# Xuất file
# ----------------------------------------------------------------------------------------------
@dataclass(frozen=True)
class Track:
    folder: str
    name: str
    guid: str
    build: Callable[[], Loop]
    rms_db: float  # độ to mục tiêu (RMS dBFS) — nhạc nền & ambience giữ thấp để SFX nổi bật


TRACKS = [
    Track("BGM", "BGM_MainMenu_Shakuhachi", "5e1a7c0b3d9f4e2a8b6c1d0e9f8a7b01", bgm_main_menu, -21.0),
    Track("Ambience", "AMB_MainMenu_MoonGarden", "5e1a7c0b3d9f4e2a8b6c1d0e9f8a7b02", amb_main_menu, -26.0),
    Track("BGM", "BGM_Stage01_KotoTaiko", "5e1a7c0b3d9f4e2a8b6c1d0e9f8a7b03", bgm_stage01, -21.0),
    Track("Ambience", "AMB_Stage01_CastleNight", "5e1a7c0b3d9f4e2a8b6c1d0e9f8a7b04", amb_stage01, -25.0),
    Track("BGM", "BGM_Stage02_BambooShakuhachi", "5e1a7c0b3d9f4e2a8b6c1d0e9f8a7b05", bgm_stage02, -21.0),
    Track("Ambience", "AMB_Stage02_BambooForest", "5e1a7c0b3d9f4e2a8b6c1d0e9f8a7b06", amb_stage02, -25.0),
    Track("BGM", "BGM_Stage03_KagemushaTaiko", "5e1a7c0b3d9f4e2a8b6c1d0e9f8a7b07", bgm_stage03_boss, -18.0),
    Track("Ambience", "AMB_Stage03_StormCourtyard", "5e1a7c0b3d9f4e2a8b6c1d0e9f8a7b08", amb_stage03, -25.0),
]

AUDIO_META = """fileFormatVersion: 2
guid: {guid}
AudioImporter:
  externalObjects: {{}}
  serializedVersion: 8
  defaultSettings:
    serializedVersion: 2
    loadType: 1
    sampleRateSetting: 0
    sampleRateOverride: 44100
    compressionFormat: 1
    quality: 0.7
    conversionMode: 0
    preloadAudioData: 0
  platformSettingOverrides: {{}}
  forceToMono: 0
  normalize: 0
  loadInBackground: 1
  ambisonic: 0
  3D: 0
  userData:
  assetBundleName:
  assetBundleVariant:
"""


def finalize(loop: Loop, rms_db: float) -> np.ndarray:
    x = loop.buf - loop.buf.mean(axis=1, keepdims=True)
    rms = np.sqrt(np.mean(x ** 2)) + 1e-12
    x *= 10 ** (rms_db / 20.0) / rms
    peak = np.max(np.abs(x))
    if peak > 0.89:  # trần -1 dBFS: nén mềm đỉnh thay vì hạ cả bài
        x = np.tanh(x / 0.89) * 0.89
    return x


def write_wav(path: Path, stereo: np.ndarray) -> None:
    pcm = (np.clip(stereo.T, -1, 1) * 32767).astype("<i2")
    with wave.open(str(path), "wb") as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())


def encode_ogg(wav: Path, ogg: Path) -> None:
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", str(wav), "-c:a", "libvorbis", "-q:a", "5",
                    "-map_metadata", "-1", str(ogg)], check=True)


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--only", nargs="*", help="Chỉ sinh các track có tên chứa chuỗi này")
    parser.add_argument("--wav-dir", type=Path, help="Giữ thêm bản .wav (để nghe thử/kiểm tra) ở thư mục này")
    args = parser.parse_args()
    if shutil.which("ffmpeg") is None:
        print("Cần ffmpeg (có libvorbis) trong PATH.", file=sys.stderr)
        return 1
    with tempfile.TemporaryDirectory() as tmp:
        for track in TRACKS:
            if args.only and not any(s in track.name for s in args.only):
                continue
            loop = track.build()
            audio = finalize(loop, track.rms_db)
            out_dir = AUDIO_DIR / track.folder
            out_dir.mkdir(parents=True, exist_ok=True)
            wav = Path(tmp) / f"{track.name}.wav"
            write_wav(wav, audio)
            ogg = out_dir / f"{track.name}.ogg"
            encode_ogg(wav, ogg)
            (out_dir / f"{track.name}.ogg.meta").write_text(AUDIO_META.format(guid=track.guid), newline="\n")
            if args.wav_dir:
                args.wav_dir.mkdir(parents=True, exist_ok=True)
                shutil.copy(wav, args.wav_dir / wav.name)
            print(f"{ogg.relative_to(ROOT)}  {loop.n / SR:5.1f}s  peak {np.max(np.abs(audio)):.2f}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
