"""Render the Multitask intro (title animation) as a video from a JSON variant.

Sequence (all timings in beats of the intro music):
  1. MULTITASK appears one letter at a time in the centre.
  2. The word clears; an arrow flies across drawing the horizontal line, another flies down drawing the vertical line.
  3. The four quadrants fill on four beats (red, yellow, green, blue by default).
  4. On the last beat MULTI / TASK lands in the top quadrants with a "press any key" prompt.

Usage:
  python Tools/IntroVideo/render_intro.py Tools/IntroVideo/variants/original.json --out ValidationArtifacts/IntroDrafts/original.mp4
  python Tools/IntroVideo/render_intro.py <variant.json> --frame 9.3 --out frame.png   # one still for quick checks

Every look-and-timing value lives in the variant file; see Tools/IntroVideo/README.md.
"""

import argparse
import json
import math
import os
import random
import shutil
import subprocess
import sys

from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
WORD = "MULTITASK"


# ---------------------------------------------------------------- helpers

def hex_rgb(value):
    value = value.lstrip("#")
    return tuple(int(value[i:i + 2], 16) for i in range(0, len(value), 2))


def clamp01(value):
    return max(0.0, min(1.0, value))


def ease_out_cubic(t):
    return 1 - (1 - clamp01(t)) ** 3


def ease_out_back(t, overshoot=1.70158):
    t = clamp01(t) - 1
    return 1 + (overshoot + 1) * t ** 3 + overshoot * t ** 2


def ease_in_out(t):
    t = clamp01(t)
    return 3 * t * t - 2 * t * t * t


def resolve(path):
    return path if os.path.isabs(path) else os.path.join(ROOT, path)


def load_font(spec, size):
    font = ImageFont.truetype(resolve(spec["file"]), size)
    if spec.get("variation"):
        font.set_variation_by_name(spec["variation"])
    return font


def find_ffmpeg():
    found = shutil.which("ffmpeg")
    if found:
        return found
    local = os.path.join(os.environ.get("LOCALAPPDATA", ""), "BluePixel", "tools", "ffmpeg-9.0.1",
                         "ffmpeg-9.0.1-full_build", "bin", "ffmpeg.exe")
    if os.path.exists(local):
        return local
    sys.exit("ffmpeg was not found. Put it on PATH.")


# ---------------------------------------------------------------- renderer

