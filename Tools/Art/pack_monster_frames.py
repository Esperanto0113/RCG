"""Pack original drawings and image_gen in-betweens. No generated/warped poses.

Alpha components isolate extended arms without cutting on an arbitrary grid.
Only transparent trimming, uniform import-scale normalization and packing happen here.
"""
from pathlib import Path
import json
from PIL import Image
import numpy as np
import monster_components as ndimage

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / 'Docs/Design/monster-animation-source'
DEST = ROOT / 'Assets/_Project/Resources/Characters/Monsters/Animation'


def extract(path):
    source = Image.open(path)
    assert source.mode == 'RGBA', f'{path.name}: real transparent alpha required'
    pixels = np.array(source)
    assert (pixels[:, :, 3] == 0).mean() > .2, 'Background must be transparent'
    labels, count = ndimage.label(pixels[:, :, 3] > 40)
    sizes = np.bincount(labels.ravel())
    main_ids = sorted(range(1, count + 1), key=lambda i: sizes[i], reverse=True)[:18]
    main = [np.argwhere(labels == i) for i in main_ids]
    assert min(map(len, main)) > 1000, 'Missing body pose'
    main.sort(key=lambda p: p[:, 0].max())
    ordered = []
    for row in range(3):
        ordered.extend(sorted(main[row*6:row*6+6], key=lambda p: p[:, 1].mean()))
    buckets = [[p] for p in ordered]
    centers = [p.mean(axis=0) for p in ordered]
    for label in range(1, count + 1):
        if label in main_ids or sizes[label] < 5:
            continue
        part = np.argwhere(labels == label)
        cy, cx = part.mean(axis=0)
        row = min(2, int(cy / (source.height / 3)))
        index = min(range(row*6, row*6+6), key=lambda i: np.sum((centers[i] - [cy, cx])**2))
        buckets[index].append(part)
    result = []
    for i, parts in enumerate(buckets):
        points = np.concatenate(parts)
        yy, xx = points[:, 0], points[:, 1]
        x0, x1, y0, y1 = xx.min(), xx.max()+1, yy.min(), yy.max()+1
        tile = np.zeros((y1-y0, x1-x0, 4), dtype=np.uint8)
        tile[yy-y0, xx-x0] = pixels[yy, xx]
        core = ordered[i]
        foot = core[core[:, 0] >= core[:, 0].max()-12]
        anchor = (foot[:, 1].min() + foot[:, 1].max()) / 2 - x0
        if i >= 12:
            anchor = (x1-x0)/2
        result.append((Image.fromarray(tile), float(anchor / (x1-x0))))
    return result


def clip(indices, starts, duration):
    assert len(indices) == len(starts) and starts[0] == 0
    assert all(a < b for a, b in zip(starts, starts[1:])) and starts[-1] < duration
    return dict(frames=indices, starts=starts, duration=duration)


def pack(kind):
    original = extract(SOURCE / f'{kind}.png')
    between = extract(SOURCE / f'{kind}-inbetweens.png')
    # Match sheet import scale once; never normalize individual pose heights.
    ratio = original[0][0].height / between[0][0].height
    between = [(im.resize((round(im.width*ratio), round(im.height*ratio)), Image.Resampling.NEAREST), pivot)
               for im, pivot in between]
    # Match the generated sheet's RGB exposure at display time, without changing
    # source pixels. Idle poses provide a stable lighting reference for both sets.
    def mean_rgb(poses):
        pixels = [np.asarray(im) for im, _ in poses[:6]]
        rgb = np.concatenate([a[:, :, :3][a[:, :, 3] > 240] for a in pixels]) / 255.0
        linear = np.where(rgb <= .04045, rgb / 12.92, ((rgb + .055) / 1.055) ** 2.4)
        return linear.mean(axis=0)
    gain = mean_rgb(original) / mean_rgb(between)
    display_tints = {id(im): gain.tolist() for im, _ in between}
    drawings = [pose for pair in zip(original, between) for pose in pair]
    # Keep original pose order. Generated candidates remain in the atlas for
    # review but are quarantined from playback: some contain duplicate limbs.
    atlas = Image.new('RGBA', (2048, 2048))
    frames = []
    x = y = row_height = 0
    for im, pivot in drawings:
        if x + im.width + 4 > atlas.width:
            x = 0
            y += row_height + 8
            row_height = 0
        assert y + im.height + 4 <= atlas.height, 'Atlas overflow'
        atlas.paste(im, (x, y))
        frames.append(dict(x=x, y=atlas.height-y-im.height, width=im.width, height=im.height, pivotX=pivot,
                           tintR=display_tints.get(id(im), [1, 1, 1])[0],
                           tintG=display_tints.get(id(im), [1, 1, 1])[1],
                           tintB=display_tints.get(id(im), [1, 1, 1])[2]))
        row_height = max(row_height, im.height)
        x += im.width + 8
    attack_starts = ([0, .03, .09, .17, .24, .38, .54, .65]
                     if kind == 'boss' else [0, .035, .12, .24, .33, .44, .56, .65])
    manifest = dict(referenceHeight=original[0][0].height, frames=frames,
                    idle=clip(list(range(0, 12, 2)), [0, .38, .65, .74, 1.05, 1.38], 1.8),
                    attack=clip([0] + list(range(12, 24, 2)) + [0], attack_starts, .68),
                    death=clip(list(range(24, 36, 2)), [0, .12, .25, .40, .58, .76], 1.05))
    assert all(index % 2 == 0 for name in ('idle', 'attack', 'death')
               for index in manifest[name]['frames']), 'Unreviewed generated pose in playback'
    atlas.save(DEST / f'{kind}_sheet.png')
    (DEST / f'{kind}.json').write_text(json.dumps(manifest, indent=2)+'\n')
    print(f'{kind}: 18 approved drawings active; generated candidates excluded; reference {manifest["referenceHeight"]}')


if __name__ == '__main__':
    for kind in ('dust', 'grime', 'boss'):
        pack(kind)
