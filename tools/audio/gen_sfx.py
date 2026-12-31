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

    print("Wrote", len(os.listdir(OUT)), "files to", OUT)


if __name__ == "__main__":
    main()
