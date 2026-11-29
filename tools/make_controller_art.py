#!/usr/bin/env python3
"""Draws the game controller picture for Settings > Controls (Nov 2026).

An original, brand-free controller shape: the game overlays the face-button letters or
symbols, shoulder and Start labels for whichever controller is connected
(FrogsUIController.cs). Button positions here must match ControllerSpots in that file.

    python3 tools/make_controller_art.py
writes five 840 x 520 layers to Assets/Resources/Controller/: Shadow, Left, Centre and Right
(light grey, so the game can tint each part to the player's chosen colours) and Details
(sticks, D-pad, sockets; never tinted).
"""
import os
from PIL import Image, ImageDraw, ImageFilter

W, H = 840, 520
S = 3  # draw 3x bigger, then shrink, for smooth edges

ROOT = os.path.join(os.path.dirname(__file__), "..", "Documents", "Coding Projects", "Unity Projects",
                    "Frogs-N-Logs", "Assets", "Resources", "Controller")

# Normalized centres (x, y from the top-left), shared with FrogsUIController.cs.
LEFT_STICK = (0.27, 0.42)
DPAD = (0.37, 0.69)
RIGHT_STICK = (0.63, 0.69)
FACE = {"north": (0.73, 0.30), "south": (0.73, 0.54), "west": (0.655, 0.42), "east": (0.805, 0.42)}
SELECT = (0.42, 0.40)
START = (0.58, 0.40)
L1 = (0.24, 0.135)
R1 = (0.76, 0.135)

BODY = (58, 74, 60)        # deep pond green-grey
BODY_LIGHT = (82, 102, 82)
SHOULDER = (44, 56, 46)
SOCKET = (28, 30, 32)
STICK = (22, 24, 26)
STICK_TOP = (64, 66, 70)


def P(x, y):
    return (x * W * S, y * H * S)


def circle(d, c, r, fill):
    x, y = P(*c)
    r *= W * S
    d.ellipse((x - r, y - r, x + r, y + r), fill=fill)


