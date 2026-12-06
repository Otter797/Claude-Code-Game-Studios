"""Synthesizes Gravelight's placeholder sound effects (build step 6) as 16-bit mono WAVs.

Standard library only, deterministic (fixed seeds). Stand-ins until the sound list in
design/model-list.md section 9 is sourced. Run from the repo root:

    python tools/audio/gen_sfx.py

Writes Assets/Gravelight/Audio/*.wav (overwrites).
"""
import math
import os
import random
import struct
import wave

RATE = 44100
OUT = os.path.join("Assets", "Gravelight", "Audio")


def write(name, samples, peak=0.9):
    """Normalises to `peak` and writes a 16-bit mono WAV."""
    top = max(1e-9, max(abs(s) for s in samples))
    scale = peak / top
    os.makedirs(OUT, exist_ok=True)
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(b"".join(struct.pack("<h", int(max(-1.0, min(1.0, s * scale)) * 32767)) for s in samples))


def n(seconds):
    return int(seconds * RATE)


def noise(count, rng):
    return [rng.uniform(-1.0, 1.0) for _ in range(count)]


def lowpass(x, cutoff):
    """One-pole low-pass; cutoff in Hz (scalar or per-sample list)."""
    out, y = [], 0.0
    for i, s in enumerate(x):
        c = cutoff[i] if isinstance(cutoff, list) else cutoff
        a = 1.0 - math.exp(-2.0 * math.pi * c / RATE)
        y += a * (s - y)
        out.append(y)
    return out


def highpass(x, cutoff):
    low = lowpass(x, cutoff)
    return [a - b for a, b in zip(x, low)]


def bandpass(x, lo, hi):
    return lowpass(highpass(x, lo), hi)


def env_ad(count, attack, decay_power=1.0):
    """Attack (seconds) then a decay to zero shaped by decay_power."""
    a = max(1, n(attack))
    out = []
    for i in range(count):
        if i < a:
            out.append(i / a)
        else:
            t = (i - a) / max(1, count - a)
            out.append((1.0 - t) ** decay_power)
    return out


def mul(x, e):
    return [a * b for a, b in zip(x, e)]


def add(*xs):
    length = max(len(x) for x in xs)
    return [sum(x[i] for x in xs if i < len(x)) for i in range(length)]


def sine(freq, count, phase=0.0):
    return [math.sin(phase + 2 * math.pi * (freq[i] if isinstance(freq, list) else freq) * i / RATE) for i in range(count)]


def chirp(f0, f1, count):
    out, ph = [], 0.0
    for i in range(count):
        f = f0 + (f1 - f0) * i / count
        ph += 2 * math.pi * f / RATE
        out.append(math.sin(ph))
    return out


def loop_fade(x, seconds=0.25):
    """Crossfades the tail into the head so the clip loops without a click."""
    k = n(seconds)
    head, body, tail = x[:k], x[k:-k], x[-k:]
    mixed = [tail[i] * (1 - i / k) + head[i] * (i / k) for i in range(k)]
    return mixed + body


def swing(rng, length=0.32, lo=500, hi=2600):
    c = n(length)
    sweep = [lo + (hi - lo) * math.sin(math.pi * i / c) for i in range(c)]
    return mul(lowpass(highpass(noise(c, rng), 250), sweep), env_ad(c, length * 0.45, 2.0))


