"""Synthesizes Gravelight's placeholder sound effects (build step 6) as 16-bit mono WAVs.

Standard library only, deterministic (fixed seeds). Stand-ins until the sound list in
design/model-list.md section 9 is sourced. Run from the repo root:

    python tools/audio/gen_sfx.py

Writes Assets/Gravelight/Audio/*.wav (overwrites). With names of sets (see SETS at the end)
only those are made:

    python tools/audio/gen_sfx.py skulls
"""
import math
import os
import random
import struct
import sys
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

    # The trapped chest (added last, as above).
    # A tight cord that is plucked: a short hard twang, its overtones gone first. A slack one: a dull thud and a low flutter.
    c = n(0.42)
    taut = add(*[mul([s * amp for s in sine(330 * k * (1 + 0.0009 * k * k), c)], env_ad(c, 0.0012, 5.0 + 2.2 * k)) for k, amp in ((1, 1.0), (2, 0.55), (3, 0.42), (4, 0.2), (5, 0.16), (7, 0.08))])
    write("cord_taut", add(taut, [s * 0.35 for s in mul(bandpass(noise(c, rng), 1200, 5200), env_ad(c, 0.0006, 26.0))]), 0.6)
    c = n(0.5)
    flutter = [0.5 + 0.5 * math.cos(2 * math.pi * 11 * i / RATE) for i in range(c)]
    slack = add(mul(chirp(104, 74, c), env_ad(c, 0.004, 5.5)),
                [s * 0.7 for s in mul(mul(bandpass(noise(c, rng), 160, 900), flutter), env_ad(c, 0.004, 3.2))])
    write("cord_slack", slack, 0.6)

    # Shears through a cord: the blades slide on each other, bite, and click shut.
    c = n(0.24)
    slide = mul(bandpass(noise(c, rng), 3200, 9500), env_ad(c, 0.05, 5.0))
    shut = [0.0] * n(0.055) + add(mul(sine(2350, n(0.12)), env_ad(n(0.12), 0.0006, 9.0)), mul(sine(3720, n(0.12)), env_ad(n(0.12), 0.0006, 12.0)),
                                  [s * 1.3 for s in mul(bandpass(noise(n(0.12), rng), 900, 6000), env_ad(n(0.12), 0.0008, 14.0))])
    write("shears_snip", add([s * 0.8 for s in slide], [s * 0.7 for s in shut]), 0.6)

    # A slow match catches: a spit, then a hiss that settles. And how it goes on: a soft hiss that crackles, faded at both ends
    # so that one can begin before the last has gone.
    c = n(0.9)
    flare = mul(bandpass(noise(c, rng), 1500, [9000 - 5500 * i / c for i in range(c)]), env_ad(c, 0.02, 2.4))
    write("match_lit", add(flare, [s * 0.8 for s in mul(bandpass(noise(c, rng), 300, 1500), env_ad(c, 0.004, 16.0))]), 0.55)
    c = n(0.95)
    hiss = bandpass(noise(c, rng), 2200, 6500)
    spits = [0.0] * c
    for _ in range(13):
        at = rng.randrange(0, c - n(0.012))
        size = n(rng.uniform(0.002, 0.009))
        amp = rng.uniform(0.4, 1.6)
        for i in range(size):
            spits[at + i] += amp * rng.uniform(-1, 1) * (1 - i / size) ** 2
    swell = [math.sin(math.pi * i / c) ** 0.7 for i in range(c)]
    write("match_burns", mul(add([s * 0.5 for s in hiss], bandpass(spits, 900, 7000)), swell), 0.4)

    # A small pot of powder goes off in a closed room: a crack, a thump, and what comes back from the walls.
    c = n(1.7)
    crack = mul(noise(c, rng), env_ad(c, 0.0004, 60.0))
    body = mul(lowpass(noise(c, rng), [2600 * math.exp(-5.0 * i / c) + 90 for i in range(c)]), env_ad(c, 0.002, 7.0))
    thump = mul(chirp(96, 34, c), env_ad(c, 0.003, 6.0))
    boom = add([s * 0.9 for s in crack], [s * 3.2 for s in body], [s * 0.9 for s in thump])
    for late, much in ((0.043, 0.34), (0.081, 0.26), (0.137, 0.2), (0.212, 0.14), (0.305, 0.09)):
        soft = lowpass(boom, 1500)
        boom = add(boom, [0.0] * n(late) + [s * much for s in soft[:c - n(late)]])
    write("powder_bang", [math.tanh(1.4 * s) for s in boom], 0.95)

    # A heavy lid goes up on dry hinges: a wooden groan that climbs, in small jerks, and a knock where it comes to rest.
    c = n(1.0)
    groan, ph = [], 0.0
    for i in range(c):
        t = i / c
        ph += (74 + 58 * t + 9 * math.sin(2 * math.pi * 3.1 * t)) / RATE
        groan.append((2.0 * (ph % 1.0) - 1.0) * (0.55 + 0.45 * math.sin(2 * math.pi * 17 * t * (1 + 0.4 * t))))
    groan = mul(bandpass(groan, 260, 1500), [math.sin(math.pi * min(1.0, i / (0.78 * c))) ** 0.8 if i < 0.78 * c else 0.0 for i in range(c)])
    knock = [0.0] * n(0.74) + mul(add(chirp(150, 88, n(0.2)), [s * 0.6 for s in bandpass(noise(n(0.2), rng), 200, 1400)]), env_ad(n(0.2), 0.002, 7.0))
    write("lid_rises", add(groan, [s * 0.75 for s in knock]), 0.6)

    # A hand feels its way along a wall. It slides: skin on dry wood.
    c = n(0.3)
    write("hand_slides", mul(bandpass(noise(c, rng), 1500, 5200), [math.sin(math.pi * i / c) ** 2 for i in range(c)]), 0.25)

    # It presses something that holds fast: a dull knock against the wall.
    def knocks(low, seconds, bright):
        k = n(seconds)
        return mul(add(chirp(low * 1.5, low, k), [s * bright for s in bandpass(noise(k, rng), 180, 1100)]), env_ad(k, 0.002, 9.0))
    write("press_solid", knocks(84, 0.22, 0.45), 0.6)

    # Something that gives a little: it creaks as it goes in, and knocks hollow.
    c = n(0.34)
    creak, ph = [], 0.0
    for i in range(c):
        t = i / c
        ph += (96 - 34 * t + 7 * math.sin(2 * math.pi * 5 * t)) / RATE
        creak.append((2.0 * (ph % 1.0) - 1.0) * math.sin(math.pi * t) ** 0.7)
    write("press_gives", add([s * 0.8 for s in bandpass(creak, 420, 1900)], [0.0] * n(0.13) + [s * 0.9 for s in knocks(128, 0.24, 0.7)]), 0.6)

    # Something that is loose: the iron behind it rattles.
    def clinks(times, tones, seconds):
        out = [0.0] * n(seconds)
        for at, much in times:
            k = n(0.075)
            ring = mul(add(*[[s * share for s in sine(f * rng.uniform(0.985, 1.015), k)] for f, share in tones]), env_ad(k, 0.0004, 7.0))
            tick = mul(bandpass(noise(k, rng), 2200, 9000), env_ad(k, 0.0004, 26.0))
            for i in range(k):
                if n(at) + i < len(out):
                    out[n(at) + i] += much * (ring[i] + 0.8 * tick[i])
        return out
    iron = [(1870, 0.5), (3140, 0.35), (4730, 0.2)]
    write("press_loose", add([s * 0.8 for s in knocks(118, 0.25, 0.8)],
                             clinks([(0.02, 0.55), (0.075, 0.8), (0.118, 0.5), (0.171, 0.42), (0.232, 0.25), (0.31, 0.14)], iron, 0.46)), 0.6)

    # A hidden catch springs: a heavy iron bolt snaps back, and its spring hums after it.
    c = n(0.7)
    hum = mul(add(sine([212 + 5 * math.sin(2 * math.pi * 23 * i / RATE) for i in range(c)], c), [0.5 * s for s in sine(431, c)]), env_ad(c, 0.004, 5.0))
    snap = clinks([(0.0, 1.0), (0.021, 0.9), (0.094, 0.35)], [(980, 0.7), (2210, 0.5), (3620, 0.35), (5480, 0.2)], 0.7)
    write("catch_springs", add(snap, [s * 0.3 for s in hum], [s * 0.9 for s in knocks(96, 0.3, 0.8)]), 0.8)

    # A heap of stones is dragged over a stone floor.
    c = n(1.35)
    grind = bandpass(noise(c, rng), 90, 1300)
    jerks = lowpass([abs(s) ** 3 for s in noise(c, rng)], 14)
    top = max(jerks)
    slide = [math.sin(math.pi * min(1.0, i / c)) ** 0.6 * (0.35 + 0.65 * jerks[i] / top) for i in range(c)]
    write("stones_slide", add(mul(grind, slide), [0.0] * n(1.02) + [s * 0.5 for s in knocks(70, 0.3, 1.0)]), 0.7)

    # A rune wakes: a glass that is rubbed and struck at once, low and clear, with a breath in it. It is played at six notes.
    def glass(f, seconds, partials, attack):
        k = n(seconds)
        rings = []
        for times, share, fades in partials:
            ring = [math.sin(2 * math.pi * f * times * i / RATE + 0.22 * math.sin(2 * math.pi * 5.1 * i / RATE)) for i in range(k)]
            rings.append([share * s for s in mul(ring, env_ad(k, attack, fades))])
        return add(*rings)
    c = n(1.5)
    tone = glass(294.0, 1.5, [(1.0, 0.8, 2.6), (2.0, 0.34, 3.4), (2.756, 0.3, 5.5), (5.404, 0.14, 9.0), (0.5, 0.25, 2.2)], 0.012)
    breath = mul(bandpass(noise(c, rng), 900, 3200), env_ad(c, 0.03, 5.0))
    write("rune_tone", add(tone, [s * 0.16 for s in breath]), 0.7)

    # A ring of the ward breaks: it cracks, its glass falls through several notes, and the fire in the wood crackles out.
    c = n(1.6)
    crack = mul(noise(c, rng), env_ad(c, 0.0005, 38.0))
    fall = [0.0] * c
    for f, late, share in ((1480, 0.0, 0.5), (1175, 0.07, 0.45), (880, 0.15, 0.42), (587, 0.25, 0.4), (294, 0.37, 0.42)):
        note = glass(f, 1.1, [(1.0, 0.7, 5.0), (2.756, 0.3, 9.0)], 0.002)
        for i, s in enumerate(note):
            if n(late) + i < c:
                fall[n(late) + i] += share * s
    sparks = [0.0] * c
    for _ in range(46):
        at, k = int(c * (0.08 + 0.8 * rng.random() ** 1.6)), n(0.006 + 0.012 * rng.random())
        pop = mul(noise(k, rng), env_ad(k, 0.0003, 5.0))
        much = 0.55 * (1.0 - at / c)
        for i in range(k):
            if at + i < c:
                sparks[at + i] += much * pop[i]
    low = mul(chirp(118, 52, c), env_ad(c, 0.004, 9.0))
    write("ward_breaks", add([s * 0.55 for s in crack], fall, highpass(sparks, 700), [s * 0.8 for s in low]), 0.8)

    # It flares up against who touched it wrongly: the air is drawn in, and strikes.
    c = n(1.5)
    draws = [min(1.0, i / n(0.1)) ** 2 if i < n(0.1) else (1.0 - (i - n(0.1)) / (c - n(0.1))) ** 4.0 for i in range(c)]
    wind = mul(lowpass(noise(c, rng), [500 + 5200 * d for d in draws]), draws)
    strike = [0.0] * n(0.085) + mul(chirp(140, 31, c - n(0.085)), env_ad(c - n(0.085), 0.003, 4.5))
    howl = mul(add(sine([196 - 60 * i / c for i in range(c)], c), sine([277 - 90 * i / c for i in range(c)], c)), [0.5 * d for d in draws])
    write("ward_flares", [math.tanh(1.3 * s) for s in add([s * 1.5 for s in wind], [s * 1.1 for s in strike], [s * 0.6 for s in howl])], 0.92)

    for made in SETS.values():
        made()
    print("Wrote", len(os.listdir(OUT)), "files to", OUT)


