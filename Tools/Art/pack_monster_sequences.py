"""Prepare one coherent 36-pose sheet per monster (never interleave sheets).

Default writes review candidates only. --install publishes reviewed atlases.
Requires Pillow + NumPy. Background removal was explicitly authorized by user.
"""
from pathlib import Path
import argparse
import hashlib
import json
import numpy as np
from PIL import Image, ImageDraw
import monster_components

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / 'Docs/Design/monster-animation-source/v2'
RUNTIME = ROOT / 'Assets/_Project/Resources/Characters/Monsters/Animation'


def remove_background(source):
    pixels = np.array(Image.open(source).convert('RGBA'))
    if (pixels[:, :, 3] == 0).mean() > .20:
        return pixels
    rgb = pixels[:, :, :3].astype(float)
    neutral = (rgb.max(axis=2)-rgb.min(axis=2) < 35) & (rgb.min(axis=2) > 145)
    labels, count = monster_components.label(neutral)
    sizes = np.bincount(labels.ravel())
    assert count > 0, 'No neutral background found'
    exterior = np.unique(np.concatenate([labels[0], labels[-1], labels[:, 0], labels[:, -1],
                                         [sizes[1:].argmax()+1]]))
    exterior = exterior[exterior != 0]
    pixels[np.isin(labels, exterior)] = 0
    # Remove enclosed neutral background in lint loops, while protecting white
    # highlights connected to warm ivory eyes/claws. Preserve each whole region
    # that touches the ivory halo so highlight interiors are never punched out.
    enclosed = ((rgb.max(axis=2)-rgb.min(axis=2) < 12) &
                (rgb.min(axis=2) > 160) & (pixels[:, :, 3] > 0))
    ivory = (rgb[:, :, 0] > 210) & (rgb[:, :, 1] > 180) & (rgb[:, :, 0]-rgb[:, :, 2] > 12)
    padded = np.pad(ivory, 3)
    halo = np.zeros_like(ivory)
    for dy in range(7):
        for dx in range(7):
            halo |= padded[dy:dy+ivory.shape[0], dx:dx+ivory.shape[1]]
    holes, hole_count = monster_components.label(enclosed)
    protection = np.ones_like(enclosed)
    if source.name.startswith('dust'):
        # Dust has closed lint loops above and behind its face. Restrict the
        # ivory exception to face/hand territory; bright background inside
        # top/rear loops is not a highlight.
        protection[:] = False
        bodies, body_count = monster_components.label(pixels[:, :, 3] > 40)
        body_sizes = np.bincount(bodies.ravel())
        for label in sorted(range(1, body_count+1), key=lambda n: body_sizes[n], reverse=True)[:36]:
            yy, xx = np.nonzero(bodies == label)
            x0, x1, y0, y1 = xx.min(), xx.max()+1, yy.min(), yy.max()+1
            protection[y0+int((y1-y0)*.35):y1, x0:x0+int((x1-x0)*.78)] = True
    preserve = np.unique(holes[halo & enclosed & protection])
    pixels[enclosed & ~np.isin(holes, preserve)] = 0
    assert (pixels[:, :, 3] == 0).mean() > .20, 'Background extraction failed'
    return pixels


def extract(pixels):
    labels, count = monster_components.label(pixels[:, :, 3] > 40)
    sizes = np.bincount(labels.ravel())
    main_ids = sorted(range(1, count+1), key=lambda n: sizes[n], reverse=True)[:36]
    assert len(main_ids) == 36 and min(sizes[main_ids]) > 300, 'Missing full poses'
    main = [np.argwhere(labels == n) for n in main_ids]
    main.sort(key=lambda p: p[:, 0].max())
    ordered = []
    for row in range(6):
        ordered.extend(sorted(main[row*6:row*6+6], key=lambda p: p[:, 1].mean()))
    centers = np.array([p.mean(axis=0) for p in ordered])
    buckets = [[p] for p in ordered]
    for n in range(1, count+1):
        if n in main_ids or sizes[n] < 5:
            continue
        part = np.argwhere(labels == n)
        center = part.mean(axis=0)
        nearest = int(np.argmin(((centers-center)**2).sum(axis=1)))
        buckets[nearest].append(part)
    poses = []
    for index, parts in enumerate(buckets):
        p = np.concatenate(parts)
        yy, xx = p[:, 0], p[:, 1]
        y0, x0, y1, x1 = yy.min(), xx.min(), yy.max()+1, xx.max()+1
        assert x1-x0 < pixels.shape[1] / 4 and y1-y0 < pixels.shape[0] / 4, 'Cross-cell contamination'
        tile = np.zeros((y1-y0, x1-x0, 4), dtype=np.uint8)
        tile[yy-y0, xx-x0] = pixels[yy, xx]
        core = ordered[index]
        foot = core[core[:, 0] >= core[:, 0].max()-6]
        anchor = (foot[:, 1].min()+foot[:, 1].max()) / 2 - x0
        if index >= 24:
            anchor = (x1-x0)/2
        poses.append((Image.fromarray(tile), float(anchor/(x1-x0))))
    return poses


