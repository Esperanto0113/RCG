"""Package tiers 6-10 without modifying existing art or gameplay data."""
import copy
import importlib.util
import json
import shutil
import uuid
import zipfile
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

OUT = Path(__file__).resolve().parent
ROOT = OUT.parents[2]
ART = ROOT / 'Assets/_Project/Art/Equipment/Icons/Generated'
spec = importlib.util.spec_from_file_location('previous', OUT.parent / 'tier02-05-pixel-v1/package_icons.py')
base = importlib.util.module_from_spec(spec)
spec.loader.exec_module(base)
CONFIG = json.loads((OUT / 'prompts.json').read_text())
NEAREST = Image.Resampling.NEAREST


def guid(key):
    return uuid.uuid5(uuid.NAMESPACE_URL, 'rcg/equipment/tier06-10-pixel-v1/' + key).hex


def cutout(path):
    data = np.asarray(Image.open(path).convert('RGBA'))
    rgb = data[:, :, :3]
    key = np.median(rgb[:64, :64], axis=(0, 1)).astype(int)
    mask = data[:, :, 3] >= 128 if data[:, :, 3].min() < 128 else np.max(np.abs(rgb.astype(int) - key), axis=2) > 22
    ys, xs = np.where(mask)
    assert len(xs) > 1000 and xs.min() > 32 and ys.min() > 32, path
    image = Image.fromarray(np.dstack((rgb, (mask * 255).astype(np.uint8))))
    image = image.crop((xs.min(), ys.min(), xs.max() + 1, ys.max() + 1))
    size = tuple(max(1, round(v * 48 / max(image.size))) for v in image.size)
    result = Image.new('RGBA', (64, 64))
    result.paste(image.resize(size, NEAREST), ((64 - size[0]) // 2, (64 - size[1]) // 2))
    return result


def backdrop(item):
    if item['tier'] != 10:
        return Image.new('RGBA', (64, 64), item['background'])
    colors = [tuple(bytes.fromhex(c[1:])) + (255,) for c in CONFIG['rainbowColors']]
    yy, xx = np.indices((64, 64))
    bands = np.minimum(6, (xx + yy) * 7 // 127)
    return Image.fromarray(np.asarray(colors, dtype=np.uint8)[bands])


def main():
    protected_dirs = [*(ART / f'Tier{i:02d}PixelV1' for i in range(1, 6)), ROOT / 'Assets/_Project/Data/Equipment', ROOT / 'Assets/_Project/Scripts/Equipment']
    protected = {str(p.relative_to(ROOT)): base.sha(p) for d in protected_dirs for p in d.rglob('*') if p.is_file()}
    for directory in ('source', 'ready', 'cutouts', 'previews'):
        (OUT / directory).mkdir(exist_ok=True)
    items = CONFIG['items']
    assert len(items) == 20 and all(i['source'] for i in items)
    sources = []
    for item in items:
        path = OUT / 'source' / f"{item['id']}_tier{item['tier']:02d}_source.png"
        if not path.exists():
            shutil.copy2(item['source'], path)
        sources.append(path)
    prepared = [cutout(path) for path in sources]
    colors = np.concatenate([np.asarray(im)[np.asarray(im)[:, :, 3] > 0, :3] for im in prepared])
    palette = Image.fromarray(colors.reshape(1, -1, 3)).quantize(colors=96, dither=Image.Dither.NONE)
    template = base.yaml_load((ART / 'Tier01PixelV1/tool_old_broom_tier01_128.png.meta').read_text())
    manifest = {'tool': CONFIG['tool'], 'artworkOnly': True, 'highestTier': 10, 'tiers': CONFIG['tiers'], 'items': []}
    icons = []
    for tier in CONFIG['tiers']:
        folder = ART / f"Tier{tier['tier']:02d}PixelV1"
        folder.mkdir(exist_ok=True)
        meta = {'fileFormatVersion': 2, 'guid': guid(folder.name), 'folderAsset': 'yes', 'DefaultImporter': {'externalObjects': {}, 'userData': '', 'assetBundleName': '', 'assetBundleVariant': ''}}
        folder.with_suffix('.meta').write_text(base.yaml_dump(meta).replace("folderAsset: 'yes'", 'folderAsset: yes'))
    for item, pixels, source in zip(items, prepared, sources):
        stem = f"{item['id']}_tier{item['tier']:02d}"
        alpha = pixels.getchannel('A')
        pixels = pixels.convert('RGB').quantize(palette=palette, dither=Image.Dither.NONE).convert('RGBA')
        pixels.putalpha(alpha)
        background = backdrop(item)
        icon = background.copy()
        icon.alpha_composite(pixels)
        for size in (64, 128):
            icon.resize((size, size), NEAREST).save(OUT / 'ready' / f'{stem}_{size}.png')
            pixels.resize((size, size), NEAREST).save(OUT / 'cutouts' / f'{stem}_transparent_{size}.png')
        path = ART / f"Tier{item['tier']:02d}PixelV1" / f'{stem}_128.png'
        meta = copy.deepcopy(template)
        meta['guid'] = guid(stem)
        meta['TextureImporter']['spriteSheet']['spriteID'] = guid(stem + '/sprite')
        path.with_suffix('.png.meta').write_text(base.yaml_dump(meta))
        shutil.copy2(OUT / 'ready' / f'{stem}_128.png', path)
        bounds = pixels.getbbox()
        assert min(bounds[0], bounds[1], 64 - bounds[2], 64 - bounds[3]) >= 8
        assert set(np.unique(np.asarray(alpha))) == {0, 255}
        assert np.array_equal(np.asarray(Image.open(path)), np.repeat(np.repeat(np.asarray(icon), 2, axis=0), 2, axis=1))
        empty = np.asarray(alpha) == 0
        assert np.array_equal(np.asarray(icon)[empty], np.asarray(background)[empty])
        if item['tier'] == 10:
            assert len(np.unique(np.asarray(background)[empty], axis=0)) == 7
        manifest['items'].append({'id': item['id'], 'name': item['name'], 'slot': item['slot'], 'artTier': item['tier'], 'background': item['background'], 'asset': str(path.relative_to(ROOT)), 'guid': meta['guid'], 'spriteFileId': 21300000, 'logicalSize': 64, 'textureSize': 128, 'sha256': base.sha(path), 'source': str(source.relative_to(OUT)), 'bounds': list(bounds)})
        icons.append(icon)
    preview = Image.new('RGB', (1088, 1424), '#20252b')
    draw = ImageDraw.Draw(preview)
    base.label(draw, (28, 26), 'Equipment / Tiers 6-10', max_width=1000, size=30, anchor='lt')
    for col, category in enumerate(('Cleaning Tool', 'Detergent', 'Gloves', 'Workwear')):
        base.label(draw, (240 + col * 232, 82), category, size=21)
    for row, tier in enumerate(CONFIG['tiers']):
        y = 124 + row * 242
        base.label(draw, (88, y + 55), f"Tier {tier['tier']}", max_width=90, size=21)
        base.label(draw, (88, y + 89), tier['label'], max_width=90, size=19)
        atlas = Image.new('RGBA', (256, 64))
        for col in range(4):
            index = row * 4 + col
            x = 144 + col * 232
            preview.paste(icons[index].resize((192, 192), NEAREST), (x, y))
            base.label(draw, (x + 96, y + 204), items[index]['name'])
            atlas.paste(icons[index], (col * 64, 0))
        preview.crop((136, y, 1060, y + 232)).save(OUT / 'previews' / f"tier{tier['tier']:02d}-equipment.png")
        atlas.save(OUT / 'ready' / f"tier{tier['tier']:02d}_atlas_64.png")
    preview.save(OUT / 'equipment-tiers06-10-preview.png')
    previous = Image.open(OUT.parent / 'tier02-05-pixel-v1/equipment-tiers01-05-preview.png')
    overview = Image.new('RGB', (2176, 1424), '#20252b')
    overview.paste(previous, (0, 0))
    overview.paste(preview, (1088, 0))
    ImageDraw.Draw(overview).rectangle((0, 1340, 2175, 1423), fill='#20252b')
    overview.save(OUT / 'equipment-tiers01-10-preview.png')
    assert all(base.sha(ROOT / p) == value for p, value in protected.items())
    assert len({i['guid'] for i in manifest['items']}) == 20
    manifest['checks'] = {'newItems': 20, 'existingItemsRetained': 20, 'binaryTransparency': True, 'minimumPadding': 8, 'integerUpscale': True, 'exactTierBackgrounds': True, 'rainbowBands': 7, 'sharedForegroundPaletteColors': 96, 'protectedFilesUnchanged': len(protected)}
    base.json_save(OUT / 'manifest.json', manifest)
    base.json_save(OUT / 'protected-files.json', protected)
    base.json_save(OUT / 'progress.json', {'status': 'complete', 'completed': [i['id'] for i in items], 'pending': []})
    with zipfile.ZipFile(OUT / 'equipment-tiers06-10-pixel-v1.zip', 'w', zipfile.ZIP_DEFLATED) as archive:
        for directory in ('ready', 'cutouts', 'previews'):
            for file in sorted((OUT / directory).glob('*.png')):
                archive.write(file, str(file.relative_to(OUT)))
        for name in ('manifest.json', 'prompts.json', 'README.md', 'equipment-tiers06-10-preview.png', 'equipment-tiers01-10-preview.png', 'unity-import-validation.txt'):
            if (OUT / name).exists():
                archive.write(OUT / name, name)
    print(json.dumps(manifest['checks']))


if __name__ == '__main__':
    main()