# ---------------------------------------------------------------------------------------------
# Sets for the minigames that are played on the things themselves. Each has its own dice, so that a
# new one changes nothing about the others.

def resonate(x, f, width):
    """What a throat does to breath: it lets through what is near `f` (Hz, scalar or per-sample list)."""
    r = math.exp(-math.pi * width / RATE)
    out, a, b = [], 0.0, 0.0
    for i, s in enumerate(x):
        y = (1.0 - r) * s + 2.0 * r * math.cos(2.0 * math.pi * (f[i] if isinstance(f, list) else f) / RATE) * a - r * r * b
        out.append(y)
        a, b = y, a
    return out


def echoes(x, times, soft=1700):
    """A vault answers: later, weaker and duller. `times` = (seconds, share)."""
    out = list(x) + [0.0] * n(max(t for t, _ in times))
    dull = lowpass(x, soft)
    for late, much in times:
        k = n(late)
        for i, s in enumerate(dull):
            out[k + i] += much * s
    return out


VAULT = ((0.047, 0.3), (0.083, 0.26), (0.131, 0.22), (0.197, 0.17), (0.283, 0.12), (0.391, 0.08), (0.52, 0.05))
VOWELS = {"a": (820, 1250, 2600), "e": (520, 1850, 2550), "i": (330, 2250, 2950), "o": (480, 880, 2400), "u": (340, 760, 2250)}
HISSES = {"s": (4600, 9000, 0.075), "sh": (2100, 5200, 0.09), "f": (1500, 7000, 0.06), "th": (1200, 6000, 0.05), "t": (2600, 8000, 0.022)}


