"""Remove generated neutral backgrounds, explicitly authorized by the user.

Flood-fill only light neutral pixels connected to the exterior. Enclosed eyes
and highlights remain intact. The source generation is preserved alongside it.
"""
from pathlib import Path
import numpy as np
import monster_components as ndimage
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / 'Docs/Design/monster-animation-source'
for kind in ('dust', 'grime', 'boss'):
    source = SOURCE / f'{kind}-inbetweens-generated.png'
    pixels = np.array(Image.open(source).convert('RGBA'))
    rgb = pixels[:, :, :3].astype(float)
    neutral = (rgb.max(axis=2) - rgb.min(axis=2) < 35) & (rgb.min(axis=2) > 145)
    labels, count = ndimage.label(neutral)
    sizes = np.bincount(labels.ravel())
    # The exterior is the largest light-neutral component; small enclosed white
    # highlights are not part of it. Border-connected islands are background too.
    exterior = np.unique(np.concatenate([labels[0], labels[-1], labels[:,0], labels[:,-1], [sizes[1:].argmax()+1]]))
    exterior = exterior[exterior != 0]
    remove = np.isin(labels, exterior)
    pixels[remove] = 0
    Image.fromarray(pixels).save(SOURCE / f'{kind}-inbetweens.png')
    print(kind, 'transparent exterior:', round(remove.mean()*100, 1), '%')
