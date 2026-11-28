"""Gunshots built from layers: a sharp crack, a noisy body, a chest thump, a room tail.
Three takes of each so rapid fire never sounds like one sample repeating."""
import sys, wave
import numpy as np
RATE = 44100
out = sys.argv[1]

def env(n, decay): return np.exp(-np.arange(n) / (decay * RATE))
def lp(x, hz):
    a = 1 - np.exp(-2 * np.pi * hz / RATE); y = np.empty_like(x); s = 0.0
    for i, v in enumerate(x): s += (v - s) * a; y[i] = s
    return y
def hp(x, hz): return x - lp(x, hz)
def sweep(n, f0, f1, decay):
    f = f1 + (f0 - f1) * np.exp(-np.arange(n) / (decay * RATE * .6))
    return np.sin(2 * np.pi * np.cumsum(f) / RATE) * env(n, decay)
def room(x, rng, size, wet):
    """Early slaps off metal walls, then a dense decaying wash."""
    n = len(x); y = x.copy()
    for ms, g in ((23, .45), (41, .36), (67, .3), (97, .22), (139, .16)):
        d = int(ms * size * RATE / 1000 * rng.uniform(.9, 1.1))
        if d < n: y[d:] += lp(x, 3500)[:n - d] * g * wet
    return y
def ping(n, hz, decay, rng): return np.sin(2 * np.pi * hz * np.arange(n) / RATE + rng.uniform(0, 6)) * env(n, decay)

def shot(seed, seconds, crack, body, body_decay, thump, thump_f, thump_decay, tail, tail_decay, tail_hz, size, drive, rattle=0.0):
    rng = np.random.default_rng(seed); n = int(seconds * RATE)
    noise = rng.standard_normal(n)
    x = hp(noise, 2500) * env(n, .004) * crack
    x += hp(lp(noise, 4200 * rng.uniform(.9, 1.1)), 180) * env(n, body_decay) * body
    x += sweep(n, thump_f[0] * rng.uniform(.93, 1.07), thump_f[1], thump_decay) * thump
    t = lp(rng.standard_normal(n), tail_hz) * env(n, tail_decay)
    t[:int(.012 * RATE)] *= np.linspace(0, 1, int(.012 * RATE))
    x += t * tail
    if rattle:  # the action slamming: two short metal rings just after the bang
        for k, (hz, at) in enumerate(((1850, .018), (3120, .03), (2380, .055))):
            s = int(at * RATE * rng.uniform(.9, 1.15)); m = n - s
            x[s:] += (ping(m, hz * rng.uniform(.96, 1.04), .022, rng) + hp(rng.standard_normal(m), 3000) * env(m, .006) * .5) * rattle * (.9 - k * .2)
    x = room(x, rng, size, .55)
    x = np.tanh(x * drive)
    x[-int(.03 * RATE):] *= np.linspace(1, 0, int(.03 * RATE))
    return x / np.max(np.abs(x)) * .97

def save(name, x):
    with wave.open(f"{out}/{name}.wav", "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(RATE)
        w.writeframes((np.clip(x, -1, 1) * 32767).astype("<i2").tobytes())
    print(name, round(len(x) / RATE, 2), "s")

for i, c in enumerate("ABC"):
    # Pistol: a hard dry crack with a quick punch, short room.
    save(f"Pistol_Fire_{c}", shot(10 + i, .75, 1.5, 1.0, .028, .9, (190, 60), .05, .22, .16, 1800, 1.0, 2.6, rattle=.12))
    # Shotgun: a big boom that hits the chest and rolls round the room.
    save(f"Shotgun_Fire_{c}", shot(20 + i, 1.5, 1.3, 1.5, .06, 1.7, (130, 36), .14, .5, .38, 1100, 1.6, 3.4))
    # Rapid fire: tight and punchy with the action rattling, short enough to stack.
    save(f"Energy_Fire_{c}", shot(30 + i, .42, 1.2, .9, .02, .8, (230, 80), .035, .14, .08, 2400, .7, 2.4, rattle=.4))
