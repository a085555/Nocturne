"""Moonlit Duel location and body Foley. Original synthesis, no recordings.

The two buses are 48 kHz stereo. The score supplies impacts and the pose
trace supplies quiet steps, weight transfers and movements between cues.
"""
import numpy as np

RATE = 48_000
LENGTH = RATE * 60
STEP = RATE // 60


def render(rows, loop):
    ambience = np.zeros((LENGTH, 2), np.float32)
    movement = np.zeros_like(ambience)
    rng = np.random.default_rng(74155)

    def noise(n, low, high):
        # Periodic Gaussian excitation with soft skirts. On the continuous
        # air and river layers the FFT period is exactly one film cycle.
        k = LENGTH if n == LENGTH else 1 << (n - 1).bit_length()
        hz = np.fft.rfftfreq(k, 1 / RATE)
        sp = np.fft.rfft(rng.standard_normal(k))
        sp *= (1 - np.exp(-(hz / low)**4)) / np.sqrt(1 + (hz / high)**6)
        v = np.fft.irfft(sp, k)[:n]
        return v / max(v.std(), 1e-9)

    def put(bus, start, sound, x, peak):
        # A centred image with small interaural level differences, including
        # on the far side of the bridge. Retain the same wavefront in mono.
        p = np.clip(x / 1320, -.5, .5)
        gain = np.sqrt([1-p, 1+p])
        gain *= peak / (gain.max() * max(1e-8, np.abs(sound).max()))
        clip = (sound[:, None] * gain).astype(np.float32)
        if loop:
            start %= LENGTH
        elif start < 0:
            clip, start = clip[-start:], 0
        if start >= LENGTH:
            return
        n = min(len(clip), LENGTH-start)
        bus[start:start+n] += clip[:n]
        if loop and n < len(clip):
            bus[:len(clip)-n] += clip[n:]

    def time(duration):
        return np.arange(round(duration * RATE)) / RATE

    def grain(t, lo, hi, attack, decay):
        return noise(len(t), lo, hi) * (1-np.exp(-t/attack)) * np.exp(-t/decay)

    # A shared low wind, independent eddies and banks of running water.
    # Every modulation also travels an integer number of cycles in a minute.
    phase = np.arange(LENGTH) * (2*np.pi/LENGTH)
    gust = 1 + .29*np.sin(4*phase+.3) + .14*np.sin(11*phase) + .09*np.sin(29*phase)
    bed = noise(LENGTH, 55, 247) * .0098 * gust + noise(LENGTH, 280, 815) * .0036
    for side in range(2):
        surf = .95 + .20*np.cos(18*phase+side) + .12*np.sin(41*phase+2*side)
        ambience[:, side] = (bed + noise(LENGTH, 91, 405)*.0053*gust
                             + noise(LENGTH, 490, 1930)*.0046*surf
                             + noise(LENGTH, 1830, 5800)*.00135*surf)
    del phase, gust, surf, bed

    # Uneven dry leaf clusters blowing from the bough across the deck.
    for start in [11, 121, 317, 486, 725, 813, 945, 1112, 1353, 1601,
                  1769, 1990, 2220, 2414, 2674, 2922, 3067, 3184, 3555]:
        x = rng.uniform(-200, 720)
        for j in range(7):
            t = time(rng.uniform(.034, .17))
            leaf = noise(len(t), 1900, 7860) * np.sin(np.pi*t/t[-1])**2
            put(ambience, start*STEP + int(j*rng.uniform(1900, 5000)),
                leaf, x-60*j, rng.uniform(.008, .029))

    def creak(frame, x, level):
        # Sticking and releasing fibres under a changing load. Accelerate
        # irregular grain bursts, then let the board settle into the joint.
        t = time(rng.uniform(.29, .62))
        u = t / t[-1]
        ticks = np.maximum(0, np.sin(2*np.pi*(6*u+12*u*u) + .46*noise(len(t), 9, 75)))**5
        fibre = noise(len(t), 215, 378) + .42*noise(len(t), 570, 1040)
        rub = fibre * (.22+ticks) * np.sin(np.pi*u)**.9
        put(movement, frame*STEP, rub, x, level)

    def step(frame, x, red, peak, landing=False, toe=False):
        # Contact patch first, then the hollow board below it. A heel
        # excites lower, longer resonances than a light toe placement.
        k = rng.uniform(.91, 1.11) * (.83 if red else 1.18) * (1.22 if toe else 1)
        t = time(.48 if landing else .25)
        d = (.059 if landing else .028) / k
        body = grain(t, 73*k, 192*k, .0017, d)
        wood = grain(t, 225*k, 490*k, .0008, .64*d)
        grit = grain(t, 840, 4760, .00035, .008)
        sole = body + .54*wood + (.74 if toe else .37)*grit
        if landing:
            sole += .69*grain(t, 46, 92, .005, .073)
        put(movement, frame*STEP, sole, x, peak)

    def scrape(frame, x, gain, seconds):
        t = time(seconds)
        u = t / t[-1]
        rub = noise(len(t), 305, 1740) + .28*noise(len(t), 2610, 5310)
        ridges = np.maximum(.1, 1 + .28*noise(len(t), 8, 54))
        put(movement, frame*STEP, rub*ridges*np.sin(np.pi*u)**.72, x, gain)

    def breathe(frame, who, seconds, peak, effort=False):
        t = time(seconds)
        u = t / t[-1]
        k = .84 if who == 'r' else 1.18
        air = noise(len(t), 495*k, 915*k) + .48*noise(len(t), 1150*k, 2280*k)
        if effort:
            air += 1.36*noise(len(t), 119*k, 260*k)
        env = np.sin(np.pi*u)**(.53 if effort else 1.2) * np.exp(-u*(3 if effort else .7))
        env *= np.maximum(.1, 1 + .15*noise(len(t), 11, 46))
        put(movement, frame*STEP, air*env, position(frame, who, 'head'), peak)

    def position(frame, who, name):
        return int(rows[frame][who+'_'+name+'_x']) / 100

    # Shared explicit cues own the contact. Don't also sound a procedural
    # foot plant on a landing, skid, takeoff or a foley-covered strike.
    reserved = {'c': [], 'r': []}
    for f, row in enumerate(rows):
        kind = row['kind']
        red = row['actor'] == 'red'
        who = 'r' if red else 'c'
        x = int(row['x']) / 100
        power = int(row['strength']) / 100
        if kind in ('land', 'jump', 'skid', 'strain'):
            reserved[who].append(f)
        if kind == 'land':
            step(f, x, red, (.33 if red else .285)*power, True)
            creak(f+3, x, .075*power)
            breathe(f+2, who, .32, .078*power, True)
        elif kind == 'jump':
            scrape(f-6, x, .075*power, .106)
            step(f, x, red, .141*power, toe=True)
            breathe(f-4, who, .24, .066, True)
        elif kind == 'skid':
            # Long slides stay on both soles. Stop the scrape as soon as a
            # foot lifts or the rear boot comes to rest.
            end = f + 1
            while end < len(rows) and end-f < 60:
                if (int(rows[end][who+'_heel_y']) < 27300
                        or int(rows[end][who+'_front_y']) < 27300
                        or rows[end][who+'_heel_x'] == rows[end-1][who+'_heel_x']):
                    break
                end += 1
            scrape(f, x, .16*power, max(.06, (end-f-1) / 60))
            creak(f, x, .069*power)
        elif kind == 'strain':
            creak(f-3, x, .081)
            breathe(f, who, .36, .071, True)
        elif kind in ('graze', 'kick', 'wood'):
            for side in reserved:
                reserved[side].append(f)
        elif kind in ('bind', 'shove') and power > .88:
            creak(f+2, x, .062)

    for who in ('c', 'r'):
        red = who == 'r'
        contacts = []
        for foot in ('front', 'heel'):
            y = np.array([int(r[who+'_'+foot+'_y']) for r in rows]) / 100
            up = np.flatnonzero((y[:-1] >= 272.98) & (y[1:] < 272.98)) + 1
            down = np.flatnonzero((y[:-1] < 272.98) & (y[1:] >= 272.98)) + 1
            for a, f in zip(up, down):
                lift = 273 - min(y[a:f])
                if lift < 8 or lift > 300 or any(abs(f-i) < 6 for i in reserved[who]):
                    continue
                contacts.append((int(f), foot, lift, f-a))
        last = -100
        for f, foot, lift, length in sorted(contacts):
            if f-last < 8:
                continue
            weight = min(1, lift/39)**.55 * np.clip(10/length, .61, 1.14)
            toe = foot == 'heel'
            peak = (.114 if red else .087) * (.64 if toe else 1) * weight
            step(f, position(f, who, foot), red, peak*rng.uniform(.83, 1.08), toe=toe)
            last = f

        # A short, dry cloth snap at fast shoulder reversals. Select one
        # maximum per gesture rather than playing a sample on every frame.
        arm = np.array([[int(r[who+'_elbow_'+k]) for k in 'xy'] for r in rows])/100
        speed = np.linalg.norm(np.diff(arm, axis=0), axis=1)
        last = -100
        for f in range(10, len(rows)-10):
            if speed[f] < 14 or f-last < 15 or speed[f] < max(speed[f-7:f+8]):
                continue
            if any(abs(f-i) < 5 for i in reserved[who]):
                continue
            t = time(.148)
            snap = grain(t, 890, 4320, .012, .024) + .65*grain(t, 320, 890, .002, .016)
            put(movement, (f-1)*STEP, snap, position(f, who, 'neck'), .053)
            last = f

    for f, who in [(94,'c'), (339,'r'), (759,'c'), (938,'r'), (1064,'c'),
                   (1388,'r'), (1771,'c'), (2085,'r'), (2180,'c'), (2388,'r'),
                   (2540,'r'), (2705,'c'), (3022,'c'), (3070,'r'), (3128,'c'),
                   (3194,'r'), (3535,'r')]:
        breathe(f, who, rng.uniform(.41, .76), .039 if f < 3000 else .063)
    for f in [33, 562, 1039, 1744, 3017, 3148]:
        creak(f, position(f, 'r', 'heel'), .041 if f < 3000 else .064)
    return ambience, movement