def whisper(rng, syllables, throat):
    """Words without a voice: breath through a mouth. `syllables` = (consonant, vowel, seconds); a larger `throat` is a deeper one."""
    levels, tones, hisses = [], ([], [], []), []
    for consonant, vowel, seconds in syllables:
        at = len(levels)
        if consonant in HISSES:
            lo, hi, long = HISSES[consonant]
            hisses.append((at, consonant))
            pause = n(long)
            levels += [0.06] * pause
            for k in range(3):
                tones[k].extend([VOWELS[vowel][k] / throat] * pause)
        c = n(seconds)
        levels += [math.sin(math.pi * (i + 0.5) / c) ** 0.6 for i in range(c)]
        for k in range(3):
            tones[k].extend([VOWELS[vowel][k] / throat] * c)
    count = len(levels)
    breath = mul(noise(count, rng), lowpass(levels, 30))
    glide = [lowpass([t - row[0] for t in row], 14) for row in tones]
    out = [0.0] * count
    for row, first, width, share in zip(glide, (tones[k][0] for k in range(3)), (110, 150, 210), (1.0, 0.75, 0.5)):
        part = resonate(breath, [g + first for g in row], width)
        out = [o + share * p for o, p in zip(out, part)]
    top = max(1e-9, max(abs(s) for s in out))
    out = [s / top for s in out]
    for at, consonant in hisses:
        lo, hi, long = HISSES[consonant]
        c = n(long * 1.5)
        hiss = mul(bandpass(noise(c, rng), lo / throat ** 0.5, hi), [math.sin(math.pi * (i + 0.5) / c) for i in range(c)])
        for i, s in enumerate(hiss):
            if at + i < count:
                out[at + i] += 0.55 * s
    return highpass(out, 180)


def skulls():
    rng = random.Random(21)
    voices = {
        "monk": (1.12, [("th", "e", 0.1), ("f", "e", 0.2), ("s", "i", 0.12), ("", "o", 0.17), ("", "i", 0.27)]),
        "knight": (1.0, [("s", "i", 0.12), ("", "o", 0.13), ("t", "e", 0.14), ("sh", "a", 0.25), ("", "e", 0.2)]),
        "maiden": (0.8, [("sh", "i", 0.15), ("", "e", 0.1), ("s", "a", 0.2), ("t", "i", 0.12), ("", "i", 0.3)]),
        "king": (1.32, [("f", "o", 0.22), ("", "a", 0.18), ("s", "o", 0.16), ("th", "u", 0.36)]),
    }
    for name, (throat, words) in voices.items():
        said = whisper(rng, words, throat)
        # Under it the bone hums, so low that it is felt more than heard.
        c = len(said)
        hum = mul(add(sine(74.0 / throat, c), [0.6 * s for s in sine(76.3 / throat, c)]), [math.sin(math.pi * (i + 0.5) / c) for i in range(c)])
        write("skull_" + name, echoes(add(said, [s * 0.22 for s in hum]), VAULT), 0.62)

    # A candle is set on a skull: wax on bone, which is hollow.
    c = n(0.16)
    tock = mul(add(chirp(430, 330, c), [0.5 * s for s in chirp(905, 760, c)]), env_ad(c, 0.0015, 14.0))
    scrape = mul(bandpass(noise(c, rng), 700, 3400), env_ad(c, 0.004, 9.0))
    write("candle_set", echoes(add(tock, [s * 0.7 for s in scrape]), ((0.047, 0.16), (0.09, 0.1), (0.15, 0.06))), 0.5)

    # The true flame leaps up: a warm gust, and the bone rings with it.
    c = n(1.7)
    gust = [min(1.0, i / n(0.07)) * (1.0 - i / c) ** 2.2 for i in range(c)]
    fire = mul(lowpass(noise(c, rng), [260 + 3300 * g for g in gust]), gust)
    flutter = [0.75 + 0.25 * math.sin(2 * math.pi * (11 + 5 * i / c) * i / RATE) for i in range(c)]
    ring = add(*[[share * s for s in mul(sine(f, c, k), env_ad(c, 0.05 + 0.03 * k, 2.0 + 0.5 * k))] for k, (f, share) in enumerate(((220.0, 0.5), (330.0, 0.4), (440.6, 0.3), (659.0, 0.16), (881.0, 0.08)))])
    write("flame_leaps", echoes(add([s * 2.4 for s in mul(fire, flutter)], [s * 0.42 for s in ring]), VAULT[:4]), 0.75)

    # A false one turns cold: it hisses out, and something groans under it.
    c = n(1.5)
    out = [(1.0 - i / c) ** 1.6 for i in range(c)]
    hiss = mul(lowpass(highpass(noise(c, rng), 900), [900 + 6500 * o for o in out]), [o * min(1.0, i / n(0.02)) for i, o in enumerate(out)])
    groan = [0.0] * c
    for f, share in ((98.0, 1.0), (103.7, 0.8), (147.3, 0.35)):
        ph = 0.0
        for i in range(c):
            ph += f * (1.0 - 0.36 * i / c) / RATE
            groan[i] += share * (math.sin(2 * math.pi * ph) + 0.35 * math.sin(6 * math.pi * ph))
    groan = mul(groan, [math.sin(math.pi * min(1.0, (i + 0.5) / c)) ** 0.7 for i in range(c)])
    write("flame_dies", echoes(add([s * 0.8 for s in hiss], [s * 0.34 for s in groan]), VAULT[:5]), 0.8)


