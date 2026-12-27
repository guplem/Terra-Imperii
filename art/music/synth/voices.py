"""Fire and people. The voices have no words: they are only the color of a room or of a market."""

import numpy as np

from .dsp import RATE, bell, fade, high_pass, loop_noise, low_pass, seconds, shape_spectrum, wander
from .nature import _tide

# The two lowest tones of the mouth for some open sounds. No sound follows a language.
MOUTHS = np.array([(320, 900), (420, 1050), (520, 1150), (600, 1300), (450, 1600), (360, 1800)])


def _into_circle(total: np.ndarray, sound: np.ndarray, at: float) -> None:
    """Mixes a sound into a loop. What goes over the end comes back at the start."""
    np.add.at(total, (seconds(at) + np.arange(len(sound))) % len(total), sound)


def _voice(rng, pitch: np.ndarray, start, end, soft: float) -> np.ndarray:
    """One breath of a voice. The mouth moves from one shape to another one, and `soft` takes the high tones away."""
    count = len(pitch)
    share = np.linspace(0, 1, count)
    first, second = (start[i] + (end[i] - start[i]) * share for i in (0, 1))
    phase = 2 * np.pi * np.cumsum(pitch) / RATE
    total = np.zeros(count)
    for number in range(1, int(3200 / pitch.min()) + 1):
        freq = number * pitch
        mouth = 1 / (1 + ((freq - first) / 110) ** 2) + 0.5 / (1 + ((freq - second) / 150) ** 2) + 0.04
        total += mouth * number**-soft * np.sin(number * phase + rng.uniform(0, 0.4))
    return total


def _murmurs(rng, length: float, people: int, most_pause: float) -> np.ndarray:
    """Some people who talk. Each one has an own pitch, speaks for a while, and then listens."""
    count = seconds(length)
    total = np.zeros(count)
    for person in range(people):
        low = rng.uniform(98, 140) if person % 2 else rng.uniform(170, 235)
        at, last = rng.uniform(0, length), 0.0
        loud = rng.uniform(0.5, 1)
        while last < length - most_pause:
            # A sentence falls at its end.
            parts = int(rng.integers(4, 11))
            for part in range(parts):
                size = rng.uniform(0.11, 0.24)
                tone = low * (1.14 - 0.26 * part / parts) * rng.uniform(0.94, 1.08)
                points = seconds(size)
                pitch = tone * np.linspace(1.03, rng.uniform(0.92, 1.02), points) * (1 + 0.012 * wander(rng, points, 9))
                mouths = MOUTHS[rng.integers(len(MOUTHS), size=2)] * rng.uniform(0.92, 1.1)
                sound = _voice(rng, pitch, mouths[0], mouths[1], 1.0)
                sound = fade(sound, 0.035, 0.05) * loud * rng.uniform(0.45, 1)
                _into_circle(total, sound, (at + last) % length)
                last += size * rng.uniform(0.85, 1.1)
            last += rng.uniform(0.4, most_pause)
    return total


def _circle_filter(total: np.ndarray, curve) -> np.ndarray:
    """Filters a loop. The whole loop is one turn, so the seam stays closed."""
    freqs = np.fft.rfftfreq(len(total), 1 / RATE)
    return np.fft.irfft(np.fft.rfft(total) * curve(freqs), len(total))


def murmur(rng, length: float = 22) -> np.ndarray:
    """A family at home, through the wall: warm and low, with long pauses."""
    talk = _murmurs(rng, length, 3, 3.2)
    return _circle_filter(talk, lambda f: high_pass(f, 90) * low_pass(f, 750, 2))


def market(rng, length: float = 24) -> np.ndarray:
    """A soft crowd. So many voices are together that nobody can follow one."""
    count = seconds(length)
    talk = _circle_filter(_murmurs(rng, length, 13, 1.6), lambda f: high_pass(f, 110) * low_pass(f, 1700, 1.5))
    talk /= np.sqrt(np.mean(talk**2))
    # The far part of the crowd is one mass.
    mass = loop_noise(rng, count, lambda f: bell(f, 430, 0.9) * high_pass(f, 120))
    return talk + 0.55 * mass * (0.7 + 0.3 * _tide(rng, count, (2, 3, 7)))


