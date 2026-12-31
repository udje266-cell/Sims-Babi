"""Prépare les voix des habitants : python3 Outils/voix.py <dossier « speech » du corpus>

De vraies personnes, enregistrées : « African Accented French » (OpenSLR 57), licence Apache 2.0,
https://www.openslr.org/57/ . Chaque phrase est coupée dans ses creux, puis ses morceaux changent d'ordre :
il reste le timbre, le souffle et la mélodie d'une vraie voix, mais plus de mots.
Le début et la fin de la phrase gardent leur place, pour que l'intonation reste naturelle."""
import pathlib
import subprocess
import sys
import wave

import numpy as np

RATE = 16000
OUT = pathlib.Path(__file__).resolve().parent.parent / 'Assets/SimsBabi/Resources/Sons'
VOICES, PHRASES = 3, 6
dice = np.random.default_rng(57)


def read(path):
    with wave.open(str(path)) as file:
        if file.getframerate() != RATE or file.getsampwidth() != 2:
            return np.zeros(0)
        return np.frombuffer(file.readframes(file.getnframes()), np.int16).astype(float)[::file.getnchannels()] / 32768


def loudness(x, size=320, hop=80):
    square = np.concatenate([[0], np.cumsum(x ** 2)])
    at = np.arange(0, len(x) - size, hop)
    return np.sqrt((square[at + size] - square[at]) / size), hop


def pitch(x):
    """Hauteur médiane de la voix, par autocorrélation ; et part du temps où elle est nette."""
    found, frames = [], 0
    for at in range(0, len(x) - 1024, 512):
        part = x[at:at + 1024] * np.hanning(1024)
        if np.sqrt(np.mean(part ** 2)) < .01:
            continue
        frames += 1
        spectrum = np.fft.rfft(part, 4096)
        same = np.fft.irfft(np.abs(spectrum) ** 2)
        low, high = RATE // 330, RATE // 75
        lag = low + int(np.argmax(same[low:high]))
        if same[lag] > .5 * same[0]:
            found.append(RATE / lag)
    return (float(np.median(found)), len(found) / frames) if len(found) > 12 else (0, 0)


def trim(x):
    level, hop = loudness(x)
    if not len(level):
        return x[:0]
    loud = np.flatnonzero(level > .12 * level.max())
    return x[max(0, loud[0] * hop - 400):loud[-1] * hop + 900]


def pieces(x):
    """Coupe dans les creux de la voix, tous les 0,2 à 0,55 s."""
    level, hop = loudness(x)
    cuts, at = [0], 0
    while len(x) - at > .75 * RATE:
        low, high = int((at + .2 * RATE) / hop), min(len(level), int((at + .55 * RATE) / hop))
        at = (low + int(np.argmin(level[low:high]))) * hop + 160
        cuts.append(at)
    cuts.append(len(x))
    return [x[a:b] for a, b in zip(cuts, cuts[1:])]


def join(parts, fade=240):
    out = parts[0].copy()
    ramp = np.sin(np.linspace(0, np.pi / 2, fade))
    for part in parts[1:]:
        out[-fade:] = out[-fade:] * ramp[::-1] + part[:fade] * ramp
        out = np.concatenate([out, part[fade:]])
    return out


def phrase(x, seconds):
    parts = [p for p in pieces(trim(x)) if len(p) > 1200]
    if len(parts) < 4:
        return None
    middle = parts[1:-1]
    order = dice.permutation(len(middle))
    # Jamais deux morceaux qui se suivaient déjà : on reconnaîtrait le mot.
    for _ in range(60):
        if all(b != a + 1 for a, b in zip(order, order[1:])):
            break
        order = dice.permutation(len(middle))
    chosen, total = [], len(parts[0]) + len(parts[-1])
    for i in order:
        if total > seconds * RATE:
            break
        chosen.append(middle[i])
        total += len(middle[i])
    level = [np.sqrt(np.mean(p ** 2)) + 1e-4 for p in [parts[0], *chosen, parts[-1]]]
    usual = np.median(level)
    # Un morceau beaucoup plus fort que ses voisins trahirait la coupe.
    return join([p * np.clip(usual / l, .6, 1.6) for p, l in zip([parts[0], *chosen, parts[-1]], level)])


def main(folder):
    speakers = {}
    for path in sorted(folder.rglob('*.wav')):
        speakers.setdefault(path.parent, []).append(path)
    voices = []
    for where, paths in speakers.items():
        clips = [read(p) for p in paths[:24]]
        clips = [c for c in clips if 2 * RATE < len(c) < 14 * RATE]
        if len(clips) < 5:
            continue
        clips.sort(key=len, reverse=True)
        sample = np.concatenate([trim(c) for c in clips[:4]])
        high, clear = pitch(sample)
        level, _ = loudness(sample)
        # Un micro propre : le silence est bien plus bas que la voix, et rien ne sature.
        noise = np.percentile(level, 4) / np.percentile(level, 90)
        clipped = np.mean(np.abs(sample) > .97)
        if high and clipped < .0005 and np.percentile(level, 90) > .02:
            voices.append((clear - 4 * noise, high, where, clips))
    voices.sort(key=lambda v: -v[0])
    for kind, low, top in (('f', 180, 265), ('h', 88, 150)):
        chosen = []
        for voice in voices:
            if low < voice[1] < top and all(abs(voice[1] - other[1]) > 7 for other in chosen):
                chosen.append(voice)
            if len(chosen) == VOICES:
                break
        for number, (note, high, where, clips) in enumerate(chosen, 1):
            made = 0
            for clip in clips:
                x = phrase(clip, (1.1, 1.6, 2.1, 2.6, 1.8, 1.3)[made])
                if x is None:
                    continue
                spectrum = np.fft.rfft(x)
                freq = np.fft.rfftfreq(len(x), 1 / RATE)
                x = np.fft.irfft(spectrum * (freq ** 4 / (freq ** 4 + 110 ** 4)), len(x))
                x[:160] *= np.linspace(0, 1, 160)
                x[-800:] *= np.linspace(1, 0, 800)
                x *= .11 / np.sqrt(np.mean(x ** 2))
                x = np.tanh(x * 1.2) / 1.2
                made += 1
                name = OUT / f'parle_{kind}{number}_{made}.ogg'
                raw = (np.clip(x, -1, 1) * 32767).astype(np.int16).tobytes()
                subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-f', 's16le', '-ar', str(RATE), '-ac', '1', '-i', '-', '-c:a', 'libvorbis', '-q:a', '3', str(name)], input=raw, check=True)
                if made == PHRASES:
                    break
            print(f'{kind}{number} {where.name} {high:.0f} Hz, note {note:.2f}, {made} phrases')


main(pathlib.Path(sys.argv[1]))