def clip(frames, starts, duration):
    assert len(frames) == len(starts) and starts[0] == 0
    assert all(a < b for a, b in zip(starts, starts[1:])) and starts[-1] < duration
    return dict(frames=frames, starts=starts, duration=duration)


def pack(kind, install=False):
    source = SOURCE / f'{kind}-generated.png'
    pixels = remove_background(source)
    Image.fromarray(pixels).save(SOURCE / f'{kind}-transparent.png')
    poses = extract(pixels)
    atlas = Image.new('RGBA', (2048, 2048))
    frames = []
    x = y = row_height = 0
    for index, (tile, pivot) in enumerate(poses):
        if x + tile.width + 8 > atlas.width:
            x = 0
            y += row_height + 8
            row_height = 0
        assert y + tile.height + 8 <= atlas.height, 'Atlas overflow'
        atlas.paste(tile, (x, y))
        frames.append(dict(x=x, y=atlas.height-y-tile.height, width=tile.width,
                           height=tile.height, pivotX=pivot, tintR=1, tintG=1, tintB=1))
        x += tile.width + 8
        row_height = max(row_height, tile.height)
    manifest = dict(version=2, referenceHeight=poses[0][0].height,
                    sourceSha256=hashlib.sha256(source.read_bytes()).hexdigest(), frames=frames,
                    idle=clip(list(range(12)), [round(i*.15, 4) for i in range(12)], 1.8),
                    attack=clip([0]+list(range(12, 24))+[0],
                                [0, .02, .06, .10, .145, .19, .24, .30, .36, .42, .49, .56, .62, .66], .68),
                    death=clip(list(range(24, 36)),
                               [0, .06, .12, .20, .28, .36, .44, .52, .61, .70, .79, .88], 1.05))
    unique = [len(set(hashlib.sha256(im.tobytes()).hexdigest() for im, _ in poses[n:n+12]))
              for n in (0, 12, 24)]
    assert min(unique) == 12, f'Duplicate drawings in {kind}: {unique}'
    output = RUNTIME if install else SOURCE / 'packed' 
    output.mkdir(exist_ok=True)
    atlas.save(output / f'{kind}_sheet.png')
    (output / f'{kind}.json').write_text(json.dumps(manifest, indent=2)+'\n')
    # Ground-aligned inspection sheet at native resolution; no synthesized poses.
    review = Image.new('RGBA', (1800, 1800), (39, 43, 52, 255))
    draw = ImageDraw.Draw(review)
    for i, (tile, pivot) in enumerate(poses):
        col, row = i%6, i//6
        floor = row*300 + 266
        root = col*300 + 160
        review.alpha_composite(tile, (round(root-tile.width*pivot), floor-tile.height))
        draw.line((col*300+8, floor, col*300+292, floor), fill=(85, 95, 105, 255))
        label = ('idle' if i<12 else 'attack' if i<24 else 'death') + f' {i%12+1:02}'
        draw.text((col*300+8, row*300+280), label, fill='white')
    review.save(SOURCE / f'{kind}-review.png')
    unique = [len(set(hashlib.sha256(im.tobytes()).hexdigest() for im, _ in poses[n:n+12]))
              for n in (0, 12, 24)]
    summary = dict(kind=kind, frames=36, uniquePerClip=unique,
                   heights=[im.height for im, _ in poses], widths=[im.width for im, _ in poses],
                   installed=install)
    (SOURCE/f'{kind}-checks.json').write_text(json.dumps(summary, indent=2)+'\n')
    print(json.dumps(summary))


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--kind', choices=['dust','grime','boss'])
    parser.add_argument('--install', action='store_true')
    args = parser.parse_args()
    for kind in [args.kind] if args.kind else ('dust','grime','boss'):
        pack(kind, args.install)