def winch():
    rng = random.Random(34)

    # Iron on iron, at each of these times: how it rings, and how long that lasts.
    def strikes(times, tones, seconds, lasts=0.11, fades=6.0):
        out = [0.0] * n(seconds)
        for at, much in times:
            k = n(lasts)
            ring = mul(add(*[[s * share for s in sine(f * rng.uniform(0.975, 1.025), k)] for f, share in tones]), env_ad(k, 0.0005, fades))
            tick = mul(bandpass(noise(k, rng), 1500, 7600), env_ad(k, 0.0004, 26.0 * lasts / 0.11))
            for i in range(min(k, len(out) - n(at))):
                out[n(at) + i] += much * (ring[i] + 0.7 * tick[i])
        return out

    # Wood that is knocked, or the gate that strikes stone: low, and soon over.
    def thud(at, freq, lasts, seconds, much=1.0):
        k, out = n(lasts), [0.0] * n(seconds)
        body = mul(add(chirp(freq * 1.25, freq * 0.8, k), [0.35 * s for s in lowpass(noise(k, rng), freq * 6)]), env_ad(k, 0.002, 5.0))
        for i in range(min(k, len(out) - n(at))):
            out[n(at) + i] += much * body[i]
        return out

    def creak(f0, f1, lasts, seconds):
        k, ph, out = n(lasts), 0.0, [0.0] * n(seconds)
        for i in range(k):
            t = i / k
            ph += (f0 + (f1 - f0) * t + 6 * math.sin(2 * math.pi * 4.3 * t) + 3 * rng.uniform(-1, 1)) / RATE
            out[i] = (2.0 * (ph % 1.0) - 1.0) * math.sin(math.pi * t) ** 0.6
        return bandpass(out, 260, 1500)

    catch, chain = [(1430, 0.6), (2390, 0.4), (3870, 0.2)], [(790, 0.5), (1510, 0.5), (2730, 0.3)]
    heavy = [(305, 0.8), (652, 0.7), (1190, 0.5), (2120, 0.3)]

    # A spoke lifts the catch.
    write("winch_ticks", add(strikes([(0.0, 0.9), (0.043, 0.4)], catch, 0.17, 0.09, 8.0), thud(0.0, 205, 0.09, 0.17, 0.5)), 0.42)

    # The wheel is hauled on: it groans, the chain runs over its edge link by link, and the catch falls in behind the next spoke.
    links = [(0.03 + 0.052 * i + rng.uniform(-0.008, 0.008), 0.3 + 0.07 * i) for i in range(7)]
    haul = add([s * 0.75 for s in creak(58, 96, 0.38, 0.95)], [s * 0.55 for s in strikes(links, chain, 0.95)], strikes([(0.355, 1.0)], heavy, 0.95, 0.42, 5.0), thud(0.355, 88, 0.26, 0.95, 1.1))
    write("winch_hauls", echoes(haul, VAULT[:4]), 0.85)

    # The spokes tear away: the chain runs back rattling, and the gate drops onto what stops it.
    at, back = 0.0, []
    while at < 0.36:
        back.append((at, 0.35 + rng.uniform(0.0, 0.35)))
        at += 0.034 - 0.04 * at
    after = [(0.4 + 0.05 * i + rng.uniform(0.0, 0.02), 0.5 * 0.62 ** i) for i in range(6)]
    slip = add([s * 0.7 for s in strikes(back + after, chain, 1.05)], strikes([(0.37, 1.0)], [(148, 0.9), (322, 0.7), (684, 0.5), (1290, 0.3)], 1.05, 0.5, 4.5), thud(0.37, 61, 0.42, 1.05, 1.5))
    write("winch_slips", echoes(slip, VAULT[:4]), 0.9)

    # The gate is up: it strikes the stone over it, the iron hums, grit trickles down.
    up = add(strikes([(0.0, 1.0)], [(141, 1.0), (233, 0.7), (391, 0.5), (655, 0.35), (1120, 0.2)], 1.6, 1.3, 3.2), thud(0.0, 52, 0.5, 1.6, 1.6),
             [s * 0.4 for s in strikes([(0.21, 0.6), (0.34, 0.4), (0.52, 0.25)], chain, 1.6)])
    grit = [0.0] * n(1.6)
    for _ in range(70):
        first, k = n(rng.uniform(0.05, 1.3)), n(0.012)
        grain = mul(highpass(noise(k, rng), 2600), env_ad(k, 0.0005, 9.0))
        much = 0.16 * (1.0 - first / len(grit)) * rng.uniform(0.3, 1.0)
        for i in range(min(k, len(grit) - first)):
            grit[first + i] += much * grain[i]
    write("gate_up", echoes(add(up, grit), VAULT[:4]), 0.88)


# ---------- the puzzle box ----------

def puzzle():
    rng = random.Random(35)

    # Small brass that is struck: how it rings, and how long that lasts.
    def ting(at, tones, lasts, fades, seconds, much=1.0, tick=0.5):
        k, out = n(lasts), [0.0] * n(seconds)
        ring = mul(add(*[[s * share for s in sine(f, k)] for f, share in tones]), env_ad(k, 0.0006, fades))
        hit = mul(bandpass(noise(k, rng), 2200, 8200), env_ad(k, 0.0004, 60.0 * lasts / 0.2))
        for i in range(min(k, len(out) - n(at))):
            out[n(at) + i] += much * (ring[i] + tick * hit[i])
        return out

    # A ring is pushed round: brass slides on brass over fine teeth, and it clicks home.
    seconds = 0.46
    slide = bandpass(noise(n(0.3), rng), 1900, 5200)
    slide = [s * 0.34 * math.sin(math.pi * min(1.0, i / len(slide))) ** 0.7 for i, s in enumerate(slide)] + [0.0] * (n(seconds) - n(0.3))
    teeth = [0.0] * n(seconds)
    for i in range(13):
        at = 0.018 + 0.27 * (0.5 - 0.5 * math.cos(math.pi * (i + 0.5) / 13))
        teeth = add(teeth, ting(at, [(3150 + rng.uniform(-160, 160), 0.6), (5230, 0.3)], 0.016, 9.0, seconds, 0.2, 0.8))
    home = ting(0.292, [(1240, 0.7), (2310, 0.6), (3890, 0.35)], 0.11, 9.0, seconds, 1.0, 0.8)
    write("box_turns", add(slide, teeth, home), 0.5)

    # A sun comes to the mark: a pin drops behind it, and the ring rings a little.
    seconds = 0.95
    sun = add(ting(0.0, [(622, 0.7), (1470, 0.5), (2890, 0.3)], 0.16, 8.0, seconds, 0.9, 0.9), ting(0.012, [(1865, 0.6), (2797, 0.45), (4402, 0.25), (5610, 0.12)], 0.9, 6.5, seconds, 0.55, 0.0))
    write("box_sun", sun, 0.55)

    # The lid springs open: the bolt goes back, the spring sings, the lid strikes its stop and hums.
    seconds = 1.5
    k, ph, spring = n(0.6), 0.0, []
    for i in range(k):
        t = i / RATE
        ph += (236 + 26 * math.exp(-t * 7) + 9 * math.sin(2 * math.pi * 13 * t) * math.exp(-t * 5)) / RATE
        spring.append((math.sin(2 * math.pi * ph) + 0.6 * math.sin(4.02 * math.pi * ph) + 0.4 * math.sin(6.07 * math.pi * ph)) * math.exp(-t * 6.0) * min(1.0, t / 0.004))
    spring = [0.42 * s for s in spring] + [0.0] * (n(seconds) - k)
    bolt = ting(0.0, [(183, 0.9), (412, 0.8), (930, 0.5), (2140, 0.3)], 0.26, 7.0, seconds, 1.0, 0.9)
    stop = ting(0.215, [(338, 0.7), (871, 0.7), (1654, 0.5), (2706, 0.35)], 0.85, 5.5, seconds, 0.75, 0.7)
    write("box_opens", echoes(add(bolt, spring, stop), VAULT[:3]), 0.8)


