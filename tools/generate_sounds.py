#!/usr/bin/env python3
"""Synthesises the game's sound effects into game/audio/*.wav (16-bit mono, 22.05 kHz).

Run from the repository root: python3 tools/generate_sounds.py
"""
import math
import pathlib
import random
import struct
import wave

OUT = pathlib.Path(__file__).resolve().parent.parent / "game" / "audio"
RATE = 22050


def write(name, samples):
    OUT.mkdir(parents=True, exist_ok=True)
    peak = max(1e-9, max(abs(s) for s in samples))
    with wave.open(str(OUT / f"{name}.wav"), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(b"".join(struct.pack("<h", int(max(-1, min(1, s / peak * 0.8)) * 32767)) for s in samples))


def tone(freq, dur, decay=6.0, vibrato=0.0, glide=0.0):
    n = int(RATE * dur)
    out = []
    phase = 0.0
    for i in range(n):
        t = i / RATE
        f = freq * (1 + glide * t / dur) + vibrato * math.sin(2 * math.pi * 7 * t) * freq * 0.02
        phase += 2 * math.pi * f / RATE
        env = math.exp(-decay * t / dur) * min(1.0, t * 200)
        out.append(math.sin(phase) * env + 0.25 * math.sin(2 * phase) * env)
    return out


def concat(*parts):
    out = []
    for p in parts:
        out.extend(p)
    return out


def mix_at(base, part, start):
    n = int(RATE * start)
    base.extend([0.0] * max(0, n + len(part) - len(base)))
    for i, s in enumerate(part):
        base[n + i] += s
    return base


def main():
    random.seed(7)

    # select: short bright blip
    write("select", tone(880, 0.09, decay=5))

    # move: soft wooden tick
    move = [random.uniform(-1, 1) * math.exp(-i / 350) * 0.6 for i in range(int(RATE * 0.08))]
    move = [m + t for m, t in zip(move, tone(220, 0.08, decay=8) + [0] * 2000)]
    write("move", move)

    # capture: pop with a falling tone
    pop = tone(520, 0.18, decay=7, glide=-0.5)
    noise = [random.uniform(-1, 1) * math.exp(-i / 500) * 0.5 for i in range(int(RATE * 0.1))]
    write("capture", mix_at(list(pop), noise, 0.0))

    # wrong: gentle low wobble, never harsh
    write("wrong", tone(196, 0.28, decay=3, vibrato=1.0))

    # success: happy rising arpeggio
    notes = [523.25, 659.25, 783.99, 1046.5]
    success = []
    for i, f in enumerate(notes):
        mix_at(success, tone(f, 0.28 if i < 3 else 0.5, decay=4), i * 0.12)
    write("success", success)

    # promote: sparkle glide
    sparkle = []
    for i, f in enumerate([784, 988, 1175, 1568, 1976]):
        mix_at(sparkle, tone(f, 0.18, decay=5), i * 0.07)
    write("promote", sparkle)

    print(f"Wrote 6 files to {OUT}")


if __name__ == "__main__":
    main()
