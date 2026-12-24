#!/usr/bin/env python3
"""Two real copies of the Linux build play each other online, with nobody at the controls
(Assets/Scripts/OnlineRehearsal.cs), and then their notes are compared.

    python3 tools/online_rehearsal.py unity-build/FrogsNLogs.x86_64 [folder for the logs]

Needs xvfb and a software OpenGL (mesa) if there's no screen.
"""
import bisect, os, re, signal, subprocess, sys, time

game, out = sys.argv[1], sys.argv[2] if len(sys.argv) > 2 else "rehearsal"
os.makedirs(out, exist_ok=True)
os.chmod(game, 0o755)
LIMIT = 240


def start(part, screen):
    log = os.path.abspath(f"{out}/{part}.log")
    env = dict(os.environ, FROGS_REHEARSAL=part, LIBGL_ALWAYS_SOFTWARE="1", HOME=os.path.abspath(f"{out}/home-{part}"))
    os.makedirs(env["HOME"], exist_ok=True)
    cmd = ["xvfb-run", "-n", str(screen), "-s", "-screen 0 480x270x24", os.path.abspath(game),
           "-screen-fullscreen", "0", "-screen-width", "480", "-screen-height", "270", "-force-glcore", "-logFile", log]
    return log, subprocess.Popen(cmd, env=env, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, start_new_session=True)


logs = {}
hostlog, host = start("host", 91)
time.sleep(2)
joinlog, join = start("join", 92)
began = time.time()
while time.time() - began < LIMIT and (host.poll() is None or join.poll() is None):
    time.sleep(1)
for name, p in (("host", host), ("join", join)):
    if p.poll() is None:
        print(f"{name} was still going after {LIMIT} s")
        os.killpg(p.pid, signal.SIGKILL)


def read(path):
    said, notes = [], []
    text = open(path, errors="replace").read() if os.path.exists(path) else ""
    lines = text.splitlines()
    for i, line in enumerate(lines):
        if "[Rehearsal]" in line and " at " in line and " place " in line:
            v = lambda k, l=line: re.search(rf" {k} (\S+)", l)
            notes.append(dict(t=float(v("at").group(1)), place=int(v("place").group(1)), score=int(v("score").group(1)),
                              flies=int(v("flies").group(1)), fps=int(v("fps").group(1)),
                              behind=float(v("behind").group(1)) if v("behind") else 0, same=v("same").group(1) if v("same") else "",
                              frogs=[tuple(map(float, f.split(","))) for f in re.findall(r" frog (\S+)", line)],
                              bird=tuple(map(float, v("bird").group(1).split(",")))))
        elif "[Rehearsal]" in line or "[Online]" in line:
            said.append(line.strip())
        elif "Exception" in line:
            said.append("!! " + line.strip())
            said.extend("      " + more.strip() for more in lines[i + 1:i + 9] if more.strip())
    return said, notes


ok = True
hs, hn = read(hostlog)
js, jn = read(joinlog)
print("== the host said"); print("\n".join(hs[:80]))
print("== the friend said"); print("\n".join(js[:80]))
print(f"{len(hn)} notes from the host, {len(jn)} from the friend")
for text in hs + js:
    if text.startswith("!!") or "GAVE UP" in text or "NOT back" in text or "Couldn't make sense" in text or "different" in text:
        ok = False


def far(a, b): return sum((x - y) ** 2 for x, y in zip(a[:3], b[:3])) ** 0.5


times = [n["t"] for n in hn]
by = {}
for n in jn:
    i = bisect.bisect(times, n["t"])
    if i == 0 or i >= len(hn): continue
    a, b = hn[i - 1], hn[i]
    if a["place"] != n["place"] or b["place"] != n["place"] or b["t"] - a["t"] > 0.6 or len(a["frogs"]) != len(n["frogs"]): continue
    k = (n["t"] - a["t"]) / max(b["t"] - a["t"], 1e-6)
    d = []
    for p, q, r in zip(a["frogs"], b["frogs"], n["frogs"]):
        if far(p, q) > 3: continue
        d.append(far([x + (y - x) * k for x, y in zip(p, q)], r))
    s = by.setdefault(n["place"], dict(d=[], flies=[], behind=[], fps=[], hfps=[], same=set()))
    s["d"] += d
    s["flies"].append(abs(n["flies"] - a["flies"]))
    s["behind"].append(n["behind"]); s["fps"].append(n["fps"]); s["hfps"].append(a["fps"]); s["same"].add(n["same"])
for place, s in sorted(by.items()):
    d = sorted(s["d"]) or [99]
    line = (f"place {place}: {len(s['flies'])} looks, frogs {sum(d)/len(d):.2f} m out on average, 95% within {d[int(len(d)*.95)-1]:.2f} m, "
            f"flies up to {max(s['flies'])} out, {sum(s['behind'])/len(s['behind']):.2f} s behind, "
            f"{sum(s['hfps'])/len(s['hfps']):.0f} / {sum(s['fps'])/len(s['fps']):.0f} pictures a second, scenery the same: {'/'.join(sorted(s['same']))}")
    print(line)
    if sum(d) / len(d) > 0.35 or s["same"] != {"True"}: ok = False
if len(by) < 3: ok = False; print("They didn't get to all three places together")
print("REHEARSAL " + ("WENT WELL" if ok else "NEEDS WORK"))
sys.exit(0 if ok else 1)
