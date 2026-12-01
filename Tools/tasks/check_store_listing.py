"""Check the English Google Play listing graphics, copy, and gameplay screenshots."""
import json
from pathlib import Path
import struct
import sys

ROOT = Path(__file__).resolve().parents[2]
LISTING = ROOT / "Art/StoreListing/en-US"
PNG_SIGNATURE = b"\x89PNG\r\n\x1a\n"


def require(condition, message):
    if not condition:
        raise ValueError(message)


def png_info(path):
    with path.open("rb") as source:
        header = source.read(29)
    require(len(header) == 29 and header[:8] == PNG_SIGNATURE
            and header[8:16] == b"\x00\x00\x00\x0dIHDR", f"{path.name}: invalid PNG header")
    width, height, depth, color = struct.unpack(">IIBB", header[16:26])
    return width, height, depth, color


def main():
    icon = LISTING / "app-icon.png"
    feature = LISTING / "feature-graphic.png"
    require(png_info(icon) == (512, 512, 8, 6), "The icon must be a 512×512 RGBA PNG.")
    require(icon.stat().st_size <= 1024 * 1024, "The icon exceeds 1024 KB.")
    require(png_info(feature) == (1024, 500, 8, 2), "The feature graphic must be a 1024×500 RGB PNG.")
    copy = json.loads((LISTING / "listing.json").read_text(encoding="utf-8"))
    for field, limit in (("app_name", 30), ("short_description", 80), ("full_description", 4000)):
        value = copy[field]
        require(isinstance(value, str) and 0 < len(value.strip()) <= limit, f"{field} exceeds its length limit or is empty.")
    print("Store listing icon, feature graphic, and English copy passed.")

    screenshots = sorted((LISTING / "Screenshots").glob("*.png"))
    require(len(screenshots) <= 8, "Keep at most eight phone screenshots.")
    for path in screenshots:
        width, height, depth, color = png_info(path)
        require(depth == 8 and color == 2, f"{path.name}: export as RGB PNG without alpha.")
        require(1920 <= width <= 3840 and width * 9 == height * 16,
                f"{path.name}: use 16:9 landscape at 1920×1080 or higher.")
        require(path.stat().st_size <= 8 * 1024 * 1024, f"{path.name}: screenshot exceeds 8 MB.")
    if len(screenshots) < 3:
        print("M5-08: capture at least three authentic gameplay frames. See docs/store_listing.md.")
        return 3
    print(f"{len(screenshots)} phone screenshot files passed. Review gameplay content in Play Console.")
    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except (OSError, ValueError, KeyError) as error:
        print(error, file=sys.stderr)
        raise SystemExit(1)
