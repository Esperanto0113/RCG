"""Package generated tier-1 art without changing live equipment references."""

import copy
import hashlib
import json
import shutil
import subprocess
import uuid
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont

OUT = Path(__file__).resolve().parent
ROOT = OUT.parents[2]
ASSETS = ROOT / "Assets/_Project/Art/Equipment/Icons/Generated/Tier01PixelV1"
BG = (112, 119, 128)
CONFIG = json.loads((OUT / "prompts.json").read_text())
NEAREST = Image.Resampling.NEAREST


def load_yaml(text):
    result = subprocess.run(
        ["ruby", "-ryaml", "-rjson", "-e", "puts YAML.safe_load(STDIN.read).to_json"],
        input=text, text=True, capture_output=True, check=True,
    )
    return json.loads(result.stdout)


def dump_yaml(value):
    return subprocess.run(
        ["ruby", "-ryaml", "-rjson", "-e", "puts JSON.parse(STDIN.read).to_yaml"],
        input=json.dumps(value), text=True, capture_output=True, check=True,
    ).stdout


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def guid(name):
    return uuid.uuid5(uuid.NAMESPACE_URL, "rcg/equipment/tier01-pixel-v1/" + name).hex


def write_json(path, value):
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2) + "\n")


def prepare(source):
    rgb = np.asarray(Image.open(source).convert("RGB"))
    # Neutral-gray background is disjoint from every item's warm palette.
    distance = np.max(np.abs(rgb.astype(np.int16) - np.array(BG)), axis=2)
    mask = distance > 40
    ys, xs = np.where(mask)
    assert len(xs) > 1000, source
    rgba = np.dstack((rgb, np.where(mask, 255, 0).astype(np.uint8)))
    crop = Image.fromarray(rgba).crop((xs.min(), ys.min(), xs.max() + 1, ys.max() + 1))
    scale = 48 / max(crop.size)
    size = tuple(max(1, round(v * scale)) for v in crop.size)
    fitted = crop.resize(size, NEAREST)
    canvas = Image.new("RGBA", (64, 64))
    canvas.paste(fitted, ((64 - size[0]) // 2, (64 - size[1]) // 2))
    return canvas


def main():
    for folder in (OUT / "source", OUT / "ready", OUT / "cutouts", ASSETS):
        folder.mkdir(parents=True, exist_ok=True)
    asset_meta = ASSETS.with_suffix(".meta")
    if asset_meta.exists():
        assert load_yaml(asset_meta.read_text())["guid"] == guid("folder"), asset_meta
    asset_meta.write_text(dump_yaml({
        "fileFormatVersion": 2, "guid": guid("folder"), "folderAsset": "yes",
        "DefaultImporter": {"externalObjects": {}, "userData": "", "assetBundleName": "", "assetBundleVariant": ""},
    }).replace("folderAsset: 'yes'", "folderAsset: yes"))
    template = load_yaml((ROOT / "Assets/_Project/Resources/Characters/Monsters/dust.png.meta").read_text())
    before = {item["dataAsset"]: digest(ROOT / item["dataAsset"]) for item in CONFIG["items"]}
    prepared = [prepare(item["source"]) for item in CONFIG["items"]]
    swatches = np.concatenate([np.asarray(im)[np.asarray(im)[:, :, 3] > 0, :3] for im in prepared])
    # Preserve the small lemon-leaf accent when fitting one shared palette.
    green = swatches[(swatches[:, 1] > swatches[:, 0] * 1.2) & (swatches[:, 1] > swatches[:, 2] * 1.2)]
    samples = np.concatenate((swatches, np.repeat(green, 20, axis=0)))
    palette = Image.fromarray(samples.reshape(1, -1, 3)).quantize(colors=48, dither=Image.Dither.NONE)
    report = {"tier": 1, "background": "#707780", "tool": CONFIG["tool"], "liveEquipmentReferencesUseThisSet": True, "items": []}
    preview = Image.new("RGB", (656, 764), "#20252b")
    draw = ImageDraw.Draw(preview)
    font_path = "/System/Library/Fonts/AppleSDGothicNeo.ttc"
    title_font = ImageFont.truetype(font_path, 26)
    label_font = ImageFont.truetype(font_path, 21)
    draw.text((32, 23), "TIER 01 / STARTER EQUIPMENT", font=title_font, fill="#edf0f4")
    for index, (item, cutout) in enumerate(zip(CONFIG["items"], prepared)):
        stem = item["id"] + "_tier01"
        shutil.copy2(item["source"], OUT / "source" / (stem + "_source.png"))
        pixels = cutout.convert("RGB").quantize(palette=palette, dither=Image.Dither.NONE).convert("RGBA")
        pixels.putalpha(cutout.getchannel("A"))
        if item["id"] == "detergent_cheap_lemon":
            rgb = np.asarray(pixels)[:, :, :3]
            assert np.any((rgb[:, :, 1] > rgb[:, :, 0] * 1.2) & (rgb[:, :, 1] > rgb[:, :, 2] * 1.2))
        icon = Image.new("RGBA", (64, 64), BG + (255,))
        icon.alpha_composite(pixels)
        for size in (64, 128):
            icon.resize((size, size), NEAREST).save(OUT / "ready" / f"{stem}_{size}.png")
            pixels.resize((size, size), NEAREST).save(OUT / "cutouts" / f"{stem}_transparent_{size}.png")
        asset = ASSETS / f"{stem}_128.png"
        if asset.exists():
            assert load_yaml(asset.with_suffix(".png.meta").read_text())["guid"] == guid(stem), asset
        meta = copy.deepcopy(template)
        meta["guid"] = guid(stem)
        importer = meta["TextureImporter"]
        importer["spriteMeshType"] = 0
        importer["spriteGenerateFallbackPhysicsShape"] = 0
        importer["maxTextureSize"] = 128
        importer["spriteSheet"]["spriteID"] = guid(stem + "/sprite")
        importer["spriteSheet"]["internalID"] = 21300000
        for platform in importer["platformSettings"]:
            platform["maxTextureSize"] = 128
            platform["textureCompression"] = 0
        asset.with_suffix(".png.meta").write_text(dump_yaml(meta))
        shutil.copy2(OUT / "ready" / f"{stem}_128.png", asset)
        x, y = 32 + (index % 2) * 312, 80 + (index // 2) * 330
        preview.paste(icon.resize((256, 256), NEAREST), (x + 12, y + 12))
        draw.text((x + 140, y + 294), item["name"], font=label_font, fill="#edf0f4", anchor="mt")
        data = load_yaml("\n".join((ROOT / item["dataAsset"]).read_text().splitlines()[3:]))["MonoBehaviour"]
        assert data["equipmentId"] == item["id"]
        report["liveEquipmentReferencesUseThisSet"] &= data["icon"]["guid"] == meta["guid"]
        report["items"].append({
            "id": item["id"], "name": data["equipmentName"], "equipmentTier": 1,
            "dataAsset": item["dataAsset"],
            "existingRarity": data["grade"], "existingMinStage": data["minStage"],
            "asset": str(asset.relative_to(ROOT)), "guid": meta["guid"],
            "spriteFileId": 21300000, "logicalSize": [64, 64], "textureSize": [128, 128],
            "bounds": list(pixels.getbbox()), "sha256": digest(asset),
        })
        enlarged = np.asarray(Image.open(asset))
        assert np.array_equal(enlarged, np.repeat(np.repeat(np.asarray(icon), 2, 0), 2, 1))
        box = pixels.getbbox()
        assert min(box[0], box[1], 64 - box[2], 64 - box[3]) >= 8
        assert set(pixels.getchannel("A").get_flattened_data()) == {0, 255}
        assert importer["textureType"] == 8 and importer["spriteMode"] == 1
        assert importer["textureSettings"]["filterMode"] == 0
        assert importer["mipmaps"]["enableMipMap"] == 0
    preview.save(OUT / "tier01-equipment-preview.png")
    assert all(digest(ROOT / path) == sha for path, sha in before.items())
    report["checks"] = {"itemCount": 4, "minimumPaddingPixels": 8, "sharedForegroundPaletteColors": 48, "integerUpscaleVerified": True, "importSettingsVerified": True, "packagingDidNotModifyEquipmentData": True}
    write_json(OUT / "manifest.json", report)
    print(json.dumps(report["checks"]))


if __name__ == "__main__":
    main()