# ------------------------------------------------------------------ the alchemist's seal

def seal():
    rng = random.Random(36)

    def put(out, at, what, much=1.0):
        first = n(at)
        for i in range(min(len(what), len(out) - first)):
            out[first + i] += much * what[i]
        return out

    # A glazed jar is touched to wood: it clinks, dully, for it is full.
    seconds = 0.3
    k = n(0.13)
    clink = mul(add(*[[s * share for s in sine(f, k)] for f, share in ((1180, 0.6), (2630, 0.45), (4120, 0.25))]), env_ad(k, 0.0007, 9.0))
    knock = mul(add(chirp(265, 170, k), [0.5 * s for s in lowpass(noise(k, rng), 900)]), env_ad(k, 0.0015, 8.0))
    jar = put(put([0.0] * n(seconds), 0.0, add(clink, [1.1 * s for s in knock])), 0.052, add([0.35 * s for s in clink], [0.4 * s for s in knock]))
    write("jar_taken", jar, 0.42)

    # Grains run over its lip into an iron dish.
    seconds = 0.62
    runs = [0.0] * n(seconds)
    for _ in range(420):
        at = 0.02 + 0.43 * rng.random()
        k = n(rng.uniform(0.003, 0.009))
        much = math.sin(math.pi * min(1.0, (at + 0.04) / 0.5)) ** 0.7 * rng.uniform(0.2, 1.0)
        put(runs, at, mul(bandpass(noise(k, rng), rng.uniform(2300, 3900), 9000), env_ad(k, 0.0004, 6.0)), much)
    for _ in range(26):   # the dish rings a little under them
        k = n(0.05)
        put(runs, 0.03 + 0.42 * rng.random(), mul(sine(rng.choice((1890, 2740, 3510)) * rng.uniform(0.99, 1.01), k), env_ad(k, 0.0006, 7.0)), 0.13 * rng.uniform(0.4, 1.0))
    write("jar_pours", runs, 0.5)

    # The seal takes it in: a breath that is drawn, and a note like a wet finger on glass.
    seconds = 1.15
    k = n(seconds)
    swell = [math.sin(math.pi * min(1.0, (i / k) / 0.8)) ** 1.6 if i / k < 0.8 else 0.0 for i in range(k)]
    glass = add(*[[s * share for s in sine(f, k)] for f, share in ((587, 0.5), (590.6, 0.42), (880, 0.34), (1318, 0.18), (1762, 0.09))])
    breath = bandpass(noise(k, rng), 700, 2600)
    write("seal_drinks", echoes(mul(add(glass, [0.5 * s for s in breath]), swell), VAULT[:4]), 0.42)

    # It breaks: the mixture catches fire with a thump, roars up, crackles, and the glass note falls and is gone.
    seconds = 2.6
    k = n(seconds)
    out = [0.0] * k
    thump = mul(add(chirp(92, 41, n(0.5)), [0.4 * s for s in lowpass(noise(n(0.5), rng), 320)]), env_ad(n(0.5), 0.004, 4.5))
    put(out, 0.0, thump, 1.5)
    roar = add(lowpass(noise(k, rng), 620), [0.5 * s for s in bandpass(noise(k, rng), 500, 2400)])
    put(out, 0.0, [s * min(1.0, (i / RATE) / 0.05) * math.exp(-(i / RATE) * 2.5) * (0.8 + 0.2 * math.sin(2 * math.pi * 11 * i / RATE + 2 * math.sin(2 * math.pi * 3.1 * i / RATE))) for i, s in enumerate(roar)], 1.5)
    ph, fall = 0.0, []
    for i in range(k):
        t = i / RATE
        ph += 880 * 2 ** (-1.1 * t) / RATE
        fall.append((math.sin(2 * math.pi * ph) + 0.5 * math.sin(3.01 * math.pi * ph)) * math.exp(-t * 2.4) * min(1.0, t / 0.03))
    put(out, 0.02, fall, 0.34)
    for _ in range(90):   # sparks, and the wood under the burning lines
        at = rng.random() ** 1.6 * 2.2
        k2 = n(rng.uniform(0.004, 0.016))
        put(out, at, mul(bandpass(noise(k2, rng), 1300, 7600), env_ad(k2, 0.0003, 7.0)), 0.75 * rng.uniform(0.2, 1.0) * math.exp(-at * 0.7))
    write("seal_breaks", echoes(out, VAULT), 0.92)

    # A wrong mixture: it hisses and boils over.
    seconds = 1.9
    k = n(seconds)
    hiss = bandpass(noise(k, rng), 1500, 6800)
    out = [s * 0.75 * min(1.0, (i / RATE) / 0.02) * math.exp(-(i / RATE) * 2.1) for i, s in enumerate(hiss)]
    for _ in range(64):
        at = rng.random() ** 1.3 * 1.5
        lasts, low = rng.uniform(0.02, 0.06), rng.uniform(150, 520)
        bubble = mul(chirp(low, low * rng.uniform(1.6, 2.8), n(lasts)), env_ad(n(lasts), 0.004, 3.5))
        put(out, at, bubble, 0.75 * rng.uniform(0.3, 1.0) * math.exp(-at * 0.8))
    put(out, 0.0, mul(lowpass(noise(n(0.35), rng), 420), env_ad(n(0.35), 0.006, 5.0)), 1.4)
    write("seal_fumes", echoes(out, VAULT[:4]), 0.8)


