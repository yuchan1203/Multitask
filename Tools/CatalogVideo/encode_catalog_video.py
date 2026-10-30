"""Encode recorded catalog loop frames into the catalog video.

Frames come from Unity: Multitask > Catalog > Record ... Loop Frames
(ValidationArtifacts/CatalogVideo/{familyId}/frame_0000.png ...).

    python Tools/CatalogVideo/encode_catalog_video.py catch
"""
import argparse
import os
import shutil
import subprocess
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
FPS = 30


def find_ffmpeg():
    found = shutil.which("ffmpeg")
    if found:
        return found
    local = os.path.join(os.environ.get("LOCALAPPDATA", ""), "BluePixel", "tools", "ffmpeg-9.0.1",
                         "ffmpeg-9.0.1-full_build", "bin", "ffmpeg.exe")
    if os.path.exists(local):
        return local
    sys.exit("ffmpeg was not found. Put it on PATH.")


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("family", help="family id, e.g. catch")
    parser.add_argument("--frames", help="frame folder (default ValidationArtifacts/CatalogVideo/<family>)")
    parser.add_argument("--out", help="output mp4 (default Assets/StreamingAssets/Catalog/<family>.mp4)")
    args = parser.parse_args()

    frames = args.frames or os.path.join(ROOT, "ValidationArtifacts", "CatalogVideo", args.family)
    out = args.out or os.path.join(ROOT, "Assets", "StreamingAssets", "Catalog", f"{args.family}.mp4")
    if not os.path.exists(os.path.join(frames, "frame_0000.png")):
        sys.exit(f"No frames in {frames}. Record them in Unity first (Multitask > Catalog).")
    os.makedirs(os.path.dirname(out), exist_ok=True)

    cmd = [find_ffmpeg(), "-v", "error", "-y", "-framerate", str(FPS), "-i", os.path.join(frames, "frame_%04d.png"),
           "-c:v", "libx264", "-pix_fmt", "yuv420p", "-crf", "20", "-preset", "slow", "-movflags", "+faststart",
           # Same colour tagging as the intro (Tools/IntroVideo/render_intro.py): BT.709 so Unity's VideoPlayer and
           # browsers show the slot colours the game draws.
           "-vf", "scale=out_color_matrix=bt709:out_range=tv,"
                  "setparams=colorspace=bt709:color_primaries=bt709:color_trc=bt709:range=tv",
           "-colorspace", "bt709", "-color_primaries", "bt709", "-color_trc", "bt709", "-color_range", "tv",
           # Baseline, no B-frames, a keyframe every second: cheap to loop back to frame 0 and to start on page change.
           "-profile:v", "baseline", "-level", "4.2", "-bf", "0", "-g", str(FPS),
           out]
    if subprocess.call(cmd) != 0:
        sys.exit("ffmpeg failed")
    count = len([name for name in os.listdir(frames) if name.endswith(".png")])
    print(f"{out} ({count} frames, {count / FPS:.2f}s, {os.path.getsize(out) // 1024} KB)")


if __name__ == "__main__":
    main()
