"""Original nonmusical sword, projectile and contact Foley. No source recordings."""
import numpy as np

RATE, STEP = 48000, 800


def clock(seconds):
    return np.arange(round(seconds * RATE)) / RATE


def band(rng, t, centre, width):
    """Turbulent air or friction with a broad, soft-edged resonance."""
    n = 1 << (len(t) - 1).bit_length()
    hz = np.fft.rfftfreq(n, 1 / RATE)
    colour = np.exp(-0.5 * ((hz-centre)/width)**2) * (1 - np.exp(-(hz/90)**2))
    y = np.fft.irfft(np.fft.rfft(rng.standard_normal(n)) * colour)[:len(t)]
    return y / max(1e-8, y.std())


def put(track, sample, x, wave, peak):
    # A common direct signal keeps the transient intact when folded to mono.
    pan = np.clip(np.asarray(x) / 1800, -.38, .38)
    wave = wave * (peak / max(1e-8, np.max(np.abs(wave))))
    n = min(len(wave), len(track)-sample)
    if n <= 0:
        return
    for channel, sign in enumerate((-1, 1)):
        tone = wave * np.sqrt(1 + sign*pan)
        track[sample:sample+n, channel] += tone[:n]


def strike(rng, kind, force):
    # A short edge click excites unequal resonances in each of two blades.
    final, dry = kind == "climax", kind == "deflect"
    t = clock(3.58 if final else .18 if dry else .49 + .35 * force)
    y = np.zeros_like(t)
    head = t[:4800]
    y[:len(head)] = (1.9 * band(rng, head, 5300, 2850) * np.exp(-head/.006)
                    + band(rng, head, 1700, 870) * np.exp(-head/.016))
    stretch = rng.uniform(.93, 1.09) * (1.42 if dry else .83 if final else 1)
    for hz, weight, decay in [(814,.37,.085), (1463,.66,.12), (2367,.58,.14),
                              (3211,.47,.09), (5195,.32,.073), (8183,.21,.042)]:
        f = hz * stretch * rng.uniform(.95, 1.05)
        tau = decay * (5.25 if final else .19 if dry else .9)
        phase = 2 * np.pi * f * t
        y += weight * (np.sin(phase) + .59 * np.sin(phase*1.0063)) * np.exp(-t/tau)
    if final:
        y += .76 * np.sin(2*np.pi*489*t) * np.exp(-t/.74)
    return y * np.minimum(1, t/.00024) * np.minimum(1, (t[-1]-t)/.021)


def body(rng, base, life):
    t = clock(life)
    y = np.sin(2*np.pi*base*(t + .019*(1-np.exp(-t/.024))))
    y += .56*band(rng,t,base*2.25,base) + .4*band(rng,t,714,449)*np.exp(-t/.014)
    return y * np.minimum(1, t/.0011) * np.exp(-7*t/life)


