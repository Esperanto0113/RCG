from pathlib import Path
from PIL import Image, ImageDraw, ImageFont


ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "Docs" / "equipment_window_left_right_mockup.png"
ICON_DIR = ROOT / "Assets" / "Art" / "EquipmentIcons" / "Generated" / "UnifiedStyle"
FONT_PATH = Path("/System/Library/Fonts/AppleSDGothicNeo.ttc")


COLORS = {
    "bg": (71, 45, 24, 255),
    "panel": (117, 70, 24, 255),
    "panel_light": (176, 112, 36, 255),
    "slot": (82, 48, 31, 255),
    "slot_empty": (62, 42, 34, 255),
    "gold": (234, 185, 58, 255),
    "gold_dark": (116, 72, 20, 255),
    "cream": (255, 238, 197, 255),
    "white": (255, 250, 235, 255),
    "blue": (39, 163, 214, 255),
    "green": (62, 169, 82, 255),
    "brown": (88, 54, 27, 255),
    "shadow": (26, 18, 14, 180),
    "common": (225, 225, 210, 255),
    "rare": (43, 212, 236, 255),
}


def font(size, bold=False):
    if FONT_PATH.exists():
        return ImageFont.truetype(str(FONT_PATH), size=size, index=1 if bold else 0)
    return ImageFont.load_default()


def rounded(draw, xy, radius, fill, outline=None, width=1):
    draw.rounded_rectangle(xy, radius=radius, fill=fill, outline=outline, width=width)


def text_center(draw, box, text, fnt, fill):
    left, top, right, bottom = box
    bbox = draw.textbbox((0, 0), text, font=fnt)
    tw = bbox[2] - bbox[0]
    th = bbox[3] - bbox[1]
    draw.text((left + (right - left - tw) / 2, top + (bottom - top - th) / 2 - 2), text, font=fnt, fill=fill)


def load_icon(name, size):
    img = Image.open(ICON_DIR / name).convert("RGBA")
    return img.resize((size, size), Image.Resampling.LANCZOS)


def draw_slot(draw, canvas, x, y, title, icon_name=None, equipped=True):
    rounded(draw, (x, y, x + 138, y + 138), 12, COLORS["slot"], COLORS["gold"], 5)
    if equipped and icon_name:
        icon = load_icon(icon_name, 82)
        canvas.alpha_composite(icon, (x + 28, y + 30))
        label = "장착중"
        label_color = COLORS["green"]
    else:
        rounded(draw, (x + 31, y + 32, x + 107, y + 108), 15, COLORS["slot_empty"], (145, 119, 91, 255), 4)
        draw.line((x + 69, y + 50, x + 69, y + 90), fill=(145, 119, 91, 255), width=5)
        draw.line((x + 49, y + 70, x + 89, y + 70), fill=(145, 119, 91, 255), width=5)
        label = "비어 있음"
        label_color = (180, 160, 135, 255)
    text_center(draw, (x + 8, y + 8, x + 130, y + 31), title, font(18, True), COLORS["cream"])
    text_center(draw, (x + 16, y + 111, x + 122, y + 134), label, font(15, True), label_color)


def draw_inventory_cell(draw, canvas, x, y, icon_name=None, selected=False, equipped=False):
    outline = COLORS["rare"] if selected else COLORS["gold"]
    rounded(draw, (x, y, x + 104, y + 104), 10, COLORS["slot"], outline, 4)
    if icon_name:
        canvas.alpha_composite(load_icon(icon_name, 72), (x + 16, y + 13))
    if equipped:
        rounded(draw, (x + 8, y + 76, x + 66, y + 96), 5, COLORS["green"], None, 1)
        text_center(draw, (x + 8, y + 76, x + 66, y + 96), "장착중", font(13, True), COLORS["white"])


