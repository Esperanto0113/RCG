"""Authored pixel-grid UI icons. Writes only to this review folder, never Assets.

Run with Pillow. Every asset is drawn on an integer pixel grid, with a binary
alpha channel. SVG exports contain the same horizontal pixel runs as the PNG.
"""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
import json, math, hashlib, zipfile

ROOT = Path(__file__).resolve().parents[1]
PROJECT = ROOT.parents[2]
P = dict(ink='#18251e', shadow='#465343', muted='#74816a', sage='#aab78b',
         cream='#e5dcb5', light='#fff1c5', gold='#d8ac55', ochre='#9b6839',
         rust='#a25230', red='#d77c51', green='#76925b', blue='#699799',
         pale='#b7d1c2', violet='#897593', purple='#574d71', silver='#a5b4a5',
         gear='#a2a2a2', gear_light='#d0d0d0', gear_shade='#777777')

class Pixel:
    def __init__(self,w=32,h=32):
        self.im=Image.new('RGBA',(w,h)); self.d=ImageDraw.Draw(self.im)
    def rect(self,x,y,w,h,c): self.d.rectangle((x,y,x+w-1,y+h-1),fill=P.get(c,c))
    def poly(self,points,c): self.d.polygon(points,fill=P.get(c,c))
    def line(self,points,c,width=1): self.d.line(points,fill=P.get(c,c),width=width)
    def stamp(self,rows,x,y,c='light',scale=1):
        for yy,row in enumerate(rows):
            for xx,v in enumerate(row):
                if v not in '.0 ': self.rect(x+xx*scale,y+yy*scale,scale,scale,c)
    def framed(self,points,inside):
        mask=Image.new('1',self.im.size);ImageDraw.Draw(mask).polygon(points,fill=1)
        # Expand a silhouette by one pixel in the four cardinal directions.
        for dx,dy in ((-1,0),(1,0),(0,-1),(0,1),(0,0)):
            self.im.paste(P['ink'],(dx,dy),mask)
        self.poly(points,inside)

ICONS=[]
def save(c,name,label,group='common',scale=1,motif=''):
    im=c.im.resize((c.im.width*scale,c.im.height*scale),Image.Resampling.NEAREST)
    filename=f'px-{name}.png';im.save(ROOT/'png'/filename)
    svg=[f'<svg xmlns="http://www.w3.org/2000/svg" width="{im.width}" height="{im.height}" viewBox="0 0 {im.width} {im.height}" shape-rendering="crispEdges">']
    pixels=[]
    for y in range(im.height):
        row=[];x=0
        while x<im.width:
            col=im.getpixel((x,y));end=x+1
            while end<im.width and im.getpixel((end,y))==col:end+=1
            if col[3]:
                hx='#%02x%02x%02x'%col[:3]
                svg.append(f'<path fill="{hx}" d="M{x} {y}h{end-x}v1H{x}z"/>')
                row.append([x,end-x,hx])
            x=end
        pixels.append(row)
    svg.append('</svg>');(ROOT/'svg'/f'px-{name}.svg').write_text('\n'.join(svg))
    (ROOT/'source'/f'px-{name}.pixels.json').write_text(json.dumps({'size':im.size,'rows':pixels},separators=(',',':')))
    ICONS.append(dict(id=name,label=label,group=group,motif=motif,file='png/'+filename,
                      original='Assets/_Project/Resources/UI/PixelWorkshop/'+filename,
                      size=list(im.size),logical_size=list(c.im.size),sha256=hashlib.sha256((ROOT/'png'/filename).read_bytes()).hexdigest()))

def coin():
    c=Pixel()
    # Broad round face, a thin offset edge and a shallow inset like a coin.
    # Integer-resolution ellipses intentionally retain their pixel stair steps.
    c.d.ellipse((3,4,28,29),fill=P['ochre'],outline=P['ink'])
    c.d.ellipse((2,2,27,27),fill=P['gold'],outline=P['ink'])
    c.line([(4,12),(5,9),(8,6),(11,4),(18,4)],'cream')
    c.d.ellipse((6,6,23,23),fill=P['ochre'])
    c.d.ellipse((7,7,23,23),fill=P['gold'])
    c.line([(22,24),(19,26),(13,26)],'gold')
    money=['...#...','...#...','..####.','.##..##','.##....','.####..',
           '..####.','....##.','....##.','##..##.','.####..','...#...','...#...']
    c.stamp(money,12,9,'ochre');c.stamp(money,11,8,'cream')
    return c

