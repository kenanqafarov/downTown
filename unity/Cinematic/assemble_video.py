import json
import os
import subprocess

base = r"c:\Users\User\Desktop\downTown\unity\Cinematic"
renders = os.path.join(base, "renders")
out_dir = os.path.join(base, "output")
os.makedirs(out_dir, exist_ok=True)

with open(os.path.join(base, "beats.json")) as f:
    beats_data = json.load(f)

song_mp3 = os.path.join(base, "song.mp3")
fps = 30

# Exact beat-synced cut list (timestamps from beats.json: 2.536, 3.743, 4.951 [DROP], 6.158, 7.366, 9.177, 10.988, 14.373)
timeline = [
    ("shot_01", 2.536, False, False),
    ("shot_02", 1.207, False, False),
    ("shot_03", 1.208, False, False),
    ("shot_04", 1.207, True,  True),   # Drop at 4.951s: flash + kick zoom punch
    ("shot_05", 1.208, True,  False),  # Beat 6.158s: flash
    ("shot_06", 1.811, True,  True),   # Beat 7.366s: flash + punch
    ("shot_03", 1.811, True,  False),  # Beat 9.177s: flash
    ("shot_07", 3.385, False, False),  # Outro 10.988 -> 14.373 + fade out
]

clip_paths = []
for idx, (shot_name, dur, flash_in, punch) in enumerate(timeline):
    shot_dir = os.path.join(renders, shot_name)
    out_clip = os.path.join(out_dir, f"_seg_{idx:02d}.mp4")
    vf_parts = [f"trim=duration={dur:.3f},setpts=PTS-STARTPTS"]
    if punch:
        # Subtle 5% zoom punch at start of beat
        vf_parts.append("scale=1134:2016,crop=1080:1920")
    if flash_in:
        vf_parts.append("fade=t=in:st=0:d=0.14:color=white")
    if idx == len(timeline) - 1:
        vf_parts.append(f"fade=t=out:st={max(0.1, dur - 0.85):.3f}:d=0.85:color=black")
    vf = ",".join(vf_parts)
    cmd = [
        "ffmpeg", "-y", "-framerate", str(fps),
        "-i", os.path.join(shot_dir, "frame_%04d.png"),
        "-vf", vf,
        "-c:v", "libx264", "-pix_fmt", "yuv420p", "-crf", "16",
        out_clip
    ]
    subprocess.run(cmd, check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    clip_paths.append(out_clip)

concat_txt = os.path.join(out_dir, "_concat.txt")
with open(concat_txt, "w") as f:
    for p in clip_paths:
        f.write(f"file '{p}'\n")

final_mp4 = os.path.join(out_dir, "final_video.mp4")
preview_mp4 = os.path.join(out_dir, "preview_10s.mp4")

subprocess.run([
    "ffmpeg", "-y", "-f", "concat", "-safe", "0", "-i", concat_txt,
    "-i", song_mp3,
    "-c:v", "libx264", "-preset", "slow", "-crf", "16", "-pix_fmt", "yuv420p",
    "-c:a", "aac", "-b:a", "192k", "-shortest",
    final_mp4
], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)

subprocess.run([
    "ffmpeg", "-y", "-i", final_mp4, "-t", "10", "-c", "copy", preview_mp4
], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)

for p in clip_paths:
    if os.path.exists(p): os.remove(p)
if os.path.exists(concat_txt): os.remove(concat_txt)

print(f"OK: Exported {final_mp4} and {preview_mp4}")