class IntroRenderer:
    def __init__(self, cfg):
        self.cfg = cfg
        # outputScale renders the same design bigger (1.5 -> 1920x1080) without touching the 1280x720 numbers.
        k = cfg.get("outputScale", 1.0)
        self.w, self.h = int(round(cfg["size"][0] * k)), int(round(cfg["size"][1] * k))
        self.ss = cfg.get("supersample", 2) * k
        self.W, self.H = int(round(cfg["size"][0] * self.ss)), int(round(cfg["size"][1] * self.ss))
        music = cfg["music"]
        self.beat = 60.0 / music["bpm"]
        self.offset = music["firstBeatSeconds"]
        tl = dict(cfg["timeline"])
        # Any "...Seconds" entry (e.g. measured in a video editor) overrides the matching beat entry.
        for key, value in cfg["timeline"].items():
            if not key.endswith("Seconds"):
                continue
            base = key[:-len("Seconds")]
            if isinstance(value, list):
                tl[base + "Beats"] = [self.beat_at(v) for v in value]
            else:
                tl[base + "Beat"] = self.beat_at(value)
        self.tl = tl
        self.duration = self.time_of(tl["endBeat"])
        f = cfg["fonts"]
        self.word_font = load_font(f["word"], int(cfg["word"]["size"] * self.ss))
        self.title_font = load_font(f["title"], int(cfg["title"]["size"] * self.ss))
        self.prompt_font = load_font(f["prompt"], int(cfg["prompt"]["size"] * self.ss))
        label_cfg = cfg.get("menuLabel")
        self.label_font = load_font(f.get("label", f["title"]), int(label_cfg["size"] * self.ss)) if label_cfg else None
        self.rng = random.Random(cfg.get("seed", 7))

    def time_of(self, beat):
        return self.offset + beat * self.beat

    def beat_at(self, seconds):
        return (seconds - self.offset) / self.beat

    # Each part draws in supersampled pixels on one RGBA canvas.
    def frame(self, seconds):
        cfg = self.cfg
        b = self.beat_at(seconds)
        img = Image.new("RGB", (self.W, self.H), hex_rgb(cfg["background"]))
        draw = ImageDraw.Draw(img, "RGBA")
        self.draw_quadrants(img, draw, b)
        self.draw_lines(draw, b)
        self.draw_word(img, b)
        self.draw_title(img, b)
        self.draw_prompt(img, b, seconds)
        img = self.apply_shake(img, b)
        img = self.apply_flash(img, b)
        return img.resize((self.w, self.h), Image.LANCZOS)

    # ---- 1. MULTITASK letters
    def draw_word(self, img, b):
        cfg, tl = self.cfg["word"], self.tl
        clear = tl["wordClearBeat"]
        clear_len = cfg.get("clearBeats", 0.25)
        if b < tl["wordStartBeat"] or b >= clear + clear_len:
            return
        layer = Image.new("RGBA", img.size, (0, 0, 0, 0))
        d = ImageDraw.Draw(layer)
        font = self.word_font
        spacing = cfg.get("letterSpacing", 0.08) * font.size
        widths = [font.getlength(ch) for ch in WORD]
        total = sum(widths) + spacing * (len(WORD) - 1)
        x = (self.W - total) / 2
        cy = self.H / 2
        color = hex_rgb(cfg["color"])
        colors = [hex_rgb(c) for c in cfg.get("letterColors", [])]
        step = cfg.get("letterStepBeats", 0.5)
        anim = cfg.get("letterAnim", "pop")
        fade = 1 - clamp01((b - clear) / clear_len) if b >= clear else 1
        for i, ch in enumerate(WORD):
            appear = tl["wordStartBeat"] + i * step
            if b < appear:
                break
            t = (b - appear) / cfg.get("letterAnimBeats", 0.35)
            dy, scale, alpha = 0.0, 1.0, 1.0
            if anim == "drop":
                dy = -(1 - ease_out_back(t, 2.2)) * self.H * 0.35
            elif anim == "bounce":
                scale = max(0.01, ease_out_back(t, 3.0))
            elif anim == "fade":
                alpha = ease_out_cubic(t)
            if cfg.get("clearAnim") == "scatter" and b >= clear:
                k = clamp01((b - clear) / clear_len)
                dy += ease_out_cubic(k) * self.H * 0.6 * (1 if i % 2 else -1)
            c = colors[i % len(colors)] if colors else color
            a = int(255 * alpha * fade)
            glyph = Image.new("RGBA", (int(widths[i] + font.size), int(font.size * 1.6)), (0, 0, 0, 0))
            ImageDraw.Draw(glyph).text((glyph.size[0] / 2, glyph.size[1] / 2), ch, font=font, fill=c + (a,), anchor="mm")
            if scale != 1.0:
                gw, gh = glyph.size
                glyph = glyph.resize((max(1, int(gw * scale)), max(1, int(gh * scale))), Image.LANCZOS)
            gx = int(x + widths[i] / 2 - glyph.size[0] / 2)
            gy = int(cy + dy - glyph.size[1] / 2)
            layer.paste(glyph, (gx, gy), glyph)
            x += widths[i] + spacing
        img.paste(layer, (0, 0), layer)

    # ---- 2. arrows drawing the cross
    def draw_lines(self, draw, b):
        cfg, tl = self.cfg["lines"], self.tl
        lw = int(cfg["width"] * self.ss)
        color = hex_rgb(cfg["color"]) + (255,)
        cx, cy = self.W / 2, self.H / 2
        h0, h1 = tl["horizontalStartBeat"], tl["horizontalEndBeat"]
        v0, v1 = tl["verticalStartBeat"], tl["verticalEndBeat"]
        ease = ease_in_out if cfg.get("ease", "smooth") == "smooth" else (lambda t: clamp01(t))
        if b >= h0:
            p = ease((b - h0) / (h1 - h0))
            x_head = self.W - p * (self.W + cfg.get("overshoot", 0.12) * self.W)
            draw.rectangle([max(0, x_head), cy - lw / 2, self.W, cy + lw / 2], fill=color)
            if p < 1:
                self.draw_arrow(draw, x_head, cy, "left", b)
        if b >= v0:
            p = ease((b - v0) / (v1 - v0))
            y_head = p * (self.H + cfg.get("overshoot", 0.12) * self.H)
            draw.rectangle([cx - lw / 2, 0, cx + lw / 2, min(self.H, y_head)], fill=color)
            if p < 1:
                self.draw_arrow(draw, cx, y_head, "down", b)

    def draw_arrow(self, draw, x, y, direction, b):
        cfg = self.cfg["arrow"]
        s = cfg.get("scale", 1.0) * self.ss
        shaft, head, fletch = (hex_rgb(cfg[k]) + (255,) for k in ("shaftColor", "headColor", "fletchColor"))
        length, thick, head_len, head_half = 130 * s, 5 * s, 22 * s, 12 * s

        def pt(along, across):
            # along: distance back from the tip along the flight path; across: sideways offset
            if direction == "left":
                return (x + along, y + across)
            return (x + across, y - along)

        if cfg.get("trail", False):
            for k in range(1, 6):
                a = int(70 * (1 - k / 6))
                back = length + k * 40 * s
                draw.line([pt(length, 0), pt(back, 0)], fill=shaft[:3] + (a,), width=int(thick * (1 - k / 7)))
        draw.line([pt(head_len * 0.6, 0), pt(length, 0)], fill=shaft, width=int(thick))
        draw.polygon([pt(0, 0), pt(head_len, -head_half), pt(head_len, head_half)], fill=head)
        tail = length
        draw.polygon([pt(tail - 28 * s, 0), pt(tail - 6 * s, -14 * s), pt(tail + 6 * s, -14 * s), pt(tail - 14 * s, 0),
                      pt(tail + 6 * s, 14 * s), pt(tail - 6 * s, 14 * s)], fill=fletch)

    # ---- 3. quadrants
    def quad_rects(self):
        cx, cy = self.W / 2, self.H / 2
        return [(0, 0, cx, cy), (cx, 0, self.W, cy), (0, cy, cx, self.H), (cx, cy, self.W, self.H)]

    def draw_quadrants(self, img, draw, b):
        cfg, tl = self.cfg["quadrants"], self.tl
        colors = [hex_rgb(c) for c in cfg["colors"]]
        anim = cfg.get("anim", "instant")
        anim_beats = cfg.get("animBeats", 0.25)
        cx, cy = self.W / 2, self.H / 2
        for i, (x0, y0, x1, y1) in enumerate(self.quad_rects()):
            start = tl["quadrantBeats"][i]
            if b < start:
                continue
            t = clamp01((b - start) / anim_beats)
            if anim == "grow":
                # grows out of the centre where the two lines cross
                k = ease_out_back(t, 1.4)
                gx0 = cx + (x0 - cx) * k
                gx1 = cx + (x1 - cx) * k
                gy0 = cy + (y0 - cy) * k
                gy1 = cy + (y1 - cy) * k
                draw.rectangle([min(gx0, gx1), min(gy0, gy1), max(gx0, gx1), max(gy0, gy1)], fill=colors[i] + (255,))
            elif anim == "wipe":
                k = ease_out_cubic(t)
                draw.rectangle([x0, y0, x0 + (x1 - x0) * k, y1], fill=colors[i] + (255,))
            else:
                draw.rectangle([x0, y0, x1, y1], fill=colors[i] + (255,))
            if cfg.get("flashWhite", False) and t < 1:
                draw.rectangle([x0, y0, x1, y1], fill=(255, 255, 255, int(200 * (1 - t))))
        # keep the cross visible over the colour fills
        lines = self.cfg["lines"]
        if b >= tl["quadrantBeats"][0]:
            lw = int(lines["width"] * self.ss)
            c = hex_rgb(lines["color"]) + (255,)
            draw.rectangle([0, cy - lw / 2, self.W, cy + lw / 2], fill=c)
            draw.rectangle([cx - lw / 2, 0, cx + lw / 2, self.H], fill=c)

    # ---- 4. MULTI / TASK
    def title_words(self):
        """(text, quadrant) pairs: "split" puts MULTI / TASK in the top two cells, "quadrant" one word in one cell."""
        cfg = self.cfg["title"]
        if cfg.get("layout") == "quadrant":
            return [(cfg.get("text", WORD), cfg.get("quadrant", 1))]
        return [("MULTI", 0), ("TASK", 1)]

    def text_glyph(self, text, font, style, alpha=1.0):
        glyph = Image.new("RGBA", (int(font.getlength(text) + font.size), int(font.size * 1.7)), (0, 0, 0, 0))
        gd = ImageDraw.Draw(glyph)
        if style.get("shadow"):
            gd.text((glyph.size[0] / 2 + 6 * self.ss, glyph.size[1] / 2 + 6 * self.ss), text, font=font,
                    fill=hex_rgb(style["shadow"]) + (int(style.get("shadowAlpha", 150) * alpha),), anchor="mm")
        gd.text((glyph.size[0] / 2, glyph.size[1] / 2), text, font=font, fill=hex_rgb(style["color"]) + (int(255 * alpha),),
                anchor="mm", stroke_width=int(style.get("stroke", 0) * self.ss),
                stroke_fill=hex_rgb(style.get("strokeColor", "#000000")))
        return glyph

    def place_in_quadrant(self, img, glyph, quadrant, dy=0.0):
        x0, y0, x1, y1 = self.quad_rects()[quadrant]
        gx = int((x0 + x1) / 2 - glyph.size[0] / 2)
        gy = int((y0 + y1) / 2 + dy - glyph.size[1] / 2)
        img.paste(glyph, (gx, gy), glyph)

    @staticmethod
    def menu_matched_style(style):
        """--export-menu pastes the glyph onto a transparent layer through its own alpha, which multiplies the shadow's
        colour and alpha once more (white at 150 becomes grey 150 at alpha 88). The in-game title is that PNG, so the
        video draws the shadow with the same resulting values to end on the identical picture."""
        if not style.get("shadow"):
            return style
        a = style.get("shadowAlpha", 150)
        r, g, b = hex_rgb(style["shadow"])
        matched = dict(style)
        matched["shadow"] = "#%02X%02X%02X" % tuple(round(c * a / 255) for c in (r, g, b))
        matched["shadowAlpha"] = round(a * a / 255)
        return matched

    def draw_title(self, img, b):
        cfg, tl = self.cfg["title"], self.tl
        start = tl["titleBeat"]
        if b < start:
            return
        t = (b - start) / cfg.get("animBeats", 0.3)
        anim = cfg.get("anim", "instant")
        scale = ease_out_back(t, 2.5) if anim == "slam" else 1.0
        alpha = ease_out_cubic(t) if anim == "fade" else 1.0
        dy = -(1 - ease_out_back(t, 1.6)) * self.H * 0.5 if anim == "drop" else 0.0
        style = self.menu_matched_style(cfg)
        for word, quadrant in self.title_words():
            glyph = self.text_glyph(word, self.title_font, style, alpha)
            if scale != 1.0:
                glyph = glyph.resize((max(1, int(glyph.size[0] * scale)), max(1, int(glyph.size[1] * scale))), Image.LANCZOS)
            self.place_in_quadrant(img, glyph, quadrant, dy)

    def export_menu(self, out_dir):
        """Main-menu parts that match the last video frame: title/label PNGs plus layout.json for Unity."""
        os.makedirs(out_dir, exist_ok=True)

        def save_layer(name, draw):
            layer = Image.new("RGBA", (self.W, self.H), (0, 0, 0, 0))
            draw(layer)
            box = layer.getbbox()
            crop = layer.crop(box)
            down = self.W / self.w  # supersampled -> output pixels (1920x1080 with --scale 1.5)
            size = (max(1, round(crop.size[0] / down)), max(1, round(crop.size[1] / down)))
            crop.resize(size, Image.LANCZOS).save(os.path.join(out_dir, name + ".png"))
            x0, y0, x1, y1 = box
            # Unity anchors: x left to right, y bottom to top.
            return {"file": name, "anchorMin": [x0 / self.W, 1 - y1 / self.H], "anchorMax": [x1 / self.W, 1 - y0 / self.H]}

        title_cfg = self.cfg["title"]
        title = save_layer("title", lambda layer: [self.place_in_quadrant(layer, self.text_glyph(w, self.title_font, title_cfg), q)
                                                   for w, q in self.title_words()])
        labels = []
        label_cfg = self.cfg.get("menuLabel", {})
        for item in label_cfg.get("items", []):
            name = "label-" + item["id"]
            entry = save_layer(name, lambda layer, item=item: self.place_in_quadrant(
                layer, self.text_glyph(item["text"], self.label_font, label_cfg), item["quadrant"]))
            entry.update({"id": item["id"], "quadrant": item["quadrant"]})
            labels.append(entry)
        layout = {
            "source": self.cfg.get("name", ""),
            "colors": self.cfg["quadrants"]["colors"],
            "lineColor": self.cfg["lines"]["color"],
            "lineWidthOfHeight": self.cfg["lines"]["width"] / self.cfg["size"][1],
            "title": title,
            "labels": labels,
            "musicTailSeconds": round(self.duration, 3),
        }
        with open(os.path.join(out_dir, "layout.json"), "w", encoding="utf-8") as fh:
            json.dump(layout, fh, ensure_ascii=False, indent=2)
        print(f"menu parts -> {out_dir}")

    def draw_prompt(self, img, b, seconds):
        cfg, tl = self.cfg["prompt"], self.tl
        if not cfg.get("text") or b < tl["promptBeat"]:
            return
        blink = cfg.get("blinkBeats", 0)
        alpha = cfg.get("alpha", 1.0)
        if blink:
            phase = ((b - tl["promptBeat"]) / blink) % 1.0
            alpha *= 0.35 + 0.65 * (0.5 + 0.5 * math.cos(phase * 2 * math.pi))
        d = ImageDraw.Draw(img, "RGBA")
        x0, y0, x1, y1 = self.quad_rects()[3]
        d.text(((x0 + x1) / 2, y1 - 40 * self.ss), cfg["text"], font=self.prompt_font,
               fill=hex_rgb(cfg["color"]) + (int(255 * alpha),), anchor="mm")

    # ---- whole-frame effects
    def apply_shake(self, img, b):
        cfg = self.cfg.get("shake")
        if not cfg:
            return img
        for beat in cfg["beats"]:
            t = (b - beat) / cfg.get("beats_len", 0.5)
            if 0 <= t < 1:
                amp = cfg["pixels"] * self.ss * (1 - t)
                dx = int(amp * math.sin(t * 40))
                dy = int(amp * math.cos(t * 33))
                shifted = Image.new("RGB", img.size, hex_rgb(self.cfg["background"]))
                shifted.paste(img, (dx, dy))
                return shifted
        return img

    def apply_flash(self, img, b):
        cfg = self.cfg.get("flash")
        if not cfg:
            return img
        for beat in cfg["beats"]:
            t = (b - beat) / cfg.get("beats_len", 0.4)
            if 0 <= t < 1:
                overlay = Image.new("RGB", img.size, hex_rgb(cfg.get("color", "#FFFFFF")))
                return Image.blend(img, overlay, cfg.get("strength", 0.6) * (1 - t))
        return img


