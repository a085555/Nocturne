"""Review film.ps1 *-trace.csv in world space. Thresholds flag frames for inspection."""
import argparse
import csv
from itertools import groupby


def point(row, name):
    return complex(int(row[name + "x"]), int(row[name + "y"])) / 100


def gap(p, a, b):
    """Distance to a finite segment, including near-misses beyond its tip."""
    t = ((p - a) / (b - a)).real if b != a else 0
    return abs(p - (a + min(1, max(0, t)) * (b - a)))


def edge(p):
    return p["grip"] + (p["tip"] - p["grip"]) * (20 / 209), p["tip"]


def separation(a, b, c, d):
    def cross(u, v):
        return (u.conjugate() * v).imag
    u, v = b - a, d - c
    den = cross(u, v)
    if den and 0 <= cross(c-a, v)/den <= 1 and 0 <= cross(c-a, u)/den <= 1:
        return 0
    return min(gap(a,c,d), gap(b,c,d), gap(c,a,b), gap(d,a,b))


def turns(pair):
    # In older traces both stances reverse together on a depth turn.
    # A lone reversal is normally a somersault, with full-length blades.
    def changes(poses):
        x = [(p["front"] - p["heel"]).real for p in poses]
        return [i for i in range(1, len(x)) if x[i-1] * x[i] <= 0]
    left, right = map(changes, pair)
    return {k for i in left for j in right if abs(i-j) <= 3
            for k in range(min(i,j)-20, max(i,j)+21)}


def exceptions(rows, poses, who):
    skip = set()
    for i, r in enumerate(rows):
        if not r["actor"].startswith(who) or r["kind"] not in ("kick", "skid"):
            continue
        if r["kind"] == "kick":
            skip.add(i)
            for step in (-1, 1):
                for j in range(i + step, len(rows) if step > 0 else -1, step):
                    if poses[j]["front"].imag == 273:
                        break
                    skip.add(j)
        else:
            # A skid cue begins a deliberate translation with both boots down.
            for j in range(i, len(rows)):
                if any(poses[j][foot].imag != 273 for foot in ("front", "heel")):
                    break
                skip.add(j)
    return skip


def measure(rows, limit):
    start = int(rows[0]["frame"])
    if any(int(r["frame"]) != start + i for i, r in enumerate(rows)):
        raise ValueError("Expected one row per consecutive frame")
    print(f"Frames {start}..{start+len(rows)-1}, world units, 0.972 px/unit at 1080p wide")
    pair = [[{k: point(r, f"{w}_{k}_") for k in ("head", "hip", "knee", "grip", "tip", "front", "heel")}
             for r in rows] for w in "cr"]
    depth = turns(pair)

    def report(name, values, threshold):
        values = sorted(values, reverse=True)
        hits = [(v, i) for v, i in values if v > threshold]
        def label(item):
            return f"{item[0]:.3f}@{start + item[1]}"
        peak = label(values[0]) if values else "n/a"
        details = " ".join(map(label, hits[:limit]))
        print(f"{name:19s} max {peak:16s} over {threshold:g}: {len(hits)}/{len(values)}  {details}".rstrip())

    for w, poses in zip("cr", pair):
        turning = {i for i,r in enumerate(rows) if int(r.get(w+"_turn", i in depth))}
        skip = turning | exceptions(rows, poses, w)
        for foot in ("front", "heel"):
            def planted(i):
                return i not in skip and poses[i][foot].imag == 273
            drift = []
            for down, indices in groupby(range(len(rows)), key=planted):
                if down:
                    first = next(indices)
                    x = [poses[i][foot].real for i in indices]
                    if x:
                        x.append(poses[first][foot].real)
                        drift.append(((max(x) - min(x)) * .972, first))
            report(w + " " + foot + " drift px", drift, 2)
        report(w + " blade error", ((abs(abs(p["tip"] - p["grip"]) - 209), i)
                                    for i,p in enumerate(poses) if i not in turning), .03)
        y = [p["hip"].imag for p in poses]
        report(w + " hip y", zip(y, range(len(y))), 215)
        report(w + " hip y step", ((abs(y[i] - y[i-1]), i) for i in range(1, len(y))), 30)
        step = [abs(p["tip"] - q["tip"]) for p,q in zip(poses, poses[1:])]
        report(w + " tip step", zip(step, range(1, len(rows))), 104.5)
        # Separate isolated jumps from sustained fast cuts.
        report(w + " tip speed spike", ((step[i] - max(step[i-1], step[i+1]), i+1)
                                       for i in range(1, len(step)-1)), 52)

    # Interpolate *both* endpoints, so an edge cannot jump through a mask
    # unnoticed between the logged poses. Samples in the report use frames.
    for w, (sword, target) in zip("cr", (pair, pair[::-1])):
        nearest = {}
        for i in range(len(rows)-1):
            for j in range(8):
                def lerp(poses, key):
                    a = poses[i][key]
                    return a + (poses[i+1][key] - a) * (j/8)
                def check(name, value):
                    nearest[name] = min(nearest.get(name, (float("inf"), 0)),
                                        (value, start+i+j/8))
                a, b = lerp(sword, "grip"), lerp(sword, "tip")
                check("mask centre", gap(lerp(target, "head"), a, b))
                frame = start+i
                if w == "c" and 230 <= frame < 260:
                    check("flip", gap(lerp(target, "front"), a, b))
                if w == "c" and 2501 <= frame < 2549:
                    check("low counter", gap(b, lerp(target, "knee"), lerp(target, "front")))
        for name, (distance, f) in nearest.items():
            print(f"{w} to {name:14s} min {distance:.3f}@{f:g}")

    heads, steel, metal, held = [], [], [], []
    stop = -1
    for i, (r, a, b) in enumerate(zip(rows, *pair)):
        heads.append((abs(a["head"] - b["head"]), start+i))
        if r["kind"] in ("parry", "bind", "climax"):
            stop = i + max(1, int(r["hold"]))
            contact = point(r, "")
            tips = a["tip"], b["tip"]
        if i < stop:
            steel.append((separation(*edge(a), *edge(b)), i))
            metal.append((max(gap(contact, *edge(p)) for p in (a,b)), i))
            held.append((max(abs(p["tip"] - t) for p,t in zip((a,b),tips)), i))
    print("Head centres        min %.3f@%d, below 103: %d" %
          (*min(heads), sum(v < 103 for v,_ in heads)))
    report("blade gap at cue", steel, .03)
    report("metal cue gap", metal, .03)
    report("held tip drift", held, .03)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("trace")
    parser.add_argument("--limit", type=int, default=5, help="examples per metric")
    args = parser.parse_args()
    with open(args.trace, encoding="utf-8-sig", newline="") as source:
        measure(list(csv.DictReader(source)), args.limit)
