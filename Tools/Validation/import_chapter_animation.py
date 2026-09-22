"""Inspect atlas pixels, copy the unchanged PNG, and author Unity frame rectangles."""
from pathlib import Path
from PIL import Image
import fcntl, hashlib, json, shutil, sys
from atlas_frame_geometry import frame_geometry

root = Path(__file__).resolve().parents[2]
key, source = sys.argv[1:]
source = Path(source)
with Image.open(source) as image:
    if 'A' not in image.getbands():
        raise ValueError('Atlas has no real alpha channel')
    alpha = image.getchannel('A')
    width, height = image.size
    if alpha.histogram()[0] / (width * height) < .1:
        raise ValueError('Atlas has insufficient transparent background')
    xs, ys = [0] * width, [0] * height
    for index, value in enumerate(alpha.getdata()):
        if value > 32:
            xs[index % width] += 1
            ys[index // width] += 1

    def cuts(projection, radius_fraction=32):
        size = len(projection)
        result = [0]
        for index in range(1, 4):
            target = round(size * index / 4)
            radius = round(size / radius_fraction)
            result.append(min(range(target-radius, target+radius+1), key=lambda x: (projection[x], abs(x-target))))
        return result + [size]

    xcuts, ycuts = cuts(xs), cuts(ys)
    frames, bounds, hashes, row_cuts, row_seams = [], [], [], [], []
    for row in range(4):
        row_projection = [0] * width
        for yy in range(ycuts[row], ycuts[row+1]):
            for xx in range(width):
                if alpha.getpixel((xx, yy)) > 32:
                    row_projection[xx] += 1
        row_x = cuts(row_projection, 16)
        row_cuts.append(row_x)
        row_seams.append([row_projection[x] for x in row_x[1:-1]])
        for column in range(4):
            box = (row_x[column], ycuts[row], row_x[column+1], ycuts[row+1])
            cell_alpha = alpha.crop(box)
            bounds.append(cell_alpha.point(lambda value: 255 if value > 32 else 0).getbbox())
            hashes.append(hashlib.sha256(image.crop(box).tobytes()).hexdigest())
            frames.append(dict(x=box[0], y=height-box[3], width=box[2]-box[0], height=box[3]-box[1], pivotX=((column+.5)*width/4-box[0])/(box[2]-box[0]), pivotY=0))
    if any(bounds[i] is None for i in range(15)):
        raise ValueError('Missing a required visible animation pose')
    if len(set(hashes[:4])) < 3 or len(set(hashes[4:8])) < 3:
        raise ValueError('Idle/attack need distinct frame content')
    # The authored baseline remains fixed within each clip; airborne/recoil poses retain their motion.
    for row in range(4):
        baseline = max(bounds[i][3] for i in range(row*4, row*4+4) if bounds[i])
        for index in range(row*4, row*4+4):
            frames[index]['pivotY'] = (frames[index]['height'] - baseline) / frames[index]['height']
    # Generated alpha can contain invisible 1/255 speckles in the empty cell.
    # Select an actually transparent source texel for the terminal frame; never edit the PNG.
    empty = next((x, y) for y in range(ycuts[3], height) for x in range(row_cuts[3][3], width) if alpha.getpixel((x, y)) == 0)
    frames[15] = dict(x=empty[0], y=height-empty[1]-1, width=1, height=1, pivotX=.5, pivotY=0)
    geometry = frame_geometry(alpha, ycuts)
    geometry[15] = frames[15]
    frames = geometry
    data = {'geometryVersion': 2, 'referenceHeight': bounds[0][3]-bounds[0][1], 'frames': frames}
    for row, (name, duration, starts) in enumerate([
        ('idle', .96, [0, .24, .48, .72]),
        ('attack', .68, [0, .12, .24, .44]),
        ('hit', .12, [0, .03, .06, .09]),
        ('death', .24, [0, .06, .12, .18]),
    ]):
        data[name] = {'duration': duration, 'frames': list(range(row*4, row*4+4)), 'starts': starts}
    inspection = {'size': [width, height], 'xCuts': xcuts, 'yCuts': ycuts,
                  'rowXCuts': row_cuts, 'rowSeamInk': row_seams,
                  'seamInk': {'x': [xs[x] for x in xcuts[1:-1]], 'y': [ys[y] for y in ycuts[1:-1]]},
                  'bounds': bounds, 'frameHashes': hashes,
                  'meshQuads': [len(f.get('meshQuads', []))//4 for f in frames]}

destination = root/'Assets/_Project/Resources/ChapterArt/Animations'
destination.mkdir(parents=True, exist_ok=True)
texture = destination/(key+'_sheet.png')
shutil.copy2(source, texture)
(destination/(key+'.json')).write_text(json.dumps(data, indent=2))
manifest = root/'Docs/Design/chapter-original-art/animation-manifest.json'
with manifest.open('r+') as file:
    fcntl.flock(file, fcntl.LOCK_EX)
    document = json.load(file)
    job = next(job for job in document['jobs'] if job['id'] == key)
    job.update(status='generated', source=str(source), inspection=inspection)
    document['completedSheets'] = sum(job['status']=='generated' for job in document['jobs'])
    document['status'] = 'in_progress'
    document['layout'] = {'columns':4, 'rows':4, 'note':'Alpha components determine tight sprite geometry and per-frame bounds; PNG pixels remain unchanged.'}
    document['clips'] = {name: data[name] for name in ('idle','attack','hit','death')}
    file.seek(0); json.dump(document,file,ensure_ascii=False,indent=2); file.truncate()
print(json.dumps({'id':key,'frames':16,'inspection':inspection},ensure_ascii=False))
