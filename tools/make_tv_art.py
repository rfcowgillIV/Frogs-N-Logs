"""Makes the Apple TV home-screen art (added Nov 2026) from the app icon.

    python3 tools/make_tv_art.py

Apple TV app icons are layered: the frog (front) floats over the pond (back) and the two
move apart a little when you hover over the app. The Top Shelf banners show across the top of
the Apple TV home screen when Frogs-N-Logs is in the top row. Everything is drawn here, so
it can be remade at any size. Writes PNGs to Assets/Art/Icon/TV/.
"""
import math
import os
import random

from PIL import Image, ImageDraw, ImageFilter, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
PROJECT = os.path.join(HERE, "..", "Documents", "Coding Projects", "Unity Projects", "Frogs-N-Logs", "Assets")
ICON = os.path.join(PROJECT, "Art", "Icon", "AppIcon.png")
FONT = os.path.join(PROJECT, "Fonts", "VarelaRound-Regular.ttf")
OUT = os.path.join(PROJECT, "Art", "Icon", "TV")

TOP = (122, 205, 235)      # sky-blue water at the top of the app icon
BOTTOM = (38, 128, 168)    # deeper water at the bottom
PAD = (150, 214, 84)
PAD_EDGE = (118, 190, 58)
TITLE = (140, 205, 74)


def frog_cutout():
    """The frog, lily pad and fly from the app icon, with the blue background removed."""
    src = Image.open(ICON).convert("RGB")
    w, h = src.size
    px = src.load()
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    opx = out.load()
    for y in range(h):
        bg = [(px[2, y][i] + px[w - 3, y][i]) / 2 for i in range(3)]
        for x in range(w):
            c = px[x, y]
            d = math.sqrt(sum((c[i] - bg[i]) ** 2 for i in range(3)))
            a = max(0.0, min(1.0, (d - 18) / 22))
            if a > 0:
                opx[x, y] = (c[0], c[1], c[2], int(a * 255))
    return out.crop(out.getbbox())


def water(size, seed=1):
    w, h = size
    img = Image.new("RGB", size)
    d = ImageDraw.Draw(img)
    for y in range(h):
        t = y / max(1, h - 1)
        d.line([(0, y), (w, y)], fill=tuple(int(TOP[i] + (BOTTOM[i] - TOP[i]) * t) for i in range(3)))
    # Gentle wavy ripple lines, like the game's water.
    rnd = random.Random(seed)
    s = h / 720
    ripple = Image.new("RGBA", size, (0, 0, 0, 0))
    rd = ImageDraw.Draw(ripple)
    for _ in range(int(w * h / (110000 * s * s)) + 6):
        x0, y0 = rnd.uniform(0, w), rnd.uniform(0, h)
        length, amp = rnd.uniform(60, 160) * s, rnd.uniform(4, 9) * s
        pts = [(x0 + i, y0 + amp * math.sin(i / (18 * s))) for i in range(0, int(length), max(1, int(4 * s)))]
        if len(pts) > 1:
            rd.line(pts, fill=(255, 255, 255, 46), width=max(2, int(3 * s)))
    img.paste(ripple, (0, 0), ripple)
    return img


def lily_pad(draw, cx, cy, r, angle):
    box = [cx - r, cy - r * 0.62, cx + r, cy + r * 0.62]
    draw.ellipse(box, fill=PAD_EDGE)
    inner = [cx - r * 0.9, cy - r * 0.55, cx + r * 0.9, cy + r * 0.55]
    draw.ellipse(inner, fill=PAD)
    # The little notch.
    a = math.radians(angle)
    draw.polygon([(cx, cy), (cx + r * 1.1 * math.cos(a - 0.22), cy + r * 0.7 * math.sin(a - 0.22)),
                  (cx + r * 1.1 * math.cos(a + 0.22), cy + r * 0.7 * math.sin(a + 0.22))], fill=None)