# ---------------------------------------------------------------- output

def render_video(renderer, out_path):
    cfg = renderer.cfg
    fps = cfg.get("fps", 30)
    frames = int(math.ceil(renderer.duration * fps))
    ffmpeg = find_ffmpeg()
    os.makedirs(os.path.dirname(os.path.abspath(out_path)), exist_ok=True)
    music = cfg["music"]
    audio = resolve(music["file"])
    is_webm = out_path.lower().endswith(".webm")
    fade = float(music.get("fadeOutSeconds", 1.0))
    video_codec = ["-c:v", "libvpx", "-b:v", "4M", "-deadline", "good"] if is_webm else \
        ["-c:v", "libx264", "-pix_fmt", "yuv420p", "-crf", "18", "-preset", "medium", "-movflags", "+faststart",
         # Convert and tag as BT.709 so players (Unity's VideoPlayer, browsers) decode the same colours the
         # main menu draws; ffmpeg's untagged default (BT.601) shifts the quadrant colours by ~10 levels.
         # setparams stamps the frames themselves: the scale filter alone only tags the matrix, so the stream
         # kept primaries/transfer unspecified and Windows Media Foundation warned "Color primaries 0".
         "-vf", "scale=out_color_matrix=bt709:out_range=tv,"
                "setparams=colorspace=bt709:color_primaries=bt709:color_trc=bt709:range=tv",
         "-colorspace", "bt709", "-color_primaries", "bt709", "-color_trc", "bt709", "-color_range", "tv",
         # Baseline without B-frames keeps presentation timestamps monotonic (no Unity "Unexpected timestamp" warning).
         "-profile:v", "baseline", "-level", "4.2", "-bf", "0",
         # Every frame a keyframe: the game re-seeks the video onto the music after a hitch, and with the default
         # 250-frame GOP each seek decoded from frame 0 and never landed before the next one replaced it.
         "-g", "1"]
    audio_codec = ["-c:a", "libvorbis"] if is_webm else ["-c:a", "aac", "-b:a", "160k"]
    cmd = [ffmpeg, "-v", "error", "-y",
           "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{renderer.w}x{renderer.h}", "-r", str(fps), "-i", "-"]
    if music.get("includeAudio", True) and os.path.exists(audio):
        cmd += ["-ss", str(music.get("audioStartSeconds", 0)), "-t", f"{renderer.duration:.3f}", "-i", audio,
                "-af", f"afade=t=out:st={max(0.0, renderer.duration - fade):.3f}:d={fade:.3f}"]
        cmd += video_codec + audio_codec + ["-shortest"]
    else:
        cmd += video_codec
    cmd += [out_path]
    proc = subprocess.Popen(cmd, stdin=subprocess.PIPE)
    for i in range(frames):
        proc.stdin.write(renderer.frame(i / fps).tobytes())
        if i % fps == 0:
            print(f"\r{os.path.basename(out_path)} {i}/{frames}", end="", flush=True)
    proc.stdin.close()
    if proc.wait() != 0:
        sys.exit("ffmpeg failed")
    print(f"\r{out_path} ({frames} frames, {renderer.duration:.2f}s)")


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("variant")
    parser.add_argument("--out", help=".mp4 / .webm video, or .png with --frame")
    parser.add_argument("--frame", type=float, help="render one still at this time in seconds")
    parser.add_argument("--sheet", action="store_true", help="write a contact sheet of key moments (png)")
    parser.add_argument("--no-audio", action="store_true", help="video only (the game plays the music itself)")
    parser.add_argument("--scale", type=float, help="output scale over the 1280x720 design (1.5 = 1920x1080)")
    parser.add_argument("--export-menu", metavar="DIR", help="write the main-menu title/label PNGs and layout.json")
    args = parser.parse_args()
    with open(args.variant, encoding="utf-8") as fh:
        cfg = json.load(fh)
    if args.scale:
        cfg["outputScale"] = args.scale
    renderer = IntroRenderer(cfg)
    if args.export_menu:
        renderer.export_menu(args.export_menu)
        return
    if args.no_audio:
        renderer.cfg["music"]["includeAudio"] = False
    if args.frame is not None:
        renderer.frame(args.frame).save(args.out)
    elif args.sheet:
        tl = renderer.tl
        beats = [tl["wordStartBeat"] + 2, tl["wordClearBeat"] - 0.1, (tl["horizontalStartBeat"] + tl["horizontalEndBeat"]) / 2,
                 (tl["verticalStartBeat"] + tl["verticalEndBeat"]) / 2, tl["quadrantBeats"][1] + 0.3,
                 tl["quadrantBeats"][3] + 0.5, tl["titleBeat"] + 0.15, tl["endBeat"] - 0.5]
        thumbs = [renderer.frame(renderer.time_of(bb)).resize((renderer.w // 3, renderer.h // 3), Image.LANCZOS) for bb in beats]
        tw, th = thumbs[0].size
        sheet = Image.new("RGB", (tw * 4 + 30, th * 2 + 20), (30, 30, 30))
        for i, t in enumerate(thumbs):
            sheet.paste(t, (6 + (i % 4) * (tw + 6), 6 + (i // 4) * (th + 6)))
        sheet.save(args.out)
    else:
        render_video(renderer, args.out)


if __name__ == "__main__":
    main()
