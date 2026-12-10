import json
import wave
import numpy as np

wav_path = r"c:\Users\User\Desktop\downTown\unity\Cinematic\song.wav"
out_path = r"c:\Users\User\Desktop\downTown\unity\Cinematic\beats.json"

with wave.open(wav_path, "rb") as wf:
    sr = wf.getframerate()
    n_frames = wf.getnframes()
    raw = wf.readframes(n_frames)

samples = np.frombuffer(raw, dtype=np.int16).astype(np.float32) / 32768.0
duration = len(samples) / sr

# Short-time energy & spectral flux (hop 512, win 1024)
hop = 512
win = 1024
frames = []
flux = []
prev_mag = None
for i in range(0, len(samples) - win, hop):
    seg = samples[i:i+win] * np.hanning(win)
    mag = np.abs(np.fft.rfft(seg))
    rms = float(np.sqrt(np.mean(seg * seg)))
    frames.append(rms)
    if prev_mag is None:
        flux.append(0.0)
    else:
        diff = np.maximum(0.0, mag - prev_mag)
        flux.append(float(np.sum(diff)))
    prev_mag = mag

frames = np.array(frames)
flux = np.array(flux)
fps = sr / hop

# Autocorrelation on flux to find BPM in [85, 145]
f_norm = flux - np.mean(flux)
ac = np.correlate(f_norm, f_norm, mode="full")[len(f_norm)-1:]
min_lag = int(fps * 60.0 / 145.0)
max_lag = int(fps * 60.0 / 85.0)
best_lag = min_lag + int(np.argmax(ac[min_lag:max_lag+1]))
bpm = round(60.0 * fps / best_lag, 2)
beat_period = 60.0 / bpm

# Find best phase offset for beats
best_offset = 0.0
best_score = -1.0
for off in np.linspace(0.0, beat_period, 40, endpoint=False):
    score = 0.0
    t = off
    while t < duration:
        idx = min(len(flux) - 1, int(t * fps))
        score += flux[idx]
        t += beat_period
    if score > best_score:
        best_score = score
        best_offset = float(off)

beats = []
t = best_offset
while t < duration - 0.05:
    beats.append(round(float(t), 3))
    t += beat_period

# Onsets: local peaks in flux above 1.3x median
thresh = np.median(flux) * 1.45
onsets = []
for i in range(1, len(flux) - 1):
    if flux[i] > thresh and flux[i] >= flux[i-1] and flux[i] >= flux[i+1]:
        ts = round(float(i / fps), 3)
        if not onsets or ts - onsets[-1] > 0.18:
            onsets.append(ts)

# Drop detection: biggest jump in smoothed 1.5s RMS energy
win_s = max(1, int(1.5 * fps))
smooth_rms = np.convolve(frames, np.ones(win_s)/win_s, mode="same")
# Look for max energy rise after 3.0s
start_idx = int(3.0 * fps)
rise = np.diff(smooth_rms[start_idx:])
drop_idx = start_idx + int(np.argmax(rise)) if len(rise) > 0 else int(duration * 0.5 * fps)
drop_time = round(float(drop_idx / fps), 3)
# Snap drop to nearest beat
drop_beat = min(beats, key=lambda b: abs(b - drop_time)) if beats else drop_time

result = {
    "duration": round(duration, 3),
    "bpm": bpm,
    "beat_period": round(beat_period, 4),
    "drop_time": drop_beat,
    "beats": beats,
    "onsets": onsets
}
with open(out_path, "w") as f:
    json.dump(result, f, indent=2)

print(f"Duration={duration:.2f}s | BPM={bpm} | Beats={len(beats)} | Drop={drop_beat}s | Onsets={len(onsets)}")
