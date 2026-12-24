"""Cuts the downloaded recordings into the files the game looks for (docs/AUDIO.md).

    python -I scripts/cut-audio.py <folder with the unpacked downloads> src/Game/Audio

Needs numpy and ffmpeg. The dice are seeded, so the same downloads give the same files.
"""

import pathlib
import subprocess
import sys

import numpy as np

RATE = 44100
DICE = np.random.default_rng(1224)
SOURCE = pathlib.Path(sys.argv[1])
OUT = pathlib.Path(sys.argv[2])


def load(name, start=0.0, length=None, speed=1.0):
    """Reads a recording by its file name, wherever the archive put it."""
    found = [p for p in SOURCE.rglob(name) if "__MACOSX" not in p.parts]
    if len(found) != 1:
        sys.exit(f"{name}: expected one file, found {len(found)}")
    raw = subprocess.run(
        ["ffmpeg", "-v", "error", "-i", str(found[0]), "-ac", "1", "-ar", str(RATE), "-f", "f32le", "-"],
        capture_output=True, check=True).stdout
    x = np.frombuffer(raw, np.float32).astype(np.float64)
    x = x[int(start * RATE):None if length is None else int((start + length) * RATE)]
    if speed != 1:
        x = np.interp(np.arange(0, len(x) - 1, speed), np.arange(len(x)), x)
    return x


def strike(x, level=0.35, before=0.008):
    """Drops what comes before the blow, so the sound falls on the frame it belongs to."""
    loud = np.flatnonzero(np.abs(x) >= np.abs(x).max() * level)[0]
    return x[max(0, loud - int(before * RATE)):]


def shape(x, length, fade=0.12, rise=0.002):
    x = x[:int(length * RATE)].copy()
    up, down = min(len(x), int(rise * RATE)), min(len(x), int(fade * RATE))
    x[:up] *= np.linspace(0, 1, up)
    x[-down:] *= np.linspace(1, 0, down) ** 2
    return x


def layer(*parts):
    """Lays sounds over each other: (sound, loudness, seconds in). Each is brought to full first."""
    out = np.zeros(max(len(x) + int(at * RATE) for x, _, at in parts))
    for x, gain, at in parts:
        begin = int(at * RATE)
        out[begin:begin + len(x)] += x / np.abs(x).max() * gain
    return out


def band(x, low, high):
    """Keeps one band of a sound, with soft shoulders."""
    spectrum = np.fft.rfft(x)
    f = np.fft.rfftfreq(len(x), 1 / RATE) + 1e-6
    return np.fft.irfft(spectrum / (1 + (low / f) ** 4) / (1 + (f / high) ** 4), len(x))


def save(name, x, loud, rms=False):
    """Writes ogg. ``loud`` is the loudest 50 ms in dB, or the whole file's level when ``rms`` is set."""
    x = x - x.mean()
    window = len(x) if rms else min(len(x), int(0.05 * RATE))
    power = np.convolve(x ** 2, np.ones(window) / window, "valid").max() if not rms else (x ** 2).mean()
    x = x * 10 ** (loud / 20) / np.sqrt(power)
    # Above 0.6 the peaks are bent over instead of cut off; nothing passes 0.89 (-1 dB).
    over = np.abs(x) > 0.6
    x[over] = np.sign(x[over]) * (0.6 + 0.29 * np.tanh((np.abs(x[over]) - 0.6) / 0.29))
    subprocess.run(
        ["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(RATE), "-ac", "1", "-i", "-",
         "-map_metadata", "-1", "-c:a", "libvorbis", "-q:a", "5", str(OUT / f"{name}.ogg")],
        input=x.astype(np.float32).tobytes(), check=True)


def each(cue, loud, takes):
    for number, take in enumerate(takes, 1):
        save(f"{cue}_{number}", take, loud)


def noise(length, low, high):
    return band(DICE.standard_normal(int(length * RATE)), low, high)


def hit(number, length=0.35):
    return shape(strike(load(f"hit{number:02}.mp3.flac")), length)


def flesh(start, length):
    return shape(strike(load("rippingintomeat_0.mp3", start, length + 0.3), 0.2), length)


def step(number_of_steps, gap, speed):
    boot = shape(strike(load("boots-leather-step-01.wav")), 0.3)
    soil = shape(strike(load("soil-steps-01.wav")), 0.3)
    parts = []
    for i in range(number_of_steps):
        at = i * gap + DICE.uniform(0, 0.015)
        pace = speed * DICE.uniform(0.92, 1.08)
        parts.append((np.interp(np.arange(0, len(boot) - 1, pace), np.arange(len(boot)), boot), 0.5 + 0.12 * i, at))
        parts.append((soil, 0.3, at))
    return layer(*parts)


def bow(pitch):
    """A string let go: a low note that dies at once, and the air after it. Made here."""
    t = np.arange(int(0.4 * RATE)) / RATE
    string = sum(np.sin(2 * np.pi * pitch * n * t * (1 - 0.06 * t)) / n * np.exp(-t * (14 + 9 * n)) for n in range(1, 7))
    air = noise(0.3, 900, 5000) * np.sin(np.linspace(0, np.pi, int(0.3 * RATE))) ** 2
    slap = noise(0.03, 400, 3000) * np.linspace(1, 0, int(0.03 * RATE)) ** 2
    return shape(layer((string, 1, 0), (slap, 0.5, 0), (air, 0.22, 0.02)), 0.4)


