"""Prépare les sons de la route : python3 -I Outils/sons.py <dossier des boucles téléchargées>

Le moteur vient de « racing car engine sound loops », sur OpenGameArt, licence CC0 (loop_0.wav et loop_2_0.wav) :
https://opengameart.org/content/racing-car-engine-sound-loops
Tout le reste est calculé ici."""
import pathlib
import sys
import wave

import numpy as np

RATE = 22050
OUT = pathlib.Path(__file__).resolve().parent.parent / 'Assets/SimsBabi/Resources/Sons'
dice = np.random.default_rng(225)


def read(path):
    with wave.open(str(path)) as file:
        data = np.frombuffer(file.readframes(file.getnframes()), np.int16) / 32768.0
        return data, file.getframerate()


def band(x, low, high, slope=1.6):
    """Garde les fréquences entre low et high. Par Fourier : une boucle reste une boucle."""
    freq = np.maximum(np.fft.rfftfreq(len(x), 1 / RATE), 1e-3)
    gain = 1 / (1 + (freq / high) ** (2 * slope)) / (1 + (low / freq) ** (2 * slope))
    return np.fft.irfft(np.fft.rfft(x) * gain, len(x))


def save(name, x, peak=0.8):
    x = x / np.abs(x).max() * peak
    with wave.open(str(OUT / f'{name}.wav'), 'wb') as file:
        file.setnchannels(1)
        file.setsampwidth(2)
        file.setframerate(RATE)
        file.writeframes((x * 32767).astype(np.int16).tobytes())


def engine(source, name, high):
    data, rate = read(source)
    count = int(len(data) * RATE / rate)
    spectrum = np.fft.rfft(data)[:count // 2 + 1]
    # Moins d'aigus : une voiture de ville, pas de course.
    save(name, band(np.fft.irfft(spectrum, count), 30, high))


def seconds(length):
    return np.arange(int(RATE * length)) / RATE


def fall(t, rate):
    return np.exp(-t * rate)


OUT.mkdir(parents=True, exist_ok=True)
folder = pathlib.Path(sys.argv[1])
engine(folder / 'loop_0.wav', 'moteur_bas', 1100)
engine(folder / 'loop_2_0.wav', 'moteur_haut', 1900)

t = seconds(2)
noise = lambda: dice.normal(size=len(t))
save('roulement', band(noise(), 40, 380) + 0.25 * band(noise(), 500, 1500))
save('terre', band(noise(), 60, 500) * (1 + 0.7 * band(noise(), 2, 14) / 0.03) + 0.5 * band(noise(), 900, 3200), 0.7)
# Le cri des pneus : un sifflement large qui tremble.
wobble = np.cumsum(780 + 26 * np.sin(2 * np.pi * 7 * t) + 14 * np.sin(2 * np.pi * 11.5 * t)) / RATE
wobble *= round(wobble[-1]) / wobble[-1]
save('pneus', np.sin(2 * np.pi * wobble) + 0.5 * np.sin(4 * np.pi * wobble) + 0.9 * band(noise(), 650, 1500) / 0.2, 0.6)
# La pompe : un moteur électrique et le carburant qui coule.
save('pompe', 0.5 * np.sin(2 * np.pi * 100 * t) + 0.25 * np.sin(2 * np.pi * 200 * t) + 1.2 * band(noise(), 300, 1400) / 0.3, 0.5)

t = seconds(0.55)
save('choc', band(dice.normal(size=len(t)), 40, 700) * fall(t, 9) + 0.12 * band(dice.normal(size=len(t)), 1500, 5000) * fall(t, 16) + 0.12 * np.sin(2 * np.pi * 62 * t) * fall(t, 12))
t = seconds(0.32)
save('portiere', band(dice.normal(size=len(t)), 60, 420) * fall(t, 22) + 0.05 * band(dice.normal(size=len(t)), 900, 2600) * fall(t, 60), 0.7)
t = seconds(0.9)
# Le démarreur hoquette, puis le moteur prend.
save('demarreur', (band(dice.normal(size=len(t)), 200, 1500) * 3 + np.sign(np.sin(2 * np.pi * 95 * t)) * 0.4) * (0.55 + 0.45 * np.sin(2 * np.pi * 9.5 * t)) * np.minimum(1, (0.9 - t) * 12) * np.minimum(1, t * 40), 0.5)
t = seconds(8)
# L'alarme d'un distributeur : deux notes aigres, qui s'éteignent à la fin.
note = np.where(t * 2.4 % 1 < 0.5, 940, 720)
save('alarme', band(np.sign(np.sin(2 * np.pi * np.cumsum(note) / RATE)), 500, 3200) * np.minimum(1, (8 - t) * 0.8), 0.6)
print(sorted(f'{path.name} {path.stat().st_size // 1024} Ko' for path in OUT.glob('*.wav')))
