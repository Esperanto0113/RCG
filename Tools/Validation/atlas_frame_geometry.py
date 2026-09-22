"""Read alpha components into tight Sprite mesh quads; never alter atlas pixels."""
from collections import deque


def frame_geometry(alpha, row_cuts):
    width, height = alpha.size
    pixels = alpha.tobytes()
    result = []
    visited = bytearray(width*height)
    all_owned = [set() for _ in range(16)]
    for start in range(len(visited)):
        if visited[start] or pixels[start] <= 32:
            continue
        visited[start] = 1
        queue = deque([start])
        component = []
        sum_x = sum_y = 0
        while queue:
            current = queue.popleft()
            component.append(current)
            x, y = current % width, current // width
            sum_x += x; sum_y += y
            for yy in range(max(0,y-1),min(height,y+2)):
                for xx in range(max(0,x-1),min(width,x+2)):
                    neighbor = yy*width+xx
                    if not visited[neighbor] and pixels[neighbor] > 32:
                        visited[neighbor] = 1
                        queue.append(neighbor)
        if len(component) < 3:
            continue
        column = min(3, int((sum_x/len(component)) / (width/4)))
        row = min(3, int((sum_y/len(component)) / (height/4)))
        for pixel in component:
            x, y = pixel % width, pixel // width
            all_owned[row*4+column].add((x//2, y//2))
    for row in range(4):
        owned = all_owned[row*4:row*4+4]
        for column, tiles in enumerate(owned):
            if row == 3 and column == 3:
                result.append(None)
                continue
            if not tiles:
                raise ValueError(f'No isolated sprite in row {row}, column {column}')
            left=min(x for x,y in tiles)*2
            right=min(width,(max(x for x,y in tiles)+1)*2)
            first=min(y for x,y in tiles)*2
            last=min(height,(max(y for x,y in tiles)+1)*2)
            if right-left > width*.45:
                raise ValueError(f'Adjacent characters joined in row {row}, column {column}')
            lines={}
            for x,y in tiles:
                lines.setdefault(y,[]).append(x)
            rectangles=[]
            active={}
            previous_y=None
            for y, xs in sorted(lines.items()):
                xs.sort(); runs=[]; begin=end=xs[0]
                for x in xs[1:]:
                    if x == end+1: end=x
                    else: runs.append((begin,end+1)); begin=end=x
                runs.append((begin,end+1))
                if previous_y is None or y != previous_y+1: active={}
                next_active={}
                for begin,end in runs:
                    pair=(begin,end)
                    if pair in active:
                        index=active[pair]; rectangles[index][3]+=2
                    else:
                        index=len(rectangles); rectangles.append([begin*2,y*2,(end-begin)*2,2])
                    next_active[pair]=index
                active=next_active;previous_y=y
            quads=[]
            for x,y,w,h in rectangles:
                w=min(w,width-x);h=min(h,height-y)
                quads.extend([x-left,last-y-h,w,h])
            if len(quads)>60000:
                raise ValueError('Sprite mesh exceeds 16-bit vertex limit')
            result.append(dict(x=left,y=height-last,width=right-left,height=last-first,
                pivotX=((column+.5)*width/4-left)/(right-left),pivotY=0,
                meshQuads=quads,sourceTop=first,sourceBottom=last))
    for row in range(4):
        baseline=max(f['sourceBottom'] for f in result[row*4:row*4+4] if f)
        for f in result[row*4:row*4+4]:
            if f:
                f['pivotY']=(f['sourceBottom']-baseline)/f['height']
                f.pop('sourceTop');f.pop('sourceBottom')
    return result