def status():
    c=Pixel();c.framed([(5,5),(26,5),(28,7),(28,26),(4,26),(4,7)],'ochre')
    c.rect(6,7,21,17,'cream');c.rect(7,8,19,1,'light');c.rect(23,24,4,1,'shadow')
    c.rect(8,10,8,11,'shadow');c.rect(10,11,4,1,'gold');c.rect(9,12,6,4,'gold')
    c.rect(10,13,4,4,'cream');c.rect(9,17,6,3,'green');c.rect(8,19,8,2,'green')
    c.rect(19,11,6,2,'ink');c.rect(19,15,6,1,'muted');c.rect(19,18,4,1,'muted')
    c.rect(10,3,12,4,'ink');c.rect(12,4,8,3,'silver');c.rect(14,3,4,1,'light')
    return c

def upgrade():
    c=Pixel()
    # Reference supplies the oblique hammer silhouette, not its gold color.
    c.framed([(14,14),(17,17),(6,28),(3,27),(3,24)],'ochre')
    c.line([(14,16),(5,25)],'gold',2);c.line([(4,26),(6,27)],'rust')
    c.framed([(8,6),(12,3),(21,14),(17,17)],'silver')
    c.line([(9,6),(12,4),(19,13)],'pale',2)
    c.line([(9,6),(12,4)],'light')
    c.line([(17,16),(20,14)],'muted',2)
    c.poly([(26,5),(30,10),(28,10),(28,26),(24,26),(24,10),(22,10)],'ink')
    c.poly([(26,7),(28,9),(27,9),(27,24),(25,24),(25,9),(24,9)],'green')
    c.rect(25,11,1,12,'sage')
    return c

def equipment():
    c=Pixel();c.rect(11,4,11,8,'ink');c.rect(13,6,7,5,'ochre');c.rect(14,7,5,5,'ink')
    c.framed([(4,11),(6,9),(26,9),(28,11),(28,26),(4,26)],'green')
    c.rect(6,11,20,6,'sage');c.rect(6,11,20,1,'cream');c.rect(5,18,22,2,'ink')
    c.rect(6,21,20,3,'shadow');c.rect(8,22,3,1,'green');c.rect(22,21,3,3,'green')
    c.rect(14,16,5,7,'ink');c.rect(15,16,3,5,'gold');c.rect(15,16,3,1,'light')
    c.rect(5,24,2,2,'ochre');c.rect(25,24,2,2,'ochre');return c

def promotion():
    c=Pixel();c.framed([(8,17),(15,19),(11,29),(8,25),(4,26)],'rust')
    c.framed([(18,19),(24,17),(28,26),(24,25),(21,29)],'rust')
    c.line([(9,22),(10,24)],'red');c.line([(22,22),(23,24)],'red')
    c.poly([(11,3),(21,3),(26,8),(26,18),(21,23),(11,23),(6,18),(6,8)],'ink')
    c.poly([(12,5),(20,5),(24,9),(24,17),(20,21),(12,21),(8,17),(8,9)],'ochre')
    c.poly([(12,5),(20,5),(23,8),(23,16),(19,20),(12,20),(9,17),(9,9)],'gold')
    c.line([(10,10),(10,8),(13,6),(18,6)],'light')
    c.poly([(17,9),(19,13),(24,13),(20,17),(21,21),(17,19),(13,21),(14,17),(10,13),(15,13)],'ochre')
    c.poly([(16,8),(18,12),(23,12),(19,16),(20,20),(16,18),(12,20),(13,16),(9,12),(14,12)],'light')
    return c