def school(rng, length: float = 26) -> np.ndarray:
    """A lesson: the teacher says a line, and the class says it again together. Nobody can hear a word."""
    total = np.zeros(seconds(length))
    class_ = [(rng.uniform(245, 330), rng.uniform(0.5, 1), rng.uniform(0, 0.05)) for _ in range(6)]
    at = 0.4
    while at < length - 5.2:
        size = int(rng.integers(4, 7))
        # The tune of a line: it rises a little, and falls at its end.
        tune = [1 + 0.12 * np.sin(np.pi * (part + 0.5) / size) - 0.10 * (part == size - 1) for part in range(size)]
        mouths = MOUTHS[rng.integers(len(MOUTHS), size=size + 1)]
        beats = rng.uniform(0.21, 0.29, size)

        def line(low: float, loud: float, start: float, pace: float, soft: float) -> float:
            for part in range(size):
                points = seconds(beats[part] * pace * 1.08)
                pitch = low * tune[part] * np.linspace(1.02, 0.98, points) * (1 + 0.010 * wander(rng, points, 8))
                sound = fade(_voice(rng, pitch, mouths[part], mouths[part + 1], soft), 0.04, 0.06)
                _into_circle(total, sound * loud, start % length)
                start += beats[part] * pace
            return start

        at = line(128, 1.0, at, 1.0, 1.0) + rng.uniform(0.25, 0.4)
        # Children are never together to the point, and they are slower than the teacher.
        ends = [line(low * rng.uniform(0.985, 1.015), 0.42 * loud, at + late + rng.uniform(0, 0.03), 1.12, 1.2) for low, loud, late in class_]
        at = max(ends) + rng.uniform(0.7, 1.5)
    return _circle_filter(total, lambda f: high_pass(f, 90) * low_pass(f, 1250, 2))


def town(rng, length: float = 26) -> np.ndarray:
    """A whole town from far: the lowest part of many voices and of all work, as one warm and even sound."""
    count = seconds(length)
    talk = _circle_filter(_murmurs(rng, length, 11, 1.2), lambda f: high_pass(f, 90) * low_pass(f, 620, 2))
    talk /= np.sqrt(np.mean(talk**2))
    mass = loop_noise(rng, count, lambda f: bell(f, 260, 0.9) * high_pass(f, 80))
    total = 0.6 * talk + 0.8 * mass * (0.75 + 0.25 * _tide(rng, count, (1, 3, 4)))
    for _ in range(int(length * 1.6)):
        # Far away, somebody always knocks on something.
        tone = rng.uniform(190, 520)
        time = np.arange(seconds(0.2)) / RATE
        knock = np.sin(2 * np.pi * tone * time) * np.exp(-time * 38) * rng.uniform(0.15, 0.7)
        _into_circle(total, fade(knock, 0.006, 0.04), rng.uniform(0, length))
    return total


def baby(rng) -> np.ndarray:
    """A baby calls two or three times. It wants something, but it is not in pain."""
    at, parts = 0.03, []
    base = rng.uniform(355, 410)
    for index in range(int(rng.integers(2, 4))):
        size = rng.uniform(0.42, 0.72)
        points = seconds(size)
        share = np.linspace(0, 1, points)
        rise, early = rng.uniform(0.10, 0.27), rng.uniform(0.5, 1.0)
        pitch = base * rng.uniform(0.95, 1.06) * (1 + rise * np.sin(np.pi * share**early) - 0.10 * share) * (1 + 0.010 * wander(rng, points, 13))
        sound = _voice(rng, pitch, (820, 1900), (620, 1500), 1.15)
        parts.append((at, fade(sound / np.max(np.abs(sound)), 0.07, 0.16) * (0.8 + 0.2 * (index == 1))))
        at += size + rng.uniform(0.22, 0.4)
    total = np.zeros(seconds(at))
    for start, sound in parts:
        total[seconds(start) : seconds(start) + len(sound)] += sound
    return shape_spectrum(total, lambda f: low_pass(f, 1900, 1.5))


