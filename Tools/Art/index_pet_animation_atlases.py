#!/usr/bin/env python3
"""Index transparent authored poses without altering or resampling any artwork.
Requires Pillow and numpy. Run from any directory; emits Unity-readable sprite rectangles.
"""
import json
from pathlib import Path
import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
DEST = ROOT / 'Assets/_Project/Resources/Pets/Animation'
SOURCE = ROOT / 'Docs/Design/pets/animation-source'
MOVEMENT = ROOT / 'Docs/Design/pets/animation-movement-source'
HOP_SOURCE = ROOT / 'Docs/Design/pets/animation-hop-source'
FAMILIES = ['duster', 'sponge', 'recycler', 'vacuum', 'soap']
COLUMNS = [13, 12, 12, 13, 12, 12, 13, 12, 13, 12]
HOP_LIFT = [0, 2, 8, 12, 9, 3, 0, 0]


def place_hop_loop(path, data, indices, scale):
    """Place one authored hop, with an exact copy of the first pose at the end.

    Preserve take-off -> apex -> landing order. Register the head before applying
    one low arc, so folded feet cannot accidentally lower the airborne body.
    All positioning is baked into the atlas by copying intact source pixels.
    """
    bodies, _, ownership, _ = data
    with Image.open(path) as source:
        rgba = np.asarray(source.convert('RGBA'), dtype=np.float32) / 255
    rgba[:, :, :3] *= rgba[:, :, 3, None]
    frames = []
    for index in indices:
        b = bodies[index]
        yy, xx = np.where(ownership == index)
        tx = xx + 96 - round((b[0]+b[2])/2)
        ty = yy + 168 - b[3]
        assert tx.min() >= 0 and tx.max() < 192 and ty.min() >= 0 and ty.max() < 192
        frame = np.zeros((192, 192, 4), dtype=np.float32)
        frame[ty, tx] = rgba[yy, xx]
        frames.append(frame)
    ys, xs = np.where(frames[0][:, :, 3] > .5)
    x0, x1 = int(xs.min()), round(xs.min() + (xs.max()-xs.min())*.6)
    y0, y1 = round(ys.min() + (ys.max()-ys.min())*.25), round(ys.min() + (ys.max()-ys.min())*.85)
    reference = frames[0][y0:y1, x0:x1]
    shifts = [(0, 0)]
    for frame in frames[1:]:
        candidates = []
        for dy in range(-14, 15):
            for dx in range(-12, 13):
                sample = frame[y0-dy:y1-dy, x0-dx:x1-dx]
                if sample.shape == reference.shape:
                    error = float(np.abs(reference-sample).mean()) + .00015*(dx*dx+dy*dy)
                    candidates.append((error, dx, dy))
        shifts.append(min(candidates)[1:])
    # The closing drawing and its placement are identical to the opening drawing.
    shifts[-1] = shifts[0]
    center = round(float(np.mean([dx for dx, _ in shifts])))
    shifts = [(dx-center, min(0, dy-round(HOP_LIFT[i]*scale))) for i, (dx, dy) in enumerate(shifts)]
    assert shifts[0] == shifts[-1] and indices[0] == indices[-1]
    registered = [np.roll(frame, shifts[i][::-1], axis=(0, 1)) for i, frame in enumerate(frames)]
    # Low-frequency silhouette/color ignores one-pixel texture noise in the score.
    def distances(sequence):
        small = [f.reshape(48, 4, 48, 4, 4).mean(axis=(1, 3)) for f in sequence]
        return np.array([[np.abs(a-b).sum() for b in small] for a in small])
    before, after = distances(frames), distances(registered)
    def edges(matrix, order):
        return [float(matrix[a, b]) for a, b in zip(order, order[1:]+order[:1])]
    order = list(range(8))
    assert np.array_equal(registered[0], registered[-1])
    return shifts, dict(sourceOrder=[0, 1, 2, 3, 4, 5, 6, 0], hopLift=HOP_LIFT,
        horizontalOffsets=[dx for dx, _ in shifts], verticalOffsets=[dy for _, dy in shifts],
        before=edges(before, order), after=edges(after, order))


