"""Rebuild the original BLACK SECTOR industrial ambience. Python standard library."""
from array import array
from math import exp, pi, sin
from pathlib import Path
from random import Random
import wave

RATE = 22050
OUT = Path(__file__).resolve().parents[2] / "Assets/_StrikeZone/Resources/Exhibition"
OUT.mkdir(parents=True, exist_ok=True)

def tone(frequency, t):
    return sin(2 * pi * frequency * t)

def render(name, duration, voices, seed):
    random = Random(seed)
    samples = array("h")
    gentle = slow = 0
    for sample in range(RATE * duration):
        t = sample / RATE
        noise = random.uniform(-1, 1)
        gentle += (noise - gentle) * .071
        slow += (noise - slow) * .004
        left, right = voices(t, noise, gentle, slow)
        seam = min(1, t * 9, (duration-t) * 9)
        samples.extend(round(max(-.91, min(.91, value * seam)) * 32767) for value in (left, right))
    with wave.open(str(OUT / f"{name}.wav"), "wb") as audio:
        audio.setparams((2, 2, RATE, 0, "NONE", "not compressed"))
        audio.writeframes(samples.tobytes())

def industrial(t, noise, air, low):
    wheel = t % 3.2
    rotor = .036*tone(54,t) + .017*tone(108.4,t)
    motor = rotor*(.55+.45*tone(.5,t))+.16*low+.075*air
    steel = .031*tone(357,wheel)*exp(-wheel*14)*min(1,wheel*80)
    return motor+steel,motor-steel*.4

if __name__ == "__main__":
    render("Industrial", 12, industrial, 11)
