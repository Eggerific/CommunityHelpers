"""Makes Bubbles the goldfish's sounds (a rising "bloop" for the jump, a soft splash) in Assets/Sounds.

Synthesized from scratch, so there's no license to track. Standard library only.
Run from the project root:  python Tools/make_fish_sounds.py
Tweak the numbers below and run it again; Unity re-imports the files.
"""
import math
import os
import random
import struct
import wave

RATE = 22050
OUT = os.path.join("Assets", "Sounds")


def save(name, samples, volume):
    path = os.path.join(OUT, name)
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(b"".join(struct.pack("<h", int(max(-1.0, min(1.0, s)) * volume * 32767)) for s in samples))
    print("wrote", path)


def bloop(f0, f1, seconds):
    """A water-drop "bloop": a sine whose pitch rises quickly, with a fast fade."""
    out, phase = [], 0.0
    n = int(RATE * seconds)
    for i in range(n):
        t = i / RATE
        k = t / seconds
        freq = f0 + (f1 - f0) * (1 - (1 - k) ** 3)
        phase += 2 * math.pi * freq / RATE
        env = min(1.0, t / 0.004) * (1 - k) ** 2
        out.append(math.sin(phase) * env)
    return out


def mix(base, other, at):
    start = int(RATE * at)
    out = base + [0.0] * max(0, start + len(other) - len(base))
    for i, s in enumerate(other):
        out[start + i] += s
    return out


def splash(seconds=0.45, seed=3):
    """Soft filtered noise that fades out, with a few little drops on top."""
    rnd = random.Random(seed)
    out, low = [], 0.0
    n = int(RATE * seconds)
    for i in range(n):
        t = i / RATE
        low += 0.18 * (rnd.uniform(-1, 1) - low)  # one-pole low-pass: a "shh" rather than a hiss
        env = min(1.0, t / 0.01) * math.exp(-t * 9)
        out.append(low * env * 2.2)
    for at, f in ((0.05, 900), (0.12, 1300), (0.2, 1100)):
        out = mix(out, [s * 0.35 for s in bloop(f, f * 1.6, 0.07)], at)
    return out


def main():
    os.makedirs(OUT, exist_ok=True)
    save("fish_jump.wav", mix(bloop(380, 1100, 0.16), [s * 0.6 for s in bloop(500, 1400, 0.12)], 0.09), 0.45)
    save("fish_splash.wav", splash(), 0.5)


if __name__ == "__main__":
    main()
