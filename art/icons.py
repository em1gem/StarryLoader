"""Draws the launcher icons. Needs Pillow and numpy.

Usage: python art/icons.py
"""
import math
from pathlib import Path

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parent.parent
COPY_ICONS = ROOT / "patcher/lib/src/main/resources/starry/patcher"
APP_ICONS = ROOT / "installer/src/main/res/drawable-nodpi"

# Adaptive icon layers are 108dp. Launchers show at most the middle 72dp (288 px here).
SIZE = 432
SCALE = 4

STAR_CYAN = [(0.0, (226, 255, 255)), (0.3, (200, 250, 250)), (0.62, (84, 230, 228)), (0.9, (0, 214, 218))]
HD_BLUE = [(0.0, (140, 240, 250)), (0.5, (40, 208, 246)), (1.0, (8, 196, 255))]
STAR_VIOLET = [(0.0, (250, 246, 255)), (0.3, (226, 212, 255)), (0.62, (172, 140, 255)), (0.9, (128, 88, 250))]


def canvas():
    return Image.new("L", (SIZE * SCALE, SIZE * SCALE), 0)


def polygon(mask, points, fill=255):
    ImageDraw.Draw(mask).polygon([(x * SCALE, y * SCALE) for x, y in points], fill=fill)


def blur(image, radius):
    return image.filter(ImageFilter.GaussianBlur(radius * SCALE))


def soften_corners(mask, radius):
    return blur(mask, radius).point(lambda v: max(0, min(255, (v - 118) * 13)))


def shrink(mask, pixels):
    return mask.filter(ImageFilter.MinFilter(int(pixels * SCALE) * 2 + 1))


def grow(mask, pixels):
    return mask.filter(ImageFilter.MaxFilter(int(pixels * SCALE) * 2 + 1))


def star_points(cx, cy, radius, inner=0.47):
    points = []
    for i in range(10):
        r = radius if i % 2 == 0 else radius * inner
        angle = math.radians(-90 + i * 36)
        points.append((cx + r * math.cos(angle), cy + r * math.sin(angle)))
    return points


def star_mask(cx, cy, radius, stroke, gap):
    """A star outline cut into five pieces, one slanted gap on the same side of every arm."""
    mask = canvas()
    outer = star_points(cx, cy, radius)
    polygon(mask, outer)
    # Moving every edge inwards by the stroke width gives a smaller star with the same proportions.
    ax, ay = outer[0]
    bx, by = outer[1]
    apothem = abs((bx - ax) * (ay - cy) - (ax - cx) * (by - ay)) / math.hypot(bx - ax, by - ay)
    polygon(mask, star_points(cx, cy, radius * (1 - stroke / apothem)), 0)

    for arm in range(5):
        tip = outer[arm * 2]
        notch = outer[(arm * 2 + 1) % 10]
        middle = tuple(t + (n - t) * 0.80 for t, n in zip(tip, notch))
        angle = math.atan2(notch[1] - tip[1], notch[0] - tip[0]) + math.radians(62)
        dx, dy = math.cos(angle), math.sin(angle)
        reach = stroke * 1.9
        polygon(mask, [
            (middle[0] + dx * along - dy * across, middle[1] + dy * along + dx * across)
            for along, across in ((-reach, -gap / 2), (reach, -gap / 2), (reach, gap / 2), (-reach, gap / 2))
        ], 0)
    return soften_corners(mask, 1.3)


def hd_mask(left, top, height):
    """The letters HD, drawn on a 100-unit grid."""
    pieces = [
        [(0, 0), (20, 18), (20, 40), (44, 40), (56, 58), (20, 58), (20, 100), (0, 100)],
        [(66, 0), (86, 0), (86, 100), (66, 84), (66, 58), (62, 58), (52, 42), (66, 42)],
        [(106, 16), (126, 34), (126, 82), (172, 82), (188, 98), (182, 100), (106, 100)],
        [(106, 0), (182, 0), (204, 20), (204, 84), (198, 92), (184, 78), (184, 26), (177, 18), (124, 18)],
    ]
    mask = canvas()
    for piece in pieces:
        polygon(mask, [(left + x * height / 100, top + y * height / 100) for x, y in piece])
    return soften_corners(mask, 0.7)