def relic():
    rng = random.Random(37)

    def put(out, at, what, much=1.0):
        first = n(at)
        for i in range(min(len(what), len(out) - first)):
            out[first + i] += much * what[i]
        return out

    def rough(freq, count, much=0.35):
        """A voice that is not whole: a buzzing tone whose pitch and loudness are never still. `freq` = Hz for each sample."""
        shake, ph, out = lowpass(noise(count, rng), 24), 0.0, []
        top = max(1e-9, max(abs(s) for s in shake))
        for i in range(count):
            wild = shake[i] / top
            ph += freq[i] * (1.0 + 0.09 * wild) / RATE
            t = ph % 1.0
            out.append((2.0 * t - 1.0) * (1.0 - much + much * wild))
        return out

    def slope(points, count):
        """A line through (share of the time, value)."""
        out, k = [], 0
        for i in range(count):
            at = i / count
            while k + 2 < len(points) and at > points[k + 1][0]:
                k += 1
            (a, x), (b, y) = points[k], points[k + 1]
            out.append(x + (y - x) * max(0.0, min(1.0, (at - a) / (b - a))))
        return out

    def throat(voice, first, second):
        return add(resonate(voice, first, 90), [0.6 * s for s in resonate(voice, second, 160)])

    # Holy water on it: a hiss that spits, and something under it that does not like it.
    k = n(1.7)
    out = [s * 0.8 * min(1.0, (i / RATE) / 0.03) * math.exp(-(i / RATE) * 1.9) for i, s in enumerate(bandpass(noise(k, rng), 2300, 9500))]
    for _ in range(120):
        at = rng.random() ** 1.3 * 1.35
        k2 = n(rng.uniform(0.003, 0.012))
        put(out, at, mul(bandpass(noise(k2, rng), 1800, 9000), env_ad(k2, 0.0003, 6.0)), 0.9 * rng.uniform(0.2, 1.0) * math.exp(-at))
    k = n(1.1)
    voice = throat(rough(slope([(0, 84), (0.4, 101), (1, 62)], k), k), slope([(0, 420), (0.4, 610), (1, 330)], k), slope([(0, 1150), (0.5, 1500), (1, 900)], k))
    put(out, 0.12, mul(voice, [math.sin(math.pi * i / k) ** 1.4 for i in range(k)]), 1.7)
    write("relic_hisses", echoes(out, VAULT[:4]), 0.72)

    # It wakes in the hands: metal rings, and a deep breath is drawn that ends as a growl.
    k = n(2.0)
    out = [0.0] * k
    for f, share, dies in ((137, 1.0, 1.9), (211, 0.7, 2.4), (356, 0.4, 3.4), (613, 0.2, 5.0)):
        put(out, 0.0, [s * share * 0.33 * math.exp(-(i / RATE) * dies) * min(1.0, i / n(0.004)) for i, s in enumerate(sine(f, k))])
    voice = throat(rough(slope([(0, 47), (0.35, 68), (1, 39)], k), k, 0.5), slope([(0, 240), (0.4, 520), (1, 260)], k), slope([(0, 800), (0.4, 1250), (1, 700)], k))
    put(out, 0.02, mul(voice, [min(1.0, (i / k) / 0.3) ** 1.5 * (1.0 - i / k) ** 0.8 for i in range(k)]), 6.5)
    breath = resonate(noise(k, rng), slope([(0, 500), (0.3, 1500), (1, 420)], k), 300)
    put(out, 0.0, mul(breath, [min(1.0, (i / k) / 0.2) * (1.0 - i / k) ** 1.6 for i in range(k)]), 2.2)
    write("relic_wakes", echoes(out, VAULT), 0.85)

    # One beat of a heart that is not there.
    out = [0.0] * n(0.6)
    for at, much, f in ((0.0, 1.0, 74), (0.2, 0.72, 60)):
        k = n(0.24)
        put(out, at, mul(add(chirp(f, f * 0.52, k), [0.42 * s for s in chirp(2 * f, 1.2 * f, k)], [0.35 * s for s in lowpass(noise(k, rng), 210)]), env_ad(k, 0.006, 3.6)), much)
    write("relic_beats", out, 0.6)

    # It writhes: a strained cry in metal, with a rasp in it.
    k = n(1.05)
    voice = throat(rough(slope([(0, 96), (0.3, 158), (0.62, 131), (1, 74)], k), k, 0.45), slope([(0, 360), (0.35, 760), (1, 380)], k), slope([(0, 1300), (0.35, 1900), (1, 1050)], k))
    shape = [math.sin(math.pi * min(1.0, i / k)) ** 0.8 for i in range(k)]
    out = mul(voice, shape)
    put(out, 0.0, mul(resonate(noise(k, rng), slope([(0, 900), (0.4, 2400), (1, 1100)], k), 420), shape), 0.5)
    for f, share in ((523, 0.05), (789, 0.035), (1187, 0.02)):
        put(out, 0.04, mul(sine(slope([(0, f * 0.94), (0.4, f * 1.05), (1, f * 0.9)], k), k), [s * share for s in shape]))
    write("relic_writhes", echoes(out, VAULT[:4]), 0.75)

    # The curse lets go: one long breath out, a note that sinks with it, and a small clear bell when it is quiet.
    k = n(1.7)
    fades = [min(1.0, (i / k) / 0.06) * (1.0 - i / k) ** 1.3 for i in range(k)]
    out = mul(resonate(noise(k, rng), slope([(0, 1500), (0.5, 760), (1, 320)], k), 260), fades)
    out = [2.6 * s for s in out] + [0.0] * n(1.3)
    voice = throat(rough(slope([(0, 118), (0.4, 76), (1, 38)], k), k, 0.4), slope([(0, 640), (1, 260)], k), slope([(0, 1500), (1, 700)], k))
    put(out, 0.0, mul(voice, [f * f for f in fades]), 3.4)
    k2 = n(2.1)
    for f, share, dies in ((659, 0.34, 2.0), (1318, 0.17, 3.0), (1977, 0.09, 4.2), (2741, 0.05, 6.0)):
        put(out, 0.85, [s * share * math.exp(-(i / RATE) * dies) * min(1.0, i / n(0.006)) for i, s in enumerate(sine(f, k2))])
    write("relic_yields", echoes(out, VAULT), 0.8)

    # It falls back on its altar: hollow metal on marble, and it rocks until it lies still.
    out = [0.0] * n(1.5)
    for at, much in ((0.11, 1.0), (0.27, 0.36), (0.385, 0.24), (0.48, 0.15), (0.56, 0.09), (0.625, 0.05)):
        k = n(0.7)
        for f, share, dies in ((391, 0.7, 9.0), (873, 0.6, 11.0), (1429, 0.45, 14.0), (2205, 0.3, 19.0), (3310, 0.2, 26.0)):
            put(out, at, [s * share * 0.5 * math.exp(-(i / RATE) * dies) for i, s in enumerate(sine(f * rng.uniform(0.985, 1.015), k))], much)
        k = n(0.12)
        put(out, at, mul(add(chirp(190, 82, k), [0.6 * s for s in lowpass(noise(k, rng), 1100)]), env_ad(k, 0.0008, 6.0)), 1.7 * much)
    write("relic_falls", echoes(out, VAULT[:4]), 0.8)