def main():
    rng = random.Random(7)

    write("sword_swing", swing(rng))
    write("dodge", swing(rng, 0.22, 300, 1400), 0.6)

    c = n(0.35)
    thud = mul(chirp(140, 55, c), env_ad(c, 0.004, 3.0))
    crack = mul(bandpass(noise(c, rng), 600, 3000), env_ad(c, 0.002, 12.0))
    write("hit_flesh", add(thud, [s * 0.6 for s in crack]))

    c = n(0.9)
    partials = [(523, 1.0), (1311, 0.6), (2203, 0.45), (3517, 0.3), (4889, 0.2)]
    clang = add(*[mul([s * amp for s in sine(f, c)], env_ad(c, 0.001, 2.5 + f / 1500)) for f, amp in partials])
    clang = add(clang, mul(highpass(noise(c, rng), 2000), env_ad(c, 0.001, 30.0)))
    write("block_clang", clang, 0.8)

    for k in range(3):
        c = n(0.16)
        step = mul(bandpass(noise(c, rng), 80 + 30 * k, 900 + 200 * k), env_ad(c, 0.003, 6.0))
        write(f"footstep_stone_{k + 1}", step, 0.55)

    c = n(0.06)
    write("lock_click", mul(bandpass(noise(c, rng), 2500, 9000), env_ad(c, 0.001, 8.0)), 0.6)
    c = n(0.5)
    clunk = add(mul(chirp(220, 120, c), env_ad(c, 0.002, 4.0)),
                [s * 0.5 for s in mul(bandpass(noise(c, rng), 1500, 6000), env_ad(c, 0.001, 20.0))])
    write("lock_open", clunk, 0.7)

    c = n(0.7)
    zap = add(mul(chirp(1800, 300, c), env_ad(c, 0.01, 1.5)),
              mul(bandpass(noise(c, rng), 1500, 7000), env_ad(c, 0.01, 2.0)))
    write("bolt_cast", zap, 0.6)

    c = n(1.1)
    rumble = lowpass(noise(c, rng), 300)
    trem = [0.6 + 0.4 * math.sin(2 * math.pi * 22 * i / RATE) for i in range(c)]
    write("hound_growl", mul(mul(rumble, trem), env_ad(c, 0.15, 1.2)), 0.8)

    c = n(0.9)
    vib = [900 + 250 * math.sin(2 * math.pi * 9 * i / RATE) for i in range(c)]
    shriek = add(mul(sine(vib, c), env_ad(c, 0.05, 1.5)),
                 [s * 0.7 for s in mul(bandpass(noise(c, rng), 1200, 5000), env_ad(c, 0.05, 1.5))])
    write("ghoul_screech", shriek, 0.7)

    c = n(0.9)
    pings = []
    for k in range(5):
        start = n(0.07 * k + rng.uniform(0, 0.03))
        f = rng.uniform(3200, 5200)
        cc = c - start
        ping = mul(sine(f, cc), env_ad(cc, 0.001, 10.0))
        pings.append([0.0] * start + ping)
    write("coins", add(*pings), 0.6)

    c = n(2.0)
    fall = mul(chirp(1400, 500, c // 8), env_ad(c // 8, 0.001, 3.0))
    write("drip", fall + [0.0] * (c - len(fall)), 0.4)

    # Lockpicking: a metal snap, and a gritty scrape while the pick strains.
    c = n(0.35)
    snap = add(mul(highpass(noise(c, rng), 3000), env_ad(c, 0.0005, 25.0)),
               [s * 0.5 for s in mul(sine(3900, c), env_ad(c, 0.0005, 6.0))],
               [s * 0.3 for s in mul(sine(6100, c), env_ad(c, 0.0005, 9.0))])
    write("pick_snap", snap, 0.75)
    c = n(0.3)
    grit = [0.0] * c
    for _ in range(40):
        at = rng.randrange(0, c - n(0.004))
        for i in range(n(0.003)):
            grit[at + i] += rng.uniform(-1, 1)
    scrape = add(mul(bandpass(noise(c, rng), 1800, 6000), env_ad(c, 0.03, 1.5)), [s * 0.6 for s in bandpass(grit, 2000, 8000)])
    write("pick_strain", scrape, 0.45)

    # A great bronze bell, three strikes (the bells at 15 minutes).
    c = n(6.0)
    strike = n(1.6)
    partials = [(110, 1.0), (220, 0.7), (264, 0.45), (330, 0.35), (440, 0.25), (587, 0.15), (880, 0.08)]
    one = add(*[mul([s * amp for s in sine(f, strike + n(2.8))], env_ad(strike + n(2.8), 0.004, 1.6 + f / 400)) for f, amp in partials])
    bell = [0.0] * c
    for k in range(3):
        start = k * strike
        for i, s in enumerate(one):
            if start + i < c:
                bell[start + i] += s
    write("bell_toll", bell, 0.8)

    # Loops. (The wind loop is gone: in game it read as static. Designer, 2026-12-05.)
    c = n(10.25)
    noise(c, rng)   # keep the random stream where the wind used to draw from it, so the clips after it stay the same

    c = n(6.25)
    # A soft flame: a low breathing rush with a few rounded pops (playtest 2026-12-04: the old
    # 140 sharp high-passed bursts read as clicking).
    breath = [0.6 + 0.4 * math.sin(2 * math.pi * 0.23 * i / RATE + 1.3 * math.sin(2 * math.pi * 0.07 * i / RATE)) for i in range(c)]
    rush = mul(bandpass(noise(c, rng), 120, 900), breath)
    pops = [0.0] * c
    for _ in range(22):
        at = rng.randrange(0, c - n(0.05))
        size = n(rng.uniform(0.012, 0.035))
        amp = rng.uniform(0.15, 0.5) ** 1.5
        for i in range(size):
            pops[at + i] += amp * rng.uniform(-1, 1) * (1 - i / size) ** 2
    write("torch_crackle", loop_fade(add(rush, [s * 0.9 for s in bandpass(pops, 250, 1800)])), 0.5)

    # The safe's dial (added last so the sounds above keep their random numbers).
    # A number passing: a tiny dry tick. The right number: a lower, fuller click as the wheel's gate takes the fence.
    c = n(0.03)
    write("dial_tick", mul(bandpass(noise(c, rng), 3500, 9000), env_ad(c, 0.0005, 10.0)), 0.22)
    c = n(0.14)
    catch = add(mul(sine(310, c), env_ad(c, 0.001, 7.0)),
                [s * 0.8 for s in mul(bandpass(noise(c, rng), 900, 4200), env_ad(c, 0.0008, 9.0))])
    write("dial_click", catch, 0.6)
    c = n(0.3)
    drop = add(mul(chirp(160, 90, c), env_ad(c, 0.002, 3.5)),
               [s * 0.6 for s in mul(bandpass(noise(c, rng), 500, 2600), env_ad(c, 0.001, 6.0))])
    write("dial_reset", drop, 0.55)

    print("Wrote", len(os.listdir(OUT)), "files to", OUT)


if __name__ == "__main__":
    main()
