"""Makes every icon for Frogs-N-Logs (Apple TV art added Nov 2026; new storybook icon Dec 2026).

    python3 tools/make_tv_art.py

From the cut-outs in tools/icon/ (the game's own frog, fly, lily pads and logo) it writes:
  Assets/Art/Icon/AppIcon.png        the app icon, for every kind of app
  Assets/Art/Icon/TV/*.png           Apple TV: a layered icon (the frog in front floats over the
                                     pond behind and they move apart when you hover over it) and
                                     the Top Shelf banners for the top of the home screen
  .github/pages/favicon.ico          the little picture in the browser tab
  .github/pages/apple-touch-icon.png the icon when the web game is added to an iPad's home screen
"""
import os

from PIL import Image, ImageDraw, ImageFilter, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
PROJECT = os.path.join(HERE, "..", "Documents", "Coding Projects", "Unity Projects", "Frogs-N-Logs", "Assets")
FONT = os.path.join(PROJECT, "Fonts", "VarelaRound-Regular.ttf")
ICONS = os.path.join(PROJECT, "Art", "Icon")
OUT = os.path.join(ICONS, "TV")
PAGES = os.path.join(HERE, "..", ".github", "pages")

TOP, BOTTOM = (150, 222, 246), (38, 132, 178)   # the water, from top to bottom
pieces = {n: Image.open(os.path.join(HERE, "icon", n + ".png")).convert("RGBA")
          for n in ("Frog", "Fly", "Face", "Pad1", "Pad2", "Pad3", "Logo")}


def fit(name, w=None, h=None, turn=0):
    im = pieces[name]
    k = w / im.width if w else h / im.height
    im = im.resize((max(1, round(im.width * k)), max(1, round(im.height * k))), Image.LANCZOS)
    return im.rotate(turn, expand=True, resample=Image.BICUBIC) if turn else im


def put(canvas, im, cx, cy):
    x, y = round(cx - im.width / 2), round(cy - im.height / 2)
    canvas.alpha_composite(im, (max(0, x), max(0, y)), (max(0, -x), max(0, -y)))


def water(w, h, glow=(0.5, 0.43)):
    column = Image.new("RGB", (1, h))
    for y in range(h):
        t = y / (h - 1)
        column.putpixel((0, y), tuple(round(a + (b - a) * t) for a, b in zip(TOP, BOTTOM)))
    img = column.resize((w, h)).convert("RGBA")
    light = Image.new("L", (256, 256), 0)
    gx, gy = glow[0] * 256, glow[1] * 256
    rx = 90 * min(1, h / w)
    ImageDraw.Draw(light).ellipse((gx - rx, gy - 90, gx + rx, gy + 90), fill=120)
    light = light.filter(ImageFilter.GaussianBlur(26)).resize((w, h), Image.BICUBIC)
    img.paste(Image.new("RGBA", (w, h), (255, 255, 240, 255)), (0, 0), light)
    return img


def ripples(canvas, cx, cy, rx, ry, line, rings=((1.03, 120), (1.2, 70), (1.38, 35))):
    layer = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    for k, a in rings:
        d.ellipse((cx - rx * k, cy - ry * k, cx + rx * k, cy + ry * k), outline=(255, 255, 255, a), width=max(1, round(line)))
    canvas.alpha_composite(layer.filter(ImageFilter.GaussianBlur(line / 6)))


def pads(canvas, spots):
    w, h = canvas.size
    for i, (x, y, size) in enumerate(spots):
        im = fit("Pad%d" % (i % 3 + 1), w=size * h)
        ripples(canvas, x * w, y * h + im.height * 0.06, im.width / 2, im.height / 2, h / 130, ((1.06, 90), (1.28, 40)))
        put(canvas, im, x * w, y * h)
    return canvas


def app_icon(n=1024):
    img = water(n, n)
    frog = fit("Frog", w=n * 0.853)
    cy = n - n * 0.0605 - frog.height * 0.19
    ripples(img, n / 2, cy, frog.width / 2, frog.height * 0.2, n * 9 / 1024)
    put(img, frog, n / 2, n - n * 0.0605 - frog.height / 2)
    put(img, fit("Fly", w=n * 0.195, turn=12), n * 0.868, n * 0.175)
    return img.convert("RGB")


def tv_icon(w, h):
    back = pads(water(w, h), [(0.10, 0.27, 0.30), (0.91, 0.36, 0.26), (0.07, 0.86, 0.34), (0.94, 0.88, 0.32)])
    front = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    put(front, fit("Frog", h=h * 0.80), w * 0.49, h * 0.53)
    put(front, fit("Fly", w=h * 0.17, turn=12), w * 0.74, h * 0.20)
    return back.convert("RGB"), front


def words(canvas, text, size, cx, cy):
    d = ImageDraw.Draw(canvas)
    font = ImageFont.truetype(FONT, round(size))
    d.text((cx, cy + size * 0.05), text, font=font, anchor="mm", fill=(16, 44, 58), stroke_width=round(size * 0.13), stroke_fill=(16, 44, 58))
    d.text((cx, cy), text, font=font, anchor="mm", fill=(255, 250, 232))


def top_shelf(w, h):
    img = pads(water(w, h, (0.76, 0.45)), [(0.045, 0.20, 0.24), (0.965, 0.50, 0.20), (0.035, 0.84, 0.30), (0.545, 0.17, 0.17), (0.965, 0.90, 0.24)])
    frog = fit("Frog", h=h * 0.86)
    ripples(img, w * 0.76, h * 0.80, frog.width / 2, frog.height * 0.2, h / 90)
    put(img, frog, w * 0.76, h * 0.54)
    put(img, fit("Fly", w=h * 0.19, turn=12), w * 0.76 + h * 0.52, h * 0.20)
    put(img, fit("Logo", h=h * 0.66), w * 0.31, h * 0.41)
    words(img, "Eat the flies. Don\u2019t get eaten by the bird.", h * 0.058, w * 0.31, h * 0.84)
    return img.convert("RGB")


def main():
    os.makedirs(OUT, exist_ok=True)
    icon = app_icon()
    icon.save(os.path.join(ICONS, "AppIcon.png"))
    icon.resize((180, 180), Image.LANCZOS).save(os.path.join(PAGES, "apple-touch-icon.png"))
    # In a browser tab it's tiny: just the frog face from the logo.
    face = pieces["Face"]
    side = max(face.size)
    tab = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    tab.alpha_composite(face, ((side - face.width) // 2, (side - face.height) // 2))
    tab.resize((256, 256), Image.LANCZOS).save(os.path.join(PAGES, "favicon.ico"), sizes=[(16, 16), (32, 32), (48, 48), (64, 64)])
    for w, h, tag in [(400, 240, "Small"), (800, 480, "Small@2x"), (1280, 768, "Large")]:
        back, front = tv_icon(w, h)
        back.save(os.path.join(OUT, "TVIcon-%s-Back.png" % tag))
        front.save(os.path.join(OUT, "TVIcon-%s-Front.png" % tag))
    for w, h, tag in [(1920, 720, "TopShelf"), (3840, 1440, "TopShelf@2x"),
                      (2320, 720, "TopShelfWide"), (4640, 1440, "TopShelfWide@2x")]:
        top_shelf(w, h).save(os.path.join(OUT, "TV%s.png" % tag))
    print("Icons written")


if __name__ == "__main__":
    main()