def purse():
    rng = random.Random(38)

    def put(out, at, what, much=1.0):
        first = n(at)
        for i in range(min(len(what), len(out) - first)):
            out[first + i] += much * what[i]
        return out

    def coin(high=1.0):
        """One coin against another: a short bright ring, none of its notes in tune."""
        f, k = high * rng.uniform(2900, 4700), n(0.13)
        dies = rng.uniform(30, 60)
        out = [0.0] * k
        for ratio, share in ((1.0, 1.0), (1.47, 0.6), (2.09, 0.35), (2.76, 0.2)):
            put(out, 0.0, [share * s * math.exp(-(i / RATE) * dies * ratio) for i, s in enumerate(sine(f * ratio, k))])
        return out

    def coins(out, at, count, spread, much, high=1.0):
        for _ in range(count):
            put(out, at + spread * rng.random() ** 1.4, coin(high), much * rng.uniform(0.25, 1.0))

    def leather(k, low, top):
        return bandpass(noise(k, rng), low, top)

    # The purse turns at the end of its swing: coins shift under leather, and the cord creaks.
    out = [0.0] * n(0.42)
    coins(out, 0.03, 7, 0.16, 0.5)
    out = lowpass(out, 3600)
    k = n(0.2)
    put(out, 0.0, mul(leather(k, 300, 1500), env_ad(k, 0.05, 2.4)), 0.5)
    put(out, 0.02, mul(resonate(noise(k, rng), [760 + 240 * math.sin(i / k * 9) for i in range(k)], 60), env_ad(k, 0.06, 2.2)), 0.9)
    write("purse_swings", out, 0.42)

    # Asleep: a breath drawn in through the nose with a rattle in it, a little rest, and a long one out.
    out = [0.0] * n(2.7)
    k = n(1.05)
    rattle = [0.62 + 0.38 * math.sin(2 * math.pi * (27 + 3 * math.sin(i / RATE * 5)) * i / RATE) for i in range(k)]
    drawn = add(resonate(noise(k, rng), [430 + 160 * i / k for i in range(k)], 150), [0.5 * s for s in resonate(noise(k, rng), [1350 + 250 * i / k for i in range(k)], 260)])
    put(out, 0.0, mul(mul(drawn, rattle), [math.sin(math.pi * min(1.0, i / k)) ** 1.3 for i in range(k)]), 1.0)
    k = n(1.3)
    gone = add(resonate(noise(k, rng), [520 - 170 * i / k for i in range(k)], 260), [0.35 * s for s in bandpass(noise(k, rng), 900, 2600)])
    put(out, 1.3, mul(gone, [min(1.0, (i / k) / 0.12) * (1.0 - i / k) ** 1.5 for i in range(k)]), 0.75)
    write("sleeper_breathes", lowpass(out, 3000), 0.5)

    # A hand closes on it: leather gives, and the coins in it are pressed together.
    out = [0.0] * n(0.45)
    k = n(0.16)
    put(out, 0.0, mul(leather(k, 220, 1700), env_ad(k, 0.012, 3.2)), 1.5)
    put(out, 0.0, mul(chirp(150, 88, k), env_ad(k, 0.006, 4.2)), 0.7)
    crunch = [0.0] * n(0.45)
    coins(crunch, 0.012, 16, 0.1, 0.55)
    write("purse_caught", add(out, lowpass(crunch, 4300)), 0.62)

    # The blade goes through the cord: it hisses along it, a strand snaps, and the purse is heavy in the hand.
    out = [0.0] * n(0.75)
    k = n(0.17)
    put(out, 0.0, mul(bandpass(noise(k, rng), 3000, 9000), [(i / k) ** 1.6 * (1.0 if i < k * 0.93 else (k - i) / (k * 0.07)) for i in range(k)]), 0.8)
    k = n(0.03)
    put(out, 0.165, mul(bandpass(noise(k, rng), 700, 5200), env_ad(k, 0.0005, 5.0)), 1.9)
    for f, share in ((3130, 0.10), (4790, 0.06), (7010, 0.04)):
        k = n(0.4)
        put(out, 0.03, [share * s * math.exp(-(i / RATE) * 8) * min(1.0, i / n(0.05)) for i, s in enumerate(sine(f, k))])
    fall = [0.0] * n(0.75)
    coins(fall, 0.235, 14, 0.13, 0.5)
    k = n(0.12)
    put(fall, 0.225, mul(leather(k, 180, 1300), env_ad(k, 0.004, 3.6)), 1.2)
    write("purse_cut", add(out, lowpass(fall, 4600)), 0.66)

    # The hand closes on nothing: a slap of cloth, coins thrown about, and the sleeper starts with a grunt.
    out = [0.0] * n(0.95)
    k = n(0.09)
    put(out, 0.0, mul(leather(k, 350, 3400), env_ad(k, 0.002, 4.4)), 1.7)
    thrown = [0.0] * n(0.95)
    coins(thrown, 0.03, 18, 0.32, 0.75, 1.06)
    k = n(0.55)
    ph, voice = 0.0, []
    shake = lowpass(noise(k, rng), 30)
    top = max(1e-9, max(abs(s) for s in shake))
    for i in range(k):
        t = i / k
        ph += (96 + 62 * math.sin(math.pi * min(1.0, t * 1.25)) - 18 * t) * (1.0 + 0.06 * shake[i] / top) / RATE
        voice.append(2.0 * (ph % 1.0) - 1.0)
    first, second = [560 - 190 * i / k for i in range(k)], [1120 - 160 * i / k for i in range(k)]
    grunt = add(resonate(voice, first, 110), [0.5 * s for s in resonate(voice, second, 170)], [0.35 * s for s in resonate(noise(k, rng), first, 240)])
    put(out, 0.13, mul(grunt, [min(1.0, (i / k) / 0.08) * (1.0 - i / k) ** 1.1 for i in range(k)]), 5.0)
    write("purse_missed", add(out, lowpass(thrown, 5200)), 0.85)


def bag():
    rng = random.Random(41)

    def put(out, at, what, much=1.0):
        first = n(at)
        for i in range(min(len(what), len(out) - first)):
            out[first + i] += much * what[i]
        return out

    def stroke(seconds, low, high, attack, power):
        k = n(seconds)
        return mul(bandpass(noise(k, rng), low, high), env_ad(k, attack, power))

    # A thing goes into the bag: a hand brushes along canvas, the thing settles, and the strap gives a little.
    out = [0.0] * n(0.36)
    put(out, 0.0, stroke(0.15, 420, 3200, 0.035, 1.8), 1.0)
    put(out, 0.085, stroke(0.19, 260, 2100, 0.02, 2.6), 1.15)
    k = n(0.1)
    put(out, 0.1, mul(chirp(128, 74, k), env_ad(k, 0.005, 3.4)), 0.42)
    k = n(0.14)
    put(out, 0.16, mul(resonate(noise(k, rng), [690 + 130 * math.sin(i / k * 7) for i in range(k)], 55), env_ad(k, 0.03, 2.4)), 0.16)
    write("bag_rustle", lowpass(out, 5200), 0.5)

    # The next thing in a chest comes to light: a flick of cloth, and it stirs against its neighbour.
    out = [0.0] * n(0.17)
    put(out, 0.0, stroke(0.075, 800, 4600, 0.006, 3.4), 1.0)
    for f, share in ((1180, 0.17), (1730, 0.1), (2610, 0.05)):
        k = n(0.12)
        put(out, 0.03, [share * s * math.exp(-(i / RATE) * 46) * min(1.0, i / n(0.002)) for i, s in enumerate(sine(f, k))])
    write("find_shows", lowpass(out, 6000), 0.45)