def components(mask):
    h, w = mask.shape
    seen = np.zeros_like(mask)
    labels = np.zeros(mask.shape, dtype=np.int32)
    component_id = 0
    found = []
    for y, x in zip(*np.where(mask)):
        if seen[y, x]:
            continue
        component_id += 1
        stack = [(int(x), int(y))]
        seen[y, x] = True
        x0 = x1 = int(x)
        y0 = y1 = int(y)
        size = 0
        while stack:
            xx, yy = stack.pop()
            labels[yy, xx] = component_id
            size += 1
            x0, x1 = min(x0, xx), max(x1, xx)
            y0, y1 = min(y0, yy), max(y1, yy)
            for nx, ny in ((xx-1, yy), (xx+1, yy), (xx, yy-1), (xx, yy+1)):
                if 0 <= nx < w and 0 <= ny < h and mask[ny, nx] and not seen[ny, nx]:
                    seen[ny, nx] = True
                    stack.append((nx, ny))
        if size > 15:
            found.append([x0, y0, x1+1, y1+1, size, component_id])
    return found, labels


def gap(a, b):
    dx = max(a[0]-b[2], b[0]-a[2], 0)
    dy = max(a[1]-b[3], b[1]-a[3], 0)
    return dx*dx + dy*dy


def index_image(path, row_count, columns):
    with Image.open(path) as image:
        rgba = np.asarray(image.convert('RGBA'))
    if row_count == 10:
        return index_movement(rgba, path)
    h = rgba.shape[0]
    pieces, labels = components(rgba[:, :, 3] > 128)
    bodies = [b for b in pieces if b[4] > 1500]
    bounds = [b[:4] for b in bodies]
    owners = np.full(int(labels.max())+1, -1, dtype=np.int32)
    for index, body in enumerate(bodies): owners[body[5]] = index
    for piece in pieces:
        if piece[4] > 1500: continue
        nearest = min(range(len(bodies)), key=lambda i: gap(piece, bodies[i]))
        if gap(piece, bodies[nearest]) > 32**2: continue
        owners[piece[5]] = nearest
        b = bounds[nearest]
        b[:] = [min(b[0], piece[0]), min(b[1], piece[1]), max(b[2], piece[2]), max(b[3], piece[3])]
    rows = []
    for row in range(row_count):
        indices = sorted([i for i, b in enumerate(bodies) if row*h/row_count <= (b[1]+b[3])/2 < (row+1)*h/row_count], key=lambda i: bodies[i][0])
        assert len(indices) == columns, (str(path), row, len(indices), columns)
        rows.append(indices)
    return bodies, bounds, owners[labels], rows


def gutters(counts, cells):
    """Choose transparent gutters near the authored grid, not the character centers."""
    size = len(counts)
    occupied = np.flatnonzero(counts > counts.max() * .03)
    start, end = int(occupied[0]), int(occupied[-1]) + 1
    pitch = (end-start) / cells
    cuts = [0]
    for cell in range(1, cells):
        center, radius = round(start+pitch*cell), round(pitch*.28)
        candidates = range(center-radius, center+radius+1)
        cuts.append(min(candidates, key=lambda x: (counts[x], abs(x-center))))
    return cuts + [size]


def index_movement(rgba, path, row_count=10, columns=8):
    # A few authored tails touch the next sprite by one outline pixel. Separate
    # cells at their narrowest gutter before component labelling, retaining both
    # sides' pixels rather than treating two characters as one component.
    mask = rgba[:, :, 3] > 128
    ys = gutters(mask.sum(axis=1), row_count)
    bodies, bounds, rows = [], [], []
    ownership = np.full(mask.shape, -1, dtype=np.int32)
    for row, (y0, y1) in enumerate(zip(ys, ys[1:])):
        xs = gutters(mask[y0:y1].sum(axis=0), columns)
        indices = []
        for x0, x1 in zip(xs, xs[1:]):
            pieces, labels = components(mask[y0:y1, x0:x1])
            assert pieces, (path, row, x0)
            body = max(pieces, key=lambda p: p[4])
            assert body[4] > 1500, (path, row, x0, body)
            index = len(bodies)
            kept = [p for p in pieces if p == body or gap(p, body) <= 32**2]
            b = [min(p[0] for p in kept), min(p[1] for p in kept), max(p[2] for p in kept), max(p[3] for p in kept)]
            ownership[y0:y1, x0:x1][np.isin(labels, [p[5] for p in kept])] = index
            bodies.append([body[0]+x0, body[1]+y0, body[2]+x0, body[3]+y0, body[4], index])
            bounds.append([b[0]+x0, b[1]+y0, b[2]+x0, b[3]+y0])
            indices.append(index)
        rows.append(indices)
    return bodies, bounds, ownership, rows


