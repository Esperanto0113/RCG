from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter
import math
import shutil


ROOT = Path(__file__).resolve().parents[1]
SOURCE_DIR = ROOT / "Assets" / "Art" / "EquipmentIcons" / "SourceCaptures"
OUT_DIR = ROOT / "Assets" / "Art" / "EquipmentIcons" / "Generated"

REFERENCE_IMAGES = {
    "source_broom.png": Path("/var/folders/ct/p5vc9tyn4319jf_0qp41myb80000gn/T/codex-clipboard-117dbd04-5f88-4a14-babd-c34bc9379c94.png"),
    "source_detergent.png": Path("/var/folders/ct/p5vc9tyn4319jf_0qp41myb80000gn/T/codex-clipboard-d9a4ead1-70f7-4b05-93ea-40001c9ee2ff.png"),
    "source_gloves.png": Path("/var/folders/ct/p5vc9tyn4319jf_0qp41myb80000gn/T/codex-clipboard-3961d066-ff43-48bb-98b4-a515151178d3.png"),
    "source_apron.png": Path("/var/folders/ct/p5vc9tyn4319jf_0qp41myb80000gn/T/codex-clipboard-88ed5bc7-43f5-426c-8c9f-da1dc18c8c90.png"),
}


PALETTE = {
    "outline": (58, 39, 34, 255),
    "outline_light": (92, 61, 49, 255),
    "cream": (255, 238, 198, 255),
    "white": (255, 250, 232, 255),
    "shadow": (133, 88, 55, 255),
    "wood": (151, 91, 51, 255),
    "wood_dark": (98, 61, 39, 255),
    "straw": (181, 130, 73, 255),
    "straw_light": (217, 170, 96, 255),
    "yellow": (255, 207, 34, 255),
    "yellow_shadow": (214, 143, 16, 255),
    "pink": (225, 91, 174, 255),
    "pink_light": (255, 154, 209, 255),
    "soap": (255, 182, 194, 255),
    "blue_shadow": (88, 135, 154, 255),
    "linen": (203, 164, 111, 255),
    "linen_light": (242, 218, 174, 255),
    "linen_shadow": (148, 101, 61, 255),
}


def ensure_dirs():
    SOURCE_DIR.mkdir(parents=True, exist_ok=True)
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    for name, src in REFERENCE_IMAGES.items():
        if src.exists():
            shutil.copy2(src, SOURCE_DIR / name)


def canvas(size=256):
    return Image.new("RGBA", (size, size), (0, 0, 0, 0))


def draw_rotated(draw_fn, angle, size=256):
    temp = canvas(size)
    d = ImageDraw.Draw(temp)
    draw_fn(d)
    return temp.rotate(angle, resample=Image.Resampling.BICUBIC, expand=False)


def line(draw, xy, fill, width, joint="curve"):
    draw.line(xy, fill=fill, width=width, joint=joint)


def rounded_polygon(draw, points, fill, outline, width=6):
    draw.polygon(points, fill=fill)
    draw.line(points + [points[0]], fill=outline, width=width, joint="curve")


def add_pixel_polish(img):
    shadow = Image.new("RGBA", img.size, (0, 0, 0, 0))
    shadow.alpha_composite(img)
    alpha = shadow.getchannel("A").filter(ImageFilter.GaussianBlur(3))
    shadow_colored = Image.new("RGBA", img.size, (47, 32, 29, 70))
    shadow_colored.putalpha(alpha)
    composed = Image.alpha_composite(shadow_colored, img)
    return composed


def pixel_export(img, name):
    img = add_pixel_polish(img)
    low = img.resize((64, 64), Image.Resampling.NEAREST)
    high = low.resize((128, 128), Image.Resampling.NEAREST)
    low.save(OUT_DIR / f"{name}_64.png")
    high.save(OUT_DIR / f"{name}_128.png")


