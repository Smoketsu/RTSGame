"""Original Solstice interface sound bank. Run with numpy and scipy, passing the output directory."""
import sys
import numpy as np
from scipy.signal import butter, sosfilt
from scipy.io.wavfile import write
from pathlib import Path
sr = 44100
t = np.arange(sr * 2) / sr
p = 2 * np.pi


def start():
    global x
    x = np.zeros_like(t)


def part(at, f, amp, dec, attack=0.002, glide=0, tau=0.018, noise=0):
    """Layer a gliding sinusoid or band-limited noise. Frequency in Hz, times in seconds."""
    q = np.maximum(t - at, 0)
    env = -np.expm1(-q / attack) * np.exp(-q / dec)
    if noise:
        y = sosfilt(butter(2, [f, noise], fs=sr, btype='bandpass', output='sos'), rng.normal(size=t.shape))
        y /= np.std(y)
    else:
        y = np.sin(p * (q * f + glide * tau * (1 - np.exp(-q / tau))))
    x[:] += amp * env * y


def chime(at, f, a, d, hard=1):
    for k, b, c in [(1, 1, 1), (2.008, 0.31, 0.6), (3.013, 0.16, 0.33), (4.23, 0.06, 0.22)]:
        part(at, f * k, b * a * (1 if k == 1 else hard), d * c, 0.002, 7 * k)


def tap(at, f, a):
    part(at, f, a, 0.022, 0.00075, f * 1.81, 0.0032)
    part(at, 880, 0.34 * a, 0.009, 0.0008, noise=5700)


def save(key, length, peak=0.55):
    """Mix four quiet early reflections, fade the tail and limit the peak before writing mono PCM."""
    y = x[:int(sr * length)].copy()
    for delay, level in [(0.027, 0.09), (0.052, 0.052), (0.081, 0.029), (0.105, 0.016)]:
        n = int(sr * delay)
        y[n:] += x[:len(y) - n] * level
    y *= np.clip((length - t[:len(y)]) / 0.035, 0, 1) ** 2
    y = np.tanh(y / max(abs(y)) * 1.38)
    y *= peak / max(abs(y))
    write(output_dir / (key + '.wav'), sr, np.int16(np.round(y * 32767)))
    print(key, len(y), round(20 * np.log10(np.mean(y ** 2) ** 0.5), 2), 'dB rms')


def generate(out):
    global rng, output_dir
    output_dir = Path(out)
    output_dir.mkdir(parents=True, exist_ok=True)
    rng = np.random.default_rng(7892)

    # Skai
    start()
    tap(0, 334, 0.52)
    chime(0.012, 739.99, 0.47, 0.073)
    chime(0.043, 1108.73, 0.35, 0.091)
    part(0, 3900, 0.1, 0.056, 0.004, noise=8200)
    save('Skai', 0.41, 0.42)

    # Water
    start()
    part(0, 750, 0.14, 0.087, 0.009, noise=2650)
    for a, b in [(0, 493.88), (0.063, 740)]:
        part(a, b, 0.72, 0.078, 0.005, -b * 0.54, 0.014)
        part(a, b * 2, 0.21, 0.037, 0.002, -b, 0.013)
    save('Water', 0.45, 0.38)

    # Earth
    start()
    tap(0, 155, 0.93)
    tap(0.031, 243, 0.7)
    chime(0.012, 369.99, 0.43, 0.084, 0.52)
    part(0, 230, 0.24, 0.041, 0.002, noise=970)
    save('Earth', 0.38, 0.47)

    # Fire
    start()
    part(0, 210, 0.44, 0.073, 0.011, noise=1240)
    part(0, 185, 0.56, 0.057, 0.003, 163, 0.032)
    chime(0.009, 554.36, 0.28, 0.059)
    for at in (0.012, 0.023, 0.047, 0.097, 0.123):
        tap(at, rng.uniform(780, 1400), 0.26)
    save('Fire', 0.33, 0.48)

    # Press
    start()
    tap(0, 291, 0.69)
    chime(0.006, 739.99, 0.41, 0.042, 0.5)
    save('Press', 0.206, 0.39)

    # Target
    start()
    tap(0, 366, 0.62)
    part(0, 932, 0.54, 0.081, 0.002, -498, 0.026)
    chime(0.055, 1108.73, 0.22, 0.071)
    save('Target', 0.34, 0.42)

    # Build
    start()
    tap(0, 235, 0.7)
    tap(0.071, 353, 0.64)
    chime(0.07, 554, 0.23, 0.066)
    save('Build', 0.39, 0.41)

    # Cancel
    start()
    tap(0, 490, 0.57)
    tap(0.068, 225, 0.64)
    part(0.028, 243, 0.34, 0.046, 0.003, 380, 0.027)
    save('Cancel', 0.29, 0.39)

    # Denied
    start()
    for at, f in [(0, 311.13), (0.102, 220)]:
        part(at, f, 0.52, 0.047, 0.004, 21)
        part(at, f * 1.009, 0.31, 0.051, 0.004)
        part(at, 3 * f, 0.1, 0.031)
    save('Denied', 0.39, 0.43)

    # Complete
    start()
    tap(0, 372, 0.53)
    chime(0.005, 554.36, 0.5, 0.098)
    chime(0.113, 830.61, 0.52, 0.128)
    save('Complete', 0.79, 0.45)

    # Research
    start()
    for i, f in enumerate([369.994, 554.365, 739.989, 932.327]):
        chime(0.096 * i, f, 0.5, 0.24, 0.65)
    part(0.02, 1940, 0.073, 0.27, 0.14, noise=8100)
    save('Research', 1.38, 0.47)

    # Attack
    start()
    for a in [0, 0.225]:
        for harmonic, level in [(1, 0.7), (2, 0.26), (3, 0.15), (5, 0.075)]:
            part(a, 277.18 * harmonic, level, 0.1, 0.006, 38 * harmonic, 0.022)
        part(a, 137, 0.56, 0.077, 0.004, 90, 0.02)
        part(a, 410, 0.105, 0.059, 0.003, noise=2700)
    save('Attack', 0.76, 0.57)

    # Core
    start()
    chime(0, 246.942, 0.78, 0.31)
    chime(0.11, 369.99, 0.48, 0.34)
    chime(0.23, 554.36, 0.31, 0.24)
    part(0, 198, 0.24, 0.25, 0.11, noise=899)
    save('Core', 1.49, 0.54)

    # Cycle
    start()
    part(0, 500, 0.22, 0.2, 0.14, noise=2040)
    part(0, 554.36, 0.41, 0.27, 0.115, -190, 0.11)
    chime(0.22, 739.99, 0.43, 0.23, 0.61)
    save('Cycle', 1.24, 0.45)

    # Ready
    start()
    chime(0, 1108.73, 0.54, 0.116, 0.35)
    chime(0.055, 1479.98, 0.27, 0.116, 0.33)
    save('Ready', 0.61, 0.3)


if __name__ == '__main__':
    if len(sys.argv) != 2:
        raise SystemExit('Usage: python build_hud_audio.py OUTPUT_DIRECTORY')
    generate(sys.argv[1])
