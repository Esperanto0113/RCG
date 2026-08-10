from pathlib import Path
from PIL import Image


ROOT = Path(__file__).resolve().parents[1]
SOURCE = Path(
    "/Users/tung/.codex/generated_images/019f3a07-9bbd-7e22-ac48-883e76c70c69/"
    "ig_021f49935863f71c016a4c5a8558e0819196b441346a9b89d3.png"
)
OUT_DIR = ROOT / "Assets" / "Art" / "EquipmentIcons" / "Generated" / "UnifiedStyle"


def remove_chroma(crop):
    pixels = crop.load()
    width, height = crop.size

    for y in range(height):
        for x in range(width):
            r, g, b, a = pixels[x, y]
            greenish = g > 150 and g > r * 1.25 and g > b * 1.25
            near_key = ((r - 0) ** 2 + (g - 255) ** 2 + (b - 0) ** 2) ** 0.5 < 115
            if greenish or near_key:
                pixels[x, y] = (0, 0, 0, 0)

    return crop


def crop_to_square(crop):
    alpha = crop.getchannel("A")
    bbox = alpha.getbbox()
    if bbox:
        left, top, right, bottom = bbox
        pad = max(20, int(max(right - left, bottom - top) * 0.08))
        left = max(0, left - pad)
        top = max(0, top - pad)
        right = min(crop.width, right + pad)
        bottom = min(crop.height, bottom + pad)
        crop = crop.crop((left, top, right, bottom))

    size = max(crop.size)
    square = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    square.alpha_composite(crop, ((size - crop.width) // 2, (size - crop.height) // 2))
    return square


def main():
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    image = Image.open(SOURCE).convert("RGBA")
    image.save(OUT_DIR / "equipment_stage1_unified_source_sheet.png")

    width, height = image.size
    boxes = {
        "tool_old_broom": (0, 0, width // 2, height // 2),
        "detergent_cheap_lemon": (width // 2, 0, width, height // 2),
        "gloves_thin_rubber": (0, height // 2, width // 2, height),
        "workwear_faded_apron": (width // 2, height // 2, width, height),
    }

    preview = Image.new("RGBA", (300, 300), (246, 230, 198, 255))
    preview_positions = [(22, 22), (166, 22), (22, 166), (166, 166)]

    for index, (name, box) in enumerate(boxes.items()):
        icon = image.crop(box)
        icon = crop_to_square(remove_chroma(icon))
        icon_128 = icon.resize((128, 128), Image.Resampling.LANCZOS)
        icon_64 = icon.resize((64, 64), Image.Resampling.LANCZOS)

        icon_128.save(OUT_DIR / f"{name}_unified_128.png")
        icon_64.save(OUT_DIR / f"{name}_unified_64.png")
        preview.alpha_composite(icon_128, preview_positions[index])

    preview.save(OUT_DIR / "equipment_stage1_unified_preview.png")
    print(f"Saved unified icons to {OUT_DIR}")


if __name__ == "__main__":
    main()