def broom_icon():
    img = canvas()
    d = ImageDraw.Draw(img)

    # Handle
    line(d, [(65, 41), (160, 143)], PALETTE["outline"], 20)
    line(d, [(65, 41), (160, 143)], PALETTE["wood"], 13)
    line(d, [(72, 50), (153, 137)], (184, 112, 63, 255), 3)

    # Binding
    d.ellipse((143, 126, 177, 160), fill=PALETTE["outline"])
    d.ellipse((148, 131, 172, 155), fill=PALETTE["yellow"])
    d.rectangle((154, 134, 167, 157), fill=PALETTE["yellow"], outline=PALETTE["outline"], width=3)

    # Straw head
    head = [(144, 150), (202, 136), (229, 179), (209, 225), (148, 216), (124, 183)]
    rounded_polygon(d, head, PALETTE["straw"], PALETTE["outline"], 7)
    d.polygon([(151, 156), (197, 145), (219, 178), (147, 192)], fill=PALETTE["straw_light"])
    d.line([(130, 184), (214, 177)], fill=PALETTE["outline"], width=6)
    d.line([(132, 184), (211, 177)], fill=PALETTE["straw_light"], width=3)

    for offset in range(0, 52, 8):
        d.line([(153 + offset // 2, 156), (139 + offset, 211)], fill=PALETTE["shadow"], width=3)
        d.line([(154 + offset // 2, 157), (142 + offset, 205)], fill=PALETTE["straw_light"], width=1)

    return img


def detergent_icon():
    img = canvas()

    def body(draw):
        body_pts = [(78, 92), (103, 57), (162, 63), (186, 101), (170, 183), (107, 194), (62, 152)]
        rounded_polygon(draw, body_pts, PALETTE["pink"], PALETTE["outline"], 7)
        draw.ellipse((93, 88, 168, 156), fill=PALETTE["cream"], outline=PALETTE["outline"], width=5)
        draw.ellipse((104, 99, 157, 145), fill=PALETTE["soap"])
        draw.ellipse((95, 76, 123, 89), fill=PALETTE["pink_light"])
        draw.ellipse((79, 129, 90, 139), fill=PALETTE["pink_light"])
        draw.ellipse((151, 72, 160, 81), fill=PALETTE["pink_light"])
        draw.rectangle((151, 41, 179, 72), fill=PALETTE["yellow"], outline=PALETTE["outline"], width=5)
        for x in range(156, 179, 6):
            draw.line([(x, 45), (x - 7, 71)], fill=PALETTE["yellow_shadow"], width=2)
        draw.polygon([(160, 31), (184, 34), (177, 48), (155, 45)], fill=PALETTE["yellow"], outline=PALETTE["outline"])
        draw.rectangle((171, 19, 186, 35), fill=PALETTE["yellow"], outline=PALETTE["outline"], width=4)

    return draw_rotated(body, -17)


def gloves_icon():
    img = canvas()
    d = ImageDraw.Draw(img)

    # Back glove
    d.rounded_rectangle((104, 64, 167, 192), radius=24, fill=PALETTE["yellow_shadow"], outline=PALETTE["outline"], width=7)
    for x, h in [(110, 30), (128, 19), (146, 25), (162, 41)]:
        d.rounded_rectangle((x, 38, x + 18, 100 + h), radius=10, fill=PALETTE["yellow_shadow"], outline=PALETTE["outline"], width=5)

    # Front glove
    d.rounded_rectangle((72, 69, 140, 199), radius=24, fill=PALETTE["yellow"], outline=PALETTE["outline"], width=7)
    for x, top, bottom in [(74, 37, 125), (92, 24, 119), (111, 30, 124), (128, 48, 134)]:
        d.rounded_rectangle((x, top, x + 18, bottom), radius=10, fill=PALETTE["yellow"], outline=PALETTE["outline"], width=5)
    d.polygon([(68, 119), (38, 96), (34, 128), (72, 154)], fill=PALETTE["yellow"], outline=PALETTE["outline"])
    d.rounded_rectangle((73, 190, 141, 212), radius=8, fill=PALETTE["cream"], outline=PALETTE["outline"], width=5)
    d.line([(88, 76), (88, 181)], fill=(255, 232, 87, 255), width=4)
    d.line([(119, 74), (126, 175)], fill=PALETTE["yellow_shadow"], width=3)

    return img


def apron_icon():
    img = canvas()
    d = ImageDraw.Draw(img)

    # Straps
    line(d, [(99, 45), (80, 116)], PALETTE["outline"], 16)
    line(d, [(157, 45), (176, 116)], PALETTE["outline"], 16)
    line(d, [(99, 45), (80, 116)], PALETTE["linen_light"], 9)
    line(d, [(157, 45), (176, 116)], PALETTE["linen_light"], 9)

    # Top and skirt
    top = [(89, 79), (167, 79), (180, 146), (76, 146)]
    rounded_polygon(d, top, PALETTE["linen_light"], PALETTE["outline"], 7)
    skirt = [(72, 142), (184, 142), (204, 219), (52, 219)]
    rounded_polygon(d, skirt, PALETTE["linen"], PALETTE["outline"], 7)

    # Waist and pockets
    d.rounded_rectangle((70, 134, 186, 158), radius=8, fill=PALETTE["linen_shadow"], outline=PALETTE["outline"], width=5)
    d.rounded_rectangle((67, 165, 106, 212), radius=9, fill=PALETTE["linen_light"], outline=PALETTE["outline"], width=5)
    d.rounded_rectangle((150, 164, 190, 212), radius=9, fill=(183, 123, 77, 255), outline=PALETTE["outline"], width=5)
    d.line([(128, 154), (128, 218)], fill=PALETTE["linen_shadow"], width=3)

    # Ruffles
    for x in [76, 91, 165, 180]:
        d.arc((x - 14, 72, x + 20, 132), 82, 271, fill=PALETTE["linen_shadow"], width=4)
        d.arc((x - 10, 73, x + 16, 127), 88, 265, fill=PALETTE["white"], width=2)

    # Texture stitches
    for y in [104, 118, 178, 193]:
        d.line([(87, y), (169, y + 5)], fill=(223, 190, 139, 255), width=2)
    for y in [151, 219]:
        d.line([(63, y), (193, y)], fill=(111, 74, 51, 170), width=2)

    return img


def make_preview(names):
    preview = Image.new("RGBA", (300, 300), (246, 230, 198, 255))
    positions = [(22, 22), (166, 22), (22, 166), (166, 166)]
    for name, pos in zip(names, positions):
        icon = Image.open(OUT_DIR / f"{name}_128.png").convert("RGBA")
        preview.alpha_composite(icon, pos)
    preview.save(OUT_DIR / "equipment_stage1_preview.png")


def main():
    ensure_dirs()
    icons = {
        "tool_old_broom": broom_icon(),
        "detergent_cheap_lemon": detergent_icon(),
        "gloves_thin_rubber": gloves_icon(),
        "workwear_faded_apron": apron_icon(),
    }
    for name, icon in icons.items():
        pixel_export(icon, name)
    make_preview(list(icons.keys()))
    print(f"Generated {len(icons) * 2 + 1} files in {OUT_DIR}")


if __name__ == "__main__":
    main()