def index_hops(rgba, path):
    # In the hop source, all characters in an airborne column sit higher. Cut
    # columns first, then find each column's row gutters independently so a high
    # rabbit ear cannot be mistaken for part of the dragon in the row above.
    bodies, bounds, ownership, columns = index_movement(rgba.transpose(1, 0, 2), path, 8, 5)
    def untranspose(b):
        return [b[1], b[0], b[3], b[2], *b[4:]]
    rows = [[columns[column][row] for column in range(8)] for row in range(5)]
    return [untranspose(b) for b in bodies], [untranspose(b) for b in bounds], ownership.T, rows


def main():
    pets = []
    packing = []
    loop_report = {}
    for tier, count in enumerate(COLUMNS):
        idle_path = SOURCE / f'tier-{tier}.png'
        movement_path = MOVEMENT / f'tier-{tier}.png'
        idle = index_image(idle_path, 5, count)
        movement = index_image(movement_path, 10, 8)
        hop_path = HOP_SOURCE / f'tier-{tier}.png'
        with Image.open(hop_path) as image:
            hop = index_hops(np.asarray(image.convert('RGBA')), hop_path)
        for row, family in enumerate(FAMILIES):
            idle_indices = idle[3][row][:4]
            selected_movement, selected_path = movement, movement_path
            if tier == 9 and family == 'sponge':
                selected_path = MOVEMENT / 'sponge-9.png'
                with Image.open(selected_path) as image:
                    selected_movement = index_movement(np.asarray(image.convert('RGBA')), selected_path, 4, 4)
                walk_indices = selected_movement[3][0] + selected_movement[3][1]
                run_indices = selected_movement[3][2] + selected_movement[3][3]
            else:
                walk_indices = movement[3][row]
                run_indices = movement[3][row+5]
            idle_height = np.mean([idle[0][i][3]-idle[0][i][1] for i in idle_indices])
            walk_height = np.mean([selected_movement[0][i][3]-selected_movement[0][i][1] for i in walk_indices])
            # Every gait uses a fixed pixel density across its frames.
            movement_scale = float(walk_height / idle_height)
            old_run_height = np.mean([selected_movement[0][i][3]-selected_movement[0][i][1] for i in run_indices])
            hop_indices = hop[3][row][:7] + hop[3][row][:1]
            hop_height = np.mean([hop[0][i][3]-hop[0][i][1] for i in hop_indices])
            hop_scale = float(hop_height / old_run_height * movement_scale)
            shifts, report = place_hop_loop(hop_path, hop, hop_indices, hop_scale)
            loop_report[f'{family}_{tier}'] = report
            selected = ([(idle, idle_path, i) for i in idle_indices]
                + [(selected_movement, selected_path, i) for i in walk_indices]
                + [(hop, hop_path, i) for i in hop_indices])
            poses = []
            for frame, (data, path, index) in enumerate(selected):
                bodies, bounds, ownership, _ = data
                body, b = bodies[index], bounds[index]
                spans = []
                for yy in range(b[1], b[3]):
                    xs = np.where(ownership[yy] == index)[0]
                    if not len(xs): continue
                    starts = np.r_[0, np.where(np.diff(xs)>1)[0]+1]
                    ends = np.r_[starts[1:]-1, len(xs)-1]
                    spans.extend([[int(xs[a]), yy, int(xs[z]-xs[a]+1)] for a,z in zip(starts,ends)])
                # Mechanical pixel copy into padded cells, no resizing or deformation.
                dx = frame*192 + 96 - round((body[0]+body[2])/2)
                dy = row*192 + 168 - body[3]
                if frame >= 12:
                    dx += shifts[frame-12][0]
                    dy += shifts[frame-12][1]
                packing.append(dict(tier=tier, source=str(path.relative_to(ROOT)), frame=frame, row=row, dx=dx, dy=dy, spans=spans))
                poses.append(dict(x=frame*192, y=(4-row)*192, width=192, height=192,
                    pivotX=.5, pivotY=24/192, bodyHeight=body[3]-body[1],
                    pixelScale=1 if frame < 4 else movement_scale if frame < 12 else hop_scale))
            pets.append(dict(id=f'{family}_{tier}', atlasWidth=3840, atlasHeight=960, poses=poses))
        print(f'tier {tier}: indexed {5*20} complete poses', flush=True)
    (ROOT / 'output/validation/pets').mkdir(parents=True, exist_ok=True)
    (ROOT / 'output/validation/pets/packing.json').write_text(json.dumps(dict(frames=packing)))
    (ROOT / 'output/validation/pets/run-loop-report.json').write_text(json.dumps(loop_report, indent=2)+'\n')
    (DEST / 'layout.json').write_text(json.dumps(dict(pets=pets), indent=2)+'\n')


if __name__ == '__main__':
    main()
