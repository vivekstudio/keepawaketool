"""Draws KeepAwake's app and tray icons from the design's SVG paths.

Run from the repo root:  python3 tools/make_icons.py
Needs Pillow. Writes into src/KeepAwakeTool.App/Assets, src/KeepAwakeTool.App/Tray/Assets
and packaging/macos (the .icns used for the Mac app bundle).
"""
import math
import os
import re

from PIL import Image, ImageDraw

SS = 8  # supersampling factor

APP_EYE = "M7 18c3-5.2 6.7-7.8 11-7.8s8 2.6 11 7.8c-3 5.2-6.7 7.8-11 7.8S10 23.2 7 18z"
TRAY_EYE = "M2 12c2.6-4.6 5.9-6.8 10-6.8s7.4 2.2 10 6.8c-2.6 4.6-5.9 6.8-10 6.8S4.6 16.6 2 12z"
CLOSED_EYE = "M2.5 10.5c2.8 3.6 6 5.4 9.5 5.4s6.7-1.8 9.5-5.4M6 14.6l-1.5 2.1M12 15.9v2.6M18 14.6l1.5 2.1"
BOLT = "M13.2 7.4L9.4 12.8h2.8l-1.4 3.8 3.8-5.4h-2.8z"

TEAL = (0x0B, 0x6B, 0x5C)
WHITE = (255, 255, 255)

TRAY_COLOURS = {
    # state: (light taskbar, dark taskbar)
    "stopped": ((0x61, 0x61, 0x61), (0xB5, 0xB5, 0xB5)),
    "running": ((0x10, 0x7C, 0x10), (0x6C, 0xCB, 0x5F)),
    "paused": ((0x8A, 0x53, 0x00), (0xFC, 0xE1, 0x00)),
    "powersave": ((0xC4, 0x2B, 0x1C), (0xFF, 0x99, 0xA4)),
    "heartbeat": ((0x0B, 0x6B, 0x5C), (0x3C, 0xC2, 0xAD)),
}

TRAY_SIZES = [16, 20, 24, 32, 40, 48]
MAC_TRAY_SIZE = 36  # 18 pt menu bar icon at 2x
APP_SIZES = [16, 20, 24, 32, 40, 48, 64, 128, 256]


def tokens(d):
    return re.findall(r"[MmLlHhVvCcSsZz]|-?\d*\.?\d+(?:e-?\d+)?", d)


def parse(d):
    """Returns a list of subpaths; each is (points, closed)."""
    toks = tokens(d)
    i = 0
    cmd = None
    x = y = 0.0
    sx = sy = 0.0
    last_ctrl = None
    subpaths = []
    pts = []

    def num():
        nonlocal i
        v = float(toks[i])
        i += 1
        return v

    def cubic(p0, p1, p2, p3, n=24):
        out = []
        for k in range(1, n + 1):
            t = k / n
            mt = 1 - t
            out.append((
                mt ** 3 * p0[0] + 3 * mt * mt * t * p1[0] + 3 * mt * t * t * p2[0] + t ** 3 * p3[0],
                mt ** 3 * p0[1] + 3 * mt * mt * t * p1[1] + 3 * mt * t * t * p2[1] + t ** 3 * p3[1],
            ))
        return out

    while i < len(toks):
        if re.match(r"[A-Za-z]", toks[i]):
            cmd = toks[i]
            i += 1
            if cmd in "Zz":
                pts.append((sx, sy))
                subpaths.append((pts, True))
                pts = []
                x, y = sx, sy
                last_ctrl = None
                continue
        rel = cmd.islower()
        c = cmd.upper()
        if c == "M":
            nx, ny = num(), num()
            if rel:
                nx += x
                ny += y
            if pts:
                subpaths.append((pts, False))
            x, y = nx, ny
            sx, sy = x, y
            pts = [(x, y)]
            cmd = "l" if rel else "L"
            last_ctrl = None
        elif c == "L":
            nx, ny = num(), num()
            if rel:
                nx += x
                ny += y
            x, y = nx, ny
            pts.append((x, y))
            last_ctrl = None
        elif c == "H":
            nx = num()
            x = nx + x if rel else nx
            pts.append((x, y))
            last_ctrl = None
        elif c == "V":
            ny = num()
            y = ny + y if rel else ny
            pts.append((x, y))
            last_ctrl = None
        elif c == "C":
            vals = [num() for _ in range(6)]
            if rel:
                vals = [v + (x if k % 2 == 0 else y) for k, v in enumerate(vals)]
            p1, p2, p3 = (vals[0], vals[1]), (vals[2], vals[3]), (vals[4], vals[5])
            pts.extend(cubic((x, y), p1, p2, p3))
            last_ctrl = p2
            x, y = p3
        elif c == "S":
            vals = [num() for _ in range(4)]
            if rel:
                vals = [v + (x if k % 2 == 0 else y) for k, v in enumerate(vals)]
            p1 = (2 * x - last_ctrl[0], 2 * y - last_ctrl[1]) if last_ctrl else (x, y)
            p2, p3 = (vals[0], vals[1]), (vals[2], vals[3])
            pts.extend(cubic((x, y), p1, p2, p3))
            last_ctrl = p2
            x, y = p3
        else:
            raise ValueError("unsupported command " + cmd)
    if pts:
        subpaths.append((pts, False))
    return subpaths


