"""Draw About/thumb.png (Steam Workshop) and About/Preview.png (in-game panel). Original art, no game assets.

Usage (needs Pillow and the Windows Bahnschrift font): python -I tools/make_images.py
"""
import math
import os

from PIL import Image, ImageDraw, ImageFilter, ImageFont

ABOUT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "src", "JetSteady", "About")
W, H = 2560, 1440
ORANGE, WHITE, AIR = (255, 140, 26), (240, 244, 250), (110, 185, 235)


def stream(draw, y, bend):
    """One line of wind that bends around the figure in the middle."""
    pts = []
    for x in range(-40, W + 41, 10):
        near = math.exp(-(((x - 1830) / 330) ** 2))
        pts.append((x, y + bend * near))
    draw.line(pts, fill=AIR, width=12, joint="curve")


def main():
    img = Image.new("RGB", (W, H))
    draw = ImageDraw.Draw(img)
    for y in range(H):
        t = y / H
        draw.line([(0, y), (W, y)], fill=(int(12 + 18 * t), int(20 + 32 * t), int(38 + 48 * t)))

    air = Image.new("RGB", (W, H))
    adraw = ImageDraw.Draw(air)
    for i in range(1, 6):
        stream(adraw, 700 - i * 110, -260 + i * 34)
        stream(adraw, 700 + i * 110, 260 - i * 34)
    fade = Image.linear_gradient("L").rotate(90).resize((W, H)).point(lambda v: 40 + v * 150 // 255)
    img.paste(air, (0, 0), Image.composite(fade, Image.new("L", (W, H)), air.convert("L").point(lambda v: 255 if v > 20 else 0)))

    glow = Image.new("RGB", (W, H))
    g = ImageDraw.Draw(glow)
    for x in (1715, 1945):
        g.polygon([(x - 42, 890), (x + 42, 890), (x, 1130)], fill=ORANGE)
    glow = glow.filter(ImageFilter.GaussianBlur(26))
    img = Image.composite(Image.blend(img, glow, 0.75), img, glow.convert("L").point(lambda v: min(255, v * 2)))
    draw = ImageDraw.Draw(img)
    for x in (1715, 1945):
        draw.polygon([(x - 30, 890), (x + 30, 890), (x, 1050)], fill=(255, 205, 120))
        draw.rounded_rectangle([x - 62, 560, x + 62, 900], 50, fill=ORANGE, outline=(20, 26, 40), width=12)
    draw.rounded_rectangle([1735, 590, 1925, 960], 70, fill=WHITE, outline=(20, 26, 40), width=12)
    draw.ellipse([1690, 350, 1970, 630], fill=WHITE, outline=(20, 26, 40), width=12)
    draw.rounded_rectangle([1735, 430, 1925, 555], 55, fill=(40, 56, 84), outline=(20, 26, 40), width=10)
    draw.arc([1755, 448, 1860, 530], 180, 260, fill=AIR, width=12)

    title = ImageFont.truetype(r"C:\Windows\Fonts\bahnschrift.ttf", 300)
    title.set_variation_by_name("Bold")
    small = ImageFont.truetype(r"C:\Windows\Fonts\bahnschrift.ttf", 92)
    for text, y, colour in (("Jet", 400, WHITE), ("Steady", 670, ORANGE)):
        draw.text((150, y), text, font=title, fill=colour, stroke_width=22, stroke_fill=(14, 22, 38))
    draw.text((160, 1030), "Hold still in moving air", font=small, fill=WHITE, stroke_width=14, stroke_fill=(14, 22, 38))

    for name, size in (("thumb.png", (1152, 648)), ("Preview.png", (1280, 720))):
        img.resize(size, Image.LANCZOS).save(os.path.join(ABOUT, name), optimize=True)


if __name__ == "__main__":
    main()