def main():
    canvas = Image.new("RGBA", (1080, 620), (44, 31, 24, 255))
    draw = ImageDraw.Draw(canvas)

    # Outer panels
    rounded(draw, (18, 18, 470, 602), 14, COLORS["panel"], COLORS["gold_dark"], 6)
    rounded(draw, (492, 18, 1062, 602), 14, COLORS["panel"], COLORS["gold_dark"], 6)
    rounded(draw, (34, 34, 454, 84), 8, COLORS["panel_light"], COLORS["gold"], 4)
    rounded(draw, (508, 34, 1046, 84), 8, COLORS["panel_light"], COLORS["gold"], 4)
    text_center(draw, (34, 34, 454, 84), "장착 장비", font(28, True), COLORS["white"])
    text_center(draw, (508, 34, 1046, 84), "인벤토리", font(28, True), COLORS["white"])

    # Left slots
    draw_slot(draw, canvas, 58, 118, "청소도구", "tool_old_broom_unified_128.png")
    draw_slot(draw, canvas, 292, 118, "세제", "detergent_cheap_lemon_unified_128.png")
    draw_slot(draw, canvas, 58, 302, "장갑", "gloves_thin_rubber_unified_128.png")
    draw_slot(draw, canvas, 292, 302, "작업복", "workwear_faded_apron_unified_128.png")

    # Detail strip
    rounded(draw, (56, 488, 434, 568), 10, (73, 48, 28, 255), COLORS["gold"], 4)
    draw.text((78, 505), "선택: 낡은 빗자루", font=font(22, True), fill=COLORS["cream"])
    draw.text((78, 535), "청소력 +5  /  일반", font=font(18, True), fill=COLORS["white"])

    # Tabs
    tabs = [("전체", 518), ("도구", 626), ("세제", 734), ("장갑", 842), ("복장", 950)]
    for label, x in tabs:
        fill = COLORS["blue"] if label == "전체" else (96, 63, 36, 255)
        rounded(draw, (x, 102, x + 84, 142), 8, fill, COLORS["gold"], 3)
        text_center(draw, (x, 102, x + 84, 142), label, font(18, True), COLORS["white"])

    # Inventory grid
    icons = [
        ("tool_old_broom_unified_128.png", True, True),
        ("detergent_cheap_lemon_unified_128.png", False, True),
        ("gloves_thin_rubber_unified_128.png", False, True),
        ("workwear_faded_apron_unified_128.png", False, True),
        ("tool_old_broom_unified_128.png", False, False),
        ("detergent_cheap_lemon_unified_128.png", False, False),
        ("gloves_thin_rubber_unified_128.png", False, False),
        ("workwear_faded_apron_unified_128.png", False, False),
    ]
    start_x, start_y, gap = 548, 168, 118
    for i in range(12):
        row = i // 4
        col = i % 4
        x = start_x + col * gap
        y = start_y + row * gap
        if i < len(icons):
            icon, selected, equipped = icons[i]
            draw_inventory_cell(draw, canvas, x, y, icon, selected, equipped)
        else:
            draw_inventory_cell(draw, canvas, x, y)

    # Bottom action area
    rounded(draw, (514, 536, 1038, 584), 8, (73, 48, 28, 255), COLORS["gold"], 4)
    draw.text((536, 548), "8 / 25", font=font(22, True), fill=COLORS["white"])
    rounded(draw, (760, 544, 870, 578), 7, COLORS["green"], (30, 90, 40, 255), 3)
    rounded(draw, (888, 544, 998, 578), 7, COLORS["blue"], (20, 76, 120, 255), 3)
    text_center(draw, (760, 544, 870, 578), "장착", font(18, True), COLORS["white"])
    text_center(draw, (888, 544, 998, 578), "해제", font(18, True), COLORS["white"])

    OUT.parent.mkdir(parents=True, exist_ok=True)
    canvas.convert("RGB").save(OUT)
    print(f"Saved {OUT}")


if __name__ == "__main__":
    main()