def armour():
    rng = random.Random(42)

    def put(out, at, what, much=1.0):
        first = n(at)
        for i in range(min(len(what), len(out) - first)):
            out[first + i] += much * what[i]
        return out

    def stroke(seconds, low, high, attack, power):
        k = n(seconds)
        return mul(bandpass(noise(k, rng), low, high), env_ad(k, attack, power))

    def rings(out, at, count, spread, much, low=3100, top=7000):
        """Mail: a shower of small rings against each other, each a short thin note."""
        for _ in range(count):
            f, k, dies = rng.uniform(low, top), n(0.06), rng.uniform(70, 130)
            ring = [math.exp(-(i / RATE) * dies) * (math.sin(2 * math.pi * f * i / RATE) + 0.5 * math.sin(2 * math.pi * f * 1.52 * i / RATE)) for i in range(k)]
            put(out, at + spread * rng.random(), ring, much * rng.uniform(0.2, 1.0))

    def plate(out, at, tones, lasts, fades, much=1.0, tick=0.5):
        """A steel plate that is struck: it rings dully, for it lies on leather and a body."""
        k = n(lasts)
        ring = mul(add(*[[s * share for s in sine(f * rng.uniform(0.98, 1.02), k)] for f, share in tones]), env_ad(k, 0.0006, fades))
        put(out, at, ring, much)
        k = n(0.05)
        put(out, at, mul(bandpass(noise(k, rng), 1300, 6800), env_ad(k, 0.0004, 12.0)), much * tick)

    def thump(out, at, high, low, seconds, much):
        k = n(seconds)
        put(out, at, mul(chirp(high, low, k), env_ad(k, 0.002, 3.2)), much)

    def creak(out, at, seconds, much):
        k = n(seconds)
        put(out, at, mul(resonate(noise(k, rng), [640 + 180 * math.sin(i / k * 8) for i in range(k)], 50), env_ad(k, seconds * 0.35, 2.0)), much)

    def buckle(out, at, much):
        plate(out, at, [(2350, 0.6), (3920, 0.4), (5510, 0.2)], 0.06, 7.0, much, 0.8)

    breast, scales = [(208, 0.9), (489, 0.7), (871, 0.5), (1610, 0.3), (2680, 0.16)], [(610, 0.5), (1130, 0.5), (1970, 0.35), (3150, 0.15)]

    # A blow on leather: a thick slap, and the body under it.
    out = [0.0] * n(0.3)
    thump(out, 0.0, 152, 68, 0.16, 1.0)
    put(out, 0.0, stroke(0.11, 320, 2500, 0.0015, 4.2), 1.6)
    creak(out, 0.06, 0.14, 0.2)
    write("struck_leather", lowpass(out, 4200), 0.75)

    # On mail: the rings are driven together.
    out = [0.0] * n(0.42)
    thump(out, 0.0, 146, 66, 0.15, 0.95)
    put(out, 0.0, stroke(0.06, 1500, 6500, 0.001, 4.0), 1.1)
    rings(out, 0.0, 34, 0.06, 0.34)
    rings(out, 0.07, 16, 0.2, 0.13)
    write("struck_mail", lowpass(out, 7800), 0.78)

    # On plate: a dull clang, lower and shorter than the shield's.
    out = [0.0] * n(0.5)
    thump(out, 0.0, 138, 62, 0.17, 0.9)
    plate(out, 0.0, breast, 0.42, 5.5, 0.62, 0.9)
    plate(out, 0.055, scales, 0.12, 7.0, 0.2)
    write("struck_plate", lowpass(out, 6200), 0.82)

    # Steps in mail: it swings against the leg.
    out = [0.0] * n(0.3)
    rings(out, 0.0, 20, 0.19, 0.4, 2900, 6200)
    put(out, 0.0, stroke(0.16, 2200, 6200, 0.05, 2.2), 0.14)
    write("steps_mail", lowpass(out, 6000), 0.5)

    # Steps in plate: the plates of the leg close on each other, twice, with some mail between them.
    out = [0.0] * n(0.3)
    plate(out, 0.0, scales, 0.09, 6.0, 0.7, 0.5)
    plate(out, 0.085, [(f * 1.19, s) for f, s in scales], 0.08, 6.0, 0.42, 0.5)
    rings(out, 0.02, 9, 0.16, 0.16, 2900, 6200)
    write("steps_plate", lowpass(out, 5200), 0.5)

    # Putting on: leather gives, and a buckle closes.
    out = [0.0] * n(0.62)
    put(out, 0.0, stroke(0.2, 300, 2400, 0.05, 1.9), 1.0)
    creak(out, 0.1, 0.24, 0.5)
    put(out, 0.24, stroke(0.16, 420, 3000, 0.03, 2.4), 0.7)
    buckle(out, 0.44, 0.34)
    write("dress_leather", lowpass(out, 6200), 0.5)

    # Mail is poured over the head.
    out = [0.0] * n(0.9)
    for i in range(6):
        rings(out, 0.04 + 0.085 * i, 20, 0.11, 0.3 * (1.0 - abs(i - 2) * 0.2))
    put(out, 0.0, stroke(0.5, 1800, 6400, 0.16, 1.9), 0.4)
    thump(out, 0.5, 120, 70, 0.12, 0.3)
    rings(out, 0.5, 18, 0.1, 0.3)
    write("dress_mail", lowpass(out, 7000), 0.55)

    # Plate is laid on, drawn tight and buckled.
    out = [0.0] * n(0.9)
    plate(out, 0.0, breast, 0.3, 6.5, 0.6, 0.6)
    put(out, 0.14, stroke(0.2, 320, 2400, 0.06, 2.0), 0.55)
    creak(out, 0.2, 0.2, 0.3)
    plate(out, 0.36, scales, 0.16, 6.0, 0.55, 0.6)
    plate(out, 0.43, [(f * 1.13, s) for f, s in scales], 0.12, 6.0, 0.3, 0.5)
    buckle(out, 0.63, 0.3)
    write("dress_plate", lowpass(out, 6200), 0.6)


SETS = {"skulls": skulls, "winch": winch, "puzzle": puzzle, "seal": seal, "relic": relic, "purse": purse, "bag": bag, "armour": armour}


if __name__ == "__main__":
    if len(sys.argv) > 1:
        for wanted in sys.argv[1:]:
            SETS[wanted]()
    else:
        main()
