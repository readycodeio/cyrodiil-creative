# A Recraft line drawing on a flat dark background, cut out for the panels, which let the world through: each pixel's
# alpha is how far it stands out from the background, and its colour what it would be over nothing. Recraft's own
# remove_background takes fine lines for background and leaves nothing. Cropped to what is drawn, scaled so its longer
# side is SIZE px, saved as webp.
# usage: python -I cut_lines.py SOURCE OUT SIZE
import sys

from PIL import Image

QUALITY = 88
# Below this alpha a pixel is the background's grain, not a line.
GRAIN = 40


def main():
    if len(sys.argv) != 4:
        raise SystemExit("usage: python -I cut_lines.py SOURCE OUT SIZE")
    source, out, size = sys.argv[1], sys.argv[2], int(sys.argv[3])
    image = Image.open(source).convert("RGB")
    background = image.getpixel((4, 4))
    pixels = []
    for red, green, blue in image.get_flattened_data():
        lifted = [max(0, channel - base) for channel, base in zip((red, green, blue), background)]
        alpha = max(lifted) * 255 // max(1, 255 - max(background))
        alpha = 0 if alpha < GRAIN else min(255, alpha)
        colour = [min(255, base + lift * 255 // max(1, alpha)) for base, lift in zip(background, lifted)] if alpha else [0, 0, 0]
        pixels.append((*colour, alpha))
    cut = Image.new("RGBA", image.size)
    cut.putdata(pixels)
    cut = cut.crop(cut.getchannel("A").getbbox())
    scale = size / max(cut.size)
    cut = cut.resize((round(cut.width * scale), round(cut.height * scale)), Image.LANCZOS)
    cut.save(out, "WEBP", quality=QUALITY, alpha_quality=QUALITY, method=6)
    print(f"{out}: {cut.width}x{cut.height}")


if __name__ == "__main__":
    main()