def dungeon():
    c=Pixel();c.poly([(5,28),(5,12),(8,6),(12,3),(21,3),(26,8),(28,13),(28,28)],'ink')
    c.poly([(7,26),(7,12),(10,7),(13,5),(20,5),(24,9),(26,13),(26,26)],'muted')
    c.poly([(11,25),(11,13),(14,9),(19,9),(23,13),(23,25)],'ink')
    c.line([(8,12),(11,7),(14,6),(19,6)],'sage',2)
    c.rect(7,15,3,1,'shadow');c.rect(23,17,3,1,'shadow');c.rect(7,21,3,1,'shadow')
    c.rect(12,23,11,2,'silver');c.rect(14,20,9,2,'muted');c.rect(17,17,6,2,'shadow')
    c.rect(25,11,2,1,'cream');c.rect(4,15,4,6,'ink');c.rect(5,14,2,4,'red');c.rect(5,13,1,3,'light')
    return c

def quest():
    c=Pixel();c.framed([(7,5),(22,5),(26,9),(26,26),(7,26)],'ochre')
    c.poly([(8,6),(20,6),(20,11),(25,11),(25,24),(8,24)],'cream')
    c.line([(9,7),(18,7)],'light');c.rect(20,6,1,5,'ochre');c.rect(21,10,4,1,'ochre')
    c.rect(11,11,6,1,'muted');c.rect(11,14,8,1,'muted');c.rect(11,17,3,1,'muted')
    c.line([(15,21),(19,25),(28,16)],'ink',4);c.line([(15,20),(19,24),(28,15)],'green',2)
    c.rect(5,26,17,2,'ink');return c

def settings():
    c=Pixel()
    # One connected eight-tooth silhouette with a transparent center hole.
    outline=[(13,3),(18,3),(18,7),(21,8),(24,5),(27,8),(24,11),
             (25,14),(29,14),(29,18),(25,18),(24,21),(27,24),(24,27),
             (21,24),(18,25),(18,29),(13,29),(13,25),(10,24),(7,27),
             (4,24),(7,21),(6,18),(2,18),(2,14),(6,14),(7,11),(4,8),
             (7,5),(10,8),(13,7)]
    c.framed(outline,'gear')
    c.line([(14,4),(17,4)],'gear_light')
    c.line([(5,8),(7,6),(10,9)],'gear_light')
    c.line([(3,15),(3,17)],'gear_light')
    c.line([(14,28),(17,28)],'gear_shade')
    c.line([(22,24),(24,26),(26,24)],'gear_shade')
    c.poly([(13,10),(18,10),(21,13),(21,18),(18,21),(13,21),(10,18),(10,13)],'ink')
    c.poly([(14,11),(17,11),(20,14),(20,17),(17,20),(14,20),(11,17),(11,14)],(0,0,0,0))
    return c

def menu():
    c=Pixel()
    for y in (6,14,22):
        c.rect(4,y,24,5,'ink');c.rect(5,y,22,1,'muted');c.rect(6,y+1,20,2,'shadow')
    return c

def close():
    c=Pixel()
    c.poly([(7,4),(16,13),(25,4),(28,7),(19,16),(28,25),(25,28),(16,19),(7,28),(4,25),(13,16),(4,7)],'ink')
    c.line([(7,7),(25,25)],'shadow',2);c.line([(25,7),(7,25)],'shadow',2)
    c.line([(7,6),(14,13)],'muted');c.line([(25,6),(18,13)],'muted');return c

def lock(tall=False):
    c=Pixel(32,40 if tall else 32);dy=6 if tall else 0
    c.poly([(9,14+dy),(9,7+dy),(12,3+dy),(20,3+dy),(23,7+dy),(23,14+dy)],'ink')
    c.poly([(11,14+dy),(11,8+dy),(13,5+dy),(19,5+dy),(21,8+dy),(21,14+dy)],'silver')
    c.poly([(14,14+dy),(14,9+dy),(15,8+dy),(17,8+dy),(18,9+dy),(18,14+dy)],'ink')
    c.line([(12,10+dy),(12,8+dy),(14,6+dy),(18,6+dy)],'light')
    c.framed([(6,14+dy),(26,14+dy),(27,16+dy),(27,27+dy),(24,29+dy),(8,29+dy),(5,27+dy),(5,16+dy)],'ochre')
    c.rect(7,16+dy,18,9,'gold');c.rect(8,16+dy,16,1,'light');c.rect(7,26+dy,17,1,'gold')
    c.rect(14,19+dy,5,4,'ink');c.rect(15,22+dy,3,4,'ink');c.rect(15,19+dy,1,1,'ochre')
    return c

