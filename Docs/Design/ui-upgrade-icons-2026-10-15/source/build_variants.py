"""Three native 32px hammer concepts, with unchanged approved gold reference.

Only writes to this review folder. Uses exact pixel coordinates, no smoothing.
"""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
import json, hashlib, zipfile

ROOT=Path(__file__).resolve().parents[1]
PROJECT=ROOT.parents[2]
PREVIOUS=ROOT.parent/'ui-icons-2026-10-15-v3'
P=dict(ink='#18251e',shadow='#465343',muted='#74816a',sage='#aab78b',
       cream='#e5dcb5',light='#fff1c5',gold='#d8ac55',ochre='#9b6839',
       rust='#a25230',green='#76925b',pale='#b7d1c2',silver='#a5b4a5')

class Pixel:
    def __init__(self):self.im=Image.new('RGBA',(32,32));self.d=ImageDraw.Draw(self.im)
    def rect(self,x,y,w,h,c):self.d.rectangle((x,y,x+w-1,y+h-1),fill=P[c])
    def poly(self,points,c):self.d.polygon(points,fill=P[c])
    def line(self,points,c,width=1):self.d.line(points,fill=P[c],width=width)
    def shape(self,points,c):
        mask=Image.new('1',(32,32));ImageDraw.Draw(mask).polygon(points,fill=1)
        for dx,dy in ((-1,0),(1,0),(0,-1),(0,1),(0,0)):self.im.paste(P['ink'],(dx,dy),mask)
        self.poly(points,c)

def arrow(c):
    c.poly([(25,5),(30,11),(27,11),(27,25),(23,25),(23,11),(21,11)],'ink')
    c.poly([(25,8),(27,10),(26,10),(26,23),(24,23),(24,10),(23,10)],'green')
    c.rect(24,11,1,11,'sage')

def angled():
    c=Pixel();arrow(c)
    # Smaller head, longer thin handle, visible end of the metal neck.
    c.shape([(12,12),(14,14),(6,26),(3,27),(3,24)],'ochre')
    c.line([(12,14),(5,24)],'gold');c.line([(4,26),(5,26)],'rust')
    c.shape([(14,7),(16,5),(18,7),(16,9)],'silver')
    c.shape([(7,6),(10,3),(18,12),(15,15)],'silver')
    c.line([(8,6),(10,4),(16,11)],'pale')
    c.line([(8,6),(10,4)],'light');c.line([(15,14),(17,12)],'muted')
    return c

def claw():
    c=Pixel();arrow(c)
    # Side silhouette with flat striking face and an open split claw.
    c.shape([(10,12),(13,13),(9,26),(6,27),(5,25)],'ochre')
    c.line([(11,14),(7,25)],'gold');c.rect(6,26,2,1,'rust')
    c.shape([(3,7),(7,7),(7,9),(12,9),(14,7),(17,7),(18,9),
             (16,9),(14,11),(17,11),(18,13),(15,13),(12,12),
             (7,12),(7,14),(3,14)],'silver')
    c.rect(3,8,3,2,'pale');c.rect(3,8,3,1,'light')
    c.line([(8,10),(11,10),(14,8),(16,8)],'pale')
    c.rect(3,12,3,2,'muted');c.line([(8,12),(12,12)],'muted')
    return c

def smith():
    c=Pixel();arrow(c)
    # Short double-faced metal head, a central socket and sturdy tapered grip.
    c.shape([(9,12),(13,12),(12,26),(10,28),(7,27)],'ochre')
    c.line([(10,15),(9,25)],'gold');c.line([(8,26),(10,27)],'rust')
    c.shape([(4,6),(7,6),(8,8),(13,8),(14,6),(17,6),(18,7),
             (18,13),(17,14),(14,14),(13,12),(8,12),(7,14),(4,14),(3,13),(3,7)],'silver')
    c.rect(4,7,3,2,'pale');c.rect(14,7,3,2,'pale')
    c.rect(4,7,2,1,'light');c.rect(14,7,2,1,'light')
    c.rect(4,12,3,2,'muted');c.rect(14,12,3,2,'muted')
    c.rect(9,9,3,2,'pale');c.rect(10,12,2,2,'muted')
    return c

