"""Package generated equipment artwork; never modify gameplay data or tier 1."""

import copy
import hashlib
import json
import shutil
import subprocess
import uuid
import zipfile
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont

OUT = Path(__file__).resolve().parent
ROOT = OUT.parents[2]
ART = ROOT / "Assets/_Project/Art/Equipment/Icons/Generated"
OLD = OUT.parent / "tier01-pixel-v1"
CONFIG = json.loads((OUT / "prompts.json").read_text())
NEAREST = Image.Resampling.NEAREST
FONT = "/System/Library/Fonts/AppleSDGothicNeo.ttc"


def yaml_load(value):
    return json.loads(subprocess.run(
        ["ruby", "-ryaml", "-rjson", "-e", "puts YAML.safe_load(STDIN.read).to_json"],
        input=value, text=True, capture_output=True, check=True,
    ).stdout)


def yaml_dump(value):
    return subprocess.run(
        ["ruby", "-ryaml", "-rjson", "-e", "puts JSON.parse(STDIN.read).to_yaml"],
        input=json.dumps(value), text=True, capture_output=True, check=True,
    ).stdout


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def guid(key):
    return uuid.uuid5(uuid.NAMESPACE_URL, "rcg/equipment/tier02-05-pixel-v1/" + key).hex


def json_save(path, value):
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2) + "\n")