def pads(img, count, seed, avoid=None):
    w, h = img.size
    s = h / 720
    layer = Image.new("RGBA", img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    rnd = random.Random(seed)
    placed = 0
    tries = 0
    while placed < count and tries < 500:
        tries += 1
        r = rnd.uniform(34, 70) * s
        cx, cy = rnd.uniform(r, w - r), rnd.uniform(r, h - r)
        if avoid and avoid[0] < cx < avoid[2] and avoid[1] < cy < avoid[3]:
            continue
        # soft shadow
        d.ellipse([cx - r + 6 * s, cy - r * 0.62 + 8 * s, cx + r + 6 * s, cy + r * 0.62 + 8 * s], fill=(0, 40, 60, 60))
        d.ellipse([cx - r, cy - r * 0.62, cx + r, cy + r * 0.62], fill=PAD_EDGE)
        d.ellipse([cx - r * 0.86, cy - r * 0.52, cx + r * 0.86, cy + r * 0.52], fill=PAD)
        a = rnd.uniform(0, 2 * math.pi)
        d.polygon([(cx, cy), (cx + r * math.cos(a - 0.25), cy + r * 0.62 * math.sin(a - 0.25)),
                   (cx + r * math.cos(a + 0.25), cy + r * 0.62 * math.sin(a + 0.25))], fill=(0, 0, 0, 0))
        placed += 1
    layer = layer.filter(ImageFilter.GaussianBlur(0.6 * s))
    img.paste(layer, (0, 0), layer)
    return img


def place(canvas, sprite, height, center):
    k = height / sprite.height
    sp = sprite.resize((max(1, int(sprite.width * k)), max(1, int(sprite.height * k))), Image.LANCZOS)
    canvas.paste(sp, (int(center[0] - sp.width / 2), int(center[1] - sp.height / 2)), sp)


def title(canvas, text, height, center, fill=TITLE):
    d = ImageDraw.Draw(canvas)
    font = ImageFont.truetype(FONT, int(height))
    box = d.textbbox((0, 0), text, font=font)
    x = center[0] - (box[2] - box[0]) / 2 - box[0]
    y = center[1] - (box[3] - box[1]) / 2 - box[1]
    o = max(2, int(height / 14))
    for dx in range(-o, o + 1, max(1, o // 2)):
        for dy in range(-o, o + 1, max(1, o // 2)):
            d.text((x + dx, y + dy + o), text, font=font, fill=(10, 40, 20))
    d.text((x, y), text, font=font, fill=fill)


def app_icon(w, h):
    back = pads(water((w, h), seed=w), 7, seed=w + 1, avoid=(w * 0.3, h * 0.2, w * 0.7, h * 0.95))
    front = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    place(front, frog_cutout(), h * 0.78, (w * 0.5, h * 0.52))
    return back, front


def top_shelf(w, h):
    img = pads(water((w, h), seed=w * 3), int(w / h * 5), seed=w + 7, avoid=(w * 0.06, h * 0.06, w * 0.99, h * 0.99)).convert("RGBA")
    place(img, frog_cutout(), h * 0.86, (w * 0.80, h * 0.53))
    title(img, "FROGS-N-LOGS", h * 0.2, (w * 0.40, h * 0.44))
    title(img, "Eat the flies. Don't get eaten by the bird.", h * 0.065, (w * 0.40, h * 0.64), fill=(240, 250, 236))
    return img.convert("RGB")


def main():
    os.makedirs(OUT, exist_ok=True)
    for w, h, tag in [(400, 240, "Small"), (800, 480, "Small@2x"), (1280, 768, "Large")]:
        back, front = app_icon(w, h)
        back.save(os.path.join(OUT, "TVIcon-%s-Back.png" % tag))
        front.save(os.path.join(OUT, "TVIcon-%s-Front.png" % tag))
    for w, h, tag in [(1920, 720, "TopShelf"), (3840, 1440, "TopShelf@2x"),
                      (2320, 720, "TopShelfWide"), (4640, 1440, "TopShelfWide@2x")]:
        top_shelf(w, h).save(os.path.join(OUT, "TV%s.png" % tag))
    print("Wrote Apple TV art to", os.path.relpath(OUT))


if __name__ == "__main__":
    main()