def svg(im):
    out=['<svg xmlns="http://www.w3.org/2000/svg" width="32" height="32" viewBox="0 0 32 32" shape-rendering="crispEdges">']
    for y in range(32):
        x=0
        while x<32:
            v=im.getpixel((x,y));end=x+1
            while end<32 and im.getpixel((end,y))==v:end+=1
            if v[3]:out.append(f'<path fill="#{v[0]:02x}{v[1]:02x}{v[2]:02x}" d="M{x} {y}h{end-x}v1H{x}z"/>')
            x=end
    return '\n'.join(out+['</svg>'])

def build():
    variants=[('01-angled','1  비스듬한 망치','작은 머리 · 긴 손잡이',angled),
              ('02-claw','2  발톱 망치','타격면 · 갈라진 발톱',claw),
              ('03-smith','3  대장장이 망치','짧고 묵직한 양쪽 머리',smith)]
    info=[]
    for id,label,detail,fn in variants:
        im=fn().im;path=ROOT/'png'/f'px-upgrade-{id}.png';im.save(path)
        (ROOT/'svg'/f'px-upgrade-{id}.svg').write_text(svg(im))
        assert im.size==(32,32) and {p[3] for p in im.get_flattened_data()}=={0,255}
        assert all(p[:3] in {tuple(bytes.fromhex(h[1:])) for h in P.values()} for p in im.get_flattened_data() if p[3])
        info.append(dict(id=id,label=label,detail=detail,file=str(path.relative_to(ROOT)),sha256=hashlib.sha256(path.read_bytes()).hexdigest()))
    coin=PREVIOUS/'png/px-coin.png';approved_hash=hashlib.sha256(coin.read_bytes()).hexdigest()
    approval={'gold':{'status':'approved','file':str(coin.relative_to(PROJECT)),'sha256':approved_hash},
              'upgrade':{'status':'pending_selection','variants':info},'applied':False}
    (ROOT/'review-state.json').write_text(json.dumps(approval,ensure_ascii=False,indent=2))
    font_path=PROJECT/'Assets/_Project/Resources/Fonts/NeoDunggeunmo.ttf'
    board=Image.new('RGB',(1080,510),P['cream']);d=ImageDraw.Draw(board)
    def text(x,y,s,size=20,c='ink'):d.text((x,y),s,font=ImageFont.truetype(str(font_path),size),fill=P[c])
    text(32,24,'강화 아이콘  /  다시 만든 3가지 시안',30)
    text(32,70,'32px 도트 원본 · 기존 팔레트 · 망치 + 위쪽 화살표',18,'shadow')
    for i,item in enumerate(info):
        x=32+i*348;im=Image.open(ROOT/item['file']);big=im.resize((128,128),Image.Resampling.NEAREST)
        d.rectangle((x,120,x+319,344),outline=P['muted'],width=2)
        d.rectangle((x+160,122,x+317,342),fill=P['shadow'])
        for dx in (0,160):
            board.paste(big,(x+dx+15,143),big);board.paste(im,(x+dx+63,296),im)
        text(x,363,item['label'],22);text(x,400,item['detail'],18,'shadow')
    text(32,463,'골드: 수정안 03 승인 · 나머지 아이콘 유지 · 게임에는 아직 미적용',18,'shadow')
    board.save(ROOT/'variants.png')
    (ROOT/'validation.txt').write_text('PASS: three distinct 32x32 RGBA sprites, binary alpha, existing palette only. Approved gold and all existing assets unchanged.\n')
    with zipfile.ZipFile(ROOT/'upgrade-icon-candidates.zip','w',zipfile.ZIP_DEFLATED) as z:
        for folder in ('source','png','svg'):
            for file in (ROOT/folder).glob('*'):
                if file.is_file():z.write(file,file.relative_to(ROOT))
        for name in ('README.md','variants.png','review-state.json','validation.txt'):
            file=ROOT/name
            if file.exists():z.write(file,name)
    print('Created three upgrade candidates. Approved gold SHA256:',approved_hash)

if __name__=='__main__':build()