def motion(rows, weapons):
    def points(key):
        return np.array([complex(int(r[key+"_x"]), int(r[key+"_y"])) for r in rows])/100

    rng = np.random.default_rng(70912)
    climax = next((int(r["frame"]) for r in rows if r["kind"] == "climax"), -999)
    edges = []
    for who in "cr":
        tip, grip = points(who+"_tip"), points(who+"_grip")
        edges.append((grip, tip-grip))
        velocity = np.gradient(tip)
        speed = abs(velocity)
        # A pass crests at maximum tip velocity, before any contact hold.
        for f in range(10, len(rows)-10):
            if speed[f] < 26 or speed[f] < max(speed[f-7:f+8]):
                continue
            if climax-23 <= f <= climax:
                continue
            power = min(1, speed[f]/89)
            down = velocity[f].imag / speed[f]
            t = clock(.276 - .12*power + .018*down)
            u = t / t[-1]
            air = band(rng,t,305 + 200*power,165)
            edge = band(rng,t,1630 + 1130*power - 420*down,1020)
            breath = band(rng,t,870 + 490*power,451)
            y = (air*(1-u) + breath*u + .33*edge*power) * np.sin(np.pi*u)**2.4
            x = np.interp(f+(u-.5)*t[-1]*60, np.arange(len(rows)), tip.real)
            put(weapons, f*STEP-len(t)//2, x, y, .144*power)

    # Sliding steel is audible only where both finite cutting edges meet.
    (a,b),(c,d) = edges
    def cross(z,w):
        return (z.conj()*w).imag
    det = cross(b,d)
    det[abs(det)<.01] = np.nan
    u,v = cross(c-a,d)/det, cross(c-a,b)/det
    touching = (u>=.10) & (u<=1) & (v>=.10) & (v<=1)
    for f,r in enumerate(rows):
        if r["kind"] != "bind":
            continue
        stop = f+1
        while stop<len(rows) and touching[stop]:
            stop += 1
        if stop-f < 4:
            continue
        travel = np.hypot(np.diff(u[f:stop]), np.diff(v[f:stop]))
        t = clock((stop-f)/60)
        slide = np.interp(t*60, np.arange(stop-f), np.r_[0,travel])
        y = band(rng,t,2650,990) + .53*band(rng,t,6470,1170)
        y *= np.minimum(1,slide/.015) * np.sqrt(np.maximum(0,np.sin(np.pi*t/t[-1])))
        if np.max(abs(y)) > .1:
            put(weapons,f*STEP,int(r["x"])/100,y,.103)


def render(rows, loop):
    """Return separate stereo float32 stems, one sample clock for both cuts."""
    weapons = np.zeros((60*RATE,2), dtype=np.float32)
    impacts = np.zeros_like(weapons)
    motion(rows, weapons)
    for row in rows:
        kind = row["kind"]
        if not kind:
            continue
        frame = int(row["frame"])
        start, x = frame*STEP, int(row["x"])/100
        force = int(row["strength"])/100
        rng = np.random.default_rng(57001+frame)
        if kind in ("parry","bind","climax","deflect"):
            final = kind == "climax"
            put(weapons,start,x,strike(rng,kind,force),.471 if final else .16+.187*force)
            if kind != "deflect":
                hit = body(rng,51 if final else rng.uniform(139,187),.58 if final else .21)
                put(impacts,start,x,hit,.238 if final else .139*force)
        elif kind=="miss":
            # A near pass moves air even when the arm stops at full reach.
            # Keep the cue soft for a fast cut with its own velocity sweep.
            t = clock(.173)
            speed = np.max(abs(weapons[max(0,start-7200):start+1]))
            y = band(rng,t,640,368) + .41*band(rng,t,2820,925)
            put(weapons,start-len(t)//2,x,y*np.sin(np.pi*t/t[-1])**2,
                (.119 if speed < .054 else .045)*force)
        elif kind in ("kick","shove"):
            blow = body(rng,95 if kind=="kick" else 147,.25)
            if kind == "kick":
                # Leather slap attacks before the slower body of the thud.
                t = clock(.055)
                blow[:len(t)] += 2.3*band(rng,t,1380,720)*np.minimum(1,t/.0006)*np.exp(-t/.005)
            put(impacts,start,x,blow,.34*force)
        elif kind=="graze" and not loop:
            t = clock(.165)
            y = (band(rng,t,1180,660)+.47*band(rng,t,4750,2170))*np.exp(-t/.031)
            put(impacts,start,x,y*np.minimum(1,t/.0008),.221)
            t = clock(.136)
            y = band(rng,t,472,325)*np.sin(np.pi*t/t[-1])**1.6
            put(impacts,start+5*STEP,x,y,.134)
        elif kind=="wood" and not loop:
            t = clock(.245)
            y = band(rng,t,2670,1820)*np.exp(-t/.019)+.57*band(rng,t,792,317)*np.exp(-t/.037)
            put(weapons,start,x,y*np.minimum(1,t/.00044),.205)
            put(impacts,start,x,body(rng,194,.33),.307)
        if kind in ("throw","deflect"):
            target = "deflect" if kind=="throw" else "bracket"
            end = next((r for r in rows[frame+1:] if r["kind"] == target),None)
            if not end:
                continue
            t = clock((int(end["frame"])-frame)/60)
            u = t/t[-1]
            flight = band(rng,t,2790,1450)*(.64+.36*np.sin(2*np.pi*33*t))
            y = flight*np.sin(np.pi*u)**.7
            put(weapons,start,x+(int(end["x"])/100-x)*u,y,.072)
            if kind=="throw":
                put(weapons,start,x,strike(rng,"deflect",force),.168)
    # Sparse early reflections from the timber. Keep the direct arrival common.
    for track in (weapons, impacts):
        for channel, lag in enumerate((849,1111)):
            track[lag:,channel] += .073*track[:-lag,channel]
    return weapons, impacts
