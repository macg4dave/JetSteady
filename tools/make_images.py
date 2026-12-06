"""Make About/thumb.png (Steam Workshop) and About/Preview.png (in-game panel, README) from the artwork in images/.

Usage (needs Pillow): python -I tools/make_images.py "images/<artwork>.png"
The artwork should be 16:9. Steam and LaunchPad reject a thumb.png over 1 MiB; the tests check this.
"""
import os
import sys

from PIL import Image

ABOUT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "src", "JetSteady", "About")


def main():
    art = Image.open(sys.argv[1]).convert("RGB")
    for name, size in (("thumb.png", (1024, 576)), ("Preview.png", (1024, 576))):
        path = os.path.join(ABOUT, name)
        art.resize(size, Image.LANCZOS).save(path, optimize=True)
        print(f"{name}: {size[0]}x{size[1]}, {os.path.getsize(path) // 1024} KiB")


if __name__ == "__main__":
    main()
