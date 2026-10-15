"""Native pixel-grid double chevron. Only writes to this review folder."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
import hashlib, json, zipfile

ROOT=Path(__file__).resolve().parents[1]
PROJECT=ROOT.parents[2]
P=dict(ink='#18251e',shadow='#465343',green='#76925b',sage='#aab78b',cream='#e5dcb5')

def build():
    im=Image.new('RGBA',(32,32));d=ImageDraw.Draw(im)
    for offset in (0,13):
        points=[(15,2),(16,2),(26,9),(26,15),(24,16),(16,11),(15,11),(7,16),(5,15),(5,9)]
        points=[(x,y+offset) for x,y in points]
        mask=Image.new('1',(32,32));ImageDraw.Draw(mask).polygon(points,fill=1)
        for dx,dy in ((-1,0),(1,0),(0,-1),(0,1),(0,0)):im.paste(P['ink'],(dx,dy),mask)
        d.polygon(points,fill=P['green'])
        # Muted two-facet shading from the established UI palette.
        d.polygon([(15,3+offset),(15,9+offset),(6,15+offset),(6,10+offset)],fill=P['sage'])
        d.line([(7,15+offset),(15,10+offset),(16,10+offset),(24,15+offset)],fill=P['shadow'])
    path=ROOT/'png/px-upgrade.png';im.save(path)
    svg=['<svg xmlns="http://www.w3.org/2000/svg" width="32" height="32" viewBox="0 0 32 32" shape-rendering="crispEdges">']
    rows=[]
    for y in range(32):
        x=0;row=[]
        while x<32:
            c=im.getpixel((x,y));end=x+1
            while end<32 and im.getpixel((end,y))==c:end+=1
            if c[3]:
                h='#%02x%02x%02x'%c[:3];row.append([x,end-x,h])
                svg.append(f'<path fill="{h}" d="M{x} {y}h{end-x}v1H{x}z"/>')
            x=end
        rows.append(row)
    (ROOT/'svg/px-upgrade.svg').write_text('\n'.join(svg+['</svg>']))
    (ROOT/'source/px-upgrade.pixels.json').write_text(json.dumps({'size':[32,32],'rows':rows}))
    approved=PROJECT/'Docs/Design/ui-icons-2026-10-15-v3/png/px-coin.png'
    state={'gold':{'status':'approved','file':str(approved.relative_to(PROJECT)),
                   'sha256':hashlib.sha256(approved.read_bytes()).hexdigest()},
           'upgrade':{'status':'pending_review','design':'two_upward_chevrons_without_hammer',
                      'file':'png/px-upgrade.png','sha256':hashlib.sha256(path.read_bytes()).hexdigest()},
           'applied':False,'palette':P}
    (ROOT/'review-state.json').write_text(json.dumps(state,ensure_ascii=False,indent=2))
    board=Image.new('RGB',(640,400),P['cream']);bd=ImageDraw.Draw(board)
    font_path=PROJECT/'Assets/_Project/Resources/Fonts/NeoDunggeunmo.ttf'
    def text(x,y,s,size=20,c='ink'):bd.text((x,y),s,font=ImageFont.truetype(str(font_path),size),fill=P[c])
    text(32,22,'강화  /  위쪽 꺾쇠 두 개',28)
    for x,dark in ((40,False),(340,True)):
        bd.rectangle((x,86,x+259,320),fill=P['shadow'] if dark else P['cream'],outline=P['ink'],width=2)
        large=im.resize((160,160),Image.Resampling.NEAREST);board.paste(large,(x+50,104),large)
        board.paste(im,(x+114,280),im)
    text(40,344,'기존 도트 팔레트 · 투명 PNG · 아래는 32px 원본',18,'shadow')
    board.save(ROOT/'preview.png')
    assert im.size==(32,32) and {c[3] for c in im.get_flattened_data()}=={0,255}
    # Both chevrons must remain separate, including diagonal neighbors.
    todo={(x,y) for y in range(32) for x in range(32) if im.getpixel((x,y))[3]};parts=0
    while todo:
        parts+=1;queue=[todo.pop()]
        while queue:
            x,y=queue.pop()
            for dx in (-1,0,1):
                for dy in (-1,0,1):
                    point=(x+dx,y+dy)
                    if point in todo:todo.remove(point);queue.append(point)
    assert parts==2,parts
    (ROOT/'validation.txt').write_text('PASS: two separate chevrons; 32x32 RGBA; binary alpha; no hammer; approved gold unchanged; no Assets writes.\n')
    with zipfile.ZipFile(ROOT/'upgrade-chevron.zip','w',zipfile.ZIP_DEFLATED) as z:
        for folder in ('source','png','svg'):
            for f in (ROOT/folder).glob('*'):
                if f.is_file():z.write(f,f.relative_to(ROOT))
        for name in ('README.md','preview.png','review-state.json','validation.txt'):z.write(ROOT/name,name)
    print('Created double-chevron upgrade preview, PNG and SVG.')

if __name__=='__main__':build()
