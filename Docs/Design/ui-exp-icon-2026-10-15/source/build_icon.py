"""EXP lettering in the existing native pixel icon system; review only."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
import hashlib, json

ROOT=Path(__file__).resolve().parents[1]
PROJECT=ROOT.parents[2]
P=dict(ink='#18251e',shadow='#465343',green='#76925b',sage='#aab78b',cream='#e5dcb5',light='#fff1c5')
GLYPHS={
 'E':['#######','#######','##.....','##.....','######.','######.','##.....','##.....','#######','#######'],
 'X':['##...##','##...##','.##.##.','.##.##.','..###..','..###..','.##.##.','.##.##.','##...##','##...##'],
 'P':['######.','#######','##...##','##...##','#######','######.','##.....','##.....','##.....','##.....']}

def build():
    live=PROJECT/'Assets/_Project/Resources/UI/PixelWorkshop'
    baseline={p:hashlib.sha256(p.read_bytes()).hexdigest() for p in live.iterdir() if p.is_file()}
    mask=Image.new('1',(32,32));md=ImageDraw.Draw(mask)
    for i,letter in enumerate('EXP'):
        for y,row in enumerate(GLYPHS[letter]):
            for x,v in enumerate(row):
                if v=='#':md.point((3+i*9+x,10+y),fill=1)
    im=Image.new('RGBA',(32,32))
    # A dark single-pixel edge makes the letters legible on paper and green UI.
    for dx,dy in ((-1,0),(1,0),(0,-1),(0,1),(0,0)):im.paste(P['ink'],(dx,dy),mask)
    d=ImageDraw.Draw(im)
    for i,letter in enumerate('EXP'):
        for y,row in enumerate(GLYPHS[letter]):
            for x,v in enumerate(row):
                if v=='#':d.point((3+i*9+x,10+y),fill=P['light'] if y<2 else P['cream'] if y<7 else P['sage'])
    im.save(ROOT/'px-exp.png')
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
    (ROOT/'px-exp.svg').write_text('\n'.join(svg+['</svg>']))
    (ROOT/'source/px-exp.pixels.json').write_text(json.dumps({'size':[32,32],'rows':rows}))
    font_path=PROJECT/'Assets/_Project/Resources/Fonts/NeoDunggeunmo.ttf'
    board=Image.new('RGB',(640,344),P['cream']);bd=ImageDraw.Draw(board)
    def text(x,y,s,size=20,c='ink'):bd.text((x,y),s,font=ImageFont.truetype(str(font_path),size),fill=P[c])
    text(32,22,'경험치  /  EXP 도트 아이콘',28)
    for x,dark in ((40,False),(340,True)):
        bd.rectangle((x,86,x+259,270),fill=P['shadow'] if dark else P['cream'],outline=P['ink'],width=2)
        large=im.resize((160,160),Image.Resampling.NEAREST);board.paste(large,(x+50,85),large)
        board.paste(im,(x+114,232),im)
    text(40,296,'투명 배경 · 32px 원본 · 게임 미적용',18,'shadow')
    board.save(ROOT/'preview.png')
    assert {v[3] for v in im.get_flattened_data()}=={0,255}
    assert all(hashlib.sha256(p.read_bytes()).hexdigest()==h for p,h in baseline.items())
    (ROOT/'review-state.json').write_text(json.dumps({'status':'pending_review','applied':False,'text':'EXP','size':[32,32],
        'palette':P,'file':'px-exp.png','sha256':hashlib.sha256((ROOT/'px-exp.png').read_bytes()).hexdigest()},ensure_ascii=False,indent=2))
    print('Created EXP PNG, SVG and preview outside Assets. Existing icons unchanged.')

if __name__=='__main__':build()