def chain():
    c=Pixel(160,44)
    for slope in (-.20,.20):
        for x in range(-8,170,13):
            y=22+round((x-80)*slope)
            outer=[(x-6,y-2),(x-2,y-5),(x+4,y-5),(x+7,y-2),(x+7,y+1),(x+3,y+4),(x-3,y+4),(x-6,y+1)]
            c.poly(outer,'ink');c.line([(x-4,y-2),(x-1,y-4),(x+3,y-4),(x+5,y-2)],'pale',2)
            c.line([(x-4,y+1),(x-2,y+3),(x+2,y+3),(x+5,y)],'muted',2)
            c.poly([(x-2,y-1),(x+2,y-2),(x+3,y),(x,y+1),(x-2,y+1)],'ink')
    return c

# Each qualification gets a semantic crest; later tiers also change silhouette.
MOTIFS={
 'trainee':['.##....##.','..##..##..','...####...','...####...','..##..##..','.##....##.'],
 '00':['....##....','...####...','..######..','...####...','..##..##..','.##....##.'],
 '01':['.......##.','......##..','.....##...','....##....','..#####...','.#######..','########..','.#.#.#.#..'],
 '02':['....##....','...####...','..######..','.########.','##########','####..####','.########.','..######..'],
 '03':['..######..','.########.','##......##','##.##.##.#','##.##.##.#','##......##','.##.##.##.','..######..'],
 '04':['...####...','.########.','##..##..##','##.####.##','###....###','###....###','##.####.##','##..##..##','.########.','...####...'],
 '05':['....##....','.#..##....','###.##.##.','###.##.##.','##########','##.##.##.#','##########','##.##.##.#'],
 '06':['....##....','...####...','..##..##..','.##....##.','##..##..##','##..##..##','##......##','##########'],
 '07':['##..##..##','##..##..##','###.##.###','.########.','.########.','..######..','..######..'],
 '08':['.....##...','....###...','..#.##.#..','..######..','.########.','.###..###.','####..####','.########.','..######..'],
 '09':['....##....','..######..','.########.','##########','.########.','...####...','....##....','...####...','..##..##..','.##....##.'],
 '10':['.....#..#.','....#####.','...######.','..####....','.######...','##..#####.','....###...','..#####...','.###......','#####.....'],
 '11':['##......##','###....###','.###..###.','..######..','.########.','.##.##.##.','.########.','..##..##..','...#..#...'],
 '12':['##......##','###....###','####..####','.########.','..######..','...####...','....##....','...####...','..##..##..'],
 '13':['....##....','....##....','..######..','###.##.###','##.####.##','###.##.###','..######..','....##....','....##....'],
 '14':['...####...','..##..##..','.##....##.','##...##.##','##..##..##','##.##...##','.##....##.','..##..##..','...####...'],
 '15':['....##....','.#..##..#.','..######..','...####...','##########','##########','...####...','..######..','.#..##..#.','....##....']}
LABELS=['정식 청소 기술자격증','5급','4급','3급','2급','1급','국가 권력급','왕실 공인','제국 특급','세계수 정화','용왕 인정','마계 제패','천계 공인','신격','차원 정화','창세']
SUBJECTS=['정식 인장','빗자루','물방울','방호 가면','톱니','도시','재난 경고','왕관','마력 불꽃','세계수','용','마계의 뿔','천계의 날개','신성한 눈','차원 문','창조의 별']