def main():
    os.makedirs(ROOT, exist_ok=True)
    size = (W * S, H * S)

    # 1. Shadow (not tinted).
    shadow = Image.new("RGBA", size, (0, 0, 0, 0))
    body_shape(ImageDraw.Draw(shadow), (0, 0, 0, 110), dy=0.025)
    shadow = shadow.filter(ImageFilter.GaussianBlur(10 * S))
    sd = ImageDraw.Draw(shadow)
    for c in (L1, R1):  # shoulder buttons peek out from behind the top edge (dark, not tinted)
        x, y = P(*c)
        sd.rounded_rectangle((x - 0.1 * W * S, y - 0.055 * H * S, x + 0.1 * W * S, y + 0.09 * H * S),
                             radius=0.05 * H * S, fill=(40, 42, 45, 255))

    # 2. The shell in light grey with soft shading; the game tints it (white x colour).
    shell = Image.new("RGBA", size, (0, 0, 0, 0))
    d = ImageDraw.Draw(shell)
    body_shape(d, (215, 215, 215, 255))
    light = Image.new("RGBA", size, (0, 0, 0, 0))
    body_shape(ImageDraw.Draw(light), (255, 255, 255, 255), dy=-0.02, shrink=0.012)
    grad = Image.linear_gradient("L").rotate(180).resize(size).point(lambda v: int(v * 0.75))
    light.putalpha(Image.composite(light.getchannel("A"), Image.new("L", size, 0), grad))
    shell.alpha_composite(light)

    # Split the shell into left, centre and right parts (each can have its own colour:
    # two-tone pads, or left/right halves like detachable controllers).
    centre = Image.new("L", size, 0)
    cd = ImageDraw.Draw(centre)
    x0, x1 = 0.385 * W * S, 0.615 * W * S
    cd.rounded_rectangle((x0, 0, x1, 0.665 * H * S), radius=0.05 * W * S, fill=255)
    left = Image.new("L", size, 0)
    ImageDraw.Draw(left).rectangle((0, 0, W * S / 2, H * S), fill=255)
    left = Image.composite(Image.new("L", size, 0), left, centre)
    right = Image.composite(Image.new("L", size, 0), Image.new("L", size, 255), Image.composite(Image.new("L", size, 255), left, centre))

    # 3. Details (not tinted): sticks, D-pad, button sockets, Start/Select, the light, and
    # thin seams where the parts meet.
    det = Image.new("RGBA", size, (0, 0, 0, 0))
    d = ImageDraw.Draw(det)
    seam = centre.filter(ImageFilter.FIND_EDGES).point(lambda v: 90 if v > 40 else 0)
    seam = Image.composite(seam, Image.new("L", size, 0), shell.getchannel("A").point(lambda v: 255 if v > 250 else 0))
    det.paste((0, 0, 0, 255), (0, 0), seam.filter(ImageFilter.GaussianBlur(S * 0.6)))
    d = ImageDraw.Draw(det)
    for c in (LEFT_STICK, RIGHT_STICK):
        circle(d, c, 0.072, SOCKET)
        circle(d, c, 0.056, STICK)
        circle(d, c, 0.044, STICK_TOP)
        circle(d, c, 0.030, (50, 52, 54))
    circle(d, DPAD, 0.068, SOCKET)
    x, y = P(*DPAD)
    a, b = 0.052 * W * S, 0.017 * W * S
    d.rounded_rectangle((x - a, y - b, x + a, y + b), radius=b * 0.4, fill=STICK)
    d.rounded_rectangle((x - b, y - a, x + b, y + a), radius=b * 0.4, fill=STICK)
    for dx, dy in ((0, -1), (0, 1), (-1, 0), (1, 0)):  # little arrows
        cx, cy = x + dx * a * 0.66, y + dy * a * 0.66
        t = b * 0.45
        if dx == 0:
            pts = [(cx - t, cy - dy * t * 0.5), (cx + t, cy - dy * t * 0.5), (cx, cy + dy * t)]
        else:
            pts = [(cx - dx * t * 0.5, cy - t), (cx - dx * t * 0.5, cy + t), (cx + dx * t, cy)]
        d.polygon(pts, fill=(90, 92, 95))
    for c in FACE.values():  # the game draws the buttons themselves on top
        circle(d, c, 0.038, SOCKET)
    for c in (SELECT, START):
        x, y = P(*c)
        d.rounded_rectangle((x - 0.028 * W * S, y - 0.022 * H * S, x + 0.028 * W * S, y + 0.022 * H * S),
                            radius=0.022 * H * S, fill=SOCKET)
    circle(d, (0.5, 0.58), 0.026, (30, 34, 32))     # a frog-green light: the game's own touch
    circle(d, (0.5, 0.58), 0.016, (140, 205, 74))

    def save(img, name):
        out = img.resize((W, H), Image.LANCZOS)
        path = os.path.join(ROOT, name)
        out.save(path)
        print("wrote", path)

    def part(mask):
        img = Image.new("RGBA", size, (0, 0, 0, 0))
        img.paste(shell, (0, 0), Image.composite(shell.getchannel("A"), Image.new("L", size, 0), mask))
        return img

    save(shadow, "ControllerShadow.png")
    save(part(left), "ControllerLeft.png")
    save(part(centre), "ControllerCentre.png")
    save(part(right), "ControllerRight.png")
    save(det, "ControllerDetails.png")


def body_shape(d, fill, dy=0.0, shrink=0.0):
    """The body: a wide rounded bar with two grips hanging down."""
    def p(x, y):
        return P(x, y + dy)
    s = shrink
    x0, y0 = p(0.12 + s, 0.17 + s)
    x1, y1 = p(0.88 - s, 0.62 - s)
    d.rounded_rectangle((x0, y0, x1, y1), radius=0.16 * H * S, fill=fill)
    # Grips: tilted ovals, built from polygons around an ellipse.
    import math
    for cx, tilt in ((0.205, 0.32), (0.795, -0.32)):
        pts = []
        for i in range(64):
            a = i / 64 * math.tau
            ex, ey = (0.115 - s) * math.cos(a), (0.30 - s) * math.sin(a)
            rx = ex * math.cos(tilt) - ey * H / W * math.sin(tilt)
            ry = ex * W / H * math.sin(tilt) + ey * math.cos(tilt)
            pts.append(p(cx + rx, 0.62 + ry))
        d.polygon(pts, fill=fill)
    # Fill the gap between the grips under the centre.
    x0, y0 = p(0.26, 0.45)
    x1, y1 = p(0.74, 0.665 - s)
    d.rounded_rectangle((x0, y0, x1, y1), radius=0.10 * H * S, fill=fill)


if __name__ == "__main__":
    main()
