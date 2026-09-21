"""Four-connected labeling for sprite alpha masks (NumPy only)."""
import numpy as np

def label(mask):
    height, width = mask.shape
    labels = np.zeros(mask.shape, dtype=np.int32)
    count = 0
    for y, x in zip(*np.nonzero(mask)):
        if labels[y, x]:
            continue
        count += 1
        labels[y, x] = count
        todo = [(int(y), int(x))]
        while todo:
            yy, xx = todo.pop()
            for ny, nx in ((yy-1,xx), (yy+1,xx), (yy,xx-1), (yy,xx+1)):
                if 0 <= ny < height and 0 <= nx < width and mask[ny,nx] and not labels[ny,nx]:
                    labels[ny,nx] = count
                    todo.append((ny,nx))
    return labels, count