def drum(start):
    """One stroke out of the drum loop; the loop never lets it ring, so the ring is made here."""
    t = np.arange(int(1.8 * RATE)) / RATE
    ring = np.sin(2 * np.pi * (58 * t + 6 * (1 - np.exp(-t * 18)) / 18 * 10)) * np.exp(-t * 2.6)
    stroke = band(shape(load("Cinematic percussion loop 2.wav", start, 0.45), 0.45, 0.3), 30, 1800)
    return shape(layer((stroke, 1, 0), (ring, 0.55, 0.01)), 1.8, 0.8)


def wind(length=30):
    """Air over the yard, in gusts. Every part of it goes round whole, so the loop has no seam. Made here."""
    t = np.arange(length * RATE) / (length * RATE)

    def gusts(*waves):
        return 0.55 + sum(a * np.sin(2 * np.pi * (n * t + p)) for n, a, p in waves)

    return (noise(length, 70, 260) * gusts((1, 0.2, 0.1), (3, 0.15, 0.6), (5, 0.08, 0.3))
            + 0.35 * noise(length, 350, 900) * gusts((2, 0.25, 0.4), (3, 0.15, 0.6), (7, 0.1, 0.8)) ** 2)


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    swish = lambda n, speed=1.0: shape(load(f"swish-{n}.wav", speed=speed), 0.5, 0.02)
    clash = lambda name, length=0.8: shape(strike(load(name), 0.3), length, 0.35)

    each("swing", -17, [swish(n) for n in (3, 9, 7, 1, 6, 4)])
    each("heavyswing", -14, [
        layer((swish(3, 0.55), 1, 0), (load("tube-plastic-whoosh-01.wav", speed=0.8), 0.5, 0)),
        layer((swish(9, 0.55), 1, 0), (load("tube-plastic-whoosh-02.wav", speed=0.8), 0.5, 0)),
        swish(7, 0.5),
        swish(8, 0.5)])
    each("cut", -12, [
        layer((hit(26, 0.2), 0.8, 0), (shape(strike(load(f"apple-cut-0{a}.wav")), 0.3), 0.7, 0), (flesh(at, 0.3), 0.45, 0.02))
        for a, at in ((1, 3.6), (2, 7.6), (3, 14.7), (1, 22.6))])
    each("blunt", -11, [hit(n) for n in (14, 15, 17, 22, 31, 33)])
    each("plate", -11, [
        layer((hit(h, 0.25), 0.7, 0), (shape(strike(load(m)), 0.45, 0.25), 0.7, 0))
        for h, m in ((28, "bfh1_metal_hit_02.ogg"), (23, "bfh1_metal_hit_05.ogg"),
                     (27, "bfh1_hit_11.ogg"), (30, "bfh1_metal_falling_05.ogg"))])
    each("clash", -14, [clash(n) for n in (
        "sword_clash.1.ogg", "sword_clash.10.ogg", "sword_clash.2.ogg", "sword_clash.4.ogg",
        "sword-clash-02.wav", "sword-clash-01.wav")])
    each("bow", -14, [bow(p) for p in (98, 105, 92)])
    each("throw", -18, [swish(n, 1.15) for n in (10, 11, 2)])
    each("pierce", -13, [
        layer((shape(strike(load(f"apple-cut-0{a}.wav")), 0.25), 0.8, 0), (hit(h, 0.15), 0.6, 0))
        for a, h in ((1, 32), (2, 26), (3, 12))])
    each("sever", -10, [
        layer((hit(h, 0.3), 1, 0), (shape(strike(load(w)), 0.3), 0.4, 0.01), (flesh(at, 0.7), 0.6, 0.05))
        for h, w, at in ((37, "bfh1_wood_breaking_04.ogg", 24.1), (25, "bfh1_wood_falling_01.ogg", 19.1),
                         (10, "bfh1_breaking_02.ogg", 26.9))])
    each("grunt", -17, [shape(strike(load(f"slightscream-{n:02}.flac"), 0.1), 0.7) for n in (3, 5, 8, 9, 10, 15)])
    each("fall", -13, [
        layer((shape(strike(load("boots-leather-jump-01.wav", speed=0.7)), 0.5), 1, 0),
              (shape(strike(load(f"hit{h}.mp3.flac", speed=0.6)), 0.4), 0.45, 0),
              (shape(strike(load(f"cloth-pouch-shake-0{c}.wav")), 0.3), 0.3, 0.07))
        for h, c in ((17, 1), (22, 2), (18, 1))])
    each("drop", -17, [shape(strike(load(n), 0.2), 0.9, 0.3) for n in (
        "bfh1_metal_falling_05.ogg", "bfh1_metal_falling_03.ogg", "bfh1_falling_07.ogg")])
    each("run", -18, [step(4, 0.17, 1.0), step(4, 0.16, 1.1), step(5, 0.165, 0.95)])
    each("drum", -10, [drum(1.09), drum(9.49)])

    save("wind", wind(), -22, rms=True)
    save("fire", load("fire.wav"), -22, rms=True)
    save("music", shape(load("self_discipline.flac"), 105, 3, 0.5), -16, rms=True)


main()