def bark(rng) -> np.ndarray:
    """A dog barks two or three times. The mouth snaps open, so the voice jumps up and falls."""
    at, parts = 0.02, []
    base = rng.uniform(255, 315)
    for _ in range(int(rng.integers(2, 4))):
        size = rng.uniform(0.15, 0.20)
        points = seconds(size)
        share = np.linspace(0, 1, points)
        pitch = base * rng.uniform(0.95, 1.05) * (1 + 0.55 * np.sin(np.pi * share**0.55) - 0.30 * share) * (1 + 0.05 * wander(rng, points, 60))
        sound = _voice(rng, pitch, (520, 1150), (760, 1500), 0.75)
        rough = shape_spectrum(rng.normal(0, 1, points), lambda f: bell(f, 900, 0.9) * low_pass(f, 3200))
        sound = sound / np.max(np.abs(sound)) + 0.35 * rough / np.max(np.abs(rough))
        parts.append((at, fade(sound * np.sin(np.pi * share**0.45) ** 0.7, 0.008, 0.07) * rng.uniform(0.8, 1)))
        at += size + rng.uniform(0.13, 0.32)
    total = np.zeros(seconds(at))
    for start, sound in parts:
        total[seconds(start) : seconds(start) + len(sound)] += sound
    return shape_spectrum(total, lambda f: low_pass(f, 3000, 1.5))


def meow(rng) -> np.ndarray:
    """A cat says one word. The mouth opens and closes again, and the voice goes with it."""
    points = seconds(rng.uniform(0.55, 0.80))
    share = np.linspace(0, 1, points)
    pitch = rng.uniform(500, 570) * (1 + 0.30 * np.sin(np.pi * share**0.8) - 0.12 * share) * (1 + 0.012 * wander(rng, points, 9))
    half = points // 2
    opens = _voice(rng, pitch, (520, 2300), (980, 1700), 1.0)
    closes = _voice(rng, pitch, (980, 1700), (560, 1000), 1.0)
    mix = np.clip((np.arange(points) - half * 0.7) / (half * 0.6), 0, 1)
    sound = opens * (1 - mix) + closes * mix
    return shape_spectrum(fade(sound * (0.35 + 0.65 * np.sin(np.pi * share**0.9)), 0.05, 0.18), lambda f: low_pass(f, 3400, 1.5))


def purr(rng) -> np.ndarray:
    """A cat purrs for two breaths: 25 soft beats in a second, a little faster when the air goes in."""
    length = 3.4
    count = seconds(length)
    time = np.arange(count) / RATE
    breath = np.sin(2 * np.pi * time / 1.7)
    rate = 25 + 1.8 * breath + 0.5 * wander(rng, count, 4)
    beat = np.maximum(np.cos(2 * np.pi * np.cumsum(rate) / RATE), 0) ** 6
    low = loop_noise(rng, count, lambda f: bell(f, 170, 1.0) * high_pass(f, 60))
    air = loop_noise(rng, count, lambda f: bell(f, 650, 1.0) * low_pass(f, 1800))
    return fade((low + 0.30 * air) * (beat + 0.05) * (0.65 + 0.35 * breath), 0.25, 0.5)


def fire(rng, length: float = 18, size: float = 1) -> np.ndarray:
    """Wood that burns: a low breath, small cracks, and now and then a loud one. A large size is an oven."""
    count = seconds(length)
    breath = loop_noise(rng, count, lambda f: bell(f, 150 / size**0.5, 0.9) * high_pass(f, 45))
    flutter = loop_noise(rng, count, lambda f: low_pass(f, 9, 3))
    flame = loop_noise(rng, count, lambda f: bell(f, 620 / size**0.4, 0.8) * low_pass(f, 3000))
    total = 0.5 * size * breath * (0.8 + 0.2 * flutter) + 0.13 * flame * (0.75 + 0.25 * _tide(rng, count, (3, 5, 11)))
    for _ in range(int(length * 15)):
        points = seconds(0.03)
        time = np.arange(points) / RATE
        freq = rng.uniform(700, 2800)
        snap = rng.normal(0, 1, points) * np.exp(-time / rng.uniform(0.0008, 0.003))
        snap = shape_spectrum(snap, lambda f, c=freq: bell(f, c, 0.7))
        snap = fade(snap / (np.max(np.abs(snap)) + 1e-9), 0.0006, 0.008)
        # Most cracks are tiny, and one of many is large.
        _into_circle(total, snap * min(1.6, 0.12 * rng.pareto(1.6) + 0.05) * 1.7, rng.uniform(0, length))
    return total


def oven(rng) -> np.ndarray:
    """The fire of a bakery, in a deep chamber of brick."""
    return _circle_filter(fire(rng, 18, 2.2), lambda f: low_pass(f, 1700, 1))