def badge(rank):
    c=Pixel();key='trainee' if rank<0 else f'{rank:02}'
    face='shadow' if rank<0 else ['green','ochre','blue','purple','rust','ochre','rust','purple','rust','green','rust','purple','blue','purple','purple','ochre'][rank]
    metal='silver' if rank<0 else ('ochre' if rank<2 else 'silver' if rank<5 else 'gold')
    hi='cream' if rank<0 else 'light'
    if rank<0:
        # Sewn cloth patch before certification.
        c.framed([(7,6),(24,6),(26,9),(26,23),(23,26),(8,26),(5,23),(5,9)],'muted')
        c.rect(8,9,16,14,'shadow')
        for x in range(8,25,3):c.rect(x,7,1,1,'cream');c.rect(x,25,1,1,'sage')
        for y in range(10,24,3):c.rect(6,y,1,1,'sage');c.rect(25,y,1,1,'cream')
    else:
        # Ribbon tails common to all earned qualifications.
        c.framed([(9,20),(15,23),(12,29),(10,26),(7,28)],'rust')
        c.framed([(17,23),(23,20),(25,28),(22,26),(20,29)],'rust')
        c.line([(10,25),(11,27)],'red');c.line([(21,25),(22,27)],'red')
        if rank>=9:
            # Laurel turns into wings and finally celestial rays.
            for side in (-1,1):
                for j in range(4):
                    x=16+side*(12+j%2);y=8+j*4
                    c.framed([(x-1,y),(x+1,y-2),(x+1,y+2),(x-1,y+3)],metal)
            if rank>=13:
                for x,y in ((16,1),(3,4),(28,4),(1,16),(30,16)):
                    c.rect(x,y,1,3,hi);c.rect(x-1,y+1,3,1,hi)
        if rank<5:
            outer=[(11,4),(20,4),(25,8),(27,13),(27,18),(23,23),(18,26),(12,25),(7,21),(4,16),(5,11),(8,7)]
            inner=[(12,7),(19,7),(23,10),(24,14),(24,17),(21,21),(17,23),(12,22),(9,19),(7,15),(8,12),(10,9)]
        else:
            outer=[(7,4),(13,4),(16,2),(19,4),(25,4),(25,19),(22,24),(16,28),(10,24),(7,19)]
            inner=[(9,7),(14,7),(16,5),(18,7),(23,7),(23,18),(20,22),(16,25),(12,22),(9,18)]
        c.framed(outer,metal);c.framed(inner,face)
        c.line([(8,12),(8,9),(11,6)],hi);c.rect(12,5,4,1,hi)
        if rank>=5:
            c.line([(10,8),(13,8),(16,6),(19,8),(22,8)],hi)
            c.line([(10,18),(13,22),(16,24),(20,21)],metal)
    rows=MOTIFS[key];y=12 if rank<0 else 10 if len(rows)>=9 else 11
    x=11
    c.stamp(rows,x+1,y+1,'ink');c.stamp(rows,x,y,hi)
    # Subtle material lighting without gradients or sparkle noise.
    if rank>=0:c.rect(11,23,2,1,'ochre')
    return c