def gradient(mask, stops):
    _, top, _, bottom = mask.getbbox()
    position = (np.arange(mask.height) - top) / (bottom - top)
    where, colors = zip(*stops)
    rows = np.stack([np.interp(position, where, [c[i] for c in colors]) for i in range(3)], axis=-1)
    return Image.fromarray(np.repeat(rows[:, None, :], mask.width, axis=1).astype("uint8"), "RGB")


def paint(image, color, mask, strength=1.0):
    layer = color.convert("RGBA") if isinstance(color, Image.Image) else Image.new("RGBA", image.size, color)
    layer.putalpha(mask.point(lambda v: int(min(255, v * strength))))
    image.alpha_composite(layer)


def paint_star(image, mask, stops, glow, shadow, edge):
    paint(image, glow, blur(mask, 17), 1.15)
    paint(image, glow, blur(mask, 6), 0.75)
    paint(image, shadow, ImageChops.offset(blur(mask, 2.5), 0, 2 * SCALE), 0.7)
    paint(image, edge, mask)
    paint(image, gradient(mask, stops), shrink(mask, 1.25))


def new_layer():
    return Image.new("RGBA", (SIZE * SCALE, SIZE * SCALE), (0, 0, 0, 0))


def copy_icon(hd):
    image = new_layer()
    if hd:
        star = star_mask(216, 196, 92, 16, 7)
        letters = hd_mask(216 - 2.04 * 46 / 2, 280, 46)
        paint(image, (0, 190, 200), blur(letters, 9), 0.8)
    else:
        star = star_mask(216, 226, 118, 20, 8.5)
    paint_star(image, star, STAR_CYAN, (0, 190, 196), (2, 40, 60), (206, 255, 255))
    if hd:
        paint(image, (3, 44, 56), grow(letters, 3))
        paint(image, gradient(letters, HD_BLUE), letters)
    return image


def app_background():
    size = SIZE * SCALE
    y, x = np.mgrid[0:size, 0:size] / SCALE
    glow = np.exp(-((y - 262) / 46) ** 2) * (0.55 + 0.45 * np.exp(-((x - 120) / 150) ** 2))
    halo = np.exp(-(((x - 216) ** 2 + (y - 226) ** 2) / 150 ** 2))
    base = np.array([10, 9, 32])
    pixels = base + glow[..., None] * np.array([62, 40, 128]) + halo[..., None] * np.array([18, 14, 52])
    image = Image.fromarray(np.clip(pixels, 0, 255).astype("uint8"), "RGB").convert("RGBA")

    random = np.random.default_rng(7)
    for sx, sy, brightness in zip(random.uniform(0, SIZE, 90), random.uniform(0, SIZE, 90), random.uniform(0.2, 1, 90)):
        dot = 0.5 + brightness ** 4 * 1.3
        ImageDraw.Draw(image).ellipse(
            [(sx - dot) * SCALE, (sy - dot) * SCALE, (sx + dot) * SCALE, (sy + dot) * SCALE],
            fill=tuple(int(c * brightness) for c in (206, 214, 255)) + (255,),
        )
    return image


def app_foreground():
    image = new_layer()
    star = star_mask(216, 226, 118, 20, 8.5)
    paint_star(image, star, STAR_VIOLET, (118, 72, 240), (20, 8, 60), (244, 238, 255))
    return image


def save(image, path):
    path.parent.mkdir(parents=True, exist_ok=True)
    image.resize((SIZE, SIZE), Image.Resampling.LANCZOS).save(path, optimize=True)


if __name__ == "__main__":
    save(copy_icon(hd=False), COPY_ICONS / "star.png")
    save(copy_icon(hd=True), COPY_ICONS / "star-hd.png")
    save(app_foreground(), APP_ICONS / "ic_launcher_foreground.png")
    save(app_background().convert("RGB"), APP_ICONS / "ic_launcher_background.png")
