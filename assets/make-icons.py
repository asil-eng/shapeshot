#!/usr/bin/env python3
"""Builds the app icons from assets/logo-source.png.

The source logo is a rounded square on a black background. This cuts the
rounded square out with transparent corners, then writes:
  assets/logo.png                       1024px transparent logo (website, README)
  macos/Resources/AppIcon.icns          macOS app icon (Apple's 824px-on-1024 grid, soft shadow)
  windows/ShapeShot/ShapeShot.ico       Windows exe + tray icon (16–256px)

Requires Pillow (pip install pillow) and, for the .icns, macOS's iconutil.
Usage: python3 assets/make-icons.py
"""
import shutil
import subprocess
import tempfile
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parent.parent
SOURCE = ROOT / "assets" / "logo-source.png"
SUPERSAMPLE = 4


def cut_out_logo() -> Image.Image:
    """Returns the rounded square as a 1024x1024 RGBA image with transparent corners."""
    src = Image.open(SOURCE).convert("RGB")
    # Bounding box of the non-black artwork.
    box = src.convert("L").point(lambda v: 255 if v > 40 else 0).getbbox()
    art = src.crop(box)
    w = art.width
    radius_ratio = 218 / w  # measured corner radius of the source artwork

    size = 1024
    art = art.resize((size, size), Image.LANCZOS).convert("RGBA")

    # Anti-aliased rounded-rect mask, inset 2px to drop the dark fringe.
    big = size * SUPERSAMPLE
    inset = 2 * SUPERSAMPLE
    mask = Image.new("L", (big, big), 0)
    ImageDraw.Draw(mask).rounded_rectangle(
        (inset, inset, big - inset, big - inset),
        radius=int(radius_ratio * big),
        fill=255,
    )
    mask = mask.resize((size, size), Image.LANCZOS)
    art.putalpha(ImageChops.multiply(art.getchannel("A"), mask))
    return art


def mac_icon_canvas(logo: Image.Image) -> Image.Image:
    """Places the logo on Apple's icon grid (824px artwork on a 1024px canvas) with a soft shadow."""
    canvas_size, art_size = 1024, 824
    offset = (canvas_size - art_size) // 2
    art = logo.resize((art_size, art_size), Image.LANCZOS)

    shadow = Image.new("RGBA", (canvas_size, canvas_size), (0, 0, 0, 0))
    shadow_alpha = art.getchannel("A").point(lambda a: int(a * 0.35))
    shadow.paste((0, 0, 0, 255), (offset, offset + 12), shadow_alpha)
    shadow = shadow.filter(ImageFilter.GaussianBlur(14))

    canvas = Image.new("RGBA", (canvas_size, canvas_size), (0, 0, 0, 0))
    canvas.alpha_composite(shadow)
    canvas.alpha_composite(art, (offset, offset))
    return canvas


def write_icns(canvas: Image.Image, out: Path) -> None:
    if not shutil.which("iconutil"):
        print("iconutil not found (macOS only), skipping", out)
        return
    with tempfile.TemporaryDirectory() as tmp:
        iconset = Path(tmp) / "AppIcon.iconset"
        iconset.mkdir()
        for points in (16, 32, 128, 256, 512):
            for scale in (1, 2):
                px = points * scale
                name = f"icon_{points}x{points}{'@2x' if scale == 2 else ''}.png"
                canvas.resize((px, px), Image.LANCZOS).save(iconset / name)
        out.parent.mkdir(parents=True, exist_ok=True)
        subprocess.run(["iconutil", "-c", "icns", str(iconset), "-o", str(out)], check=True)
    print("wrote", out)


def write_ico(logo: Image.Image, out: Path) -> None:
    # Small margin so the icon doesn't touch the edges in the taskbar / tray.
    size = 256
    margin = 8
    canvas = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    canvas.alpha_composite(logo.resize((size - 2 * margin,) * 2, Image.LANCZOS), (margin, margin))
    out.parent.mkdir(parents=True, exist_ok=True)
    canvas.save(out, format="ICO", sizes=[(s, s) for s in (16, 20, 24, 32, 40, 48, 64, 128, 256)])
    print("wrote", out)


def main() -> None:
    logo = cut_out_logo()
    logo.save(ROOT / "assets" / "logo.png")
    print("wrote", ROOT / "assets" / "logo.png")
    write_icns(mac_icon_canvas(logo), ROOT / "macos" / "Resources" / "AppIcon.icns")
    write_ico(logo, ROOT / "windows" / "ShapeShot" / "ShapeShot.ico")


if __name__ == "__main__":
    main()
