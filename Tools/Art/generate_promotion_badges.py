"""Authored pixel crests matching PixelWorkshop's palette; standard library only."""
from pathlib import Path
import math, struct, zlib, uuid
ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'Assets/_Project/Resources/UI/PixelWorkshop'
INK = '#18251e'
def rgba(h):
    if h is None: return (0,0,0,0)
    return tuple(int(h[i:i+2],16) for i in (1,3,5))+(255,)
class Canvas:
    def __init__(self,w,h): self.w,self.h=w,h;self.p=[rgba(None)]*(w*h)
    def rect(self,x,y,w,h,c):
        for yy in range(max(0,y), min(self.h,y+h)):
            for xx in range(max(0,x),min(self.w,x+w)): self.p[yy*self.w+xx]=rgba(c)
    def polygon(self,points,c):
        for y in range(self.h):
            for x in range(self.w):
                inside=False
                for i in range(len(points)):
                    x1,y1=points[i];x2,y2=points[(i+1)%len(points)]
                    if (y1>y+.5)!=(y2>y+.5) and x+.5<(x2-x1)*(y+.5-y1)/(y2-y1)+x1: inside=not inside
                if inside:self.p[y*self.w+x]=rgba(c)
    def save(self,name):
        def chunk(t,d):return struct.pack('!I',len(d))+t+d+struct.pack('!I',zlib.crc32(t+d)&0xffffffff)
        data=b''.join(b'\0'+bytes(sum((list(c) for c in self.p[y*self.w:(y+1)*self.w]),[])) for y in range(self.h))
        path=OUT/(name+'.png');path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('!2I5B',self.w,self.h,8,6,0,0,0))+chunk(b'IDAT',zlib.compress(data))+chunk(b'IEND',b''))
        meta=Path(str(path)+'.meta')
        if not meta.exists():meta.write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\n')