def stroke(draw, d, scale, width, colour):
    w = max(1, round(width * scale))
    r = w / 2
    for pts, _closed in parse(d):
        sp = [(px * scale, py * scale) for px, py in pts]
        draw.line(sp, fill=colour, width=w, joint="curve")
        for px, py in (sp[0], sp[-1]):
            draw.ellipse((px - r, py - r, px + r, py + r), fill=colour)


def fill(draw, d, scale, colour):
    for pts, _closed in parse(d):
        draw.polygon([(px * scale, py * scale) for px, py in pts], fill=colour)


def circle(draw, cx, cy, rad, scale, colour):
    draw.ellipse(((cx - rad) * scale, (cy - rad) * scale, (cx + rad) * scale, (cy + rad) * scale), fill=colour)


def app_icon(size):
    big = size * SS
    img = Image.new("RGBA", (big, big), (0, 0, 0, 0))
    dr = ImageDraw.Draw(img)
    s = big / 36
    dr.rounded_rectangle((0, 0, big - 1, big - 1), radius=9 * s, fill=TEAL + (255,))
    w = 3.4 if size <= 16 else 3.0 if size <= 24 else 2.6 if size <= 32 else 2.2
    stroke(dr, APP_EYE, s, w, WHITE + (255,))
    circle(dr, 18, 18, 3.6, s, WHITE + (255,))
    return img.resize((size, size), Image.LANCZOS)


def tray_icon(state, colour, size, template=False):
    big = size * SS
    img = Image.new("RGBA", (big, big), (0, 0, 0, 0))
    dr = ImageDraw.Draw(img)
    s = big / 24
    w = 2.6 if size <= 20 else 2.2 if size <= 32 else 2.0
    c = colour + (255,)
    if state == "stopped":
        stroke(dr, CLOSED_EYE, s, w, c)
    else:
        if state == "heartbeat":
            fill(dr, TRAY_EYE, s, c)
            # Template icons (macOS) use only the alpha channel, so cut the pupil out there.
            circle(dr, 12, 12, 3.6, s, (0, 0, 0, 0) if template else (255, 255, 255, 255))
        else:
            stroke(dr, TRAY_EYE, s, w, c)
        if state == "running":
            circle(dr, 12, 12, 3.6, s, c)
        elif state == "paused":
            dr.rectangle((9 * s, 8.5 * s, 11.4 * s, 15.5 * s), fill=c)
            dr.rectangle((12.6 * s, 8.5 * s, 15 * s, 15.5 * s), fill=c)
        elif state == "powersave":
            fill(dr, BOLT, s, c)
    return img.resize((size, size), Image.LANCZOS)


def save_ico(frames, path):
    frames = sorted(frames, key=lambda f: f.size[0], reverse=True)
    frames[0].save(path, format="ICO", sizes=[f.size for f in frames], append_images=frames[1:])


def main():
    root = os.path.join(os.path.dirname(__file__), "..", "src", "KeepAwakeTool.App")
    assets = os.path.join(root, "Assets")
    tray = os.path.join(root, "Tray", "Assets")
    os.makedirs(assets, exist_ok=True)
    os.makedirs(tray, exist_ok=True)

    save_ico([app_icon(n) for n in APP_SIZES], os.path.join(assets, "app.ico"))
    app_icon(128).save(os.path.join(assets, "app-icon.png"))

    mac = os.path.join(os.path.dirname(__file__), "..", "packaging", "macos")
    os.makedirs(mac, exist_ok=True)
    big = app_icon(1024)
    big.save(os.path.join(mac, "KeepAwake.icns"), format="ICNS")

    for state, (light, dark) in TRAY_COLOURS.items():
        for theme, colour in (("light", light), ("dark", dark)):
            frames = [tray_icon(state, colour, n) for n in TRAY_SIZES]
            save_ico(frames, os.path.join(tray, f"tray-{state}-{theme}.ico"))
            if theme == "light":
                frames[-1].save(f"/tmp/preview-{state}-{theme}.png")
        # macOS menu bar: one black template PNG per state. macOS draws it white or black
        # to match the menu bar, so it stays visible on any wallpaper; the shape shows the state.
        tray_icon(state, (0, 0, 0), MAC_TRAY_SIZE, template=True).save(
            os.path.join(tray, f"tray-{state}-mac.png"))


if __name__ == "__main__":
    main()