def build():
    ICONS.clear()
    for sub in ('png','svg','source'): (ROOT/sub).mkdir(exist_ok=True)
    common=[('coin','골드',coin),('status','상태 · 프로필',status),('upgrade','강화',upgrade),('equipment','장비',equipment),('promotion','승급',promotion),('dungeon','던전',dungeon),('check','퀘스트',quest),('settings','설정',settings),('menu','메뉴',menu),('close','닫기',close),('lock','잠김',lock),('promotion-lock','승급 잠금',lambda:lock(True)),('promotion-chain','승급 사슬',chain)]
    for name,label,fn in common:save(fn(),name,label)
    save(badge(-1),'rank-trainee','수습 청소부','qualification',2,'바느질 패치')
    for rank in range(16):save(badge(rank),f'rank-{rank:02}',LABELS[rank],'qualification',2,SUBJECTS[rank])
    (ROOT/'manifest.json').write_text(json.dumps({'version':3,'applied':False,'palette':P,'icons':ICONS},ensure_ascii=False,indent=2))
    # Transparent atlas uses uniform 64px cells; no filtering or packed rotations.
    atlas=Image.new('RGBA',(8*64,4*64));regions={}
    for i,item in enumerate([v for v in ICONS if v['id']!='promotion-chain']):
        im=Image.open(ROOT/item['file']);x=(i%8)*64+(64-im.width)//2;y=(i//8)*64+(64-im.height)//2
        atlas.paste(im,(x,y));regions[item['id']]=dict(x=x,y=y,w=im.width,h=im.height)
    atlas.save(ROOT/'atlas.png');(ROOT/'atlas.json').write_text(json.dumps(regions,indent=2))
    # Human review sheet: show a large preview and actual native dimensions.
    font_path=PROJECT/'Assets/_Project/Resources/Fonts/NeoDunggeunmo.ttf'
    def font(size):return ImageFont.truetype(str(font_path),size)
    def text(im,xy,s,size=18,color='ink'):ImageDraw.Draw(im).text(xy,s,font=font(size),fill=P.get(color,color))
    board=Image.new('RGB',(1440,1820),P['cream']);d=ImageDraw.Draw(board)
    text(board,(48,30),'RCG  /  도트 작업실',36);text(board,(48,78),'스킬 제외 UI 아이콘 · 검토본 03',25)
    text(board,(48,118),'32px 그리드  /  기존 팔레트 + 설정 전용 회색  /  투명 PNG + 픽셀 SVG',18,'shadow')
    d.rectangle((48,162,1392,164),fill=P['muted']);text(board,(48,188),'공통 아이콘 13종',24)
    for i,item in enumerate(ICONS[:12]):
        x=48+(i%6)*228;y=238+(i//6)*240
        d.rectangle((x,y,x+202,y+176),fill=P['shadow'])
        im=Image.open(ROOT/item['file']);s=3 if im.height==40 else 4;q=im.resize((im.width*s,im.height*s),Image.Resampling.NEAREST)
        board.paste(q,(x+(202-q.width)//2,y+(176-q.height)//2),q)
        text(board,(x,y+184),item['label'],18);text(board,(x,y+207),f"{item['size'][0]} x {item['size'][1]}",14,'shadow')
    item=ICONS[12];im=Image.open(ROOT/item['file']);q=im.resize((480,132),Image.Resampling.NEAREST)
    d.rectangle((48,728,576,878),fill=P['shadow']);board.paste(q,(72,737),q)
    text(board,(610,748),'승급 사슬  160 x 44',22);text(board,(610,786),'잠금 아이콘과 분리된 투명 원본',18,'shadow')
    text(board,(48,920),'자격증 17종',24);text(board,(280,925),'문양과 외형으로 단계 구분 · 64px 파일 / 32px 도트 그리드',18,'shadow')
    for i,item in enumerate(ICONS[13:]):
        x=48+(i%6)*228;y=978+(i//6)*235
        d.rectangle((x,y,x+202,y+150),fill=P['shadow'])
        im=Image.open(ROOT/item['file']);q=im.resize((128,128),Image.Resampling.NEAREST);board.paste(q,(x+37,y+11),q)
        # Show a 32px rendition beside the enlarged one for readability checks.
        small=im.resize((32,32),Image.Resampling.NEAREST);board.paste(small,(x+6,y+112),small)
        label=item['label'];text(board,(x,y+160),label,16 if len(label)>11 else 18)
        text(board,(x,y+187),item['motif'],14,'shadow')
    text(board,(48,1720),'원본 보존 · 아직 게임에 적용하지 않음',22)
    text(board,(48,1760),'스킬 / 캐릭터 초상화 / 장비·펫 일러스트 / UI 패널 프레임은 이번 제작에서 제외',18,'shadow')
    board.save(ROOT/'overview.png')
    common_board=Image.new('RGB',(1440,880),P['cream']);cd=ImageDraw.Draw(common_board)
    text(common_board,(48,26),'공통 아이콘  /  밝은 바탕 + 어두운 바탕',30)
    text(common_board,(48,78),'큰 그림은 정수 2배 · 아래 작은 그림은 원본 크기',18,'shadow')
    for i,item in enumerate(ICONS[:12]):
        x=48+(i%6)*228;y=136+(i//6)*240
        cd.rectangle((x,y,x+202,y+150),outline=P['muted'],width=2)
        cd.rectangle((x+102,y+2,x+200,y+148),fill=P['shadow'])
        im=Image.open(ROOT/item['file']);q=im.resize((im.width*2,im.height*2),Image.Resampling.NEAREST)
        for dx in (0,102):
            common_board.paste(q,(x+dx+(100-q.width)//2,y+12),q)
            common_board.paste(im,(x+dx+(100-im.width)//2,y+106),im)
        text(common_board,(x,y+162),item['label'],18)
        text(common_board,(x,y+189),f"{im.width} x {im.height}",14,'shadow')
    cd.rectangle((48,638,1392,824),fill=P['shadow'])
    ci=Image.open(ROOT/'png/px-promotion-chain.png');q=ci.resize((480,132),Image.Resampling.NEAREST)
    common_board.paste(q,(72,665),q)
    text(common_board,(612,665),'승급 사슬  /  별도 투명 원본',22,'light')
    text(common_board,(612,710),'메뉴·닫기는 밝은 버튼 위에서 사용하는 짙은 문양',18,'cream')
    text(common_board,(612,746),'UI 바탕과 아이콘 그림은 합치지 않고 분리',18,'cream')
    common_board.save(ROOT/'common-preview.png')
    revision=Image.new('RGB',(640,364),P['cream']);rd=ImageDraw.Draw(revision)
    text(revision,(32,22),'수정안 03  /  골드 · 강화',28)
    for i,(name,label) in enumerate((('coin','둥근 동전 면 + 얇은 옆면'),('upgrade','비스듬한 망치 + 상승 화살표'))):
        x=24+i*310
        rd.rectangle((x,86,x+277,278),outline=P['muted'],width=2)
        rd.rectangle((x+140,88,x+275,276),fill=P['shadow'])
        im=Image.open(ROOT/f'png/px-{name}.png');large=im.resize((96,96),Image.Resampling.NEAREST)
        for dx in (0,140):
            revision.paste(large,(x+dx+21,105),large)
            revision.paste(im,(x+dx+53,228),im)
        text(revision,(x,298),label,18)
    revision.save(ROOT/'changes-preview.png')
    # Basic validation: all expected replacements, binary alpha, native palette.
    palette=set(tuple(bytes.fromhex(h[1:])) for h in P.values())
    for item in ICONS:
        im=Image.open(ROOT/item['file']);colors=set(im.get_flattened_data())
        assert im.mode=='RGBA' and im.size==tuple(item['size'])
        assert {v[3] for v in colors}=={0,255}
        assert all(v[:3] in palette for v in colors if v[3])
        old=Image.open(PROJECT/item['original']);assert old.size==im.size,(item['id'],old.size,im.size)
    assert len(ICONS)==30 and len({i['sha256'] for i in ICONS})==30
    assert not any(i['id'] in ('skill','sweep','wipe','spray') for i in ICONS)
    (ROOT/'validation.txt').write_text('PASS: 30 unique icons; original file dimensions preserved; binary alpha; original palette plus three neutral gear grays; no skill assets; no Assets writes.\n')
    with zipfile.ZipFile(ROOT/'rcg-nonskill-icons-v3.zip','w',zipfile.ZIP_DEFLATED) as z:
        for folder in ('png','svg','source'):
            for p in sorted((ROOT/folder).glob('*')):
                if p.is_file():z.write(p,p.relative_to(ROOT))
        for name in ('manifest.json','atlas.png','atlas.json','overview.png','common-preview.png','changes-preview.png','validation.txt','README.md'):
            p=ROOT/name
            if p.exists():z.write(p,name)
    print('Created and verified',len(ICONS),'icons in',ROOT)

if __name__=='__main__':build()