# Twelve-column emblems: broom, water, ward, gear, skyline, hazard, crown,
# flame, world tree, dragon, horns, wings, all-seeing star, rift, creation.
MOTIFS=[
['000001100000','000011110000','001111111100','000111111000','000011110000','000110011000','001100001100','001000000100'],
['000000001100','000000011000','000000110000','000001100000','000111110000','001111111000','011111111100','011011011100'],
['000001100000','000011110000','000111111000','001111111100','011111111110','011110111110','011100011110','001111111100','000111111000'],
['001111111100','011000000110','110110011011','110110011011','110000000011','011001100110','001111111100','000011110000'],
['000011110000','001011110100','011111111110','011100001110','111001100111','111001100111','011100001110','011111111110','001011110100','000011110000'],
['000011000000','000011001100','110011001100','110111101100','111111111111','110110110011','111111111111','110110110011','111111111111'],
['000001100000','000011110000','000111111000','001110011100','011100001110','111001100111','111001100111','111000000111','111111111111'],
['110001100011','111001100111','111111111111','011111111110','011011110110','011111111110','001111111100','001111111100'],
['000000110000','000001110000','000011100000','001011101000','001111111100','011110011100','011100011110','011100111110','001111111100','000111111000'],
['000001100000','001111111100','011111111110','111111111111','011111111110','000011110000','001111111100','011001100110','110001100011'],
['000011001100','000111111000','001111111110','011110110000','111111111000','110011111100','000001110000','000111110000','001111000000','111100000000'],
['110000000011','111000000111','011100001110','001111111100','011111111110','011011110110','011110011110','001111111100','000110011000'],
['111000000111','111100001111','011110011110','001111111100','000111111000','000011110000','000011110000','000111111000','001100001100'],
['000001100000','000011110000','001111111100','111001100111','011011110110','111001100111','001111111100','000011110000','000001100000'],
['000111100000','001100110000','011000011000','110001101100','110011001100','110110001100','011000011000','001100110000','000111100000'],
['000001100000','010001100010','001011110100','000111111000','111111111111','111111111111','000111111000','001011110100','010001100010','000001100000']]
PALETTES=[('#b4bca5','#687861'),('#be9963','#805839'),('#9db8ba','#476f7c'),('#b8aed0','#746388'),('#d2a56c','#9c5e38'),('#dfc67e','#ad7936'),('#e5c16b','#8b5140'),('#e8ce87','#7b4269'),('#e9a564','#8d3943'),('#bbd894','#416b50'),('#e6b575','#743d32'),('#ce8a9d','#673955'),('#e6dfa3','#6f97a9'),('#dabbe7','#715890'),('#abbbef','#444975'),('#fff1c5','#ad8747')]
for rank in range(-1,16):
    gold,base=('#a8ad99','#616a5c') if rank<0 else PALETTES[rank]
    c=Canvas(64,64)
    # Ribbon, laurel and increasingly ornate side ornaments.
    for x in (19,35):
        c.polygon([(x,43),(x+10,43),(x+10,62),(x+5,57),(x,62)],INK)
        c.polygon([(x+2,45),(x+8,45),(x+8,57),(x+5,54),(x+2,57)],base)
    if rank>=5:
        for side in (-1,1):
            for n in range(5):
                x=32+side*(22+n//2)-3;y=15+n*7
                c.polygon([(x,y),(x+6,y+2),(x+5,y+8),(x-1,y+5)],INK)
                c.rect(x+1,y+2,3,4,gold)
    if rank>=10:
        for x in (7,50):
            c.rect(x,9,7,3,gold);c.rect(x+2,6,3,9,gold)
    c.polygon([(12,10),(22,10),(26,6),(38,6),(42,10),(52,10),(52,37),(46,46),(32,55),(18,46),(12,37)],INK)
    c.polygon([(15,13),(24,13),(28,9),(36,9),(40,13),(49,13),(49,36),(43,44),(32,51),(21,44),(15,36)],gold)
    c.polygon([(19,17),(26,17),(29,14),(35,14),(38,17),(45,17),(45,35),(40,41),(32,47),(24,41),(19,35)],INK)
    c.polygon([(21,19),(28,19),(30,16),(34,16),(36,19),(43,19),(43,34),(38,39),(32,43),(26,39),(21,34)],base)
    motif=MOTIFS[rank] if rank>=0 else ['000001100000','000011110000','000111111000','000001100000','000001100000','000001100000']
    ox=20;oy=23 if rank<0 else 21
    for y,row in enumerate(motif):
        for x,v in enumerate(row):
            if v=='1':c.rect(ox+x*2,oy+y*2,2,2,'#fff1c5')
    c.rect(16,14,2,16,'#fff1c5');c.rect(22,11,4,2,'#fff1c5')
    # Rank notches are additional structure, not a substitute for each unique emblem.
    for n in range(1+max(0,rank)%5):c.rect(25+n*3,46,2,2,INK)
    c.save('px-rank-trainee' if rank<0 else f'px-rank-{rank:02}')
# Dedicated medal tab icon; recognizably different from the upgrade arrow.
c=Canvas(32,32)
c.polygon([(7,15),(16,18),(11,31),(7,26),(3,28)],INK);c.polygon([(25,15),(16,18),(21,31),(25,26),(29,28)],INK)
c.polygon([(8,17),(13,19),(10,27),(8,23),(6,25)],'#a25230');c.polygon([(24,17),(19,19),(22,27),(24,23),(26,25)],'#a25230')
c.polygon([(10,1),(22,1),(28,7),(28,19),(22,25),(10,25),(4,19),(4,7)],INK)
c.polygon([(11,4),(21,4),(25,8),(25,18),(21,22),(11,22),(7,18),(7,8)],'#d8bb73')
c.polygon([(15,6),(18,11),(23,12),(19,16),(19,20),(15,18),(11,20),(12,15),(9,11),(14,11)],'#fff1c5');c.save('px-promotion')
# Two diagonal silver chains cross beneath one brass lock. Captions stay below.
c=Canvas(160,44)
for slope in (-.23,.23):
    angle=math.atan(slope);co,si=math.cos(angle),math.sin(angle)
    for x in range(-8,168,16):
        def link(points):
            return [(round(x+px*co-py*si),round(22+(x-80)*slope+px*si+py*co)) for px,py in points]
        c.polygon(link([(-9,-4),(3,-8),(10,-2),(10,4),(-2,8),(-9,3)]),INK)
        c.polygon(link([(-7,-3),(3,-6),(8,-1),(8,3),(-2,6),(-7,2)]),'#a8afaa')
        c.polygon(link([(-4,-1),(2,-3),(5,0),(5,1),(-2,3),(-4,1)]),INK)
c.save('px-promotion-chain')
# Separate lock keeps its proportions when the corner-to-corner chains stretch.
c=Canvas(32,40)
c.rect(8,0,16,20,INK);c.rect(11,3,10,15,'#cbd0ba');c.rect(14,6,4,12,INK)
c.rect(3,13,26,23,INK);c.rect(6,16,20,17,'#b99753');c.rect(7,17,18,3,'#f0d69a');c.rect(14,22,4,5,INK);c.rect(15,27,2,3,INK);c.save('px-promotion-lock')
print('Generated 17 rank crests, promotion medal and chain lock.')