def cutout(source):
    rgb = np.asarray(Image.open(source).convert("RGB"))
    key = np.median(rgb[:64, :64], axis=(0, 1)).astype(int)
    mask = np.max(np.abs(rgb.astype(int) - key), axis=2) > 22
    ys, xs = np.where(mask)
    assert len(xs) > 1000 and xs.min() > 32 and ys.min() > 32, source
    rgba = Image.fromarray(np.dstack((rgb, (mask * 255).astype(np.uint8))))
    cropped = rgba.crop((xs.min(), ys.min(), xs.max() + 1, ys.max() + 1))
    scale = 48 / max(cropped.size)
    size = tuple(max(1, round(v * scale)) for v in cropped.size)
    resized = cropped.resize(size, NEAREST)
    result = Image.new("RGBA", (64, 64))
    result.paste(resized, ((64 - size[0]) // 2, (64 - size[1]) // 2))
    return result


def label(draw, xy, text, max_width=216, size=18, anchor="mt", fill="#e9edf2"):
    font = ImageFont.truetype(FONT, size)
    while draw.textbbox((0, 0), text, font=font)[2] > max_width:
        size -= 1
        assert size >= 12, text
        font = ImageFont.truetype(FONT, size)
    draw.text(xy, text, font=font, anchor=anchor, fill=fill)


def main():
    protected_dirs = [ART / "Tier01PixelV1", ROOT / "Assets/_Project/Data/Equipment", ROOT / "Assets/_Project/Scripts/Equipment"]
    protected = {str(p.relative_to(ROOT)): sha(p) for d in protected_dirs for p in d.rglob("*") if p.is_file()}
    for directory in ("source", "ready", "cutouts", "previews"):
        (OUT / directory).mkdir(parents=True, exist_ok=True)
    items = CONFIG["items"]
    assert len(items) == 16 and all(item["source"] for item in items)
    sources = []
    for item in items:
        local = OUT / "source" / f"{item['id']}_tier{item['tier']:02d}_source.png"
        sources.append(local if local.exists() else Path(item["source"]))
    prepared = [cutout(source) for source in sources]
    swatches = np.concatenate([np.asarray(im)[np.asarray(im)[:, :, 3] > 0, :3] for im in prepared])
    palette = Image.fromarray(swatches.reshape(1, -1, 3)).quantize(colors=64, dither=Image.Dither.NONE)
    template = yaml_load((ART / "Tier01PixelV1/tool_old_broom_tier01_128.png.meta").read_text())
    manifest = {"tool": CONFIG["tool"], "artworkOnly": True, "highestTier": CONFIG["reservedHighestTier"], "tiers": [CONFIG["existingTier"]] + CONFIG["tiers"], "items": []}
    preview_items = []
    old_manifest = json.loads((OLD / "manifest.json").read_text())
    for item in old_manifest["items"]:
        preview_items.append({"tier": 1, "name": item["name"], "image": Image.open(OLD / "ready" / (item["id"] + "_tier01_64.png")).convert("RGBA")})
    for tier in CONFIG["tiers"]:
        folder = ART / f"Tier{tier['tier']:02d}PixelV1"
        folder.mkdir(exist_ok=True)
        meta_path = folder.with_suffix(".meta")
        folder_guid = guid(folder.name)
        if meta_path.exists():
            assert yaml_load(meta_path.read_text())["guid"] == folder_guid
        meta_path.write_text(yaml_dump({"fileFormatVersion": 2, "guid": folder_guid, "folderAsset": "yes", "DefaultImporter": {"externalObjects": {}, "userData": "", "assetBundleName": "", "assetBundleVariant": ""}}).replace("folderAsset: 'yes'", "folderAsset: yes"))
    for item, unquantized, source in zip(items, prepared, sources):
        tier = item["tier"]
        stem = item["id"] + f"_tier{tier:02d}"
        source_path = OUT / "source" / (stem + "_source.png")
        if source.resolve() != source_path.resolve():
            shutil.copy2(source, source_path)
        pixels = unquantized.convert("RGB").quantize(palette=palette, dither=Image.Dither.NONE).convert("RGBA")
        pixels.putalpha(unquantized.getchannel("A"))
        icon = Image.new("RGBA", (64, 64), item["background"])
        icon.alpha_composite(pixels)
        for size in (64, 128):
            icon.resize((size, size), NEAREST).save(OUT / "ready" / f"{stem}_{size}.png")
            pixels.resize((size, size), NEAREST).save(OUT / "cutouts" / f"{stem}_transparent_{size}.png")
        path = ART / f"Tier{tier:02d}PixelV1" / (stem + "_128.png")
        meta = copy.deepcopy(template)
        meta["guid"] = guid(stem)
        meta["TextureImporter"]["spriteSheet"]["spriteID"] = guid(stem + "/sprite")
        if path.exists():
            assert yaml_load(path.with_suffix(".png.meta").read_text())["guid"] == meta["guid"]
        path.with_suffix(".png.meta").write_text(yaml_dump(meta))
        shutil.copy2(OUT / "ready" / f"{stem}_128.png", path)
        bounds = pixels.getbbox()
        assert min(bounds[0], bounds[1], 64 - bounds[2], 64 - bounds[3]) >= 8
        assert set(pixels.getchannel("A").get_flattened_data()) == {0, 255}
        actual = np.asarray(Image.open(path))
        expected = np.repeat(np.repeat(np.asarray(icon), 2, axis=0), 2, axis=1)
        assert np.array_equal(actual, expected)
        background = tuple(bytes.fromhex(item["background"][1:])) + (255,)
        assert icon.getpixel((0, 0)) == background
        assert np.all(np.asarray(icon)[np.asarray(pixels)[:, :, 3] == 0] == background)
        manifest["items"].append({
            "id": item["id"], "name": item["name"], "slot": item["slot"], "artTier": tier,
            "background": item["background"], "asset": str(path.relative_to(ROOT)), "guid": meta["guid"],
            "spriteFileId": 21300000, "logicalSize": 64, "textureSize": 128, "sha256": sha(path),
            "source": str(source_path.relative_to(OUT)), "bounds": list(bounds),
        })
        preview_items.append({"tier": tier, "name": item["name"], "image": icon})
    preview = Image.new("RGB", (1088, 1424), "#20252b")
    draw = ImageDraw.Draw(preview)
    label(draw, (28, 26), "장비 도트 / 1~5단계", max_width=1000, size=30, anchor="lt")
    categories = ["청소도구", "세제", "장갑", "작업복"]
    for column, category in enumerate(categories):
        label(draw, (240 + column * 232, 82), category, size=21)
    for row, tier in enumerate(manifest["tiers"]):
        y = 124 + row * 242
        draw.rectangle((26, y + 12, 38, y + 176), fill=tier["background"])
        label(draw, (88, y + 55), f"{tier['tier']}단계", max_width=82, size=21)
        label(draw, (88, y + 89), tier["label"], max_width=82, size=19)
        for column, item in enumerate([p for p in preview_items if p["tier"] == tier["tier"]]):
            x = 144 + column * 232
            preview.paste(item["image"].resize((192, 192), NEAREST), (x, y))
            label(draw, (x + 96, y + 204), item["name"])
        if tier["tier"] > 1:
            card = preview.crop((136, y, 1060, y + 232))
            card.save(OUT / "previews" / f"tier{tier['tier']:02d}-equipment.png")
    rainbow = ["#df626e", "#e89b54", "#e9ca66", "#69b378", "#61a8cf", "#7479bd", "#ad75bf"]
    for i, color in enumerate(rainbow):
        draw.rectangle((30 + i * 18, 1360, 47 + i * 18, 1381), fill=color)
    label(draw, (175, 1360), "10단계 최고등급: 무지개 / 이번 제작 범위: 1~5단계", max_width=860, size=20, anchor="lt")
    preview.save(OUT / "equipment-tiers01-05-preview.png")
    for tier in range(2, 6):
        atlas = Image.new("RGBA", (256, 64))
        for column, item in enumerate([p for p in preview_items if p["tier"] == tier]):
            atlas.paste(item["image"], (column * 64, 0))
        atlas.save(OUT / "ready" / f"tier{tier:02d}_atlas_64.png")
    assert all(sha(ROOT / p) == value for p, value in protected.items())
    manifest["checks"] = {"newItems": 16, "existingItemsRetained": 4, "exactTierBackgrounds": True, "binaryTransparency": True, "minimumPadding": 8, "integerUpscale": True, "sharedForegroundPaletteColors": 64, "protectedFilesUnchanged": len(protected)}
    json_save(OUT / "manifest.json", manifest)
    json_save(OUT / "protected-files.json", protected)
    with zipfile.ZipFile(OUT / "equipment-tiers02-05-pixel-v1.zip", "w", zipfile.ZIP_DEFLATED) as archive:
        for folder in ("ready", "cutouts", "previews"):
            for file in sorted((OUT / folder).glob("*.png")):
                archive.write(file, str(file.relative_to(OUT)))
        for name in ("manifest.json", "prompts.json", "README.md", "equipment-tiers01-05-preview.png"):
            archive.write(OUT / name, name)
        if (OUT / "unity-import-validation.txt").exists():
            archive.write(OUT / "unity-import-validation.txt", "unity-import-validation.txt")
    print(json.dumps(manifest["checks"]))


if __name__ == "__main__":
    main()
